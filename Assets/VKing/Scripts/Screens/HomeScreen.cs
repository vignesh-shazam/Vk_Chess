using TMPro;
using UnityEngine;
using ChessRealms.Core;

namespace VKing.UI.Screens
{
    /// <summary>Screen 05 — Home Dashboard. Central hub of the game.</summary>
    public class HomeScreen : UIScreen
    {
        [Header("Header")]
        [SerializeField] private TextMeshProUGUI _usernameText;
        [SerializeField] private TextMeshProUGUI _levelText;
        [SerializeField] private TextMeshProUGUI _coinsText;

        [Header("Daily Reward Banner")]
        [SerializeField] private GameObject _dailyRewardBanner;

        protected override void OnScreenShow()
        {
            RefreshHeader();
            CheckDailyReward();
        }

        // ── Button handlers (called by UI buttons) ───────────────────────────

        public void OnPlayChessPressed()      => ScreenNavigator.Instance?.Show(ScreenIds.PlayModes);
        public void OnFriendsPressed()        => ScreenNavigator.Instance?.Show(ScreenIds.Friends);
        public void OnRewardsPressed()        => ScreenNavigator.Instance?.Show(ScreenIds.DailyRewards);
        public void OnShopPressed()           => ScreenNavigator.Instance?.Show(ScreenIds.BoardShop);
        public void OnLeaderboardPressed()    => ScreenNavigator.Instance?.Show(ScreenIds.Leaderboard);
        public void OnProfilePressed()        => ScreenNavigator.Instance?.Show(ScreenIds.Profile);
        public void OnNotificationsPressed()  => ScreenNavigator.Instance?.Show(ScreenIds.Notifications);
        public void OnSettingsPressed()       => ScreenNavigator.Instance?.Show(ScreenIds.Settings);
        public void OnDailyRewardBannerPressed() => ScreenNavigator.Instance?.Show(ScreenIds.DailyRewards);

        // ── Internals ────────────────────────────────────────────────────────

        private void RefreshHeader()
        {
            // Placeholder values — replace with real auth/profile data
            if (_usernameText != null) _usernameText.text = "Player";
            if (_levelText    != null) _levelText.text    = "Level 1";
            if (_coinsText    != null) _coinsText.text    = $"🪙 {UnityEngine.PlayerPrefs.GetInt("coin_wallet_balance", 0):N0}";
        }

        private void CheckDailyReward()
        {
            // Show banner if daily reward not yet claimed today
            string today   = System.DateTime.UtcNow.ToString("yyyy-MM-dd");
            string claimed = UnityEngine.PlayerPrefs.GetString("daily_free_claimed_date", "");
            if (_dailyRewardBanner != null)
                _dailyRewardBanner.SetActive(claimed != today);
        }
    }
}
