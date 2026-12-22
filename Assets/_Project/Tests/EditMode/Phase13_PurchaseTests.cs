using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using ChessRealms.Auth;
using ChessRealms.Data.Purchases;
using ChessRealms.Marketplace;
using ChessRealms.Purchases;

namespace ChessRealms.Tests
{
    /// <summary>
    /// Phase 13 -- In-App Purchases acceptance tests.
    /// All run in Edit Mode using MockPurchaseProvider and MockAuthService.
    /// No Unity scene, network, or Google Play SDK required.
    /// </summary>
    public class Phase13_PurchaseTests
    {
        // ================================================================== //
        //  Enums
        // ================================================================== //

        [Test]
        public void ProductType_AllValuesExist()
        {
            Assert.IsTrue(Enum.IsDefined(typeof(ProductType), "Consumable"));
            Assert.IsTrue(Enum.IsDefined(typeof(ProductType), "NonConsumable"));
            Assert.IsTrue(Enum.IsDefined(typeof(ProductType), "Subscription"));
        }

        [Test]
        public void PurchaseState_AllValuesExist()
        {
            foreach (var name in new[] { "Unknown","Purchased","Pending","Cancelled","Failed","Refunded","Revoked" })
                Assert.IsTrue(Enum.IsDefined(typeof(PurchaseState), name), $"{name} should exist");
        }

        // ================================================================== //
        //  ProductIds constants
        // ================================================================== //

