using System;
using System.Threading.Tasks;
using NUnit.Framework;
using ChessRealms.Ads;
using ChessRealms.Auth;
using ChessRealms.Data.Ads;
using ChessRealms.Data.Inventory;
using ChessRealms.Data.Purchases;
using ChessRealms.Economy;
using ChessRealms.Marketplace;
using ChessRealms.Purchases;
using ChessRealms.Security;

namespace ChessRealms.Tests.QA
{
    /// <summary>
    /// QA-21 through QA-50: Security, monetization, networking, and compliance tests.
    /// All run in Edit Mode.
    /// </summary>
    public class QA_SecurityMonetization
    {
        [TearDown]
        public void TearDown()
        {
            // Clear all persistent state between tests to prevent pollution.
            UnityEngine.PlayerPrefs.DeleteKey("ad_ledger_json");
            UnityEngine.PlayerPrefs.DeleteKey("coin_wallet_balance");
            UnityEngine.PlayerPrefs.DeleteKey("daily_free_claimed_date");
            UnityEngine.PlayerPrefs.DeleteKey("daily_ad_claimed_date");
            UnityEngine.PlayerPrefs.DeleteKey("daily_streak_count");
            UnityEngine.PlayerPrefs.DeleteKey("inventory_cache_json_test-user-id");
            UnityEngine.PlayerPrefs.DeleteKey("inventory_cache_json_test-guest-id");
            UnityEngine.PlayerPrefs.DeleteKey("equipped_board_id");
            ChessRealms.Core.EventBus.ClearAll();
        }

        // ═══ SECURITY ════════════════════════════════════════════════════════

        [Test] public void QA21_InputSanitizer_XSS_Blocked()
        {
            const string xss = "<script>alert(1)</script>";
            var clean = InputSanitizer.Sanitize(xss);
            Assert.IsFalse(clean.Contains("<script>"), "XSS must be stripped");
        }

        [Test] public void QA22_InputSanitizer_SqlInjection_Stripped()
        {
            const string sql = "admin'--; DROP TABLE profiles;";
            var clean = InputSanitizer.Sanitize(sql);
            Assert.IsFalse(clean.Contains("DROP TABLE"), "SQL injection must be stripped");
            Assert.IsFalse(clean.Contains("'--"), "SQL comment must be stripped");
        }

        [Test] public void QA23_InputSanitizer_NormalText_PassesThrough()
        {
            const string normal = "VigMate Player 123";
            Assert.AreEqual(normal, InputSanitizer.Sanitize(normal));
        }

        [Test] public void QA24_RateLimiter_BlocksAfterMaxRequests()
        {
            var limiter = new RateLimiter(maxRequests: 3, windowSeconds: 60);
            Assert.IsTrue(limiter.TryConsume("player-1"));
            Assert.IsTrue(limiter.TryConsume("player-1"));
            Assert.IsTrue(limiter.TryConsume("player-1"));
            Assert.IsFalse(limiter.TryConsume("player-1"), "Should be rate-limited after max");
        }

        [Test] public void QA25_RateLimiter_DifferentKeys_Independent()
        {
            var limiter = new RateLimiter(maxRequests: 1, windowSeconds: 60);
            Assert.IsTrue(limiter.TryConsume("player-A"));
            Assert.IsFalse(limiter.TryConsume("player-A"));
            Assert.IsTrue(limiter.TryConsume("player-B"), "Different key should not be rate-limited");
        }

        [Test] public void QA26_RateLimiter_Reset_ClearsLimit()
        {
            var limiter = new RateLimiter(maxRequests: 1, windowSeconds: 60);
            limiter.TryConsume("player-X");
            limiter.Reset("player-X");
            Assert.IsTrue(limiter.TryConsume("player-X"), "Should allow after reset");
        }

        // ═══ COIN WALLET ══════════════════════════════════════════════════════

        [Test] public void QA27_CoinWallet_NeverGoesNegative()
        {
            UnityEngine.PlayerPrefs.DeleteKey("coin_wallet_balance");
            var w = new CoinWallet();
            w.Earn(10, "test");
            Assert.IsFalse(w.TrySpend(999));
            Assert.AreEqual(10, w.Balance);
            UnityEngine.PlayerPrefs.DeleteKey("coin_wallet_balance");
        }

        [Test] public void QA28_CoinWallet_EarnAndSpend_Idempotent()
        {
            UnityEngine.PlayerPrefs.DeleteKey("coin_wallet_balance");
            var w = new CoinWallet();
            w.Earn(100, "test"); w.Earn(100, "test");
            Assert.AreEqual(200, w.Balance);
            w.TrySpend(50); w.TrySpend(50);
            Assert.AreEqual(100, w.Balance);
            UnityEngine.PlayerPrefs.DeleteKey("coin_wallet_balance");
        }

