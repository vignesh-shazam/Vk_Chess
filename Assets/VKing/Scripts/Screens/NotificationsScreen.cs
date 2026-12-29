using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 23 — Notifications inbox (null-safe).</summary>
    public class NotificationsScreen : UIScreen
    {
        [SerializeField] private Transform  _listParent;
        [SerializeField] private GameObject _notifItemPrefab;
        [SerializeField] private GameObject _emptyState;

        protected override void OnScreenShow() => PopulateList();

        private void PopulateList()
        {
            ClearChildren(_listParent);
            if (_emptyState != null) _emptyState.SetActive(true);
        }

        public void OnClearAllPressed()
        {
            ClearChildren(_listParent);
            if (_emptyState != null) _emptyState.SetActive(true);
        }
    }
}
