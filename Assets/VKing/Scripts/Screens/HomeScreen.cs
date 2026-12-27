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

        private bool _listenersBound;

        protected override void OnScreenShow()
        {
            BindListeners();
            RefreshHeader();
            RefreshNotifications();
        }

        private void BindListeners()
        {
            if (_listenersBound) return;
            _listenersBound = true;

            if (_carousel != null)
                _carousel.OnModeLaunched += HandleModeLaunched;

            _rewardsButton?.onClick.AddListener(OnRewardsPressed);
            _leaderboardButton?.onClick.AddListener(OnLeaderboardPressed);
            _shopButton?.onClick.AddListener(OnShopPressed);
            _settingsButton?.onClick.AddListener(OnSettingsPressed);

            _avatarButton?.onClick.AddListener(OnProfilePressed);
            _addCoinsButton?.onClick.AddListener(OnAddCoinsPressed);
            _notificationsButton?.onClick.AddListener(OnNotificationsPressed);
        }

        private void OnDestroy()
        {
            if (_carousel != null)
                _carousel.OnModeLaunched -= HandleModeLaunched;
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
                playerName = PlayerPrefs.GetString("auth_display_name", "Vignesh");

            int level = PlayerPrefs.GetInt("player_level", 12);
            if (level < 1) level = 12;

            // Read live CoinWallet balance if stored, fallback to 12,540 initial display
            int coins = PlayerPrefs.HasKey("coin_wallet_balance")
                ? PlayerPrefs.GetInt("coin_wallet_balance", 12540)
                : 12540;

            if (_usernameText != null) _usernameText.text = playerName;
            if (_levelText != null)    _levelText.text    = $"Level {level}";
            if (_coinsText != null)    _coinsText.text    = $"{coins:N0}";
        }

        private void RefreshNotifications()
        {
            int unread = PlayerPrefs.GetInt("unread_notifications_count", 1);
            if (_notificationBadge != null)
                _notificationBadge.SetActive(unread > 0);
            if (_notificationCountText != null)
                _notificationCountText.text = unread > 9 ? "9+" : unread.ToString();
        }
    }
}
