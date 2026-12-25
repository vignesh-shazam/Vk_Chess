using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 23 — Notifications inbox.</summary>
    public class NotificationsScreen : UIScreen
    {
        [SerializeField] private Transform  _listParent;
        [SerializeField] private GameObject _notifItemPrefab;
        [SerializeField] private GameObject _emptyState;

        protected override void OnScreenShow() => PopulateList();

        private void PopulateList()
        {
            foreach (Transform child in _listParent) Destroy(child.gameObject);
            // Placeholder — real data from NotificationService
            bool hasNotifications = false;
            if (_emptyState != null) _emptyState.SetActive(!hasNotifications);
        }

        public void OnClearAllPressed()
        {
            foreach (Transform child in _listParent) Destroy(child.gameObject);
            if (_emptyState != null) _emptyState.SetActive(true);
        }
    }
}
