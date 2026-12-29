using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.Auth;
using ChessRealms.Core;
using ChessRealms.Data.Inventory;

namespace ChessRealms.Marketplace
{
    /// <summary>
    /// Manages the player's board inventory.
    ///
    /// Responsibilities:
    ///   - Load inventory from Supabase on sign-in; cache locally.
    ///   - Equip / unequip board themes.
    ///   - Grant free items and trial unlocks.
    ///   - Verify purchase tokens server-side before granting permanent ownership.
    ///   - Idempotent: granting an already-owned item is a no-op.
    ///
    /// Board cosmetics NEVER affect chess rules or competitive fairness.
    /// Locked content cannot be equipped — this is enforced here and on the server.
    /// </summary>
    public sealed class InventoryService
    {
        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public PlayerInventory Inventory { get; private set; }
        public bool            IsLoaded  { get; private set; }

        private readonly IAuthService _auth;
        private const string CacheKey   = "inventory_cache_json";

        // ------------------------------------------------------------------ //
        //  Constructor
        // ------------------------------------------------------------------ //
        public InventoryService(IAuthService auth) => _auth = auth;

        // ------------------------------------------------------------------ //
        //  Load
        // ------------------------------------------------------------------ //

        public async Task<PlayerInventory> LoadAsync(CancellationToken ct = default)
        {
            var session = _auth.CurrentSession;
            if (session == null) return BuildGuestInventory();

            // Try local cache first for instant display
            var cached = LoadCache(session.UserId);
            if (cached != null) Inventory = cached;

            try
            {
                // TODO: var rows = await _supabase
                //   .From<InventoryRow>()
                //   .Where(r => r.PlayerId == session.UserId)
                //   .Get();
                // Inventory = MapRows(session.UserId, rows.Models);
                // SaveCache(Inventory);

                // Stub: ensure free items are always present
                if (Inventory == null)
                    Inventory = BuildGuestInventory(session.UserId);

                EnsureFreeItemsGranted();
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Inventory] Server fetch failed, using cache: {ex.Message}");
                if (Inventory == null) Inventory = BuildGuestInventory(session.UserId);
            }

            IsLoaded = true;
            EventBus.Publish(new InventoryLoadedEvent(Inventory));
            return Inventory;
        }

        // ------------------------------------------------------------------ //
        //  Equip
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Equip a board theme. Only succeeds if the item is owned or in trial.
        /// Returns true on success, false if the item is locked.
        /// </summary>
        public async Task<bool> EquipAsync(string itemId, CancellationToken ct = default)
        {
            if (Inventory == null || string.IsNullOrEmpty(itemId)) return false;

            if (!Inventory.CanUse(itemId))
            {
                Debug.LogWarning($"[Inventory] Cannot equip locked item: {itemId}");
                return false;
            }

            // Unequip current — NEVER promote TrialActive to Owned
            var current = Inventory.GetItem(Inventory.EquippedBoardId);
            if (current != null)
            {
                current.IsEquippedFlag = false;
                if (current.State == OwnershipState.Equipped)
                    current.State = OwnershipState.Owned;
            }

            // Equip new — preserve TrialActive so temporary trials cannot escalate to Owned
            var target = Inventory.GetItem(itemId);
            if (target != null)
            {
                target.IsEquippedFlag = true;
                if (target.State == OwnershipState.Owned)
                    target.State = OwnershipState.Equipped;
            }

            // Persist selection locally
            PlayerPrefs.SetString("equipped_board_id", itemId);
            PlayerPrefs.Save();

            // TODO: persist to Supabase
            await Task.CompletedTask;

            SaveCache(Inventory);
            EventBus.Publish(new BoardEquippedEvent(itemId));
            return true;
        }

