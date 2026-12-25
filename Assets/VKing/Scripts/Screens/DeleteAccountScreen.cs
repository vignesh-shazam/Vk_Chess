using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 26 — Delete Account confirmation.</summary>
    public class DeleteAccountScreen : UIScreen
    {
        [SerializeField] private UnityEngine.UI.Toggle _confirmToggle;

        public void OnRequestDeletionPressed()
        {
            if (_confirmToggle != null && !_confirmToggle.isOn)
            {
                ToastNotification.Show("Please check the confirmation box.");
                return;
            }

            // Real: AuthService.DeleteAccountAsync()
            ToastNotification.Show("Account deletion requested. Please allow up to 30 days.");
            ScreenNavigator.Instance?.GoToRoot(ScreenIds.Home);
        }

        public void OnCancelPressed() => ScreenNavigator.Instance?.Back();
    }
}
