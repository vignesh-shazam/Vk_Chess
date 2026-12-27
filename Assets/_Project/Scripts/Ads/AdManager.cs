using UnityEngine;
using ChessRealms.Ads;
using ChessRealms.Auth;
using ChessRealms.Core;
using ChessRealms.Data.Ads;
using ChessRealms.Economy;
using ChessRealms.Marketplace;

namespace ChessRealms.Ads
{
    /// <summary>
    /// AdManager MonoBehaviour singleton.
    ///
    /// Owns RewardedAdService, CoinWallet, DailyRewardService,
    /// and coordinates with InventoryService.
    ///
    /// Place on a persistent GameObject in the Bootstrap scene.
    /// Assign AdConfig asset in the Inspector.
    ///
    /// Usage from anywhere:
    ///   AdManager.Instance.ShowBoardTrialAdAsync("royal_gold");
    ///   AdManager.Instance.Daily.ClaimFreeReward();
    ///   AdManager.Instance.Wallet.Balance;
    /// </summary>
    public class AdManager : UnityEngine.MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Singleton
        // ------------------------------------------------------------------ //
        public static AdManager Instance { get; private set; }

        // ------------------------------------------------------------------ //
        //  Inspector
        // ------------------------------------------------------------------ //
        [UnityEngine.SerializeField] private AdConfig _adConfig;

        // ------------------------------------------------------------------ //
        //  Services (access externally)
        // ------------------------------------------------------------------ //
        public RewardedAdService  Ads    { get; private set; }
        public CoinWallet         Wallet { get; private set; }
        public DailyRewardService Daily  { get; private set; }

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public bool IsInitialised { get; private set; }

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private async void Start()
        {
            if (!FeatureFlags.IsRewardedAdsEnabled)
            {
                Debug.Log("[AdManager] Rewarded ads disabled via FeatureFlags.");
                return;
            }

            // Initialise AdMob SDK
            AdMobProvider.InitialiseSdk();

            // Build services
            var provider = new AdMobProvider(
                _adConfig != null ? _adConfig.RewardedAdUnitId_Coins
                                  : "ca-app-pub-3940256099942544/5224354917");

            // Auth and inventory come from their respective managers
            var auth      = Auth.AuthManager.Instance?.Auth;
            var inventory = Marketplace.MarketplaceManager.Instance?.Inventory;

            Ads    = new RewardedAdService(provider, auth, inventory);
            Wallet = new CoinWallet();
            Daily  = new DailyRewardService(Wallet, Ads)
            {
                FreeCoins  = _adConfig != null ? _adConfig.DailyBonusCoinsFree  : 25,
                BonusCoins = _adConfig != null ? _adConfig.DailyBonusCoinsWithAd : 100
            };

            try
            {
                // Pre-load first ad
                await Ads.PreloadAsync();
                if (this == null) return;

                IsInitialised = true;
                Debug.Log("[AdManager] Initialised. Wallet: " + Wallet.Balance + " coins.");
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[AdManager] Initialization failed: {ex.Message}");
            }
        }

        private void OnApplicationPause(bool paused)
        {
            // Forward to AdMob provider for lifecycle compliance
            // (AdMobProvider lifecycle methods are no-ops without ADMOB_ENABLED)
        }

        // ------------------------------------------------------------------ //
        //  Convenience methods
        // ------------------------------------------------------------------ //

        /// <summary>Show a board trial ad. Never call during active gameplay.</summary>
        public System.Threading.Tasks.Task<AdShowResult> ShowBoardTrialAdAsync(string themeId) =>
            Ads.ShowRewardedAdAsync(RewardType.BoardTrial, themeId);

        /// <summary>Show a coins ad.</summary>
        public System.Threading.Tasks.Task<AdShowResult> ShowCoinsAdAsync() =>
            Ads.ShowRewardedAdAsync(RewardType.VirtualCoins);

        /// <summary>Show the daily bonus ad.</summary>
        public System.Threading.Tasks.Task<AdShowResult> ShowDailyBonusAdAsync() =>
            Ads.ShowRewardedAdAsync(RewardType.DailyBonus);

        /// <summary>Check if an ad type can be shown right now.</summary>
        public (bool canWatch, string reason) CanShowAd(RewardType type) =>
            Ads.CanWatchAd(type);
    }
}
