using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.AI;
using ChessRealms.Chess;
using ChessRealms.Chess.Engine;
using ChessRealms.Chess.Notation;
using ChessRealms.Core;
using ChessRealms.Data.Save;
using ChessRealms.Characters;

namespace ChessRealms.GameModes.Offline
{
    /// <summary>
    /// Owns the offline game session lifecycle:
    ///   - Vs AI:          spawns StockfishBridge, wires AITurnController.
    ///   - Pass-and-play:  two human players share one device; no AI.
    ///
    /// Responsibilities:
    ///   - Create ChessEngine and pass it to GameStateManager.
    ///   - Start / resume from save.
    ///   - Pause / resume.
    ///   - Autosave after every move.
    ///   - Clean up Stockfish process on exit.
    ///
    /// Does NOT contain rendering, animation, network or UI logic.
    /// </summary>
    public class OfflineGameController : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Inspector
        // ------------------------------------------------------------------ //
        [Header("Dependencies")]
        [SerializeField] private GameStateManager  _gameStateManager;
        [SerializeField] private PieceSpawner      _pieceSpawner;
        [SerializeField] private AITurnController  _aiTurnController;

        [Header("New game defaults")]
#pragma warning disable 0414  // SerializeField assigned in Inspector, read by Unity
        [SerializeField] private AIDifficulty      _defaultDifficulty = AIDifficulty.Medium;
        [SerializeField] private ChessColor        _playerColor       = ChessColor.White;
#pragma warning restore 0414

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        private ChessEngine     _engine;
        private StockfishBridge _stockfish;
        private IChessAI        _activeAi;
        private GameModeType    _mode;
        private AIDifficulty    _difficulty;
        private bool            _isPaused;
        private bool            _isEnded;

        public bool IsVsAI         => _mode == GameModeType.OfflineVsAI;
        public bool IsPaused       => _isPaused;
        public AIDifficulty Difficulty => _difficulty;

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //

