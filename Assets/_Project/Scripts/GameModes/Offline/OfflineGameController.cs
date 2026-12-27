using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.AI;
using ChessRealms.Chess;
using ChessRealms.Chess.Engine;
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
        private ChessEngine    _engine;
        private StockfishBridge _stockfish;
        private GameModeType   _mode;
        private AIDifficulty   _difficulty;
        private bool           _isPaused;

        public bool IsVsAI         => _mode == GameModeType.OfflineVsAI;
        public bool IsPaused       => _isPaused;
        public AIDifficulty Difficulty => _difficulty;

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //

        private void OnEnable()  => EventBus.Subscribe<PieceMoveEvent>(OnPieceMoved);
        private void OnDisable() => EventBus.Unsubscribe<PieceMoveEvent>(OnPieceMoved);

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveGame();
        }

        private void OnDestroy()
        {
            SaveGame();
            _stockfish?.Dispose();
        }

        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        /// <summary>Start a fresh vs-AI game.</summary>
        public async Task StartVsAI(AIDifficulty difficulty, ChessColor playerColor)
        {
            _mode       = GameModeType.OfflineVsAI;
            _difficulty = difficulty;
            _playerColor = playerColor;

            OfflineSaveManager.Delete(nameof(GameModeType.OfflineVsAI));

            await InitEngine();
            await InitStockfish(difficulty);
            BeginGame(playerColor);
        }

        /// <summary>Start a fresh pass-and-play game.</summary>
        public void StartPassAndPlay()
        {
            _mode = GameModeType.LocalPassAndPlay;
            OfflineSaveManager.Delete(nameof(GameModeType.LocalPassAndPlay));
            _ = InitEngine();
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

            _mode = mode;

            if (!System.Enum.TryParse<AIDifficulty>(save.AIDifficulty, out _difficulty))
                _difficulty = AIDifficulty.Medium;

            if (!System.Enum.TryParse<ChessColor>(save.PlayerColor, out _playerColor))
                _playerColor = ChessColor.White;

            await InitEngine();
            if (!_engine.LoadFEN(save.CurrentFEN))
            {
                Debug.LogError("[OfflineGame] Saved FEN is invalid — starting fresh.");
                _engine.Reset();
            }

            if (mode == GameModeType.OfflineVsAI)
                await InitStockfish(_difficulty);

            _isPaused = save.IsPaused;
            SpawnPieces();

            if (!_isPaused)
                TriggerAIIfNeeded();

            Debug.Log($"[OfflineGame] Resumed from save. FEN: {_engine.CurrentFEN}");
            return true;
        }

        /// <summary>Pause the game and save.</summary>
        public void Pause()
        {
            if (_isPaused) return;
            _isPaused = true;
            _stockfish?.Stop();
            EventBus.Publish(new GamePausedEvent());
            SaveGame();
        }

        /// <summary>Resume from pause.</summary>
        public void Resume()
        {
            if (!_isPaused) return;
            _isPaused = false;
            EventBus.Publish(new GameResumedEvent());
            TriggerAIIfNeeded();
        }

        /// <summary>Player resigns; end the game.</summary>
        public void Resign()
        {
            var loser = _engine.SideToMove;
            var result = loser == ChessColor.White ? GameResult.BlackWins : GameResult.WhiteWins;
            _gameStateManager.EndGame(result);
            OfflineSaveManager.Delete(_mode.ToString());
        }

        // ------------------------------------------------------------------ //
        //  Internals
        // ------------------------------------------------------------------ //

        private async Task InitEngine()
        {
            _engine = new ChessEngine();
            _engine.Reset();
            await Task.CompletedTask; // async signature for consistency with InitStockfish
        }

        private async Task InitStockfish(AIDifficulty difficulty)
        {
            _stockfish?.Dispose();
            _stockfish = new StockfishBridge { Difficulty = difficulty };
            await _stockfish.InitializeAsync();

            if (_aiTurnController != null)
            {
                var aiColor = ChessColor.White == _playerColor
                    ? ChessColor.Black : ChessColor.White;
                IChessAI activeAi = _stockfish.IsReady
                    ? _stockfish
                    : new FallbackChessAI(_engine, difficulty);
                if (!_stockfish.IsReady)
                    Debug.LogWarning("[OfflineGame] Stockfish unavailable — using FallbackChessAI.");
                _aiTurnController.Initialize(activeAi, _engine, _gameStateManager, aiColor);
            }
        }

        private void BeginGame(ChessColor localColor)
        {
            _gameStateManager.StartGame(_engine, _mode, localColor);
            SpawnPieces();
            TriggerAIIfNeeded();
        }

        private void SpawnPieces()
        {
            _pieceSpawner?.SpawnFromEngine(_engine);
        }

        private void TriggerAIIfNeeded()
        {
            if (!IsVsAI) return;
            if (_engine.SideToMove != _playerColor)
                EventBus.Publish(new GameStartedEvent(_mode)); // re-fire to wake AITurnController
        }

        private void OnPieceMoved(PieceMoveEvent _) => SaveGame();

        private void SaveGame()
        {
            if (_engine == null) return;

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
