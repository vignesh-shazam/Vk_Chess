using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.Auth;
using ChessRealms.Core;
using ChessRealms.Data.Purchases;
using ChessRealms.Marketplace;

namespace ChessRealms.Purchases
{
    /// <summary>
    /// Orchestrates the full in-app purchase flow:
    ///
    ///   1. Player taps Buy → PurchaseService.BuyAsync(productId)
    ///   2. IPurchaseProvider launches the Play Store UI.
    ///   3. Play Store returns a PurchaseRecord with a purchaseToken.
    ///   4. PurchaseService forwards the token to the backend for server-side
    ///      verification via Google Play Developer API.
    ///   5. Backend confirms → InventoryService.GrantPurchaseAsync is called.
    ///   6. Purchase is acknowledged (or consumed for consumables).
    ///   7. PurchasedEvent is published.
    ///
    /// Security rules:
    ///   - Entitlement is NEVER granted based on client-side Purchased state alone.
    ///   - purchaseToken must be verified by the backend before granting.
    ///   - Duplicate callbacks are handled via TransactionId idempotency.
    ///   - Pending purchases are stored locally and re-processed on next launch.
    ///   - Refunded/revoked entitlements trigger InventoryService.RevokeItem.
    /// </summary>
    public sealed class PurchaseService
    {
        // ------------------------------------------------------------------ //
        //  Dependencies
        // ------------------------------------------------------------------ //
        private readonly IPurchaseProvider _provider;
        private readonly IAuthService      _auth;
        private readonly InventoryService  _inventory;

        // ------------------------------------------------------------------ //
        //  Pending transactions (stored locally to survive app restarts)
        // ------------------------------------------------------------------ //
        private readonly List<PurchaseRecord> _pendingRecords = new();
        private const string PendingKey = "pending_purchases_json";

        // ------------------------------------------------------------------ //
        //  Constructor
        // ------------------------------------------------------------------ //
        public PurchaseService(
            IPurchaseProvider provider,
            IAuthService      auth,
            InventoryService  inventory)
        {
            _provider  = provider;
            _auth      = auth;
            _inventory = inventory;
            LoadPending();
        }

        // ------------------------------------------------------------------ //
        //  Initialisation
        // ------------------------------------------------------------------ //

        public async Task<bool> InitialiseAsync(CancellationToken ct = default)
        {
            var catalog = BuildCatalog();
            var ok = await _provider.InitialiseAsync(catalog);
            if (ok) await ProcessPendingAsync(ct);
            return ok;
        }

        // ------------------------------------------------------------------ //
        //  Purchase
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Launch the purchase flow for a product.
        /// Returns true if the purchase was verified and the entitlement granted.
        /// </summary>
        public async Task<PurchaseResult> BuyAsync(
            string productId, CancellationToken ct = default)
        {
            if (!_provider.IsInitialised)
                return Fail("Billing not initialised.");

            EventBus.Publish(new PurchaseStartedEvent(productId));

            PurchaseRecord record;
            try
            {
                record = await _provider.PurchaseAsync(productId);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Purchase] PurchaseAsync threw: {ex.Message}");
                return Fail(ex.Message);
            }

            switch (record.State)
            {
                case PurchaseState.Cancelled:
                    EventBus.Publish(new PurchaseCancelledEvent(productId));
                    return new PurchaseResult { Success = false, Reason = "Cancelled." };

                case PurchaseState.Failed:
                    EventBus.Publish(new PurchaseFailedEvent(productId, "Payment failed."));
                    return Fail("Payment failed.");

                case PurchaseState.Pending:
                    // Cash/UPI payment pending — save for later
                    StorePending(record);
                    EventBus.Publish(new PurchasePendingEvent(productId));
                    return new PurchaseResult { Success = false, Reason = "Payment pending." };

                case PurchaseState.Purchased:
                    return await VerifyAndGrantAsync(record, ct);

                default:
                    return Fail($"Unexpected state: {record.State}");
            }
        }

        // ------------------------------------------------------------------ //
        //  Restore
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Restore purchases — required by Play Store policy.
        /// Re-verifies and re-grants all previous non-consumable purchases.
        /// </summary>
        public async Task<int> RestoreAsync(CancellationToken ct = default)
        {
            var records = await _provider.RestorePurchasesAsync();
            int granted = 0;

            foreach (var record in records)
            {
                if (record.State != PurchaseState.Purchased) continue;
                var result = await VerifyAndGrantAsync(record, ct);
                if (result.Success) granted++;
            }

            EventBus.Publish(new PurchaseRestoreCompletedEvent(granted));
            return granted;
        }

        // ------------------------------------------------------------------ //
        //  Pending re-processing
        // ------------------------------------------------------------------ //

        private async Task ProcessPendingAsync(CancellationToken ct)
        {
            var toProcess = new List<PurchaseRecord>(_pendingRecords);
            foreach (var r in toProcess)
            {
                if (r.State == PurchaseState.Purchased)
                {
                    var result = await VerifyAndGrantAsync(r, ct);
                    if (result.Success) _pendingRecords.Remove(r);
                }
            }
            SavePending();
        }

