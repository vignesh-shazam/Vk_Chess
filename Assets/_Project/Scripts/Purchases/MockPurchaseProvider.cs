using System.Collections.Generic;
using System.Threading.Tasks;
using ChessRealms.Data.Purchases;

namespace ChessRealms.Purchases
{
    /// <summary>
    /// In-memory mock of IPurchaseProvider for unit tests.
    /// Configurable — simulates success, cancellation, failure, and pending states.
    /// </summary>
    public sealed class MockPurchaseProvider : IPurchaseProvider
    {
        public bool IsInitialised { get; private set; }

        // Test configuration
        public PurchaseState NextPurchaseState  { get; set; } = PurchaseState.Purchased;
        public bool          ShouldRestoreEmpty { get; set; } = true;
        public List<PurchaseRecord> RestoredPurchases { get; set; } = new();

        // Counters
        public int InitCallCount        { get; private set; }
        public int PurchaseCallCount    { get; private set; }
        public int RestoreCallCount     { get; private set; }
        public int AcknowledgeCallCount { get; private set; }
        public int ConsumeCallCount     { get; private set; }

        public Task<bool> InitialiseAsync(IEnumerable<ProductDefinition> catalog)
        {
            InitCallCount++;
            IsInitialised = true;
            return Task.FromResult(true);
        }

        public Task<PurchaseRecord> PurchaseAsync(string productId)
        {
            PurchaseCallCount++;
            var record = new PurchaseRecord
            {
                TransactionId  = System.Guid.NewGuid().ToString(),
                ProductId      = productId,
                State          = NextPurchaseState,
                PurchaseToken  = NextPurchaseState == PurchaseState.Purchased
                                 ? "mock-token-" + productId
                                 : null,
                PurchasedAt    = System.DateTime.UtcNow.ToString("o"),
                ServerVerified = false
            };
            return Task.FromResult(record);
        }

        public Task<List<PurchaseRecord>> RestorePurchasesAsync()
        {
            RestoreCallCount++;
            return Task.FromResult(ShouldRestoreEmpty
                ? new List<PurchaseRecord>()
                : RestoredPurchases);
        }

        public Task<bool> AcknowledgePurchaseAsync(string purchaseToken)
        {
            AcknowledgeCallCount++;
            return Task.FromResult(true);
        }

        public Task<bool> ConsumePurchaseAsync(string purchaseToken)
        {
            ConsumeCallCount++;
            return Task.FromResult(true);
        }

        public Task<List<ProductDefinition>> FetchProductDetailsAsync(
            IEnumerable<string> productIds)
        {
            var list = new List<ProductDefinition>();
            foreach (var id in productIds)
                list.Add(new ProductDefinition
                {
                    ProductId   = id,
                    DisplayName = id,
                    Price       = "₹89",
                    Type        = ProductType.NonConsumable
                });
            return Task.FromResult(list);
        }

        public void Reset()
        {
            IsInitialised = false;
            InitCallCount = PurchaseCallCount = RestoreCallCount = 0;
            AcknowledgeCallCount = ConsumeCallCount = 0;
            NextPurchaseState = PurchaseState.Purchased;
        }
    }
}