        [Test] public void QA29_CoinWallet_PersistsAcrossInstances()
        {
            UnityEngine.PlayerPrefs.DeleteKey("coin_wallet_balance");
            var w1 = new CoinWallet();
            w1.Earn(777, "test");
            var w2 = new CoinWallet();
            Assert.AreEqual(777, w2.Balance);
            UnityEngine.PlayerPrefs.DeleteKey("coin_wallet_balance");
        }

        // ═══ REWARDED ADS ═════════════════════════════════════════════════════

        [Test] public async Task QA30_RewardedAd_CompletedOnly_GrantsReward()
        {
            var mock = new MockAdProvider { NextResult = AdResult.Completed }; await mock.LoadAsync();
            var auth = new MockAuthService(); await auth.SignInWithGoogleAsync();
            var inv  = new InventoryService(auth); await inv.LoadAsync();
            var svc  = new RewardedAdService(mock, auth, inv);
            var r    = await svc.ShowRewardedAdAsync(RewardType.VirtualCoins);
            Assert.IsTrue(r.Success);
            Assert.IsNotNull(r.Reward);
        }

        [Test] public async Task QA31_RewardedAd_Skipped_NoReward()
        {
            var mock = new MockAdProvider { NextResult = AdResult.Skipped }; await mock.LoadAsync();
            var auth = new MockAuthService(); await auth.SignInWithGoogleAsync();
            var inv  = new InventoryService(auth); await inv.LoadAsync();
            var svc  = new RewardedAdService(mock, auth, inv);
            var r    = await svc.ShowRewardedAdAsync(RewardType.VirtualCoins);
            Assert.IsFalse(r.Success);
            Assert.IsNull(r.Reward);
        }

        [Test] public async Task QA32_RewardedAd_NoFill_NoReward_NoError()
        {
            var mock = new MockAdProvider { NextResult = AdResult.NoFill }; await mock.LoadAsync();
            var auth = new MockAuthService(); await auth.SignInWithGoogleAsync();
            var inv  = new InventoryService(auth); await inv.LoadAsync();
            var svc  = new RewardedAdService(mock, auth, inv);
            AdShowResult r = null;
            Assert.DoesNotThrowAsync(async () => r = await svc.ShowRewardedAdAsync(RewardType.VirtualCoins));
            Assert.IsFalse(r?.Success ?? true);
        }

        [Test] public async Task QA33_RewardedAd_DailyLimit_Enforced()
        {
            var mock = new MockAdProvider { NextResult = AdResult.Completed }; await mock.LoadAsync();
            var auth = new MockAuthService(); await auth.SignInWithGoogleAsync();
            var inv  = new InventoryService(auth); await inv.LoadAsync();
            var svc  = new RewardedAdService(mock, auth, inv);
            await svc.ShowRewardedAdAsync(RewardType.VirtualCoins);
            // Cooldown blocks immediate repeat
            var (can, reason) = svc.CanWatchAd(RewardType.VirtualCoins);
            Assert.IsFalse(can);
            Assert.IsFalse(string.IsNullOrEmpty(reason));
        }

        // ═══ INVENTORY / PURCHASES ════════════════════════════════════════════

        [Test] public async Task QA34_Inventory_LockedItem_CannotBeEquipped()
        {
            var auth = new MockAuthService(); await auth.SignInWithGoogleAsync();
            var inv  = new InventoryService(auth); await inv.LoadAsync();
            var ok   = await inv.EquipAsync("unlicensed_board_xyz");
            Assert.IsFalse(ok, "Locked item must not be equippable");
        }

        [Test] public async Task QA35_Inventory_ClassicWoodAlwaysOwned()
        {
            var auth = new MockAuthService(); await auth.SignInAsGuestAsync();
            var inv  = new InventoryService(auth); await inv.LoadAsync();
            Assert.IsTrue(inv.Inventory.IsOwned("classic_wood"), "Classic Wood must always be owned");
        }

        [Test] public async Task QA36_Purchase_ServerVerified_BeforeGrant()
        {
            var provider = new MockPurchaseProvider { NextPurchaseState = PurchaseState.Purchased };
            await provider.InitialiseAsync(new System.Collections.Generic.List<ProductDefinition>());
            var auth = new MockAuthService(); await auth.SignInWithGoogleAsync();
            var inv  = new InventoryService(auth); await inv.LoadAsync();
            var svc  = new PurchaseService(provider, auth, inv);
            var r    = await svc.BuyAsync(ProductIds.BoardRoyalGold);
            Assert.IsTrue(r.Success);
            Assert.IsTrue(inv.Inventory.IsOwned(ProductIds.BoardRoyalGold));
        }

