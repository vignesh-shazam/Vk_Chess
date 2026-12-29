using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 12 — Game History list (null-safe until Stage 5 backend sync).</summary>
    public class GameHistoryScreen : UIScreen
    {
        [SerializeField] private Transform  _listParent;
        [SerializeField] private GameObject _historyItemPrefab;
        [SerializeField] private GameObject _emptyState;

        protected override void OnScreenShow() => PopulateList();

        private void PopulateList()
        {
            ClearChildren(_listParent);
            if (_emptyState != null) _emptyState.SetActive(true);
        }

        public void OnViewReplayPressed(int matchIndex)
            => ScreenNavigator.Instance?.Show(ScreenIds.Replay);
    }
}
