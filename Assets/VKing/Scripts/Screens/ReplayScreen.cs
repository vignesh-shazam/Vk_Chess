using TMPro;
using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 11 — Game Replay viewer.</summary>
    public class ReplayScreen : UIScreen
    {
        [SerializeField] private TextMeshProUGUI _moveCounterText;
        [SerializeField] private TextMeshProUGUI _currentMoveText;

        private int _currentMoveIndex;
        private int _totalMoves = 24;  // placeholder

        protected override void OnScreenShow()
        {
            _currentMoveIndex = 0;
            RefreshDisplay();
        }

        public void OnPreviousMovePressed()
        {
            if (_currentMoveIndex > 0) _currentMoveIndex--;
            RefreshDisplay();
        }

        public void OnNextMovePressed()
        {
            if (_currentMoveIndex < _totalMoves - 1) _currentMoveIndex++;
            RefreshDisplay();
        }

        public void OnGoToStartPressed() { _currentMoveIndex = 0; RefreshDisplay(); }
        public void OnGoToEndPressed()   { _currentMoveIndex = _totalMoves - 1; RefreshDisplay(); }

        private void RefreshDisplay()
        {
            if (_moveCounterText != null)
                _moveCounterText.text = $"{_currentMoveIndex + 1} / {_totalMoves}";
        }
    }
}
