using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VKing.UI.Screens
{
    /// <summary>Screens 02–04 — Onboarding slides (guarded; unused when Splash routes directly to Home).</summary>
    public class OnboardingScreen : UIScreen
    {
        [Header("Slide Content")]
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _bodyText;
        [SerializeField] private Image           _illustration;

        [Header("Navigation")]
        [SerializeField] private string _nextScreenId;
        [SerializeField] private bool   _isFinalSlide;

        [Header("Dot Indicators")]
        [SerializeField] private Image[] _dots;
        [SerializeField] private int     _slideIndex;

        protected override void OnScreenShow() => RefreshDots();

        public void OnNextPressed()
        {
            if (_isFinalSlide || string.IsNullOrEmpty(_nextScreenId))
            {
                PlayerPrefs.SetInt("onboarding_complete", 1);
                ScreenNavigator.Instance?.GoToRoot(ScreenIds.Home);
                return;
            }

            ScreenNavigator.Instance?.Show(_nextScreenId, pushHistory: false);
        }

        public void OnSkipPressed()
        {
            PlayerPrefs.SetInt("onboarding_complete", 1);
            ScreenNavigator.Instance?.GoToRoot(ScreenIds.Home);
        }

        private void RefreshDots()
        {
            if (_dots == null) return;
            for (int i = 0; i < _dots.Length; i++)
                if (_dots[i] != null)
                    _dots[i].color = i == _slideIndex ? DS.Gold : DS.WithAlpha(DS.Gold, 0.3f);
        }
    }
}
