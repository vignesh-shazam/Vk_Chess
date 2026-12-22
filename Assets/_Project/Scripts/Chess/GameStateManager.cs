using System;
using UnityEngine;
using ChessRealms.Core;

namespace ChessRealms.Chess
{
    /// <summary>
    /// Manages the active game session. Owns the chess engine reference,
    /// processes move requests from input, and publishes game events.
    /// Does NOT contain rendering, animation, or network logic.
    /// </summary>
    public class GameStateManager : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Dependencies
        // ------------------------------------------------------------------ //
        private IChessEngine _engine;

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public bool IsGameActive { get; private set; }
        public ChessColor LocalPlayerColor { get; private set; } = ChessColor.White;
        public GameModeType ActiveMode { get; private set; }

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //
        private void OnEnable()
        {
            EventBus.Subscribe<SquareSelectedEvent>(OnSquareSelected);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SquareSelectedEvent>(OnSquareSelected);
        }

        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Start a new game session. Engine must be provided by the phase-specific
        /// game mode controller (offline, online, etc.).
        /// </summary>
        public void StartGame(IChessEngine engine, GameModeType mode,
            ChessColor localColor = ChessColor.White)
        {
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
            _engine.Reset();
            ActiveMode = mode;
            LocalPlayerColor = localColor;
            IsGameActive = true;

            Debug.Log($"[GameStateManager] Game started: {mode}, local={localColor}");
            EventBus.Publish(new GameStartedEvent(mode));
        }

        public void EndGame(GameResult result, string winnerId = null)
        {
            if (!IsGameActive) return;
            IsGameActive = false;
            EventBus.Publish(new GameEndedEvent(result, winnerId));
        }

        /// <summary>Request a move from the local player. Returns true if the move was legal and applied.</summary>
        public bool RequestMove(ChessMove move)
        {
            if (!IsGameActive || _engine == null) return false;
            if (_engine.SideToMove != LocalPlayerColor) return false;
            if (!_engine.IsLegalMove(move)) return false;

            ApplyMove(move);
            return true;
        }

        /// <summary>Apply a move validated externally (e.g. server-confirmed online move).</summary>
        public void ForceApplyMove(ChessMove move)
        {
            if (_engine == null) return;
            _engine.TryMakeMove(move);
            PostMoveChecks(move);
        }

        // ------------------------------------------------------------------ //
        //  Internals
        // ------------------------------------------------------------------ //

        private void ApplyMove(ChessMove move)
        {
            if (!_engine.TryMakeMove(move))
            {
                Debug.LogWarning($"[GameStateManager] Engine rejected move: {move}");
                return;
            }
            PostMoveChecks(move);
        }

        private void PostMoveChecks(ChessMove move)
        {
            EventBus.Publish(new PieceMoveEvent(move));

            if (_engine.IsGameOver)
            {
                EndGame(_engine.Result);
                return;
            }

            if (_engine.IsInCheck)
                EventBus.Publish(new CheckEvent(_engine.SideToMove));
        }

        private BoardSquare _selectedSquare = BoardSquare.Invalid;

        private void OnSquareSelected(SquareSelectedEvent evt)
        {
            if (!IsGameActive) return;
            if (_engine.SideToMove != LocalPlayerColor) return;

            var sq = evt.Square;

            if (!_selectedSquare.IsValid)
            {
                // First tap: select a friendly piece.
                var piece = _engine.GetPiece(sq);
                if (!piece.IsEmpty && piece.Color == LocalPlayerColor)
                    _selectedSquare = sq;
            }
            else
            {
                // Second tap: attempt the move.
                var move = new ChessMove(_selectedSquare, sq);
                _selectedSquare = BoardSquare.Invalid;

                if (!RequestMove(move))
                {
                    // Might be re-selecting another piece.
                    var piece = _engine.GetPiece(sq);
                    if (!piece.IsEmpty && piece.Color == LocalPlayerColor)
                        _selectedSquare = sq;
                }
            }
        }
    }
}
