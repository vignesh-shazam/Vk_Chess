using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 25 — Privacy Policy.</summary>
    public class PrivacyPolicyScreen : UIScreen
    {
        public void OnOpenWebPressed()
        {
            Application.OpenURL("https://vking.com/privacy");
        }
    }
}