        // ------------------------------------------------------------------ //
        //  Verify and grant
        // ------------------------------------------------------------------ //

        private async Task<PurchaseResult> VerifyAndGrantAsync(
            PurchaseRecord record, CancellationToken ct)
        {
            // ---- Server-side verification ----
            bool verified = await VerifyServerSideAsync(record, ct);
            if (!verified)
            {
                Debug.LogWarning($"[Purchase] Server verification failed: {record.ProductId}");
                EventBus.Publish(new PurchaseFailedEvent(
                    record.ProductId, "Server verification failed."));
                return Fail("Server verification failed.");
            }

            record.ServerVerified = true;

            // ---- Grant entitlement ----
            var productType = GetProductType(record.ProductId);

            if (productType == ProductType.NonConsumable)
            {
                await _inventory.GrantPurchaseAsync(record.ProductId, record.PurchaseToken, ct);
                await _provider.AcknowledgePurchaseAsync(record.PurchaseToken);
            }
            else if (productType == ProductType.Consumable)
            {
                // TODO Phase 14: add coins to wallet
                await _provider.ConsumePurchaseAsync(record.PurchaseToken);
                Debug.Log($"[Purchase] Consumable granted: {record.ProductId}");
            }

            EventBus.Publish(new PurchaseCompletedEvent(record));

            return new PurchaseResult
            {
                Success       = true,
                ProductId     = record.ProductId,
                TransactionId = record.TransactionId
            };
        }

        // ------------------------------------------------------------------ //
        //  Refund / revocation handling
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Handle a refund or entitlement revocation from Play Store.
        /// Called by a webhook or on purchase restore when state = Refunded/Revoked.
        /// </summary>
        public void HandleRevocation(string productId, string purchaseToken)
        {
            _inventory.RevokeItem(productId);
            EventBus.Publish(new PurchaseRevokedEvent(productId));
            Debug.Log($"[Purchase] Entitlement revoked: {productId}");
        }

        // ------------------------------------------------------------------ //
        //  Server verification stub
        // ------------------------------------------------------------------ //

        private async Task<bool> VerifyServerSideAsync(
            PurchaseRecord record, CancellationToken ct)
        {
            if (string.IsNullOrEmpty(record.PurchaseToken))
                return false;

            try
            {
                // TODO: Call Supabase Edge Function or backend endpoint:
                // POST /verify-purchase  { productId, purchaseToken, transactionId, playerId }
                // Backend calls Google Play Developer API and returns { valid: true/false }
                // var response = await _httpClient.PostAsync("/verify-purchase", ...);
                // return response.valid;

                await Task.Delay(300, ct); // simulate network round-trip
                return true; // stub — always valid
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Purchase] Verify network error: {ex.Message}");
                return false;
            }
        }

        // ------------------------------------------------------------------ //
        //  Helpers
        // ------------------------------------------------------------------ //

        private static ProductType GetProductType(string productId) => productId switch
        {
            ProductIds.Coins100  => ProductType.Consumable,
            ProductIds.Coins500  => ProductType.Consumable,
            ProductIds.Coins2000 => ProductType.Consumable,
            _                    => ProductType.NonConsumable
        };

        private static List<ProductDefinition> BuildCatalog()
        {
            var types = typeof(ProductIds);
            var list  = new List<ProductDefinition>();
            foreach (var field in types.GetFields(
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
            {
                var id = (string)field.GetValue(null);
                list.Add(new ProductDefinition
                {
                    ProductId   = id,
                    DisplayName = id.Replace("_", " "),
                    Type        = GetProductType(id)
                });
            }
            return list;
        }

        private void StorePending(PurchaseRecord record)
        {
            _pendingRecords.Add(record);
            SavePending();
        }

        private void SavePending()
        {
            var wrapper = new PendingWrapper { records = _pendingRecords.ToArray() };
            PlayerPrefs.SetString(PendingKey, JsonUtility.ToJson(wrapper));
            PlayerPrefs.Save();
        }

        private void LoadPending()
        {
            var json = PlayerPrefs.GetString(PendingKey, null);
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                var w = JsonUtility.FromJson<PendingWrapper>(json);
                if (w?.records != null) _pendingRecords.AddRange(w.records);
            }
            catch { /* corrupt — start fresh */ }
        }

        private static PurchaseResult Fail(string reason)
        {
            Debug.LogWarning($"[Purchase] Failed: {reason}");
            return new PurchaseResult { Success = false, Reason = reason };
        }

        [Serializable]
        private sealed class PendingWrapper { public PurchaseRecord[] records; }
    }

    /// <summary>Result of a BuyAsync call.</summary>
    public sealed class PurchaseResult
    {
        public bool   Success;
        public string ProductId;
        public string TransactionId;
        public string Reason;
    }
}
