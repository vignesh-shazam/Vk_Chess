using TMPro;
using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 20 — Settings (Sound, Vibration, Graphics, Language, Notifications).</summary>
    public class SettingsScreen : UIScreen
    {
        [SerializeField] private UnityEngine.UI.Toggle _soundToggle;
        [SerializeField] private UnityEngine.UI.Toggle _vibrationToggle;
        [SerializeField] private UnityEngine.UI.Toggle _notificationsToggle;
        [SerializeField] private TMP_Dropdown          _graphicsDropdown;
        [SerializeField] private TMP_Dropdown          _languageDropdown;

        protected override void OnScreenShow() => LoadPreferences();

        private void LoadPreferences()
        {
            if (_soundToggle         != null) _soundToggle.isOn         = PlayerPrefs.GetInt("pref_sound", 1) == 1;
            if (_vibrationToggle     != null) _vibrationToggle.isOn     = PlayerPrefs.GetInt("pref_vibration", 1) == 1;
            if (_notificationsToggle != null) _notificationsToggle.isOn = PlayerPrefs.GetInt("pref_notifications", 1) == 1;
            if (_graphicsDropdown    != null) _graphicsDropdown.value   = PlayerPrefs.GetInt("pref_graphics", 1);
        }

        public void OnSoundToggled(bool on)        { PlayerPrefs.SetInt("pref_sound", on ? 1 : 0); }
        public void OnVibrationToggled(bool on)    { PlayerPrefs.SetInt("pref_vibration", on ? 1 : 0); }
        public void OnNotificationsToggled(bool on){ PlayerPrefs.SetInt("pref_notifications", on ? 1 : 0); }
        public void OnGraphicsChanged(int idx)     { PlayerPrefs.SetInt("pref_graphics", idx); }

        public void OnDeleteAccountPressed()       => ScreenNavigator.Instance?.Show(ScreenIds.DeleteAccount);
        public void OnPrivacyPolicyPressed()       => ScreenNavigator.Instance?.Show(ScreenIds.PrivacyPolicy);
        public void OnSupportPressed()             => ScreenNavigator.Instance?.Show(ScreenIds.Support);

        public void OnSavePressed()
        {
            PlayerPrefs.Save();
            ToastNotification.Show("Settings saved.");
        }
    }
}
