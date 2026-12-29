using TMPro;
using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 13 — Player Profile (neutral local defaults until Stage 5 sync).</summary>
    public class PlayerProfileScreen : UIScreen
    {
        [SerializeField] private TextMeshProUGUI _usernameText;
        [SerializeField] private TextMeshProUGUI _levelText;
        [SerializeField] private TextMeshProUGUI _ratingText;
        [SerializeField] private TextMeshProUGUI _winsText;
        [SerializeField] private TextMeshProUGUI _lossesText;
        [SerializeField] private TextMeshProUGUI _drawsText;

        protected override void OnScreenShow() => RefreshProfile();

        private void RefreshProfile()
        {
            string name = PlayerPrefs.GetString("player_display_name", "");
            if (string.IsNullOrEmpty(name))
                name = PlayerPrefs.GetString("auth_display_name", "Player");

            int level = Mathf.Max(1, PlayerPrefs.GetInt("player_level", 1));
            int rating = PlayerPrefs.GetInt("player_rating", 1200);

            if (_usernameText != null) _usernameText.text = name;
            if (_levelText    != null) _levelText.text    = $"Level {level}";
            if (_ratingText   != null) _ratingText.text   = rating.ToString();
            if (_winsText     != null) _winsText.text     = PlayerPrefs.GetInt("player_wins", 0).ToString();
            if (_lossesText   != null) _lossesText.text   = PlayerPrefs.GetInt("player_losses", 0).ToString();
            if (_drawsText    != null) _drawsText.text    = PlayerPrefs.GetInt("player_draws", 0).ToString();
        }

        public void OnEditProfilePressed()  => ToastNotification.Show("Profile editing requires Stage 5 backend integration.");
        public void OnAchievementsPressed() => ScreenNavigator.Instance?.Show(ScreenIds.Achievements);
        public void OnGameHistoryPressed()  => ScreenNavigator.Instance?.Show(ScreenIds.GameHistory);
    }
}
