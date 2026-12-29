using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 15 — Leaderboard (Global, Regional, and Friends tabs; null-safe).</summary>
    public class LeaderboardScreen : UIScreen
    {
        public enum Tab { Global, Regional, Friends }

        [SerializeField] private Transform  _listParent;
        [SerializeField] private GameObject _leaderboardRowPrefab;
        [SerializeField] private GameObject _emptyState;

        private Tab _activeTab = Tab.Global;

        public Tab ActiveTab => _activeTab;

        protected override void OnScreenShow() => LoadLeaderboard();

        public void OnGlobalTabPressed()   { _activeTab = Tab.Global;   LoadLeaderboard(); }
        public void OnRegionalTabPressed() { _activeTab = Tab.Regional; LoadLeaderboard(); }
        public void OnFriendsTabPressed()  { _activeTab = Tab.Friends;  LoadLeaderboard(); }

        private void LoadLeaderboard()
        {
            ClearChildren(_listParent);
            if (_emptyState != null) _emptyState.SetActive(true);
        }
    }
}
