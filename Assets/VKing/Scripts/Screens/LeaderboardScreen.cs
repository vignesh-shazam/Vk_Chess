using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 15 — Leaderboard (Global and Regional tabs).</summary>
    public class LeaderboardScreen : UIScreen
    {
        public enum Tab { Global, Regional }

        [SerializeField] private Transform _listParent;
        [SerializeField] private GameObject _leaderboardRowPrefab;

        private Tab _activeTab = Tab.Global;

        protected override void OnScreenShow() => LoadLeaderboard();

        public void OnGlobalTabPressed()   { _activeTab = Tab.Global;   LoadLeaderboard(); }
        public void OnRegionalTabPressed() { _activeTab = Tab.Regional; LoadLeaderboard(); }

        private void LoadLeaderboard()
        {
            // Placeholder — real data from CompetitiveService
            foreach (Transform child in _listParent) Destroy(child.gameObject);
            for (int i = 0; i < 5; i++)
                if (_leaderboardRowPrefab != null)
                    Instantiate(_leaderboardRowPrefab, _listParent);
        }
    }
}