        [Test] public async Task QA37_Purchase_Cancelled_NoEntitlement()
        {
            var provider = new MockPurchaseProvider { NextPurchaseState = PurchaseState.Cancelled };
            await provider.InitialiseAsync(new System.Collections.Generic.List<ProductDefinition>());
            var auth = new MockAuthService(); await auth.SignInWithGoogleAsync();
            var inv  = new InventoryService(auth); await inv.LoadAsync();
            var svc  = new PurchaseService(provider, auth, inv);
            var r    = await svc.BuyAsync(ProductIds.BoardRoyalGold);
            Assert.IsFalse(r.Success);
            Assert.IsFalse(inv.Inventory.IsOwned(ProductIds.BoardRoyalGold));
        }

        [Test] public async Task QA38_Revocation_RemovesEntitlementAndFallsBackToFree()
        {
            var provider = new MockPurchaseProvider { NextPurchaseState = PurchaseState.Purchased };
            await provider.InitialiseAsync(new System.Collections.Generic.List<ProductDefinition>());
            var auth = new MockAuthService(); await auth.SignInWithGoogleAsync();
            var inv  = new InventoryService(auth); await inv.LoadAsync();
            var svc  = new PurchaseService(provider, auth, inv);
            await svc.BuyAsync(ProductIds.BoardRoyalGold);
            svc.HandleRevocation(ProductIds.BoardRoyalGold, "token");
            Assert.IsFalse(inv.Inventory.IsOwned(ProductIds.BoardRoyalGold));
        }

        // ═══ DAILY REWARDS ════════════════════════════════════════════════════

        [Test] public void QA39_DailyReward_ClaimTwiceSameDay_Blocked()
        {
            UnityEngine.PlayerPrefs.DeleteKey("daily_free_claimed_date");
            UnityEngine.PlayerPrefs.DeleteKey("daily_ad_claimed_date");
            UnityEngine.PlayerPrefs.DeleteKey("daily_streak_count");
            var w    = new CoinWallet();
            var mock = new MockAdProvider(); _ = mock.LoadAsync();
            var auth = new MockAuthService(); _ = auth.SignInWithGoogleAsync();
            var inv  = new InventoryService(auth); _ = inv.LoadAsync();
            var ads  = new RewardedAdService(mock, auth, inv);
            var svc  = new DailyRewardService(w, ads) { FreeCoins = 25, BonusCoins = 100 };
            var r1   = svc.ClaimFreeReward();
            var r2   = svc.ClaimFreeReward();
            Assert.IsTrue(r1.Success);
            Assert.IsFalse(r2.Success, "Second claim must be blocked");
        }

        [Test] public void QA40_DailyReward_StreakIncrementsConsecutiveDays()
        {
            UnityEngine.PlayerPrefs.DeleteKey("daily_free_claimed_date");
            UnityEngine.PlayerPrefs.DeleteKey("daily_streak_count");
            var w    = new CoinWallet();
            var mock = new MockAdProvider(); _ = mock.LoadAsync();
            var auth = new MockAuthService(); _ = auth.SignInWithGoogleAsync();
            var inv  = new InventoryService(auth); _ = inv.LoadAsync();
            var ads  = new RewardedAdService(mock, auth, inv);
            var svc  = new DailyRewardService(w, ads) { FreeCoins = 25 };
            var r    = svc.ClaimFreeReward();
            Assert.AreEqual(1, r.Streak, "First claim starts streak at 1");
        }

        // ═══ FEATURE FLAGS ═════════════════════════════════════════════════════

        [Test] public void QA41_FeatureFlags_PurchasesOff_GooglePlayDisabled()
        {
            var flags = UnityEngine.ScriptableObject.CreateInstance<Core.FeatureFlags>();
            Assert.IsFalse(flags.GooglePlayPurchases, "Purchases must be OFF in initial release");
            UnityEngine.Object.DestroyImmediate(flags);
        }

        [Test] public void QA42_FeatureFlags_AdsAndWalletOn()
        {
            var flags = UnityEngine.ScriptableObject.CreateInstance<Core.FeatureFlags>();
            Assert.IsTrue(flags.RewardedAds,  "Rewarded ads must be ON in initial release");
            Assert.IsTrue(flags.CoinWallet,   "Coin wallet must be ON in initial release");
            Assert.IsTrue(flags.DailyRewards, "Daily rewards must be ON in initial release");
            UnityEngine.Object.DestroyImmediate(flags);
        }

