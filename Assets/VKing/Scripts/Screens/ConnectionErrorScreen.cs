using TMPro;
using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 27 — Connection Error overlay (routes dismissal via ScreenNavigator).</summary>
    public class ConnectionErrorScreen : UIScreen
    {
        [SerializeField] private TextMeshProUGUI _errorText;

        public void Configure(string message)
        {
            if (_errorText != null) _errorText.text = message ?? string.Empty;
        }

        public void OnRetryPressed()
        {
            ToastNotification.Show("Reconnection requires backend service (Stage 5).");
            NavigateBack();
        }

        public void OnExitPressed() => ScreenNavigator.Instance?.GoToRoot(ScreenIds.Home);
    }
}
