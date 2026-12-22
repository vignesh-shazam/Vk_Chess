using System;

namespace ChessRealms.Data.Purchases
{
    /// <summary>
    /// Google Play product types.
    /// </summary>
    public enum ProductType
    {
        Consumable,     // Virtual coins — can be purchased multiple times
        NonConsumable,  // Board themes, bundles, remove-ads — purchased once
        Subscription    // Future expansion (not used in MVP)
    }

    /// <summary>
    /// Current state of a purchase transaction.
    /// </summary>
    public enum PurchaseState
    {
        Unknown,
        Purchased,      // Payment confirmed by Google Play
        Pending,        // Payment pending (e.g. cash payment)
        Cancelled,      // User cancelled
        Failed,         // Payment failed
        Refunded,       // Refunded by Google / developer
        Revoked         // Entitlement revoked (e.g. subscription lapse)
    }

    /// <summary>
    /// Catalog definition of one purchasable product.
    /// Source of truth lives in Google Play Console and in Supabase product_catalog.
    /// This ScriptableObject mirrors it for display on the client.
    /// </summary>
    [Serializable]
    public sealed class ProductDefinition
    {
        public string      ProductId;       // Google Play product ID, e.g. "board_royal_gold"
        public string      DisplayName;
        public string      Description;
        public ProductType Type;
        public string      Price;           // Display string from store, e.g. "₹89"
        public string      PriceCurrencyCode;
        public double      PriceAmountMicros; // 89000000 for ₹89
    }

    /// <summary>
    /// A completed or pending purchase transaction.
    /// </summary>
    [Serializable]
    public sealed class PurchaseRecord
    {
        public string        TransactionId;    // Google Play order ID
        public string        ProductId;
        public string        PlayerId;
        public PurchaseState State;
        public string        PurchaseToken;    // Google Play purchase token (server verification)
        public string        PurchasedAt;      // ISO 8601 UTC
        public string        AcknowledgedAt;   // ISO 8601 UTC — null until acknowledged
        public bool          ServerVerified;   // true once backend has verified the token
        public string        ReceiptJson;      // Raw receipt for audit trail
    }

    /// <summary>
    /// All products available in the Chess Realms store.
    /// IDs must match exactly with Google Play Console product IDs.
    /// </summary>
    public static class ProductIds
    {
        // Board themes (non-consumable)
        public const string BoardRoyalGold       = "board_royal_gold";
        public const string BoardMarblePalace    = "board_marble_palace";
        public const string BoardAncientTemple   = "board_ancient_temple";
        public const string BoardCrystalIce      = "board_crystal_ice";
        public const string BoardDarkFantasy     = "board_dark_fantasy";
        public const string BoardDragonBattlefield = "board_dragon_battlefield";
        public const string BoardEnchantedForest = "board_enchanted_forest";

        // Bundles (non-consumable)
        public const string BundleAllBoards      = "bundle_all_boards";
        public const string BundlePremium3       = "bundle_premium_3";

        // Utilities (non-consumable)
        public const string RemoveAds            = "remove_ads";

        // Coins (consumable)
        public const string Coins100             = "coins_100";
        public const string Coins500             = "coins_500";
        public const string Coins2000            = "coins_2000";
    }
}
