using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VKing.UI.Screens
{
    /// <summary>Screen 20 — Settings (binds Toggles/Dropdowns cleanly with full unsubscribe).</summary>
    public class SettingsScreen : UIScreen
    {
        [SerializeField] private Toggle       _soundToggle;
        [SerializeField] private Toggle       _vibrationToggle;
        [SerializeField] private Toggle       _notificationsToggle;
        [SerializeField] private TMP_Dropdown _graphicsDropdown;
        [SerializeField] private TMP_Dropdown _languageDropdown;

        protected override void BindListeners()
        {
            if (_soundToggle != null) { _soundToggle.onValueChanged.RemoveListener(OnSoundToggled); _soundToggle.onValueChanged.AddListener(OnSoundToggled); }
            if (_vibrationToggle != null) { _vibrationToggle.onValueChanged.RemoveListener(OnVibrationToggled); _vibrationToggle.onValueChanged.AddListener(OnVibrationToggled); }
            if (_notificationsToggle != null) { _notificationsToggle.onValueChanged.RemoveListener(OnNotificationsToggled); _notificationsToggle.onValueChanged.AddListener(OnNotificationsToggled); }
            if (_graphicsDropdown != null) { _graphicsDropdown.onValueChanged.RemoveListener(OnGraphicsChanged); _graphicsDropdown.onValueChanged.AddListener(OnGraphicsChanged); }
            if (_languageDropdown != null) { _languageDropdown.onValueChanged.RemoveListener(OnLanguageChanged); _languageDropdown.onValueChanged.AddListener(OnLanguageChanged); }
        }

        protected override void UnbindListeners()
        {
            if (_soundToggle != null) _soundToggle.onValueChanged.RemoveListener(OnSoundToggled);
            if (_vibrationToggle != null) _vibrationToggle.onValueChanged.RemoveListener(OnVibrationToggled);
            if (_notificationsToggle != null) _notificationsToggle.onValueChanged.RemoveListener(OnNotificationsToggled);
            if (_graphicsDropdown != null) _graphicsDropdown.onValueChanged.RemoveListener(OnGraphicsChanged);
            if (_languageDropdown != null) _languageDropdown.onValueChanged.RemoveListener(OnLanguageChanged);
        }

        protected override void OnScreenShow() => LoadPreferences();

        private void LoadPreferences()
        {
            if (_soundToggle         != null) _soundToggle.SetIsOnWithoutNotify(PlayerPrefs.GetInt("pref_sound", 1) == 1);
            if (_vibrationToggle     != null) _vibrationToggle.SetIsOnWithoutNotify(PlayerPrefs.GetInt("pref_vibration", 1) == 1);
            if (_notificationsToggle != null) _notificationsToggle.SetIsOnWithoutNotify(PlayerPrefs.GetInt("pref_notifications", 1) == 1);
            if (_graphicsDropdown    != null) _graphicsDropdown.SetValueWithoutNotify(PlayerPrefs.GetInt("pref_graphics", 1));
            if (_languageDropdown    != null) _languageDropdown.SetValueWithoutNotify(PlayerPrefs.GetInt("pref_language", 0));
        }

        public void OnSoundToggled(bool on)         { PlayerPrefs.SetInt("pref_sound", on ? 1 : 0); PlayerPrefs.Save(); }
        public void OnVibrationToggled(bool on)     { PlayerPrefs.SetInt("pref_vibration", on ? 1 : 0); PlayerPrefs.Save(); }
        public void OnNotificationsToggled(bool on) { PlayerPrefs.SetInt("pref_notifications", on ? 1 : 0); PlayerPrefs.Save(); }
        public void OnGraphicsChanged(int idx)      { PlayerPrefs.SetInt("pref_graphics", idx); PlayerPrefs.Save(); }
        public void OnLanguageChanged(int idx)      { PlayerPrefs.SetInt("pref_language", idx); PlayerPrefs.Save(); }

        public void OnDeleteAccountPressed() => ScreenNavigator.Instance?.Show(ScreenIds.DeleteAccount);
        public void OnPrivacyPolicyPressed() => ScreenNavigator.Instance?.Show(ScreenIds.PrivacyPolicy);
        public void OnSupportPressed()       => ScreenNavigator.Instance?.Show(ScreenIds.Support);

        public void OnSavePressed()
        {
            PlayerPrefs.Save();
            ToastNotification.Show("Settings saved.");
        }
    }
}