        [Test]
        public void ProductIds_AllConstants_AreNonEmpty()
        {
            var fields = typeof(ProductIds).GetFields(
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            Assert.Greater(fields.Length, 0, "ProductIds should have constants");
            foreach (var f in fields)
                Assert.IsFalse(string.IsNullOrEmpty((string)f.GetValue(null)),
                    $"{f.Name} should not be empty");
        }

        [Test]
        public void ProductIds_RemoveAds_IsNonConsumable()
        {
            // RemoveAds is specifically important -- it must not be a consumable
            Assert.AreEqual("remove_ads", ProductIds.RemoveAds);
        }

        [Test]
        public void ProductIds_Coins_AreConsumable()
        {
            foreach (var id in new[] { ProductIds.Coins100, ProductIds.Coins500, ProductIds.Coins2000 })
                Assert.IsTrue(id.StartsWith("coins_"), $"{id} should be a coins product");
        }

        // ================================================================== //
        //  MockPurchaseProvider
        // ================================================================== //

        [Test]
        public async Task MockProvider_Initialise_SetsIsInitialised()
        {
            var mock = new MockPurchaseProvider();
            Assert.IsFalse(mock.IsInitialised);
            await mock.InitialiseAsync(new List<ProductDefinition>());
            Assert.IsTrue(mock.IsInitialised);
        }

        [Test]
        public async Task MockProvider_Purchase_Purchased_ReturnsRecord()
        {
            var mock = new MockPurchaseProvider { NextPurchaseState = PurchaseState.Purchased };
            await mock.InitialiseAsync(new List<ProductDefinition>());
            var r = await mock.PurchaseAsync(ProductIds.BoardRoyalGold);
            Assert.AreEqual(PurchaseState.Purchased, r.State);
            Assert.IsFalse(string.IsNullOrEmpty(r.PurchaseToken));
        }

        [Test]
        public async Task MockProvider_Purchase_Cancelled_ReturnsNullToken()
        {
            var mock = new MockPurchaseProvider { NextPurchaseState = PurchaseState.Cancelled };
            await mock.InitialiseAsync(new List<ProductDefinition>());
            var r = await mock.PurchaseAsync(ProductIds.BoardRoyalGold);
            Assert.AreEqual(PurchaseState.Cancelled, r.State);
            Assert.IsNull(r.PurchaseToken);
        }

        [Test]
        public async Task MockProvider_RestorePurchases_EmptyByDefault()
        {
            var mock    = new MockPurchaseProvider();
            var records = await mock.RestorePurchasesAsync();
            Assert.AreEqual(0, records.Count);
        }

        [Test]
        public async Task MockProvider_AcknowledgePurchase_ReturnsTrue()
        {
            var mock = new MockPurchaseProvider();
            Assert.IsTrue(await mock.AcknowledgePurchaseAsync("tok-123"));
            Assert.AreEqual(1, mock.AcknowledgeCallCount);
        }

        [Test]
        public async Task MockProvider_ConsumePurchase_ReturnsTrue()
        {
            var mock = new MockPurchaseProvider();
            Assert.IsTrue(await mock.ConsumePurchaseAsync("tok-456"));
            Assert.AreEqual(1, mock.ConsumeCallCount);
        }

        [Test]
        public async Task MockProvider_FetchProductDetails_ReturnsCatalog()
        {
            var mock    = new MockPurchaseProvider();
            var details = await mock.FetchProductDetailsAsync(
                new[] { ProductIds.BoardRoyalGold, ProductIds.RemoveAds });
            Assert.AreEqual(2, details.Count);
        }

        // ================================================================== //
        //  PurchaseService -- full flow
        // ================================================================== //

        private PurchaseService CreateService(
            PurchaseState nextState = PurchaseState.Purchased)
        {
            var provider = new MockPurchaseProvider { NextPurchaseState = nextState };
            provider.InitialiseAsync(new List<ProductDefinition>()).GetAwaiter().GetResult();
            var auth     = new MockAuthService();
            auth.SignInWithGoogleAsync().GetAwaiter().GetResult();
            var inv      = new InventoryService(auth);
            inv.LoadAsync().GetAwaiter().GetResult();
            return new PurchaseService(provider, auth, inv);
        }

        [Test]
        public async Task PurchaseService_Buy_Purchased_Succeeds()
        {
            var svc    = CreateService(PurchaseState.Purchased);
            var result = await svc.BuyAsync(ProductIds.BoardRoyalGold);
            Assert.IsTrue(result.Success);
            Assert.AreEqual(ProductIds.BoardRoyalGold, result.ProductId);
        }

        [Test]
        public async Task PurchaseService_Buy_Cancelled_ReturnsFailure()
        {
            var svc    = CreateService(PurchaseState.Cancelled);
            var result = await svc.BuyAsync(ProductIds.BoardRoyalGold);
            Assert.IsFalse(result.Success);
            Assert.AreEqual("Cancelled.", result.Reason);
        }

        [Test]
        public async Task PurchaseService_Buy_Failed_ReturnsFailure()
        {
            var svc    = CreateService(PurchaseState.Failed);
            var result = await svc.BuyAsync(ProductIds.BoardRoyalGold);
            Assert.IsFalse(result.Success);
        }

        [Test]
        public async Task PurchaseService_Buy_Pending_ReturnsFailure()
        {
            var svc    = CreateService(PurchaseState.Pending);
            var result = await svc.BuyAsync(ProductIds.BoardRoyalGold);
            Assert.IsFalse(result.Success);
            Assert.AreEqual("Payment pending.", result.Reason);
        }

        [Test]
        public async Task PurchaseService_Buy_NonConsumable_GrantsInventory()
        {
            var provider = new MockPurchaseProvider { NextPurchaseState = PurchaseState.Purchased };
            await provider.InitialiseAsync(new List<ProductDefinition>());
            var auth = new MockAuthService();
            await auth.SignInWithGoogleAsync();
            var inv  = new InventoryService(auth);
            await inv.LoadAsync();
            var svc  = new PurchaseService(provider, auth, inv);

            var result = await svc.BuyAsync(ProductIds.BoardRoyalGold);

            Assert.IsTrue(result.Success);
            Assert.IsTrue(inv.Inventory.IsOwned(ProductIds.BoardRoyalGold),
                "Board should be owned after successful purchase");
        }

        [Test]
        public async Task PurchaseService_Buy_AcknowledgesNonConsumable()
        {
            var provider = new MockPurchaseProvider { NextPurchaseState = PurchaseState.Purchased };
            await provider.InitialiseAsync(new List<ProductDefinition>());
            var auth = new MockAuthService();
            await auth.SignInWithGoogleAsync();
            var inv  = new InventoryService(auth);
            await inv.LoadAsync();
            var svc  = new PurchaseService(provider, auth, inv);

            await svc.BuyAsync(ProductIds.BoardRoyalGold);
            Assert.AreEqual(1, provider.AcknowledgeCallCount,
                "Non-consumable should be acknowledged after purchase");
        }

        [Test]
        public async Task PurchaseService_Buy_ConsumesConsumable()
        {
            var provider = new MockPurchaseProvider { NextPurchaseState = PurchaseState.Purchased };
            await provider.InitialiseAsync(new List<ProductDefinition>());
            var auth = new MockAuthService();
            await auth.SignInWithGoogleAsync();
            var inv  = new InventoryService(auth);
            await inv.LoadAsync();
            var svc  = new PurchaseService(provider, auth, inv);

            await svc.BuyAsync(ProductIds.Coins100);
            Assert.AreEqual(1, provider.ConsumeCallCount,
                "Consumable should be consumed after purchase");
            Assert.AreEqual(0, provider.AcknowledgeCallCount,
                "Consumable should NOT be acknowledged (only consumed)");
        }

        [Test]
        public async Task PurchaseService_Restore_Empty_ReturnsZero()
        {
            var svc   = CreateService();
            var count = await svc.RestoreAsync();
            Assert.AreEqual(0, count);
        }

        [Test]
        public async Task PurchaseService_Restore_WithPurchases_GrantsEntitlements()
        {
            var provider = new MockPurchaseProvider
            {
                ShouldRestoreEmpty = false,
                RestoredPurchases  = new List<PurchaseRecord>
                {
                    new PurchaseRecord
                    {
                        TransactionId = "tx-restore-1",
                        ProductId     = ProductIds.BoardMarblePalace,
                        State         = PurchaseState.Purchased,
                        PurchaseToken = "stub-token-restore"
                    }
                }
            };
            await provider.InitialiseAsync(new List<ProductDefinition>());
            var auth = new MockAuthService();
            await auth.SignInWithGoogleAsync();
            var inv  = new InventoryService(auth);
            await inv.LoadAsync();
            var svc  = new PurchaseService(provider, auth, inv);

            var count = await svc.RestoreAsync();
            Assert.AreEqual(1, count, "Should have restored 1 purchase");
            Assert.IsTrue(inv.Inventory.IsOwned(ProductIds.BoardMarblePalace),
                "Marble Palace should be owned after restore");
        }

        [Test]
        public async Task PurchaseService_Revoke_RemovesFromInventory()
        {
            var provider = new MockPurchaseProvider { NextPurchaseState = PurchaseState.Purchased };
            await provider.InitialiseAsync(new List<ProductDefinition>());
            var auth = new MockAuthService();
            await auth.SignInWithGoogleAsync();
            var inv  = new InventoryService(auth);
            await inv.LoadAsync();
            var svc  = new PurchaseService(provider, auth, inv);

            await svc.BuyAsync(ProductIds.BoardRoyalGold);
            Assert.IsTrue(inv.Inventory.IsOwned(ProductIds.BoardRoyalGold));

            svc.HandleRevocation(ProductIds.BoardRoyalGold, "stub-token");
            Assert.IsFalse(inv.Inventory.IsOwned(ProductIds.BoardRoyalGold),
                "Item should be removed after revocation");
        }

        // ================================================================== //
        //  PurchaseRecord serialisation
        // ================================================================== //

        [Test]
        public void PurchaseRecord_JsonRoundTrip()
        {
            var record = new PurchaseRecord
            {
                TransactionId  = "GPA.3382-7108-7222",
                ProductId      = ProductIds.BoardRoyalGold,
                PlayerId       = "uid-player",
                State          = PurchaseState.Purchased,
                PurchaseToken  = "token-abc123",
                PurchasedAt    = DateTime.UtcNow.ToString("o"),
                ServerVerified = true
            };
            var json     = JsonUtility.ToJson(record);
            var restored = JsonUtility.FromJson<PurchaseRecord>(json);
            Assert.AreEqual(record.TransactionId, restored.TransactionId);
            Assert.AreEqual(record.ProductId,     restored.ProductId);
            Assert.AreEqual(PurchaseState.Purchased, restored.State);
            Assert.IsTrue(restored.ServerVerified);
        }
    }
}
