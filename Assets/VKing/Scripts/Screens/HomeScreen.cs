using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ChessRealms.Core;
using VKing.UI.Components;

namespace VKing.UI.Screens
{
    /// <summary>
    /// Screen 05 — Home Dashboard.
    /// Connects Top Player Header, Infinite Looping Game Mode Carousel,
    /// 4 Quick Access Buttons, and Footer to existing game controllers.
    /// </summary>
    public class HomeScreen : UIScreen
    {
        [Header("Top Player Header")]
        [SerializeField] private TextMeshProUGUI _usernameText;
        [SerializeField] private TextMeshProUGUI _levelText;
        [SerializeField] private TextMeshProUGUI _coinsText;
        [SerializeField] private GameObject      _notificationBadge;
        [SerializeField] private TextMeshProUGUI _notificationCountText;

        [Header("Game Mode Carousel")]
        [SerializeField] private HomeModeCarousel _carousel;

        [Header("Quick Access Buttons")]
        [SerializeField] private Button _rewardsButton;
        [SerializeField] private Button _leaderboardButton;
        [SerializeField] private Button _shopButton;
        [SerializeField] private Button _settingsButton;

        [Header("Header Buttons")]
        [SerializeField] private Button _avatarButton;
        [SerializeField] private Button _addCoinsButton;
        [SerializeField] private Button _notificationsButton;

        protected override void OnScreenShow()
        {
            RefreshHeader();
            RefreshNotifications();
        }

        protected override void BindListeners()
        {
            if (_carousel != null)
            {
                _carousel.OnModeLaunched -= HandleModeLaunched;
                _carousel.OnModeLaunched += HandleModeLaunched;
            }

            BindBtn(_rewardsButton,       OnRewardsPressed);
            BindBtn(_leaderboardButton,   OnLeaderboardPressed);
            BindBtn(_shopButton,          OnShopPressed);
            BindBtn(_settingsButton,      OnSettingsPressed);
            BindBtn(_avatarButton,        OnProfilePressed);
            BindBtn(_addCoinsButton,      OnAddCoinsPressed);
            BindBtn(_notificationsButton, OnNotificationsPressed);
        }

        protected override void UnbindListeners()
        {
            if (_carousel != null)
                _carousel.OnModeLaunched -= HandleModeLaunched;

            UnbindBtn(_rewardsButton,       OnRewardsPressed);
            UnbindBtn(_leaderboardButton,   OnLeaderboardPressed);
            UnbindBtn(_shopButton,          OnShopPressed);
            UnbindBtn(_settingsButton,      OnSettingsPressed);
            UnbindBtn(_avatarButton,        OnProfilePressed);
            UnbindBtn(_addCoinsButton,      OnAddCoinsPressed);
            UnbindBtn(_notificationsButton, OnNotificationsPressed);
        }

        private static void BindBtn(Button b, UnityEngine.Events.UnityAction a)
        {
            if (b == null) return;
            b.onClick.RemoveListener(a);
            b.onClick.AddListener(a);
        }

        private static void UnbindBtn(Button b, UnityEngine.Events.UnityAction a)
        {
            if (b != null) b.onClick.RemoveListener(a);
        }

        // ── Carousel Mode Routing ────────────────────────────────────────────

        private void HandleModeLaunched(string modeId)
        {
            switch (modeId)
            {
                case "online":
                    ScreenNavigator.Instance?.Show(ScreenIds.Matchmaking);
                    break;
                case "offline":
                    if (SceneController.Instance != null)
                        SceneController.Instance.LoadScene(SceneName.GameplayOffline);
                    else
                        ScreenNavigator.Instance?.Show(ScreenIds.Difficulty);
                    break;
                case "friends":
                    ScreenNavigator.Instance?.Show(ScreenIds.Friends);
                    break;
                case "ai_bot":
                    ScreenNavigator.Instance?.Show(ScreenIds.Difficulty);
                    break;
                case "3d_chess":
                    if (SceneController.Instance != null)
                        SceneController.Instance.LoadScene(SceneName.BoardPreview);
                    else
                        ScreenNavigator.Instance?.Show(ScreenIds.BoardShop);
                    break;
                default:
                    ScreenNavigator.Instance?.Show(ScreenIds.PlayModes);
                    break;
            }
        }

        // ── Quick Access & Header Button Handlers ────────────────────────────

        public void OnRewardsPressed()       => ScreenNavigator.Instance?.Show(ScreenIds.DailyRewards);
        public void OnLeaderboardPressed()   => ScreenNavigator.Instance?.Show(ScreenIds.Leaderboard);
        public void OnShopPressed()          => ScreenNavigator.Instance?.Show(ScreenIds.BoardShop);
        public void OnSettingsPressed()      => ScreenNavigator.Instance?.Show(ScreenIds.Settings);
        public void OnProfilePressed()       => ScreenNavigator.Instance?.Show(ScreenIds.Profile);
        public void OnAddCoinsPressed()      => ScreenNavigator.Instance?.Show(ScreenIds.CoinsRewards);
        public void OnNotificationsPressed() => ScreenNavigator.Instance?.Show(ScreenIds.Notifications);

        // ── Live Data Binding ────────────────────────────────────────────────

        private void RefreshHeader()
        {
            string playerName = PlayerPrefs.GetString("player_display_name", "");
            if (string.IsNullOrEmpty(playerName))
                playerName = PlayerPrefs.GetString("auth_display_name", "Player");

            int level = PlayerPrefs.GetInt("player_level", 1);
            if (level < 1) level = 1;

            int coins = PlayerPrefs.GetInt("coin_wallet_balance", 0);

            if (_usernameText != null) _usernameText.text = playerName;
            if (_levelText != null)    _levelText.text    = $"Level {level}";
            if (_coinsText != null)    _coinsText.text    = $"{coins:N0}";
        }

        private void RefreshNotifications()
        {
            int unread = PlayerPrefs.GetInt("unread_notifications_count", 0);
            if (_notificationBadge != null)
                _notificationBadge.SetActive(unread > 0);
            if (_notificationCountText != null)
                _notificationCountText.text = unread > 9 ? "9+" : unread.ToString();
        }
    }
}
