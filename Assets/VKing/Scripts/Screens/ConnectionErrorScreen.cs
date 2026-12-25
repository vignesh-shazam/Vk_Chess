using TMPro;
using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 27 — Connection Error overlay.</summary>
    public class ConnectionErrorScreen : UIScreen
    {
        [SerializeField] private TextMeshProUGUI _errorText;

        public void Configure(string message)
        {
            if (_errorText != null) _errorText.text = message;
        }

        public void OnRetryPressed()
        {
            Hide();
            // Real: re-attempt connection via NetworkManager/MatchService
            ToastNotification.Show("Reconnecting...");
        }

        public void OnExitPressed() => ScreenNavigator.Instance?.GoToRoot(ScreenIds.Home);
    }
}
