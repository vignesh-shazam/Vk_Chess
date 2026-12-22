using System.Threading.Tasks;
using UnityEngine;

namespace ChessRealms.Ads
{
    /// <summary>
    /// Google AdMob rewarded ad provider.
    ///
    /// SETUP (owner action):
    ///   1. Install Google Mobile Ads Unity SDK into Assets/ThirdParty/.
    ///      Download: https://github.com/googleads/googleads-mobile-unity/releases
    ///   2. Set your AdMob App ID in Assets/Plugins/Android/AndroidManifest.xml.
    ///   3. Replace placeholder ad unit IDs below with real ones from AdMob console.
    ///   4. Configure GDPR/UMP consent before initialising AdMob (required for EEA).
    ///
    /// Privacy rules:
    ///   - Personalised ads require user consent (GDPR UMP SDK).
    ///   - Non-personalised ads are shown without consent.
    ///   - Children / under-13 audiences: set tag_for_child_directed_treatment.
    ///
    /// STUB: All AdMob SDK calls are commented out behind #if ADMOB_ENABLED.
    ///       The class compiles and behaves correctly without the SDK installed.
    ///       Add ADMOB_ENABLED to Scripting Define Symbols once the SDK is added.
    /// </summary>
    public sealed class AdMobProvider : IAdProvider
    {
        // ------------------------------------------------------------------ //
        //  Ad Unit IDs  — replace with real IDs from AdMob console
        // ------------------------------------------------------------------ //
#if UNITY_ANDROID
        // Test IDs (safe to use during development — always fills, never charges)
        private const string TestAdUnitId = "ca-app-pub-3940256099942544/5224354917";
#else
        private const string TestAdUnitId = "ca-app-pub-3940256099942544/5224354917";
#endif

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public bool   IsReady   { get; private set; }
        public bool   IsShowing { get; private set; }
        public string AdUnitId  { get; }

        private TaskCompletionSource<AdResult> _tcs;

        public AdMobProvider(string adUnitId = null)
        {
            AdUnitId = adUnitId ?? TestAdUnitId;
        }

        // ------------------------------------------------------------------ //
        //  IAdProvider
        // ------------------------------------------------------------------ //

        public async Task LoadAsync()
        {
#if ADMOB_ENABLED
            // TODO: replace with real AdMob SDK load
            // var request = new AdRequest();
            // RewardedAd.Load(AdUnitId, request, (ad, error) => {
            //   if (error != null) { IsReady = false; return; }
            //   _rewardedAd = ad;
            //   IsReady = true;
            //   RegisterCallbacks();
            // });
            await Task.CompletedTask;
#else
            // Stub: simulate a 500ms load
            await Task.Delay(500);
            IsReady = true;
            Debug.Log("[AdMob] Stub: ad loaded (ADMOB_ENABLED not set).");
#endif
        }

        public async Task<AdResult> ShowAsync()
        {
            if (!IsReady)
            {
                Debug.LogWarning("[AdMob] ShowAsync called but no ad is loaded.");
                return AdResult.NotReady;
            }

            IsShowing = true;
            IsReady   = false;
            _tcs      = new TaskCompletionSource<AdResult>();

#if ADMOB_ENABLED
            // TODO: _rewardedAd.Show(reward => {
            //   _tcs.TrySetResult(AdResult.Completed);
            // });
            await Task.CompletedTask;
#else
            // Stub: simulate a 2-second ad that always completes
            Debug.Log("[AdMob] Stub: showing simulated rewarded ad...");
            await Task.Delay(2000);
            IsShowing = false;
            _tcs.TrySetResult(AdResult.Completed);
#endif

            var result = await _tcs.Task;
            IsShowing  = false;

            // Pre-load the next ad automatically
            _ = LoadAsync();

            return result;
        }

        // ------------------------------------------------------------------ //
        //  AdMob callbacks (called when ADMOB_ENABLED is set)
        // ------------------------------------------------------------------ //

#if ADMOB_ENABLED
        private void RegisterCallbacks()
        {
            // _rewardedAd.OnAdFullScreenContentClosed += () => {
            //   // If TCS not yet set, user closed without completing
            //   _tcs?.TrySetResult(AdResult.Skipped);
            //   IsShowing = false;
            //   _ = LoadAsync();
            // };
            // _rewardedAd.OnAdFailedToShowFullScreenContent += (error) => {
            //   _tcs?.TrySetResult(AdResult.Failed);
            //   IsShowing = false;
            //   _ = LoadAsync();
            // };
        }
#endif
    }
}
