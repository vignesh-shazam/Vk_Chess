using UnityEngine;

namespace ChessRealms.Ads
{
    /// <summary>
    /// AdConfig ScriptableObject.
    /// All AdMob IDs and reward configuration in one place -- no hardcoding.
    ///
    /// Create: Assets > Create > VigMate > Ad Config
    /// Save to: Assets/_Project/Config/AdConfig.asset
    ///
    /// SETUP:
    ///   - During development: leave IDs as-is (test IDs are pre-filled).
    ///   - Before release: replace test IDs with your real AdMob IDs.
    ///   - Add ADMOB_ENABLED to Scripting Define Symbols after installing the SDK.
    /// </summary>
    [CreateAssetMenu(menuName = "VigMate/Ad Config", fileName = "AdConfig")]
    public class AdConfig : ScriptableObject
    {
        // ------------------------------------------------------------------ //
        //  AdMob App ID (also set in AndroidManifest.xml)
        // ------------------------------------------------------------------ //
        [Header("AdMob App ID")]
        [Tooltip("Replace with your real AdMob App ID before release.")]
        public string AndroidAppId = "ca-app-pub-3940256099942544~3347511713"; // test

        // ------------------------------------------------------------------ //
        //  Rewarded Ad Unit IDs
        // ------------------------------------------------------------------ //
        [Header("Ad Unit IDs")]
        [Tooltip("Test: ca-app-pub-3940256099942544/5224354917")]
        public string RewardedAdUnitId_BoardTrial    = "ca-app-pub-3940256099942544/5224354917";

        [Tooltip("Test: ca-app-pub-3940256099942544/5224354917")]
        public string RewardedAdUnitId_Coins         = "ca-app-pub-3940256099942544/5224354917";

        [Tooltip("Test: ca-app-pub-3940256099942544/5224354917")]
        public string RewardedAdUnitId_DailyBonus    = "ca-app-pub-3940256099942544/5224354917";

        [Tooltip("Test: ca-app-pub-3940256099942544/5224354917")]
        public string RewardedAdUnitId_PostMatch     = "ca-app-pub-3940256099942544/5224354917";

        // ------------------------------------------------------------------ //
        //  Reward balancing (matches RewardedAdService defaults, tunable here)
        // ------------------------------------------------------------------ //
        [Header("Board Trial")]
        public float BoardTrialDurationHours  = 1f;
        public float BoardTrialCooldownSecs   = 300f;
        public int   BoardTrialMaxPerDay      = 5;

        [Header("Virtual Coins")]
        public int   CoinsPerAd               = 50;
        public float CoinAdCooldownSecs       = 300f;
        public int   CoinAdMaxPerDay          = 5;

        [Header("Daily Bonus")]
        public int   DailyBonusCoinsFree      = 25;   // free, no ad required
        public int   DailyBonusCoinsWithAd    = 100;  // extra with ad
        public float DailyBonusCooldownHours  = 24f;

        [Header("Post-Match Bonus")]
        public int   PostMatchCoinsFree       = 10;
        public int   PostMatchCoinsWithAd     = 40;
        public float PostMatchAdCooldownSecs  = 180f;
        public int   PostMatchAdMaxPerDay     = 3;

        // ------------------------------------------------------------------ //
        //  Safety
        // ------------------------------------------------------------------ //
        [Header("Safety")]
        [Tooltip("Maximum total rewarded ads per player per day across ALL types.")]
        public int   GlobalDailyAdCap         = 10;

        [Tooltip("Never show ads in the first N seconds of a session.")]
        public float MinSessionAgeBeforeAd    = 30f;
    }
}
