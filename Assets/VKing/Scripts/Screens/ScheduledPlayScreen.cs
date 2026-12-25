using TMPro;
using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 22 — Scheduled Match setup.</summary>
    public class ScheduledPlayScreen : UIScreen
    {
        [SerializeField] private TextMeshProUGUI _selectedDateText;
        [SerializeField] private TextMeshProUGUI _selectedTimeText;
        [SerializeField] private TMP_Dropdown    _modeDropdown;

        private System.DateTime _scheduledTime = System.DateTime.UtcNow.AddHours(1);

        protected override void OnScreenShow() => RefreshDisplay();

        public void OnSchedulePressed()
        {
            // Real: ScheduleService.CreateInvite(...)
            ToastNotification.Show("Match scheduled! Opponent will be notified.");
            ScreenNavigator.Instance?.Back();
        }

        private void RefreshDisplay()
        {
            if (_selectedDateText != null) _selectedDateText.text = _scheduledTime.ToString("ddd, MMM d");
            if (_selectedTimeText != null) _selectedTimeText.text = _scheduledTime.ToString("hh:mm tt");
        }
    }
}
