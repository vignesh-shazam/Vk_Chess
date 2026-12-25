using TMPro;
using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 21 — Achievements list.</summary>
    public class AchievementsScreen : UIScreen
    {
        [SerializeField] private TextMeshProUGUI _unlockedCountText;
        [SerializeField] private Transform       _listParent;
        [SerializeField] private GameObject      _achievementItemPrefab;

        protected override void OnScreenShow() => PopulateList();

        private void PopulateList()
        {
            foreach (Transform child in _listParent) Destroy(child.gameObject);

            // Placeholder entries — real data from AchievementService
            if (_unlockedCountText != null) _unlockedCountText.text = "0 / 36 Unlocked";
            for (int i = 0; i < 4; i++)
                if (_achievementItemPrefab != null)
                    Instantiate(_achievementItemPrefab, _listParent);
        }
    }
}