        private void OnEnable()
        {
            EventBus.Subscribe<PieceMoveEvent>(OnPieceMoved);
            EventBus.Subscribe<GameEndedEvent>(OnGameEnded);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PieceMoveEvent>(OnPieceMoved);
            EventBus.Unsubscribe<GameEndedEvent>(OnGameEnded);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && !_isEnded) SaveGame();
        }

        private void OnDestroy()
        {
            _aiTurnController?.CancelPendingMove();
            if (!_isEnded && _engine != null && !_engine.IsGameOver)
                SaveGame();
            DisposeAI();
        }

        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        /// <summary>Start a fresh vs-AI game.</summary>
        public async Task StartVsAI(AIDifficulty difficulty, ChessColor playerColor)
        {
            CancelAndCleanupPrevious();

            _mode        = GameModeType.OfflineVsAI;
            _difficulty  = difficulty;
            _playerColor = playerColor;
            _isPaused    = false;
            _isEnded     = false;

            OfflineSaveManager.Delete(nameof(GameModeType.OfflineVsAI));

            InitEngineSync();
            await InitStockfish(difficulty);
            BeginGame(playerColor);
        }

        /// <summary>Start a fresh pass-and-play game.</summary>
        public void StartPassAndPlay()
        {
            CancelAndCleanupPrevious();

            _mode     = GameModeType.LocalPassAndPlay;
            _isPaused = false;
            _isEnded  = false;
            OfflineSaveManager.Delete(nameof(GameModeType.LocalPassAndPlay));
            InitEngineSync();
            BeginGame(ChessColor.White);
        }

        /// <summary>
        /// Resume a saved game if one exists.
        /// Returns true when a save was found and loaded.
        /// </summary>
        public async Task<bool> TryResume(GameModeType mode)
        {
            var save = OfflineSaveManager.Load(mode.ToString());
            if (save == null) return false;

            CancelAndCleanupPrevious();

            _mode = mode;
            _isEnded = false;

            if (!System.Enum.TryParse<AIDifficulty>(save.AIDifficulty, out _difficulty))
                _difficulty = AIDifficulty.Medium;

            if (!System.Enum.TryParse<ChessColor>(save.PlayerColor, out _playerColor))
                _playerColor = ChessColor.White;

            InitEngineSync();

            // Prefer full UCI replay from start position when available so repetition history is preserved.
            bool restored = false;
            if (!string.IsNullOrWhiteSpace(save.MoveHistoryUCI))
            {
                var moves = save.MoveHistoryUCI.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                restored = _engine.ReplayFromMoves(FenParser.StartFen, moves);
                if (restored && !string.IsNullOrWhiteSpace(save.CurrentFEN) && _engine.CurrentFEN != save.CurrentFEN)
                {
                    // Saved FEN may represent a custom start position; fall back to loading FEN directly.
                    restored = _engine.LoadFEN(save.CurrentFEN);
                }
            }
            if (!restored && !_engine.LoadFEN(save.CurrentFEN))
            {
                Debug.LogError("[OfflineGame] Saved FEN is invalid — starting fresh.");
                _engine.Reset();
            }

            if (mode == GameModeType.OfflineVsAI)
                await InitStockfish(_difficulty);

            _isPaused = save.IsPaused;
            _gameStateManager?.ResumeGame(_engine, _mode, _playerColor, _isPaused);
            SpawnPieces();

            if (!_isPaused)
                TriggerAIIfNeeded();

            Debug.Log($"[OfflineGame] Resumed from save. FEN: {_engine.CurrentFEN}");
            return true;
        }

        /// <summary>Pause the game and save.</summary>
        public void Pause()
        {
            if (_isPaused || _isEnded) return;
            _isPaused = true;
            _aiTurnController?.CancelPendingMove();
            _activeAi?.Stop();
            EventBus.Publish(new GamePausedEvent());
            SaveGame();
        }

        /// <summary>Resume from pause.</summary>
        public void Resume()
        {
            if (!_isPaused || _isEnded) return;
            _isPaused = false;
            EventBus.Publish(new GameResumedEvent());
            TriggerAIIfNeeded();
        }

        /// <summary>Player resigns; end the game.</summary>
        public void Resign()
        {
            if (_engine == null || _isEnded) return;
            _aiTurnController?.CancelPendingMove();
            _activeAi?.Stop();

            var loser = IsVsAI ? _playerColor : _engine.SideToMove;
            var result = loser == ChessColor.White ? GameResult.BlackWins : GameResult.WhiteWins;
            _engine.Resign(loser);
            _isEnded = true;
            _gameStateManager?.EndGame(result);
            OfflineSaveManager.Delete(_mode.ToString());
        }

        /// <summary>Undo last move cleanly (in VsAI, undoes back to player's turn when possible).</summary>
        public bool TryUndoLastMove()
        {
            if (_engine == null || _isEnded || _isPaused) return false;
            _aiTurnController?.CancelPendingMove();
            _activeAi?.Stop();

            bool undone = _gameStateManager != null
                ? _gameStateManager.TryUndoMove()
                : _engine.TryUndoMove();
            if (!undone) return false;

            if (IsVsAI && _engine.SideToMove != _playerColor && _engine.MoveHistory.Count > 0)
            {
                if (_gameStateManager != null) _gameStateManager.TryUndoMove();
                else _engine.TryUndoMove();
            }

            SpawnPieces();
            SaveGame();
            return true;
        }

        // ------------------------------------------------------------------ //
        //  Internals
        // ------------------------------------------------------------------ //

        private void CancelAndCleanupPrevious()
        {
            _aiTurnController?.CancelPendingMove();
            DisposeAI();
        }

        private void DisposeAI()
        {
            _activeAi?.Stop();
            if (_activeAi != null && !ReferenceEquals(_activeAi, _stockfish))
                _activeAi.Dispose();
            _activeAi = null;

            _stockfish?.Dispose();
            _stockfish = null;
        }

        private void InitEngineSync()
        {
            _engine = new ChessEngine();
            _engine.Reset();
        }

        private async Task InitStockfish(AIDifficulty difficulty)
        {
            DisposeAI();
            _stockfish = new StockfishBridge { Difficulty = difficulty };
            await _stockfish.InitializeAsync();

            var aiColor = ChessColor.White == _playerColor
                ? ChessColor.Black : ChessColor.White;
            _activeAi = _stockfish.IsReady
                ? _stockfish
                : new FallbackChessAI(_engine, difficulty);

            if (!_stockfish.IsReady)
                Debug.LogWarning("[OfflineGame] Stockfish unavailable — using FallbackChessAI.");

            if (_aiTurnController != null)
                _aiTurnController.Initialize(_activeAi, _engine, _gameStateManager, aiColor);
        }

        private void BeginGame(ChessColor localColor)
        {
            _gameStateManager?.StartGame(_engine, _mode, localColor);
            SpawnPieces();
            TriggerAIIfNeeded();
        }

        private void SpawnPieces()
        {
            _pieceSpawner?.SpawnFromEngine(_engine);
        }

        private void TriggerAIIfNeeded()
        {
            if (!IsVsAI || _isPaused || _isEnded || _engine == null || _engine.IsGameOver) return;
            if (_engine.SideToMove != _playerColor)
                _aiTurnController?.TriggerAIMoveIfAITurn();
        }

        private void OnPieceMoved(PieceMoveEvent _)
        {
            if (_isEnded) return;
            if (_engine != null && _engine.IsGameOver)
            {
                _isEnded = true;
                OfflineSaveManager.Delete(_mode.ToString());
                return;
            }
            SaveGame();
        }

        private void OnGameEnded(GameEndedEvent _)
        {
            _isEnded = true;
            _aiTurnController?.CancelPendingMove();
            OfflineSaveManager.Delete(_mode.ToString());
        }

        private void SaveGame()
        {
            if (_engine == null || _isEnded || _engine.IsGameOver) return;

            var moves = _engine.MoveHistory;
            var uciHistory = new System.Text.StringBuilder();
            foreach (var m in moves)
            {
                if (uciHistory.Length > 0) uciHistory.Append(' ');
                uciHistory.Append(m.ToString());
            }

            var save = new OfflineSaveData
            {
                GameMode        = _mode.ToString(),
                PlayerColor     = _playerColor.ToString(),
                AIDifficulty    = _difficulty.ToString(),
                CurrentFEN      = _engine.CurrentFEN,
                MoveHistoryUCI  = uciHistory.ToString(),
                IsPaused        = _isPaused,
                SideToMove      = _engine.SideToMove.ToString(),
                HalfMoveClock   = _engine.HalfMoveClock,
                FullMoveNumber  = _engine.FullMoveNumber
            };

            OfflineSaveManager.Save(save);
        }
    }
}
