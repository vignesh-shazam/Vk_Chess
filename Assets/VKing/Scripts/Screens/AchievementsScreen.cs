using TMPro;
using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 21 — Achievements list (null-safe until Stage 5 backend sync).</summary>
    public class AchievementsScreen : UIScreen
    {
        [SerializeField] private TextMeshProUGUI _unlockedCountText;
        [SerializeField] private Transform       _listParent;
        [SerializeField] private GameObject      _achievementItemPrefab;
        [SerializeField] private GameObject      _emptyState;

        protected override void OnScreenShow() => PopulateList();

        private void PopulateList()
        {
            ClearChildren(_listParent);
            if (_unlockedCountText != null) _unlockedCountText.text = "0 / 36 Unlocked";
            if (_emptyState != null) _emptyState.SetActive(true);
        }
    }
}
