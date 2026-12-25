using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using ChessRealms.Core;

namespace VKing.UI.Screens
{
    /// <summary>Screen 01 — Splash. Shown for ~2s then advances to Onboarding or Home.</summary>
    public class SplashScreen : UIScreen
    {
        [SerializeField] private Slider _loadingBar;
        [SerializeField] private float  _displaySeconds = 2.5f;
        [SerializeField] private bool   _skipOnboarding = false; // set true after first launch

        protected override void OnScreenShow() => StartCoroutine(AutoAdvance());

        private IEnumerator AutoAdvance()
        {
            float elapsed = 0f;
            while (elapsed < _displaySeconds)
            {
                elapsed += Time.deltaTime;
                if (_loadingBar != null) _loadingBar.value = elapsed / _displaySeconds;
                yield return null;
            }

            // Check if onboarding already seen (PlayerPrefs flag set by OnboardingScreen)
            bool onboardingSeen = UnityEngine.PlayerPrefs.GetInt("onboarding_complete", 0) == 1;
            if (_skipOnboarding || onboardingSeen)
                ScreenNavigator.Instance?.Show(ScreenIds.Home);
            else
                ScreenNavigator.Instance?.Show(ScreenIds.Onboarding1, pushHistory: false);
        }
    }
}
