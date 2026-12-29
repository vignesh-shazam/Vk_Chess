using UnityEngine;
using UnityEngine.UI;

namespace VKing.UI.Screens
{
    /// <summary>Screen 26 — Delete Account confirmation (honest Stage 5 unavailable notice).</summary>
    public class DeleteAccountScreen : UIScreen
    {
        [SerializeField] private Toggle _confirmToggle;

        public void OnRequestDeletionPressed()
        {
            if (_confirmToggle != null && !_confirmToggle.isOn)
            {
                ToastNotification.Show("Please check the confirmation box.");
                return;
            }

            ToastNotification.Show("Account deletion requires Stage 5 Auth/backend integration.");
        }

        public void OnCancelPressed() => NavigateBack();
    }
}
