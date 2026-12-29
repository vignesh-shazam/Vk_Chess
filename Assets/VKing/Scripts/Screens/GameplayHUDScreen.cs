using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ChessRealms.Chess;
using ChessRealms.Core;
using ChessRealms.GameModes.Offline;

namespace VKing.UI.Screens
{
    /// <summary>Screen 29 — In-game HUD (clocks, status, Pause/Undo/Resign/Hint controls).</summary>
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
        [SerializeField] private TextMeshProUGUI _statusBannerText;

        [Header("Controls")]
        [SerializeField] private Button _pauseButton;
        [SerializeField] private Button _undoButton;
        [SerializeField] private Button _resignButton;
        [SerializeField] private Button _hintButton;

        [Header("Gameplay References (optional auto-resolve)")]
        [SerializeField] private GameStateManager      _gameStateManager;
        [SerializeField] private OfflineGameController _offlineController;

        private float _playerTime   = 300f;
        private float _opponentTime = 300f;
        private bool  _playersTurn  = true;
        private bool  _isPaused;
        private int   _lastDisplayedPlayerSec   = -1;
        private int   _lastDisplayedOpponentSec = -1;

        protected override void OnScreenInitialize()
        {
            if (_gameStateManager == null) _gameStateManager = FindAnyObjectByType<GameStateManager>();
            if (_offlineController == null) _offlineController = FindAnyObjectByType<OfflineGameController>();

            EventBus.Subscribe<PieceMoveEvent>(OnPieceMoved);
            EventBus.Subscribe<CheckEvent>(OnCheck);
            EventBus.Subscribe<CheckmateEvent>(OnCheckmate);
            EventBus.Subscribe<StalemateEvent>(OnStalemate);
            EventBus.Subscribe<GameEndedEvent>(OnGameEnded);
            EventBus.Subscribe<GamePausedEvent>(OnGamePaused);
            EventBus.Subscribe<GameResumedEvent>(OnGameResumed);
        }

        protected override void OnScreenDispose()
        {
            EventBus.Unsubscribe<PieceMoveEvent>(OnPieceMoved);
            EventBus.Unsubscribe<CheckEvent>(OnCheck);
            EventBus.Unsubscribe<CheckmateEvent>(OnCheckmate);
            EventBus.Unsubscribe<StalemateEvent>(OnStalemate);
            EventBus.Unsubscribe<GameEndedEvent>(OnGameEnded);
            EventBus.Unsubscribe<GamePausedEvent>(OnGamePaused);
            EventBus.Unsubscribe<GameResumedEvent>(OnGameResumed);
        }

        protected override void BindListeners()
        {
            BindBtn(_pauseButton,  OnPausePressed);
            BindBtn(_undoButton,   OnUndoPressed);
            BindBtn(_resignButton, OnResignPressed);
            BindBtn(_hintButton,   OnHintPressed);
        }

        protected override void UnbindListeners()
        {
            UnbindBtn(_pauseButton,  OnPausePressed);
            UnbindBtn(_undoButton,   OnUndoPressed);
            UnbindBtn(_resignButton, OnResignPressed);
            UnbindBtn(_hintButton,   OnHintPressed);
        }

        protected override void OnScreenShow()
        {
            RefreshClocks();
        }

        private void Update()
        {
            if (!IsVisible || _isPaused) return;
            if (_gameStateManager != null && !_gameStateManager.IsGameActive) return;

            float dt = Time.deltaTime;
            if (_playersTurn) _playerTime   = Mathf.Max(0f, _playerTime   - dt);
            else              _opponentTime = Mathf.Max(0f, _opponentTime - dt);
            RefreshClocks();
        }

        // ── Button handlers ──────────────────────────────────────────────────

        public void OnUndoPressed()
        {
            if (_offlineController != null && _offlineController.TryUndoLastMove())
            {
                SetStatus("Move undone.");
                return;
            }
            if (_gameStateManager != null && _gameStateManager.TryUndoMove())
            {
                SetStatus("Move undone.");
                return;
            }
            ToastNotification.Show("Undo is only available during active offline games.");
        }

        public void OnResignPressed()
        {
            if (ScreenNavigator.Instance != null &&
                ScreenNavigator.Instance.ShowConfirmModal(
                    "Resign Match",
                    "Are you sure you want to resign this game?",
                    onConfirm: () =>
                    {
                        if (_offlineController != null) _offlineController.Resign();
                        else _gameStateManager?.EndGame(GameResult.Resigned);
                    },
                    confirmLabel: "Resign",
                    cancelLabel: "Keep Playing"))
            {
                return;
            }
            ToastNotification.Show("Confirmation dialog unavailable.");
        }

        public void OnPausePressed() => ScreenNavigator.Instance?.Show(ScreenIds.PauseMenu);

        public void OnHintPressed() => ToastNotification.Show("Hints require Stockfish (Stage 5).");

        // ── Event handlers ───────────────────────────────────────────────────

        private void OnPieceMoved(PieceMoveEvent _)
        {
            _playersTurn = !_playersTurn;
            SetStatus(string.Empty);
        }

        private void OnCheck(CheckEvent evt) => SetStatus($"{evt.PlayerInCheck} is in check!");
        private void OnCheckmate(CheckmateEvent evt) => SetStatus($"Checkmate! {evt.LosingColor} mated.");
        private void OnStalemate(StalemateEvent _) => SetStatus("Stalemate — Draw.");
        private void OnGamePaused(GamePausedEvent _) => _isPaused = true;
        private void OnGameResumed(GameResumedEvent _) => _isPaused = false;

        private void OnGameEnded(GameEndedEvent evt)
        {
            var localColor = _gameStateManager != null ? _gameStateManager.LocalPlayerColor : ChessColor.White;
            int moves = _gameStateManager != null ? _gameStateManager.MoveCount : 0;
            GameResultScreen.SetPendingResult(evt.Result, localColor, moves);
            ScreenNavigator.Instance?.Show(ScreenIds.GameResult);
        }

        private void SetStatus(string msg)
        {
            if (_statusBannerText != null) _statusBannerText.text = msg;
        }

        private void RefreshClocks()
        {
            int pSec = Mathf.CeilToInt(_playerTime);
            if (_playerClockText != null && pSec != _lastDisplayedPlayerSec)
            {
                _lastDisplayedPlayerSec = pSec;
                _playerClockText.text = FormatTime(pSec);
            }

            int oSec = Mathf.CeilToInt(_opponentTime);
            if (_opponentClockText != null && oSec != _lastDisplayedOpponentSec)
            {
                _lastDisplayedOpponentSec = oSec;
                _opponentClockText.text = FormatTime(oSec);
            }
        }

        private static string FormatTime(int totalSeconds)
        {
            int clamped = Mathf.Max(0, totalSeconds);
            return $"{clamped / 60:00}:{clamped % 60:00}";
        }

        private static void BindBtn(Button b, UnityEngine.Events.UnityAction a)
        {
            if (b == null) return;
            b.onClick.RemoveListener(a);
            b.onClick.AddListener(a);
        }

        private static void UnbindBtn(Button b, UnityEngine.Events.UnityAction a)
        {
            if (b != null) b.onClick.RemoveListener(a);
        }
    }
}
