using TMPro;
using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 24 — Help and Support / Report Issue (honest unavailable state until Stage 5).</summary>
    public class SupportScreen : UIScreen
    {
        [SerializeField] private TMP_Dropdown    _categoryDropdown;
        [SerializeField] private TMP_InputField  _descriptionField;
        [SerializeField] private TextMeshProUGUI _statusText;

        public void OnSubmitPressed()
        {
            string desc = _descriptionField != null ? _descriptionField.text : "";
            if (string.IsNullOrWhiteSpace(desc))
            {
                ToastNotification.Show("Please describe your issue.");
                return;
            }

            if (_statusText != null)
                _statusText.text = "Support submission is unavailable until backend integration (Stage 5).";
            ToastNotification.Show("Support backend is not connected yet (Stage 5).");
        }
    }
}
