using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VKing.UI.Screens
{
    /// <summary>
    /// Screen 01 — Splash (cinematic premium version).
    ///
    /// Flow:
    ///   OnScreenShow → SplashScreenAnimator.PlayIntro()
    ///   → bar animates 0 → 100 % over _displaySeconds
    ///   → SplashScreenAnimator.PlayOutro() fades to black
    ///   → navigates to Onboarding or Home
    ///
    /// All fields wired by VKChessScreenFactory via reflection.
    /// </summary>
    public class SplashScreen : UIScreen
    {
        [Header("Loading Bar")]
        [SerializeField] private Slider          _loadingBar;
        [SerializeField] private TextMeshProUGUI _percentText;
        [SerializeField] private TextMeshProUGUI _loadingLabel;  // "Loading..."

        [Header("Timing")]
        [SerializeField] private float _displaySeconds = 2.8f;

        [Header("Animation")]
        [SerializeField] private SplashScreenAnimator _animator;

        private Coroutine _splashCoroutine;

        protected override void OnScreenShow()
        {
            if (_loadingBar   != null) _loadingBar.value = 0f;
            if (_percentText  != null) _percentText.text = "0%";
            if (_loadingLabel != null) _loadingLabel.text = "Loading...";

            // Start intro animation first; loading kicks in after a short lead-in
            _animator?.PlayIntro();
            if (_splashCoroutine != null) StopCoroutine(_splashCoroutine);
            _splashCoroutine = StartCoroutine(AnimateAndAdvance());
        }

        protected override void OnScreenHide()
        {
            if (_splashCoroutine != null)
            {
                StopCoroutine(_splashCoroutine);
                _splashCoroutine = null;
            }
        }

        private IEnumerator AnimateAndAdvance()
        {
            // Brief lead-in while logo fades in (matches animator timing ~0.9s)
            yield return new WaitForSeconds(0.9f);

            _animator?.StartLoadingGlow();

            float elapsed = 0f;
            while (elapsed < _displaySeconds)
            {
                elapsed  += Time.deltaTime;
                float pct = Mathf.Clamp01(elapsed / _displaySeconds);

                if (_loadingBar  != null) _loadingBar.value = pct;
                if (_percentText != null) _percentText.text = $"{Mathf.RoundToInt(pct * 100f)}%";

                yield return null;
            }

            // Lock at 100 %
            if (_loadingBar  != null) _loadingBar.value = 1f;
            if (_percentText != null) _percentText.text = "100%";

            yield return new WaitForSeconds(0.2f);

            // Fade out then navigate
            if (_animator != null)
            {
                _animator.PlayOutro(Navigate);
            }
            else
            {
                Navigate();
            }
        }

        private void Navigate()
        {
            ScreenNavigator.Instance?.GoToRoot(ScreenIds.Home);
        }
    }
}
