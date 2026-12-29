using TMPro;
using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 14 — Friends and Invite (null-safe; backend deferred to Stage 5).</summary>
    public class FriendsScreen : UIScreen
    {
        [SerializeField] private TMP_InputField _searchField;
        [SerializeField] private Transform      _friendsListParent;
        [SerializeField] private Transform      _requestsListParent;
        [SerializeField] private GameObject     _friendItemPrefab;
        [SerializeField] private GameObject     _emptyState;

        protected override void OnScreenShow() => PopulateLists();

        private void PopulateLists()
        {
            ClearChildren(_friendsListParent);
            ClearChildren(_requestsListParent);
            if (_emptyState != null) _emptyState.SetActive(true);
        }

        public void OnAddFriendPressed()
        {
            string query = _searchField != null ? _searchField.text : "";
            if (string.IsNullOrWhiteSpace(query))
            {
                ToastNotification.Show("Enter a username.");
                return;
            }
            ToastNotification.Show("Friends service is not connected yet (Stage 5).");
        }

        public void OnChallengePressed(string friendId)
            => ToastNotification.Show("Friend challenges require Stage 5 backend integration.");
    }
}
