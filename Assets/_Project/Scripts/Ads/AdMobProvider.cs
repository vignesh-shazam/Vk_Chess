using System.Threading.Tasks;
using UnityEngine;

namespace ChessRealms.Ads
{
    /// <summary>
    /// Google AdMob Rewarded Ad provider for VKing.
    ///
    /// SDK integration:
    ///   1. Download Google Mobile Ads Unity Plugin v9.x+
    ///      https://github.com/googleads/googleads-mobile-unity/releases
    ///   2. Import into Assets/ThirdParty/GoogleMobileAds/
    ///   3. Add ADMOB_ENABLED to Edit > Project Settings > Player > Scripting Define Symbols
    ///   4. Set real ad unit IDs in Assets/_Project/Config/AdConfig.asset
    ///   5. Set real App ID in Assets/Plugins/Android/AndroidManifest.xml
    ///
    /// Without the SDK, the stub runs: LoadAsync succeeds after 500ms, ShowAsync
    /// completes after 2s -- functional for all offline testing.
    ///
    /// Policy compliance:
    ///   - Rewarded ads shown only on explicit player action (never automatic).
    ///   - Never shown during an active chess match.
    ///   - Reward granted ONLY on Completed callback.
    ///   - UMP consent must be shown before initialising ads in EEA regions.
    /// </summary>
    public sealed class AdMobProvider : IAdProvider
    {
        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public bool   IsReady   { get; private set; }
        public bool   IsShowing { get; private set; }
        public string AdUnitId  { get; }

        private TaskCompletionSource<AdResult> _tcs;
        private bool _isInitialised;

        // ------------------------------------------------------------------ //
        //  Constructor
        // ------------------------------------------------------------------ //
        public AdMobProvider(string adUnitId)
        {
            AdUnitId = adUnitId;
        }

        // ------------------------------------------------------------------ //
        //  Initialise AdMob SDK (call once at app start, after consent)
        // ------------------------------------------------------------------ //
        public static void InitialiseSdk()
        {
#if ADMOB_ENABLED
            MobileAds.Initialize(initStatus => {
                Debug.Log("[AdMob] SDK initialised.");
            });
#else
            Debug.Log("[AdMob] SDK not enabled (ADMOB_ENABLED not set). Using stub.");
#endif
        }

        // ------------------------------------------------------------------ //
        //  IAdProvider.LoadAsync
        // ------------------------------------------------------------------ //
        public async Task LoadAsync()
        {
            IsReady = false;

#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
            if (string.IsNullOrWhiteSpace(AdUnitId) || AdUnitId.StartsWith("ca-app-pub-3940256099942544"))
            {
                Debug.LogError("[AdMob] Test or empty AdUnitId is blocked in production builds.");
                return;
            }
#endif

#if ADMOB_ENABLED
            var adRequest = new AdRequest();
            RewardedAd.Load(AdUnitId, adRequest,
                (RewardedAd ad, LoadAdError error) =>
                {
                    if (error != null || ad == null)
                    {
                        Debug.LogWarning($"[AdMob] Load failed: {error?.GetMessage()}");
                        IsReady = false;
                        return;
                    }
                    _rewardedAd = ad;
                    IsReady     = true;
                    RegisterAdCallbacks();
                    Debug.Log("[AdMob] Ad loaded.");
                });
            // Yield until load completes (max 10 seconds)
            float waited = 0f;
            while (!IsReady && waited < 10f)
            {
                await Task.Delay(200);
                waited += 0.2f;
            }
#elif UNITY_EDITOR || DEVELOPMENT_BUILD
            await Task.Delay(500);
            IsReady = true;
            Debug.Log("[AdMob] Stub: ad ready (Editor/Dev only).");
#else
            await Task.CompletedTask;
            IsReady = false;
            Debug.LogError("[AdMob] ADMOB_ENABLED is not defined in this release build.");
#endif
        }

        // ------------------------------------------------------------------ //
        //  IAdProvider.ShowAsync
        // ------------------------------------------------------------------ //
        public async Task<AdResult> ShowAsync()
        {
            if (!IsReady)
            {
                Debug.LogWarning("[AdMob] ShowAsync called but no ad loaded.");
                return AdResult.NotReady;
            }

            IsShowing = true;
            IsReady   = false;
            _tcs      = new TaskCompletionSource<AdResult>();

#if ADMOB_ENABLED
            if (_rewardedAd == null)
            {
                IsShowing = false;
                _tcs.TrySetResult(AdResult.Failed);
            }
            else
            {
                bool rewardDelivered = false;
                _rewardedAd.Show((Reward reward) => {
                    if (rewardDelivered) return;
                    rewardDelivered = true;
                    Debug.Log($"[AdMob] Reward earned: {reward.Type} x{reward.Amount}");
                    _tcs.TrySetResult(AdResult.Completed);
                });
            }
#elif UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log("[AdMob] Stub: simulating 2s ad (Editor/Dev only)...");
            await Task.Delay(2000);
            IsShowing = false;
            _tcs.TrySetResult(AdResult.Completed);
#else
            await Task.CompletedTask;
            Debug.LogError("[AdMob] Cannot grant ad reward: ADMOB_ENABLED is not set in release build.");
            IsShowing = false;
            _tcs.TrySetResult(AdResult.Failed);
#endif
            var result = await _tcs.Task;
            IsShowing  = false;

            // Pre-load next ad automatically
            _ = LoadAsync();
            return result;
        }

        // ------------------------------------------------------------------ //
        //  Lifecycle -- call from Application.onPause / onResume if needed
        // ------------------------------------------------------------------ //
        public void OnAppPaused()
        {
#if ADMOB_ENABLED
            MobileAds.SetApplicationMuted(true);
#endif
        }

        public void OnAppResumed()
        {
#if ADMOB_ENABLED
            MobileAds.SetApplicationMuted(false);
            // If ad disappeared during pause, reload
            if (!IsReady && !IsShowing) _ = LoadAsync();
#endif
        }

        // ------------------------------------------------------------------ //
        //  Callbacks (ADMOB_ENABLED only)
        // ------------------------------------------------------------------ //
#if ADMOB_ENABLED
        private RewardedAd _rewardedAd;

        private void RegisterAdCallbacks()
        {
            if (_rewardedAd == null) return;

            // User closed ad before completing -> Skipped
            _rewardedAd.OnAdFullScreenContentClosed += () =>
            {
                _tcs?.TrySetResult(AdResult.Skipped);
                IsShowing = false;
                _ = LoadAsync();
            };

            // Ad failed to show (e.g. app backgrounded mid-show)
            _rewardedAd.OnAdFailedToShowFullScreenContent += (AdError error) =>
            {
                Debug.LogWarning($"[AdMob] Show failed: {error.GetMessage()}");
                _tcs?.TrySetResult(AdResult.Failed);
                IsShowing = false;
                _ = LoadAsync();
            };
        }
#endif
    }
}
