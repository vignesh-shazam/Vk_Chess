using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VKing.UI.Screens
{
    /// <summary>Screen 16 — Daily Rewards (no fake local coin minting; backend sync in Stage 5).</summary>
    public class DailyRewardsScreen : UIScreen
    {
        [Header("Free Reward")]
        [SerializeField] private TextMeshProUGUI _freeCoinsText;
        [SerializeField] private Button          _claimFreeButton;

        [Header("Ad Reward")]
        [SerializeField] private TextMeshProUGUI _adCoinsText;

        [Header("Streak")]
        [SerializeField] private TextMeshProUGUI _streakText;
        [SerializeField] private Image[]         _streakDots;

        protected override void BindListeners()
        {
            if (_claimFreeButton != null)
            {
                _claimFreeButton.onClick.RemoveListener(OnClaimFreePressed);
                _claimFreeButton.onClick.AddListener(OnClaimFreePressed);
            }
        }

        protected override void UnbindListeners()
        {
            if (_claimFreeButton != null)
                _claimFreeButton.onClick.RemoveListener(OnClaimFreePressed);
        }

        protected override void OnScreenShow() => RefreshUI();

        public void OnClaimFreePressed()
        {
            // Never grant fake coins client-side (Stage 0 security invariant).
            ToastNotification.Show("Daily reward claims require server verification (Stage 5).");
        }

        public void OnWatchAdPressed()
        {
            ToastNotification.Show("Rewarded ads require Stage 5 AdMob integration.");
        }

        private void RefreshUI()
        {
            if (_freeCoinsText != null) _freeCoinsText.text = "Server Reward";
            if (_adCoinsText   != null) _adCoinsText.text   = "Ad Bonus (Stage 5)";

            int streak = Mathf.Max(0, PlayerPrefs.GetInt("daily_streak_count", 0));
            if (_streakText != null) _streakText.text = $"Day {streak} Streak";

            if (_streakDots != null)
            {
                for (int i = 0; i < _streakDots.Length; i++)
                    if (_streakDots[i] != null)
                        _streakDots[i].color = i < streak ? DS.Gold : DS.WithAlpha(DS.Gold, 0.25f);
            }

            if (_claimFreeButton != null)
                _claimFreeButton.interactable = false;
        }
    }
}
