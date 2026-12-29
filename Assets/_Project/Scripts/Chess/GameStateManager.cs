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
        public bool IsPaused { get; private set; }
        public bool HasPendingPromotion => _pendingPromotionFrom.IsValid && _pendingPromotionTo.IsValid;
        public ChessColor LocalPlayerColor { get; private set; } = ChessColor.White;
        public GameModeType ActiveMode { get; private set; }
        public ChessColor CurrentSideToMove => _engine != null ? _engine.SideToMove : ChessColor.White;
        public bool IsCurrentSideInCheck => _engine != null && _engine.IsInCheck;
        public int MoveCount => _engine != null ? _engine.MoveHistory.Count : 0;
        public GameResult LastResult => _engine != null ? _engine.Result : GameResult.None;

        private BoardSquare _pendingPromotionFrom = BoardSquare.Invalid;
        private BoardSquare _pendingPromotionTo   = BoardSquare.Invalid;

        private bool IsLocalBothSidesMode =>
            ActiveMode == GameModeType.LocalPassAndPlay || ActiveMode == GameModeType.Practice;

        private bool IsServerAuthoritativeMode =>
            ActiveMode == GameModeType.OnlineMatchmaking
            || ActiveMode == GameModeType.PrivateRoom
            || ActiveMode == GameModeType.ScheduledMatch;

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //
        private void OnEnable()
        {
            EventBus.Subscribe<SquareSelectedEvent>(OnSquareSelected);
            EventBus.Subscribe<GamePausedEvent>(OnGamePaused);
            EventBus.Subscribe<GameResumedEvent>(OnGameResumed);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SquareSelectedEvent>(OnSquareSelected);
            EventBus.Unsubscribe<GamePausedEvent>(OnGamePaused);
            EventBus.Unsubscribe<GameResumedEvent>(OnGameResumed);
        }

        private void OnGamePaused(GamePausedEvent _)  => IsPaused = true;
        private void OnGameResumed(GameResumedEvent _) => IsPaused = false;

        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Start a new game session. Resets the provided engine to the start position.
        /// </summary>
        public void StartGame(IChessEngine engine, GameModeType mode,
            ChessColor localColor = ChessColor.White)
        {
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
            _engine.Reset();
            ActivateSession(mode, localColor, paused: false);
            Debug.Log($"[GameStateManager] Game started: {mode}, local={localColor}");
            EventBus.Publish(new GameStartedEvent(mode));
        }

        /// <summary>
        /// Resume an existing engine session WITHOUT resetting its board or history.
        /// </summary>
        public void ResumeGame(IChessEngine engine, GameModeType mode,
            ChessColor localColor = ChessColor.White, bool paused = false)
        {
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
            ActivateSession(mode, localColor, paused);
            Debug.Log($"[GameStateManager] Game resumed: {mode}, local={localColor}, paused={paused}");
            EventBus.Publish(new GameStartedEvent(mode));
        }

        private void ActivateSession(GameModeType mode, ChessColor localColor, bool paused)
        {
            ActiveMode = mode;
            LocalPlayerColor = localColor;
            IsGameActive = !_engine.IsGameOver;
            IsPaused = paused;
            _selectedSquare = BoardSquare.Invalid;
            _pendingPromotionFrom = BoardSquare.Invalid;
            _pendingPromotionTo = BoardSquare.Invalid;
        }

        public void EndGame(GameResult result, string winnerId = null)
        {
            if (!IsGameActive) return;
            IsGameActive = false;
            IsPaused = false;
            _selectedSquare = BoardSquare.Invalid;
            _pendingPromotionFrom = BoardSquare.Invalid;
            _pendingPromotionTo = BoardSquare.Invalid;
            EventBus.Publish(new GameEndedEvent(result, winnerId));
        }

        /// <summary>Request a move from the local player. Returns true if the move was legal and applied.</summary>
        public bool RequestMove(ChessMove move)
        {
            if (!IsGameActive || IsPaused || _engine == null || _engine.IsGameOver) return false;
            if (!IsLocalBothSidesMode && _engine.SideToMove != LocalPlayerColor) return false;
            if (!_engine.IsLegalMove(move)) return false;

            ApplyMove(move);
            return true;
        }

        /// <summary>Complete a pending pawn promotion chosen by the player/UI.</summary>
        public bool SelectPromotion(ChessPieceType promotionPiece)
        {
            if (!_pendingPromotionFrom.IsValid || !_pendingPromotionTo.IsValid) return false;
            var from = _pendingPromotionFrom;
            var to   = _pendingPromotionTo;
            _pendingPromotionFrom = BoardSquare.Invalid;
            _pendingPromotionTo   = BoardSquare.Invalid;
            return RequestMove(ResolveMove(from, to, promotionPiece));
        }

        /// <summary>Cancel a pending pawn promotion selection without mutating the board.</summary>
        public void CancelPromotion()
        {
            _pendingPromotionFrom = BoardSquare.Invalid;
            _pendingPromotionTo   = BoardSquare.Invalid;
        }

        /// <summary>Undo the last move in local offline modes only.</summary>
        public bool TryUndoMove()
        {
            if (!IsGameActive || IsPaused || IsServerAuthoritativeMode || _engine == null)
                return false;
            CancelPromotion();
            _selectedSquare = BoardSquare.Invalid;
            return _engine.TryUndoMove();
        }

        /// <summary>Resolves special move flags (castling, en passant, promotion) via the engine.</summary>
        public ChessMove ResolveMove(BoardSquare from, BoardSquare to,
            ChessPieceType promotion = ChessPieceType.Queen)
        {
            if (_engine is Engine.ChessEngine ce &&
                ce.TryResolveMove(from, to, promotion, out var resolved))
            {
                return resolved;
            }

            if (_engine == null)
                return new ChessMove(from, to, SpecialMoveType.None, promotion);

            var piece = _engine.GetPiece(from);
            var special = SpecialMoveType.None;
            if (piece.Type == ChessPieceType.King)
            {
                int df = to.File - from.File;
                if (df ==  2) special = SpecialMoveType.CastleKingside;
                if (df == -2) special = SpecialMoveType.CastleQueenside;
            }
            else if (piece.Type == ChessPieceType.Pawn)
            {
                int promoRank = piece.Color == ChessColor.White ? 7 : 0;
                if (to.Rank == promoRank)
                    special = SpecialMoveType.PawnPromotion;
                else if (from.File != to.File && _engine.GetPiece(to).IsEmpty)
                    special = SpecialMoveType.EnPassant;
            }
            return new ChessMove(from, to, special, promotion);
        }

        /// <summary>
        /// Apply a move validated externally (e.g. server-confirmed online move or AI move).
        /// Returns false if the engine rejected the move (no events published on rejection).
        /// </summary>
        public bool ForceApplyMove(ChessMove move)
        {
            if (_engine == null || _engine.IsGameOver) return false;
            if (!_engine.TryMakeMove(move))
            {
                Debug.LogWarning($"[GameStateManager] ForceApplyMove rejected illegal move: {move}");
                return false;
            }
            PostMoveChecks(move);
            return true;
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

            if (_engine.IsCheckmate)
            {
                EventBus.Publish(new CheckmateEvent(_engine.SideToMove));
                if (!IsServerAuthoritativeMode)
                    EndGame(_engine.Result);
                return;
            }

            if (_engine.IsStalemate)
            {
                EventBus.Publish(new StalemateEvent());
                if (!IsServerAuthoritativeMode)
                    EndGame(_engine.Result);
                return;
            }

            if (_engine.IsGameOver)
            {
                if (!IsServerAuthoritativeMode)
                    EndGame(_engine.Result);
                return;
            }

            if (_engine.IsInCheck)
                EventBus.Publish(new CheckEvent(_engine.SideToMove));
        }

        private BoardSquare _selectedSquare = BoardSquare.Invalid;

        private void OnSquareSelected(SquareSelectedEvent evt)
        {
            // Server-authoritative controllers handle taps directly to avoid double-input races.
            if (!IsGameActive || IsPaused || IsServerAuthoritativeMode || _engine == null || _engine.IsGameOver)
                return;

            var allowedColor = IsLocalBothSidesMode ? _engine.SideToMove : LocalPlayerColor;
            if (_engine.SideToMove != allowedColor) return;

            var sq = evt.Square;

            if (!_selectedSquare.IsValid)
            {
                // First tap: select a friendly piece.
                var piece = _engine.GetPiece(sq);
                if (!piece.IsEmpty && piece.Color == allowedColor)
                    _selectedSquare = sq;
            }
            else
            {
                var from = _selectedSquare;
                _selectedSquare = BoardSquare.Invalid;

                // Resolve special flags (castling, en passant, promotion).
                if (_engine is Engine.ChessEngine ce && ce.IsPromotionMove(from, sq))
                {
                    _pendingPromotionFrom = from;
                    _pendingPromotionTo = sq;
                    EventBus.Publish(new PromotionRequestedEvent(sq, allowedColor));
                    return;
                }

                var move = ResolveMove(from, sq);
                if (!RequestMove(move))
                {
                    // Might be re-selecting another piece.
                    var piece = _engine.GetPiece(sq);
                    if (!piece.IsEmpty && piece.Color == allowedColor)
                        _selectedSquare = sq;
                }
            }
        }
    }
}
