using TMPro;
using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 16 — Daily Rewards with streak calendar.</summary>
    public class DailyRewardsScreen : UIScreen
    {
        [Header("Free Reward")]
        [SerializeField] private TextMeshProUGUI         _freeCoinsText;
        [SerializeField] private UnityEngine.UI.Button   _claimFreeButton;

        [Header("Ad Reward")]
        [SerializeField] private TextMeshProUGUI _adCoinsText;

        [Header("Streak")]
        [SerializeField] private TextMeshProUGUI         _streakText;
        [SerializeField] private UnityEngine.UI.Image[]  _streakDots; // 7 dots

        protected override void OnScreenShow() => RefreshUI();

        public void OnClaimFreePressed()
        {
            string today = System.DateTime.UtcNow.ToString("yyyy-MM-dd");
            string last  = UnityEngine.PlayerPrefs.GetString("daily_free_claimed_date", "");
            if (last == today) { ToastNotification.Show("Already claimed today!"); return; }

            UnityEngine.PlayerPrefs.SetString("daily_free_claimed_date", today);
            int streak = UnityEngine.PlayerPrefs.GetInt("daily_streak_count", 0) + 1;
            UnityEngine.PlayerPrefs.SetInt("daily_streak_count", streak);
            UnityEngine.PlayerPrefs.Save();
            ToastNotification.Show("🪙 +25 Coins claimed!");
            RefreshUI();
        }

        public void OnWatchAdPressed()
        {
            // Real: AdManager.Instance.Daily.ClaimAdReward()
            ToastNotification.Show("Loading ad for +100 coins...");
        }

        private void RefreshUI()
        {
            if (_freeCoinsText != null) _freeCoinsText.text = "+25 Coins";
            if (_adCoinsText   != null) _adCoinsText.text   = "+100 Coins";

            int streak = UnityEngine.PlayerPrefs.GetInt("daily_streak_count", 0);
            if (_streakText != null) _streakText.text = $"Day {streak} Streak 🔥";

            for (int i = 0; i < _streakDots.Length; i++)
                if (_streakDots[i] != null)
                    _streakDots[i].color = i < streak ? DS.Gold : DS.WithAlpha(DS.Gold, 0.25f);

            string today   = System.DateTime.UtcNow.ToString("yyyy-MM-dd");
            bool   claimed = UnityEngine.PlayerPrefs.GetString("daily_free_claimed_date", "") == today;
            if (_claimFreeButton != null) _claimFreeButton.interactable = !claimed;
        }
    }
}
