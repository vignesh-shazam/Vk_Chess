using TMPro;
using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 24 — Help and Support / Report Issue.</summary>
    public class SupportScreen : UIScreen
    {
        [SerializeField] private TMP_Dropdown    _categoryDropdown;
        [SerializeField] private TMP_InputField  _descriptionField;
        [SerializeField] private TextMeshProUGUI _statusText;

        public void OnSubmitPressed()
        {
            string category = _categoryDropdown != null ? _categoryDropdown.captionText.text : "General";
            string desc     = _descriptionField != null ? _descriptionField.text : "";

            if (string.IsNullOrWhiteSpace(desc)) { ToastNotification.Show("Please describe your issue."); return; }

            // Real: send to support backend / Supabase
            if (_statusText     != null) _statusText.text     = "Ticket submitted! We'll reply within 24h.";
            if (_descriptionField != null) _descriptionField.text = "";
            ToastNotification.Show("Support ticket submitted.");
        }
    }
}
