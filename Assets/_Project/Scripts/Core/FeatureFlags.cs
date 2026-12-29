using UnityEngine;

namespace ChessRealms.Core
{
    /// <summary>
    /// VKing Feature Flags.
    /// Controls which systems are active in the current release.
    ///
    /// Create: Assets > Create > VigMate > Feature Flags
    /// Save to: Assets/_Project/Resources/FeatureFlags.asset
    ///
    /// Initial Release (Free-to-Play + Rewarded Ads):
    ///   - RewardedAds          = true
    ///   - CoinWallet           = true
    ///   - DailyRewards         = true
    ///   - BoardMarketplace     = true  (view + ad unlock only)
    ///   - GooglePlayPurchases  = FALSE (kept for future activation)
    ///   - RemoveAds            = FALSE (future)
    ///   - BattlePass           = FALSE (future)
    ///   - Subscriptions        = FALSE (future)
    ///   - UpiPayments          = FALSE (future)
    ///
    /// To activate a future feature: set its flag to true in the asset.
    /// No code deletion required.
    /// </summary>
    [CreateAssetMenu(menuName = "VigMate/Feature Flags", fileName = "FeatureFlags")]
    public class FeatureFlags : ScriptableObject
    {
        // ------------------------------------------------------------------ //
        //  INITIAL RELEASE -- enabled
        // ------------------------------------------------------------------ //

        [Header("Initial Release Features (Free-to-Play)")]
        [Tooltip("Google AdMob rewarded ads system.")]
        public bool RewardedAds          = true;

        [Tooltip("Virtual coin economy -- earned via ads and gameplay.")]
        public bool CoinWallet           = true;

        [Tooltip("Daily free reward + optional ad bonus.")]
        public bool DailyRewards         = true;

        [Tooltip("Board preview and ad-based board trial unlock.")]
        public bool BoardMarketplace     = true;

        [Tooltip("Post-match optional ad for bonus coins.")]
        public bool PostMatchAdBonus     = true;

        [Tooltip("Online multiplayer matchmaking.")]
        public bool OnlineMultiplayer    = true;

        [Tooltip("Private rooms.")]
        public bool PrivateRooms         = true;

        [Tooltip("Scheduled matches.")]
        public bool ScheduledMatches     = true;

        [Tooltip("Friends and social features.")]
        public bool SocialFeatures       = true;

        [Tooltip("Competitive ratings and leaderboard.")]
        public bool CompetitiveFeatures  = true;

        // ------------------------------------------------------------------ //
        //  FUTURE PHASES -- disabled in initial release
        // ------------------------------------------------------------------ //

        [Header("Future Monetization (Disabled in Initial Release)")]

        [Tooltip("FUTURE: Google Play Billing purchases. Enable in Phase 13+ when ready.")]
        public bool GooglePlayPurchases  = false;

        [Tooltip("FUTURE: Remove-ads one-time purchase.")]
        public bool RemoveAdsProduct     = false;

        [Tooltip("FUTURE: Optional ad-free subscription.")]
        public bool Subscriptions        = false;

        [Tooltip("FUTURE: Seasonal Battle Pass.")]
        public bool BattlePass           = false;

        [Tooltip("FUTURE: UPI / card payment integration (India-specific).")]
        public bool UpiPayments          = false;

        [Tooltip("FUTURE: Coin-based board purchases (requires sufficient coin economy balance).")]
        public bool CoinPurchaseBoards   = false;

        [Tooltip("FUTURE: Premium tournaments with entry fees.")]
        public bool PaidTournaments      = false;

        // ------------------------------------------------------------------ //
        //  Singleton access
        // ------------------------------------------------------------------ //

        private static FeatureFlags _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => _instance = null;

        public static FeatureFlags Instance
        {
            get
            {
                if (_instance == null)
                    _instance = Resources.Load<FeatureFlags>("FeatureFlags");
                if (_instance == null)
                {
                    Debug.LogWarning("[FeatureFlags] Asset not found in Resources. Using defaults.");
                    _instance = CreateInstance<FeatureFlags>();
                }
                return _instance;
            }
        }

        /// <summary>Returns true if Google Play purchases are enabled.</summary>
        public static bool IsPurchasesEnabled => Instance.GooglePlayPurchases;

        /// <summary>Returns true if rewarded ads are enabled.</summary>
        public static bool IsRewardedAdsEnabled => Instance.RewardedAds;
    }
}
