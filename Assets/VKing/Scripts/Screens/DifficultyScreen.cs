using TMPro;
using UnityEngine;
using ChessRealms.AI;
using ChessRealms.Core;

namespace VKing.UI.Screens
{
    /// <summary>Screen 07 — Choose AI Difficulty.</summary>
    public class DifficultyScreen : UIScreen
    {
        [SerializeField] private TextMeshProUGUI _selectedLabel;
        [SerializeField] private TextMeshProUGUI _depthLabel;

        private AIDifficulty _selected = AIDifficulty.Medium;

        public AIDifficulty SelectedDifficulty => _selected;

        protected override void OnScreenShow()
        {
            int saved = PlayerPrefs.GetInt("selected_difficulty", (int)AIDifficulty.Medium);
            _selected = (AIDifficulty)Mathf.Clamp(saved, (int)AIDifficulty.Beginner, (int)AIDifficulty.Master);
            Refresh();
        }

        public void OnSelectDifficulty(int difficultyIndex)
        {
            _selected = (AIDifficulty)Mathf.Clamp(difficultyIndex, (int)AIDifficulty.Beginner, (int)AIDifficulty.Master);
            Refresh();
        }

        public void OnStartGame()
        {
            PlayerPrefs.SetInt("selected_difficulty", (int)_selected);
            PlayerPrefs.Save();
            if (SceneController.Instance != null)
                SceneController.Instance.LoadScene(SceneName.GameplayOffline);
            else
                ScreenNavigator.Instance?.Show(ScreenIds.GameplayHUD);
        }

        private void Refresh()
        {
            if (_selectedLabel != null)
                _selectedLabel.text = AIDifficultyConfig.GetDisplayName(_selected);
            if (_depthLabel != null)
                _depthLabel.text = $"Depth {AIDifficultyConfig.GetDepth(_selected)}";
        }
    }
}
