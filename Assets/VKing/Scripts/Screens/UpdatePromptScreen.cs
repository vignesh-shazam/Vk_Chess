using TMPro;
using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 28 — Update Available prompt (routes dismissal via ScreenNavigator).</summary>
    public class UpdatePromptScreen : UIScreen
    {
        [SerializeField] private TextMeshProUGUI _versionText;
        [SerializeField] private TextMeshProUGUI _changelogText;

        public void Configure(string newVersion, string changelog)
        {
            if (_versionText   != null) _versionText.text   = $"Version {newVersion} is available";
            if (_changelogText != null) _changelogText.text = changelog ?? string.Empty;
        }

        public void OnUpdateNowPressed()
        {
            string pkg = Application.identifier;
            if (!string.IsNullOrEmpty(pkg))
                Application.OpenURL($"https://play.google.com/store/apps/details?id={pkg}");
        }

        public void OnLaterPressed() => NavigateBack();
    }
}
