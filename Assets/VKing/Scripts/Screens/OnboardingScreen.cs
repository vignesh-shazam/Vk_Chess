using TMPro;
using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screens 02–04 — Onboarding slides (Play Intro, Rank Intro, Rewards Intro).</summary>
    public class OnboardingScreen : UIScreen
    {
        [Header("Slide Content")]
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _bodyText;
        [SerializeField] private UnityEngine.UI.Image _illustration;

        [Header("Navigation")]
        [SerializeField] private string _nextScreenId;      // next slide or HomeScreen
        [SerializeField] private bool   _isFinalSlide;

        [Header("Dot Indicators")]
        [SerializeField] private UnityEngine.UI.Image[] _dots;
        [SerializeField] private int _slideIndex;           // 0, 1, 2

        protected override void OnScreenShow() => RefreshDots();

        public void OnNextPressed()
        {
            if (_isFinalSlide)
                UnityEngine.PlayerPrefs.SetInt("onboarding_complete", 1);

            ScreenNavigator.Instance?.Show(_nextScreenId, pushHistory: false);
        }

        public void OnSkipPressed()
        {
            UnityEngine.PlayerPrefs.SetInt("onboarding_complete", 1);
            ScreenNavigator.Instance?.GoToRoot(ScreenIds.Home);
        }

        private void RefreshDots()
        {
            for (int i = 0; i < _dots.Length; i++)
                _dots[i].color = i == _slideIndex ? DS.Gold : DS.WithAlpha(DS.Gold, 0.3f);
        }
    }
}
