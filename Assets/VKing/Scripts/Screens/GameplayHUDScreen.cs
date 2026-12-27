using TMPro;
using UnityEngine;
using ChessRealms.Core;
using ChessRealms.Chess;

namespace VKing.UI.Screens
{
    /// <summary>Screen 29 — In-game HUD (clocks, captured pieces, move history, hint).</summary>
    public class GameplayHUDScreen : UIScreen
    {
        [Header("Clocks")]
        [SerializeField] private TextMeshProUGUI _playerClockText;
        [SerializeField] private TextMeshProUGUI _opponentClockText;

        [Header("Player Info")]
        [SerializeField] private TextMeshProUGUI _playerNameText;
        [SerializeField] private TextMeshProUGUI _opponentNameText;
        [SerializeField] private TextMeshProUGUI _playerRatingText;
        [SerializeField] private TextMeshProUGUI _opponentRatingText;

        private float _playerTime    = 300f;
        private float _opponentTime  = 300f;
        private bool  _playersTurn   = true;
        private int   _lastDisplayedPlayerSec   = -1;
        private int   _lastDisplayedOpponentSec = -1;

        protected override void OnEnable()
        {
            EventBus.Subscribe<PieceMoveEvent>(OnPieceMoved);
            EventBus.Subscribe<GameEndedEvent>(OnGameEnded);
        }

        protected override void OnDisable()
        {
            EventBus.Unsubscribe<PieceMoveEvent>(OnPieceMoved);
            EventBus.Unsubscribe<GameEndedEvent>(OnGameEnded);
        }

        private void Update()
        {
            if (!IsVisible) return;
            float dt = Time.deltaTime;
            if (_playersTurn) _playerTime   = Mathf.Max(0, _playerTime   - dt);
            else              _opponentTime = Mathf.Max(0, _opponentTime - dt);
            RefreshClocks();
        }

        // ── Button handlers ──────────────────────────────────────────────────

        public void OnUndoPressed()
        {
            EventBus.Publish(new SquareDeselectedEvent());
            ToastNotification.Show("Undo — not available in online play.");
        }

        public void OnResignPressed()      => ScreenNavigator.Instance?.ShowModal(ScreenIds.ConfirmModal);
        public void OnPausePressed()       => ScreenNavigator.Instance?.Show(ScreenIds.PauseMenu);
        public void OnHintPressed()        => ToastNotification.Show("💡 Hint: requires Stockfish.");

        // ── Event handlers ───────────────────────────────────────────────────

        private void OnPieceMoved(PieceMoveEvent _) => _playersTurn = !_playersTurn;

        private void OnGameEnded(GameEndedEvent _)
            => ScreenNavigator.Instance?.Show(ScreenIds.GameResult);

        private void RefreshClocks()
        {
            int pSec = Mathf.FloorToInt(_playerTime);
            if (_playerClockText != null && pSec != _lastDisplayedPlayerSec)
            {
                _lastDisplayedPlayerSec = pSec;
                _playerClockText.text = FormatTime(_playerTime);
            }

            int oSec = Mathf.FloorToInt(_opponentTime);
            if (_opponentClockText != null && oSec != _lastDisplayedOpponentSec)
            {
                _lastDisplayedOpponentSec = oSec;
                _opponentClockText.text = FormatTime(_opponentTime);
            }
        }

        private static string FormatTime(float seconds)
        {
            int m = (int)(seconds / 60), s = (int)(seconds % 60);
            return $"{m:00}:{s:00}";
        }
    }
}
