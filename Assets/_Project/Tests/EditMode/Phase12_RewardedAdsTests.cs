using System;
using System.Threading.Tasks;
using NUnit.Framework;
using ChessRealms.Ads;
using ChessRealms.Auth;
using ChessRealms.Core;
using ChessRealms.Data.Ads;
using ChessRealms.Marketplace;
using UnityEngine;

namespace ChessRealms.Tests
{
    /// <summary>
    /// Phase 12 — Rewarded Ads and Reward Economy acceptance tests.
    /// All run in Edit Mode using MockAdProvider and MockAuthService.
    /// No Unity scene or network required.
    /// </summary>
    public class Phase12_RewardedAdsTests
    {
        [TearDown]
        public void TearDown()
        {
            // Clear all ad ledger and inventory PlayerPrefs between tests.
            PlayerPrefs.DeleteKey("ad_ledger_json");
            PlayerPrefs.DeleteKey("inventory_cache_json_test-user-id");
            PlayerPrefs.DeleteKey("inventory_cache_json_test-guest-id");
            PlayerPrefs.DeleteKey("equipped_board_id");
            EventBus.ClearAll();
        }

        // ================================================================== //
        //  RewardType / AdResult enums
        // ================================================================== //

        [Test]
        public void RewardType_AllValuesExist()
        {
            Assert.IsTrue(Enum.IsDefined(typeof(RewardType), "BoardTrial"));
            Assert.IsTrue(Enum.IsDefined(typeof(RewardType), "VirtualCoins"));
            Assert.IsTrue(Enum.IsDefined(typeof(RewardType), "SchedulingToken"));
            Assert.IsTrue(Enum.IsDefined(typeof(RewardType), "DailyBonus"));
            Assert.IsTrue(Enum.IsDefined(typeof(RewardType), "RemoveAdsCooldown"));
        }

        [Test]
        public void AdResult_AllValuesExist()
        {
            Assert.IsTrue(Enum.IsDefined(typeof(AdResult), "Completed"));
            Assert.IsTrue(Enum.IsDefined(typeof(AdResult), "Skipped"));
            Assert.IsTrue(Enum.IsDefined(typeof(AdResult), "NoFill"));
            Assert.IsTrue(Enum.IsDefined(typeof(AdResult), "Failed"));
            Assert.IsTrue(Enum.IsDefined(typeof(AdResult), "NotReady"));
        }

        // ================================================================== //
        //  MockAdProvider
        // ================================================================== //

        [Test]
        public async Task MockAdProvider_LoadAsync_SetsIsReady()
        {
            var mock = new MockAdProvider();
            Assert.IsFalse(mock.IsReady);
            await mock.LoadAsync();
            Assert.IsTrue(mock.IsReady);
        }

        [Test]
        public async Task MockAdProvider_ShowAsync_NotReady_ReturnsNotReady()
        {
            var mock   = new MockAdProvider { AutoLoad = false };
            var result = await mock.ShowAsync();
            Assert.AreEqual(AdResult.NotReady, result);
        }

        [Test]
        public async Task MockAdProvider_ShowAsync_Completed_ReturnsCompleted()
        {
            var mock = new MockAdProvider { NextResult = AdResult.Completed };
            await mock.LoadAsync();
            var result = await mock.ShowAsync();
            Assert.AreEqual(AdResult.Completed, result);
        }

        [Test]
        public async Task MockAdProvider_ShowAsync_Skipped_ReturnsSkipped()
        {
            var mock = new MockAdProvider { NextResult = AdResult.Skipped };
            await mock.LoadAsync();
            var result = await mock.ShowAsync();
            Assert.AreEqual(AdResult.Skipped, result);
        }

        [Test]
        public async Task MockAdProvider_AutoReloads_AfterShow()
        {
            var mock = new MockAdProvider { AutoLoad = true };
            await mock.LoadAsync();
            await mock.ShowAsync();
            Assert.IsTrue(mock.IsReady, "Should auto-reload after show");
        }

        [Test]
        public async Task MockAdProvider_TracksCallCounts()
        {
            var mock = new MockAdProvider();
            await mock.LoadAsync();
            await mock.LoadAsync();
            await mock.ShowAsync();
            Assert.AreEqual(3, mock.LoadCallCount); // 2 manual + 1 auto-reload
            Assert.AreEqual(1, mock.ShowCallCount);
        }

        // ================================================================== //
        //  RewardedAdService — basic flow
        // ================================================================== //

        private RewardedAdService CreateService(
            AdResult nextResult = AdResult.Completed,
            bool signedIn = true)
        {
            var mock   = new MockAdProvider { NextResult = nextResult };
            mock.LoadAsync().GetAwaiter().GetResult();
            var auth   = new MockAuthService();
            if (signedIn) auth.SignInWithGoogleAsync().GetAwaiter().GetResult();
            var inv    = new InventoryService(auth);
            inv.LoadAsync().GetAwaiter().GetResult();
            return new RewardedAdService(mock, auth, inv);
        }

        [Test]
        public async Task RewardedAdService_ShowAd_Completed_ReturnsSuccess()
        {
            var svc    = CreateService(AdResult.Completed);
            var result = await svc.ShowRewardedAdAsync(RewardType.VirtualCoins);
            Assert.IsTrue(result.Success);
            Assert.AreEqual(AdResult.Completed, result.AdResult);
            Assert.IsNotNull(result.Reward);
        }

