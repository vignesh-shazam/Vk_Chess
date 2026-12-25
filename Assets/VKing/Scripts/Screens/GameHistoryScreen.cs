using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 12 — Game History list.</summary>
    public class GameHistoryScreen : UIScreen
    {
        [SerializeField] private Transform _listParent;
        [SerializeField] private GameObject _historyItemPrefab;

        protected override void OnScreenShow() => PopulateList();

        private void PopulateList()
        {
            // Placeholder: clear and show 3 dummy entries
            foreach (Transform child in _listParent)
                Destroy(child.gameObject);

            // Real data comes from Supabase match_records table
            for (int i = 0; i < 3; i++)
                if (_historyItemPrefab != null)
                    Instantiate(_historyItemPrefab, _listParent);
        }

        public void OnViewReplayPressed(int matchIndex)
            => ScreenNavigator.Instance?.Show(ScreenIds.Replay);
    }
}
