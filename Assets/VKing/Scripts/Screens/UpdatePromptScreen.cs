using TMPro;
using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 28 — Update Available prompt.</summary>
    public class UpdatePromptScreen : UIScreen
    {
        [SerializeField] private TextMeshProUGUI _versionText;
        [SerializeField] private TextMeshProUGUI _changelogText;

        public void Configure(string newVersion, string changelog)
        {
            if (_versionText   != null) _versionText.text   = $"Version {newVersion} is available";
            if (_changelogText != null) _changelogText.text = changelog;
        }

        public void OnUpdateNowPressed()
        {
            Application.OpenURL("https://play.google.com/store/apps/details?id=com.vigmate.chess");
        }

        public void OnLaterPressed() => Hide();
    }
}