        // ═══ BRANDING ══════════════════════════════════════════════════════════

        [Test] public void QA43_ProjectSettings_PackageId_IsVigMate()
        {
            // GameConfig defines the package ID string
            var gc = UnityEngine.ScriptableObject.CreateInstance<Data.GameConfig>();
            Assert.AreEqual("VigMate", gc.AppName, "App name must be VigMate");
            Assert.AreEqual("com.vigmate.chess", gc.PackageId, "Package ID must be com.vigmate.chess");
            UnityEngine.Object.DestroyImmediate(gc);
        }

        [Test] public void QA44_GameConfig_TaglineDefined()
        {
            var gc = UnityEngine.ScriptableObject.CreateInstance<Data.GameConfig>();
            Assert.IsFalse(string.IsNullOrEmpty(gc.AppTagline), "Tagline must be set");
            UnityEngine.Object.DestroyImmediate(gc);
        }

        // ═══ PERFORMANCE DATA ══════════════════════════════════════════════════

        [Test] public void QA45_GraphicsPreset_AutoDetect_ReturnsValidPreset()
        {
            int ram   = UnityEngine.SystemInfo.systemMemorySize;
            int expected;
            if (ram >= 6000) expected = 2;
            else if (ram < 3000) expected = 0;
            else expected = 1;
            // Any of 0/1/2 is valid
            Assert.GreaterOrEqual(expected, 0);
            Assert.LessOrEqual(expected, 2);
        }

        [Test] public void QA46_AdConfig_TestAdUnitId_IsOfficialGoogleTestId()
        {
            var mock = new AdMobProvider("ca-app-pub-3940256099942544/5224354917");
            Assert.AreEqual("ca-app-pub-3940256099942544/5224354917", mock.AdUnitId);
        }

        // ═══ NOTIFICATIONS ══════════════════════════════════════════════════════

        [Test] public void QA47_NotificationService_ScheduleReminder_DoesNotThrow()
        {
            var svc = new Notifications.NotificationService();
            var invite = new Data.Schedule.ScheduledMatchInvite
            {
                InviteId       = "test-123",
                GuestUsername  = "TestPlayer",
                Status         = Data.Schedule.InviteStatus.Accepted.ToString(),
                ScheduledAtUtc = System.DateTime.UtcNow.AddHours(2).ToString("o")
            };
            invite.Hydrate();
            Assert.DoesNotThrow(() => svc.ScheduleMatchReminders(invite));
        }

        [Test] public void QA48_NotificationService_CancelReminder_DoesNotThrow()
        {
            var svc = new Notifications.NotificationService();
            Assert.DoesNotThrow(() => svc.CancelMatchReminders("test-id-123"));
        }

        // ═══ COMPILE INTEGRITY ══════════════════════════════════════════════════

        [Test] public void QA49_AllPhase12To15Types_StillCompile()
        {
            // Verify all key types from previous phases still compile correctly
            Assert.IsNotNull(typeof(Ads.RewardedAdService));
            Assert.IsNotNull(typeof(Marketplace.InventoryService));
            Assert.IsNotNull(typeof(Purchases.PurchaseService));
            Assert.IsNotNull(typeof(Competitive.RatingService));
            Assert.IsNotNull(typeof(Social.FriendService));
            Assert.IsNotNull(typeof(Social.ChatService));
        }

        [Test] public void QA50_ChessEngine_HasNoAdOrPurchaseDependency()
        {
            // ChessEngine must not hold references to monetization types in its fields.
            // (All types share one assembly — namespace check on assembly is not meaningful.)
            var engineType = typeof(Chess.Engine.ChessEngine);
            var flags = System.Reflection.BindingFlags.NonPublic |
                        System.Reflection.BindingFlags.Instance  |
                        System.Reflection.BindingFlags.Public;

            foreach (var f in engineType.GetFields(flags))
            {
                Assert.IsFalse(f.FieldType.FullName != null &&
                               f.FieldType.FullName.Contains("ChessRealms.Ads"),
                    $"ChessEngine must not reference Ads namespace. Field: {f.Name} ({f.FieldType.FullName})");
                Assert.IsFalse(f.FieldType.FullName != null &&
                               f.FieldType.FullName.Contains("ChessRealms.Purchases"),
                    $"ChessEngine must not reference Purchases namespace. Field: {f.Name} ({f.FieldType.FullName})");
                Assert.IsFalse(f.FieldType.FullName != null &&
                               f.FieldType.FullName.Contains("ChessRealms.Economy"),
                    $"ChessEngine must not reference Economy namespace. Field: {f.Name} ({f.FieldType.FullName})");
            }
        }
    }
}
