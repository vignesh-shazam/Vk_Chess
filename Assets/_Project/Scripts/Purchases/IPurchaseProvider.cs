using System.Collections.Generic;
using System.Threading.Tasks;
using ChessRealms.Data.Purchases;

namespace ChessRealms.Purchases
{
    /// <summary>
    /// Contract for a billing/purchase provider.
    /// Concrete implementation: GooglePlayBillingProvider.
    /// Tests use MockPurchaseProvider.
    ///
    /// Security rules:
    ///   - Purchases are NEVER unlocked based on client-side success alone.
    ///   - PurchaseToken MUST be verified server-side before granting entitlement.
    ///   - Duplicate callbacks must be handled idempotently.
    ///   - Pending, refunded and revoked states must all be handled.
    /// </summary>
    public interface IPurchaseProvider
    {
        bool IsInitialised { get; }

        /// <summary>Initialise the billing client and fetch available products.</summary>
        Task<bool> InitialiseAsync(IEnumerable<ProductDefinition> catalog);

        /// <summary>
        /// Launch the purchase flow for a product.
        /// Returns the transaction on completion (any state including Cancelled/Failed).
        /// Never grants the entitlement here — the caller must verify server-side.
        /// </summary>
        Task<PurchaseRecord> PurchaseAsync(string productId);

        /// <summary>
        /// Restore purchases (required by Play Store policy).
        /// Returns all previously completed purchase records for this account.
        /// Each must be re-verified server-side before re-granting entitlements.
        /// </summary>
        Task<List<PurchaseRecord>> RestorePurchasesAsync();

        /// <summary>
        /// Acknowledge a purchase after server-side verification.
        /// Play Store will refund unacknowledged purchases after 3 days.
        /// </summary>
        Task<bool> AcknowledgePurchaseAsync(string purchaseToken);

        /// <summary>
        /// Consume a consumable product (e.g. coins) so it can be purchased again.
        /// </summary>
        Task<bool> ConsumePurchaseAsync(string purchaseToken);

        /// <summary>Fetch the current prices from the Play Store.</summary>
        Task<List<ProductDefinition>> FetchProductDetailsAsync(IEnumerable<string> productIds);
    }
}
