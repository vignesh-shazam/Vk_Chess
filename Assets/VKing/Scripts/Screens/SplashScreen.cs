using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VKing.UI.Screens
{
    /// <summary>
    /// Screen 01 — Splash.
    /// Animates the loading bar from 0 → 100 % over _displaySeconds,
    /// shows the percentage value below the bar, then advances to
    /// Onboarding (first launch) or Home (returning user).
    /// </summary>
    public class SplashScreen : UIScreen
    {
        [Header("Loading Bar")]
        [SerializeField] private Slider          _loadingBar;
        [SerializeField] private TextMeshProUGUI _percentText;

        [Header("Timing")]
        [SerializeField] private float _displaySeconds = 2.5f;

        [Header("Flow")]
        [SerializeField] private bool _skipOnboarding = false; // set true after first launch

        protected override void OnScreenShow()
        {
            if (_loadingBar != null)  _loadingBar.value = 0f;
            if (_percentText != null) _percentText.text = "0%";
            StartCoroutine(AnimateAndAdvance());
        }

        private IEnumerator AnimateAndAdvance()
        {
            float elapsed = 0f;

            while (elapsed < _displaySeconds)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / _displaySeconds);

                if (_loadingBar  != null) _loadingBar.value = progress;
                if (_percentText != null) _percentText.text = $"{Mathf.RoundToInt(progress * 100f)}%";

                yield return null;
            }

            // Guarantee bar reaches exactly 100 %
            if (_loadingBar  != null) _loadingBar.value = 1f;
            if (_percentText != null) _percentText.text = "100%";

            yield return new WaitForSeconds(0.15f); // brief pause at 100 %

            bool onboardingSeen = PlayerPrefs.GetInt("onboarding_complete", 0) == 1;
            if (_skipOnboarding || onboardingSeen)
                ScreenNavigator.Instance?.Show(ScreenIds.Home);
            else
                ScreenNavigator.Instance?.Show(ScreenIds.Onboarding1, pushHistory: false);
        }
    }
}
