using System;
using System.Collections.Generic;

namespace ChessRealms.Data.Inventory
{
    /// <summary>
    /// How a catalog item can be unlocked by the player.
    /// </summary>
    public enum UnlockType
    {
        Free,           // Always unlocked — no action needed
        Purchase,       // Google Play Billing
        Coins,          // Virtual currency earned in-app
        Ad,             // One rewarded-ad unlock (temporary or permanent)
        Achievement,    // Unlocked by reaching an achievement
        Seasonal        // Time-limited seasonal unlock
    }

    /// <summary>
    /// Ownership state of a single catalog item for the current player.
    /// </summary>
    public enum OwnershipState
    {
        Locked,         // Not owned, not trialing
        TrialActive,    // Temporarily unlocked (e.g. one-match ad unlock)
        Owned,          // Permanently owned
        Equipped        // Owned AND currently active
    }

    /// <summary>
    /// Runtime record of one item in the player's inventory.
    /// Synced from Supabase; also cached locally.
    /// </summary>
    [Serializable]
    public sealed class InventoryItem
    {
        public string         ItemId;           // matches BoardThemeData.ThemeId
        public OwnershipState State;
        public bool           IsEquippedFlag;   // tracks active equip without altering TrialActive ownership
        public string         PurchaseToken;    // Google Play token for verification
        public string         AcquiredAt;       // ISO 8601 UTC
        public string         TrialExpiresAt;   // ISO 8601 UTC — null if not a trial

        public bool IsOwned      => State == OwnershipState.Owned || State == OwnershipState.Equipped;
        public bool IsTrialActive => State == OwnershipState.TrialActive
                                  && !string.IsNullOrEmpty(TrialExpiresAt)
                                  && DateTime.TryParse(TrialExpiresAt,
                                         null,
                                         System.Globalization.DateTimeStyles.RoundtripKind,
                                         out var exp)
                                  && exp > DateTime.UtcNow;
        public bool IsEquipped   => State == OwnershipState.Equipped
                                  || (IsEquippedFlag && (IsOwned || IsTrialActive));
    }

    /// <summary>
    /// Full player inventory — all item ownership records.
    /// Serialisable for local caching.
    /// </summary>
    [Serializable]
    public sealed class PlayerInventory
    {
        public string               PlayerId;
        public List<InventoryItem>  Items    = new();
        public string               CachedAt;

        public InventoryItem GetItem(string itemId) =>
            Items.Find(i => i.ItemId == itemId);

        public bool IsOwned(string itemId)
        {
            var item = GetItem(itemId);
            return item != null && item.IsOwned;
        }

        public bool IsEquipped(string itemId)
        {
            var item = GetItem(itemId);
            return item != null && item.IsEquipped;
        }

        public bool IsTrialActive(string itemId)
        {
            var item = GetItem(itemId);
            return item != null && item.IsTrialActive;
        }

        public bool CanUse(string itemId)
        {
            var item = GetItem(itemId);
            if (item == null) return false;
            return item.IsOwned || item.IsTrialActive;
        }

        /// <summary>Returns the currently equipped board theme ID, or null.</summary>
        public string EquippedBoardId =>
            Items.Find(i => i.IsEquipped)?.ItemId;
    }
}
