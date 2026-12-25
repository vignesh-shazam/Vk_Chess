using TMPro;
using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 14 — Friends and Invite.</summary>
    public class FriendsScreen : UIScreen
    {
        [SerializeField] private TMP_InputField _searchField;
        [SerializeField] private Transform      _friendsListParent;
        [SerializeField] private Transform      _requestsListParent;
        [SerializeField] private GameObject     _friendItemPrefab;

        protected override void OnScreenShow() => PopulateLists();

        private void PopulateLists()
        {
            // Placeholder — real data from FriendService
        }

        public void OnAddFriendPressed()
        {
            string query = _searchField != null ? _searchField.text : "";
            if (string.IsNullOrWhiteSpace(query)) { ToastNotification.Show("Enter a username."); return; }
            ToastNotification.Show($"Sent friend request to {query}");
            if (_searchField != null) _searchField.text = "";
        }

        public void OnChallengePressed(string friendId)
        {
            ToastNotification.Show("Challenge sent!");
        }
    }
}
