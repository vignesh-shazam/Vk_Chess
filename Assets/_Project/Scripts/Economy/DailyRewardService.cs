using System;
using UnityEngine;
using ChessRealms.Ads;
using ChessRealms.Core;
using ChessRealms.Economy;

namespace ChessRealms.Economy
{
    /// <summary>
    /// Daily reward system for VigMate.
    ///
    /// Players can claim:
    ///   1. Free daily reward (once per UTC day, no ad required).
    ///   2. Bonus reward by watching a rewarded ad (once per UTC day, opt-in).
    ///
    /// Design rules:
    ///   - UTC day is used to avoid timezone manipulation.
    ///   - Last claim date stored as "yyyy-MM-dd" in UTC to prevent clock tricks.
    ///   - Claiming is idempotent: claiming twice on the same day returns false.
    ///   - Ads are NEVER required -- the free daily reward is always available.
    ///   - Core gameplay is never blocked.
    /// </summary>
    public sealed class DailyRewardService
    {
        // ------------------------------------------------------------------ //
        //  Keys
        // ------------------------------------------------------------------ //
        private const string FreeClaimKey  = "daily_free_claimed_date";
        private const string AdClaimKey    = "daily_ad_claimed_date";
        private const string StreakKey     = "daily_streak_count";

        // ------------------------------------------------------------------ //
        //  Config (defaults, overridden by AdConfig)
        // ------------------------------------------------------------------ //
        public int FreeCoins    { get; set; } = 25;
        public int BonusCoins   { get; set; } = 100;

        // ------------------------------------------------------------------ //
        //  Dependencies
        // ------------------------------------------------------------------ //
        private readonly CoinWallet         _wallet;
        private readonly RewardedAdService  _ads;

        public DailyRewardService(CoinWallet wallet, RewardedAdService ads)
        {
            _wallet = wallet;
            _ads    = ads;
        }

        // ------------------------------------------------------------------ //
        //  Queries
        // ------------------------------------------------------------------ //

        public bool CanClaimFreeToday()
        {
            var last = PlayerPrefs.GetString(FreeClaimKey, "");
            return last != TodayUtcString();
        }

        public bool CanClaimBonusToday()
        {
            var last = PlayerPrefs.GetString(AdClaimKey, "");
            return last != TodayUtcString();
        }

        public int CurrentStreak => PlayerPrefs.GetInt(StreakKey, 0);

        /// <summary>Seconds until the free reward resets (midnight UTC).</summary>
        public double SecondsUntilReset()
        {
            var now      = DateTime.UtcNow;
            var midnight = now.Date.AddDays(1);
            return (midnight - now).TotalSeconds;
        }

        // ------------------------------------------------------------------ //
        //  Claim free daily reward
        // ------------------------------------------------------------------ //

        public DailyRewardResult ClaimFreeReward()
        {
            if (!CanClaimFreeToday())
                return new DailyRewardResult
                {
                    Success = false,
                    Reason  = "Already claimed today. Come back tomorrow!",
                    SecondsUntilNext = SecondsUntilReset()
                };

            var today = TodayUtcString();
            var last  = PlayerPrefs.GetString(FreeClaimKey, "");

            // Streak: consecutive days?
            int streak = IsYesterdayUtcString(last)
                ? CurrentStreak + 1
                : 1;

            PlayerPrefs.SetString(FreeClaimKey, today);
            PlayerPrefs.SetInt(StreakKey, streak);
            PlayerPrefs.Save();

            int earned = FreeCoins;
            _wallet.Earn(earned, "daily_free");

            var result = new DailyRewardResult
            {
                Success      = true,
                CoinsEarned  = earned,
                Streak       = streak,
                IsAdBonus    = false
            };

            EventBus.Publish(new DailyRewardClaimedEvent(result));
            return result;
        }

        // ------------------------------------------------------------------ //
        //  Claim ad bonus (call after RewardedAdService.ShowRewardedAdAsync)
        // ------------------------------------------------------------------ //

        public DailyRewardResult ClaimAdBonus()
        {
            if (!CanClaimBonusToday())
                return new DailyRewardResult
                {
                    Success = false,
                    Reason  = "Bonus already claimed today."
                };

            PlayerPrefs.SetString(AdClaimKey, TodayUtcString());
            PlayerPrefs.Save();

            int earned = BonusCoins;
            _wallet.Earn(earned, "daily_ad_bonus");

            var result = new DailyRewardResult
            {
                Success     = true,
                CoinsEarned = earned,
                Streak      = CurrentStreak,
                IsAdBonus   = true
            };

            EventBus.Publish(new DailyRewardClaimedEvent(result));
            return result;
        }

        // ------------------------------------------------------------------ //
        //  Helpers
        // ------------------------------------------------------------------ //

        private static string TodayUtcString()      => DateTime.UtcNow.ToString("yyyy-MM-dd");
        private static string YesterdayUtcString()  => DateTime.UtcNow.AddDays(-1).ToString("yyyy-MM-dd");
        private static bool   IsYesterdayUtcString(string s) => s == YesterdayUtcString();
    }

    /// <summary>Result of a daily reward claim attempt.</summary>
    public sealed class DailyRewardResult
    {
        public bool   Success;
        public int    CoinsEarned;
        public int    Streak;
        public bool   IsAdBonus;
        public string Reason;
        public double SecondsUntilNext;
    }
}
