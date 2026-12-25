using TMPro;
using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 13 — Player Profile.</summary>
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
            // Placeholder values — replace with real profile data from ProfileService
            if (_usernameText != null) _usernameText.text = "Player";
            if (_levelText    != null) _levelText.text    = "Level 1";
            if (_ratingText   != null) _ratingText.text   = "1200";
            if (_winsText     != null) _winsText.text     = "0";
            if (_lossesText   != null) _lossesText.text   = "0";
            if (_drawsText    != null) _drawsText.text    = "0";
        }

        public void OnEditProfilePressed()   => ToastNotification.Show("Edit profile — coming soon.");
        public void OnAchievementsPressed()  => ScreenNavigator.Instance?.Show(ScreenIds.Achievements);
        public void OnGameHistoryPressed()   => ScreenNavigator.Instance?.Show(ScreenIds.GameHistory);
    }
}
