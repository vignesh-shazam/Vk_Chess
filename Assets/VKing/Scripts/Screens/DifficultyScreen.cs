using TMPro;
using UnityEngine;
using ChessRealms.AI;
using ChessRealms.Chess;
using ChessRealms.Core;

namespace VKing.UI.Screens
{
    /// <summary>Screen 07 — Choose AI Difficulty.</summary>
    public class DifficultyScreen : UIScreen
    {
        [SerializeField] private TextMeshProUGUI _selectedLabel;
        [SerializeField] private TextMeshProUGUI _depthLabel;

        private AIDifficulty _selected = AIDifficulty.Beginner;

        public void OnSelectDifficulty(int difficultyIndex)
        {
            _selected = (AIDifficulty)difficultyIndex;
            Refresh();
        }

        public void OnStartGame()
        {
            // Store selection, then load offline gameplay scene
            UnityEngine.PlayerPrefs.SetInt("selected_difficulty", (int)_selected);
            UnityEngine.PlayerPrefs.Save();
            EventBus.Publish(new GameStartedEvent(GameModeType.OfflineVsAI));
            SceneController.Instance?.LoadScene(SceneName.GameplayOffline);
        }

        protected override void OnScreenShow() => Refresh();

        private void Refresh()
        {
            if (_selectedLabel != null)
                _selectedLabel.text = _selected.ToString();
            if (_depthLabel != null)
                _depthLabel.text = $"Depth {AIDifficultyConfig.GetDepth(_selected)}";
        }
    }
}
