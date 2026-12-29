using TMPro;
using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 11 — Game Replay viewer (honest empty state when no replay is loaded).</summary>
    public class ReplayScreen : UIScreen
    {
        [SerializeField] private TextMeshProUGUI _moveCounterText;
        [SerializeField] private TextMeshProUGUI _currentMoveText;

        private int _currentMoveIndex;
        private int _totalMoves;

        public void LoadReplayMoveCount(int totalMoves)
        {
            _totalMoves = Mathf.Max(0, totalMoves);
            _currentMoveIndex = 0;
            RefreshDisplay();
        }

        protected override void OnScreenShow()
        {
            _currentMoveIndex = 0;
            RefreshDisplay();
        }

        public void OnPreviousMovePressed()
        {
            if (_totalMoves == 0 || _currentMoveIndex <= 0) return;
            _currentMoveIndex--;
            RefreshDisplay();
        }

        public void OnNextMovePressed()
        {
            if (_totalMoves == 0 || _currentMoveIndex >= _totalMoves - 1) return;
            _currentMoveIndex++;
            RefreshDisplay();
        }

        public void OnGoToStartPressed() { _currentMoveIndex = 0; RefreshDisplay(); }
        public void OnGoToEndPressed()   { _currentMoveIndex = Mathf.Max(0, _totalMoves - 1); RefreshDisplay(); }

        private void RefreshDisplay()
        {
            if (_moveCounterText != null)
                _moveCounterText.text = _totalMoves > 0
                    ? $"{_currentMoveIndex + 1} / {_totalMoves}"
                    : "No replay loaded";
            if (_currentMoveText != null && _totalMoves == 0)
                _currentMoveText.text = "-";
        }
    }
}