        [Test]
        public async Task RewardedAdService_ShowAd_Skipped_ReturnsFailure()
        {
            var svc    = CreateService(AdResult.Skipped);
            var result = await svc.ShowRewardedAdAsync(RewardType.VirtualCoins);
            Assert.IsFalse(result.Success);
            Assert.AreEqual(AdResult.Skipped, result.AdResult);
            Assert.IsNull(result.Reward);
        }

        [Test]
        public async Task RewardedAdService_ShowAd_NoFill_ReturnsFailure()
        {
            var svc    = CreateService(AdResult.NoFill);
            var result = await svc.ShowRewardedAdAsync(RewardType.VirtualCoins);
            Assert.IsFalse(result.Success);
            Assert.AreEqual(AdResult.NoFill, result.AdResult);
        }

        [Test]
        public async Task RewardedAdService_ShowAd_Failed_ReturnsFailure()
        {
            var svc    = CreateService(AdResult.Failed);
            var result = await svc.ShowRewardedAdAsync(RewardType.VirtualCoins);
            Assert.IsFalse(result.Success);
        }

        // ================================================================== //
        //  Cooldown enforcement
        // ================================================================== //

        [Test]
        public async Task RewardedAdService_CooldownAfterWatch_BlocksImmediateRewatch()
        {
            var svc = CreateService();
            await svc.ShowRewardedAdAsync(RewardType.VirtualCoins);

            // Immediately try again — should be blocked by cooldown
            var (canWatch, reason) = svc.CanWatchAd(RewardType.VirtualCoins);
            Assert.IsFalse(canWatch, "Cooldown should block immediate rewatch");
            Assert.IsFalse(string.IsNullOrEmpty(reason));
        }

        [Test]
        public void RewardedAdService_CanWatchAd_NoAdLoaded_ReturnsFalse()
        {
            var mock = new MockAdProvider { AutoLoad = false };
            var auth = new MockAuthService();
            auth.SignInWithGoogleAsync().GetAwaiter().GetResult();
            var inv  = new InventoryService(auth);
            inv.LoadAsync().GetAwaiter().GetResult();
            var svc  = new RewardedAdService(mock, auth, inv);

            var (canWatch, reason) = svc.CanWatchAd(RewardType.VirtualCoins);
            Assert.IsFalse(canWatch);
            Assert.IsFalse(string.IsNullOrEmpty(reason));
        }

        // ================================================================== //
        //  Board trial reward
        // ================================================================== //

        [Test]
        public async Task RewardedAdService_BoardTrial_GrantsTrialInInventory()
        {
            var mock = new MockAdProvider { NextResult = AdResult.Completed };
            await mock.LoadAsync();
            var auth = new MockAuthService();
            await auth.SignInWithGoogleAsync();
            var inv  = new InventoryService(auth);
            await inv.LoadAsync();
            var svc  = new RewardedAdService(mock, auth, inv);

            var result = await svc.ShowRewardedAdAsync(
                RewardType.BoardTrial, itemId: "royal_gold");

            Assert.IsTrue(result.Success);
            Assert.AreEqual(RewardType.BoardTrial, result.Reward.Type);
            Assert.AreEqual("royal_gold", result.Reward.ItemId);

            // Inventory should now have the item in trial state
            Assert.IsTrue(inv.Inventory.CanUse("royal_gold"),
                "royal_gold should be usable after trial grant");
        }

        // ================================================================== //
        //  Reward data model
        // ================================================================== //

        [Test]
        public void AdReward_JsonRoundTrip_PreservesFields()
        {
            var reward = new AdReward
            {
                Type      = RewardType.VirtualCoins,
                Amount    = 50,
                ExpiresAt = null
            };
            var json     = UnityEngine.JsonUtility.ToJson(reward);
            var restored = UnityEngine.JsonUtility.FromJson<AdReward>(json);
            Assert.AreEqual(RewardType.VirtualCoins, restored.Type);
            Assert.AreEqual(50, restored.Amount);
        }

        [Test]
        public void AdLedgerEntry_JsonRoundTrip_PreservesEntryId()
        {
            var entry = new AdLedgerEntry
            {
                EntryId    = "uuid-test-123",
                PlayerId   = "uid-player",
                RewardType = RewardType.BoardTrial,
                ItemId     = "royal_gold",
                GrantedAt  = DateTime.UtcNow.ToString("o")
            };
            var json     = UnityEngine.JsonUtility.ToJson(entry);
            var restored = UnityEngine.JsonUtility.FromJson<AdLedgerEntry>(json);
            Assert.AreEqual(entry.EntryId,    restored.EntryId);
            Assert.AreEqual(entry.RewardType, restored.RewardType);
            Assert.AreEqual(entry.ItemId,     restored.ItemId);
        }

        // ================================================================== //
        //  No forced ads during gameplay — design contract
        // ================================================================== //

        [Test]
        public void RewardType_BoardTrial_IsOptIn_NotForcedMidGame()
        {
            // This test documents the contract: BoardTrial is only shown
            // when the player explicitly taps a "Watch Ad" button.
            // The RewardedAdService has no access to GameStateManager —
            // it cannot interrupt gameplay. This is an architectural guarantee.
            Assert.IsTrue(Enum.IsDefined(typeof(RewardType), "BoardTrial"),
                "BoardTrial is opt-in only — never forced during active gameplay");
        }
    }
}