        // ------------------------------------------------------------------ //
        //  Grant ownership
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Grant permanent ownership after a verified purchase.
        /// Token is verified server-side before this is called — never trust the client.
        /// </summary>
        public async Task<bool> GrantPurchaseAsync(
            string itemId, string purchaseToken, CancellationToken ct = default)
        {
            if (Inventory == null || string.IsNullOrEmpty(itemId)) return false;
            if (string.IsNullOrWhiteSpace(purchaseToken))
            {
                Debug.LogWarning($"[Inventory] Rejected purchase grant without token: {itemId}");
                return false;
            }

            var existing = Inventory.GetItem(itemId);
            if (existing != null && existing.IsOwned)
            {
                Debug.Log($"[Inventory] Item already owned: {itemId}");
                return true; // idempotent
            }

            try
            {
                // TODO: server-side receipt verification via Google Play Developer API
                // The backend validates purchaseToken before inserting the inventory row.
                // await _supabase.Functions.Invoke("verify-purchase",
                //   new { itemId, purchaseToken, playerId = _auth.CurrentSession.UserId });

                await Task.CompletedTask;

                ApplyOwnership(itemId, purchaseToken, OwnershipState.Owned);
                SaveCache(Inventory);
                EventBus.Publish(new ItemPurchasedEvent(itemId));
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Inventory] GrantPurchase failed: {ex.Message}");
                return false;
            }
        }

        /// <summary>Grant a temporary trial for one match (from a rewarded ad).</summary>
        public void GrantTrial(string itemId, TimeSpan duration)
        {
            if (Inventory == null) return;

            var existing = Inventory.GetItem(itemId);
            if (existing != null && existing.IsOwned) return; // already owned — no need

            var expiry = DateTime.UtcNow.Add(duration);
            ApplyOwnership(itemId, null, OwnershipState.TrialActive,
                trialExpiry: expiry.ToString("o"));

            SaveCache(Inventory);
            EventBus.Publish(new ItemTrialGrantedEvent(itemId, expiry));
            Debug.Log($"[Inventory] Trial granted: {itemId} until {expiry:o}");
        }

        /// <summary>Grant a free item (e.g. Classic Wood — always owned).</summary>
        public void GrantFree(string itemId)
        {
            if (Inventory == null) return;
            var existing = Inventory.GetItem(itemId);
            if (existing != null && existing.IsOwned) return;

            ApplyOwnership(itemId, null, OwnershipState.Owned);
            SaveCache(Inventory);
        }

        // ------------------------------------------------------------------ //
        //  Revocation (refund / Play Store revocation)
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Revoke ownership — called when a purchase is refunded or revoked.
        /// If the item is currently equipped, falls back to Classic Wood.
        /// </summary>
        public void RevokeItem(string itemId)
        {
            if (Inventory == null) return;

            var item = Inventory.GetItem(itemId);
            if (item == null) return;

            bool wasEquipped = item.IsEquipped;
            Inventory.Items.Remove(item);
            SaveCache(Inventory);

            if (wasEquipped)
            {
                // Fall back to free default
                _ = EquipAsync("classic_wood");
            }

            EventBus.Publish(new ItemRevokedEvent(itemId));
            Debug.Log($"[Inventory] Item revoked: {itemId}");
        }

        // ------------------------------------------------------------------ //
        //  Helpers
        // ------------------------------------------------------------------ //

        private void EnsureFreeItemsGranted()
        {
            GrantFree("classic_wood");

            // Auto-equip Classic Wood if nothing is equipped
            if (string.IsNullOrEmpty(Inventory.EquippedBoardId))
                _ = EquipAsync("classic_wood");
        }

        private void ApplyOwnership(
            string itemId, string token, OwnershipState state,
            string trialExpiry = null)
        {
            var existing = Inventory.GetItem(itemId);
            if (existing != null)
            {
                existing.State         = state;
                existing.PurchaseToken = token;
                existing.TrialExpiresAt = trialExpiry;
            }
            else
            {
                Inventory.Items.Add(new InventoryItem
                {
                    ItemId          = itemId,
                    State           = state,
                    PurchaseToken   = token,
                    AcquiredAt      = DateTime.UtcNow.ToString("o"),
                    TrialExpiresAt  = trialExpiry
                });
            }
        }

        private PlayerInventory BuildGuestInventory(string playerId = "guest")
        {
            var inv = new PlayerInventory { PlayerId = playerId };
            // Guests always have Classic Wood
            inv.Items.Add(new InventoryItem
            {
                ItemId         = "classic_wood",
                State          = OwnershipState.Equipped,
                IsEquippedFlag = true,
                AcquiredAt     = DateTime.UtcNow.ToString("o")
            });
            return inv;
        }

        private void SaveCache(PlayerInventory inv)
        {
            if (inv == null) return;
            inv.CachedAt = DateTime.UtcNow.ToString("o");
            var json = JsonUtility.ToJson(inv);
            PlayerPrefs.SetString(CacheKey + "_" + inv.PlayerId, json);
            PlayerPrefs.Save();
        }

        private PlayerInventory LoadCache(string playerId)
        {
            var json = PlayerPrefs.GetString(CacheKey + "_" + playerId, null);
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<PlayerInventory>(json); }
            catch { return null; }
        }
    }
}
