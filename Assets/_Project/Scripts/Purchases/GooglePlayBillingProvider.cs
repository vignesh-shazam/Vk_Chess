using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.Data.Purchases;

namespace ChessRealms.Purchases
{
    /// <summary>
    /// Google Play Billing v6+ provider.
    ///
    /// SETUP (owner action):
    ///   1. Install Google Play Billing Unity Plugin from:
    ///      https://developer.android.com/google/play/billing/unity
    ///      Place in Assets/ThirdParty/GooglePlayBilling/
    ///   2. Add GOOGLE_PLAY_BILLING to Scripting Define Symbols.
    ///   3. Configure your Play Console with product IDs matching ProductIds class.
    ///   4. Set up server-side verification Edge Function in Supabase.
    ///
    /// Security:
    ///   - purchaseToken is forwarded to the server for Google Play Developer API
    ///     verification before any entitlement is granted.
    ///   - Duplicate purchase callbacks are handled via TransactionId idempotency.
    ///   - Pending purchases (e.g. cash/UPI) are tracked and re-checked on next launch.
    ///
    /// STUB: All Play Billing SDK calls are behind #if GOOGLE_PLAY_BILLING.
    ///       Compiles and runs without the plugin installed.
    /// </summary>
    public sealed class GooglePlayBillingProvider : IPurchaseProvider
    {
        public bool IsInitialised { get; private set; }

        private readonly Dictionary<string, ProductDefinition> _catalog = new();
        private TaskCompletionSource<PurchaseRecord>           _purchaseTcs;

        // ------------------------------------------------------------------ //
        //  IPurchaseProvider
        // ------------------------------------------------------------------ //

        public async Task<bool> InitialiseAsync(IEnumerable<ProductDefinition> catalog)
        {
#if GOOGLE_PLAY_BILLING
            // TODO:
            // var builder = BillingClientStateListener.newBuilder();
            // var client  = BillingClient.newBuilder(context).enablePendingPurchases().build();
            // client.startConnection(builder.build());
            await Task.CompletedTask;
#elif UNITY_EDITOR || DEVELOPMENT_BUILD
            await Task.Delay(200); // simulate init latency
            foreach (var p in catalog) _catalog[p.ProductId] = p;
            IsInitialised = true;
            Debug.Log("[Billing] Stub initialised (Editor/Dev only; GOOGLE_PLAY_BILLING not set).");
#else
            await Task.CompletedTask;
            IsInitialised = false;
            Debug.LogError("[Billing] GOOGLE_PLAY_BILLING is not defined in this release build.");
#endif
            return IsInitialised;
        }

        public async Task<PurchaseRecord> PurchaseAsync(string productId)
        {
            if (!IsInitialised)
                return Fail(productId, "Billing not initialised.");

            if (!_catalog.ContainsKey(productId))
                return Fail(productId, $"Product not in catalog: {productId}");

#if GOOGLE_PLAY_BILLING
            // TODO:
            // var params = BillingFlowParams.newBuilder()
            //   .setProductDetailsParamsList(...).build();
            // billingClient.launchBillingFlow(activity, params);
            // Result arrives in onPurchasesUpdated callback -> TCS.
            _purchaseTcs = new TaskCompletionSource<PurchaseRecord>();
            await Task.CompletedTask;
            return await _purchaseTcs.Task;
#elif UNITY_EDITOR || DEVELOPMENT_BUILD
            // Stub: simulate a successful purchase in Editor / Development builds only
            await Task.Delay(500);
            var record = new PurchaseRecord
            {
                TransactionId = System.Guid.NewGuid().ToString(),
                ProductId     = productId,
                State         = PurchaseState.Purchased,
                PurchaseToken = "stub-token-" + System.Guid.NewGuid().ToString("N"),
                PurchasedAt   = System.DateTime.UtcNow.ToString("o"),
                ServerVerified = false
            };
            Debug.Log($"[Billing] Stub purchase: {productId}");
            return record;
#else
            await Task.CompletedTask;
            return Fail(productId, "GOOGLE_PLAY_BILLING is not enabled in this release build.");
#endif
        }

        public async Task<List<PurchaseRecord>> RestorePurchasesAsync()
        {
#if GOOGLE_PLAY_BILLING
            // TODO: billingClient.queryPurchasesAsync(QueryPurchasesParams...)
            await Task.CompletedTask;
            return new List<PurchaseRecord>();
#else
            await Task.CompletedTask;
            Debug.Log("[Billing] Stub restore: no purchases (stub).");
            return new List<PurchaseRecord>();
#endif
        }

        public async Task<bool> AcknowledgePurchaseAsync(string purchaseToken)
        {
#if GOOGLE_PLAY_BILLING
            // TODO: billingClient.acknowledgePurchase(AcknowledgePurchaseParams...)
            await Task.CompletedTask;
            return true;
#else
            await Task.CompletedTask;
            Debug.Log("[Billing] Stub acknowledge.");
            return true;
#endif
        }

        public async Task<bool> ConsumePurchaseAsync(string purchaseToken)
        {
#if GOOGLE_PLAY_BILLING
            // TODO: billingClient.consumeAsync(ConsumeParams...)
            await Task.CompletedTask;
            return true;
#else
            await Task.CompletedTask;
            Debug.Log("[Billing] Stub consume.");
            return true;
#endif
        }

        public async Task<List<ProductDefinition>> FetchProductDetailsAsync(
            IEnumerable<string> productIds)
        {
#if GOOGLE_PLAY_BILLING
            // TODO: billingClient.queryProductDetailsAsync(QueryProductDetailsParams...)
            await Task.CompletedTask;
            return new List<ProductDefinition>();
#else
            var results = new List<ProductDefinition>();
            foreach (var id in productIds)
                if (_catalog.TryGetValue(id, out var p)) results.Add(p);
            return results;
#endif
        }

        // ------------------------------------------------------------------ //
        //  Helpers
        // ------------------------------------------------------------------ //

        private static PurchaseRecord Fail(string productId, string reason)
        {
            Debug.LogWarning($"[Billing] Purchase failed: {reason}");
            return new PurchaseRecord
            {
                ProductId = productId,
                State     = PurchaseState.Failed,
                PurchasedAt = System.DateTime.UtcNow.ToString("o")
            };
        }
    }
}
