using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.Chess;
using ChessRealms.Chess.Engine;
using ChessRealms.Core;

namespace ChessRealms.AI
{
    /// <summary>
    /// Bridges the chess AI and the game state.
    ///
    /// When it is the AI's turn, this controller:
    ///  1. Requests a move from IChessAI (async, non-blocking).
    ///  2. Parses the UCI response into a ChessMove.
    ///  3. Validates it through IChessEngine (never trusts the AI blindly).
    ///  4. Applies it via GameStateManager.ForceApplyMove on the main thread.
    ///
    /// Game state remains authoritative in ChessEngine at all times.
    /// </summary>
    public class AITurnController : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Dependencies
        // ------------------------------------------------------------------ //
        [SerializeField] private float _thinkDelayMin = 0.3f;  // Visual delay before AI "thinks"
        [SerializeField] private float _thinkDelayMax = 0.8f;

        private IChessAI          _ai;
        private IChessEngine      _engine;
        private GameStateManager  _gameState;
        private ChessColor        _aiColor;
        private CancellationTokenSource _cts;

        public bool IsAITurn => _gameState != null
                             && _gameState.IsGameActive
                             && _engine?.SideToMove == _aiColor;

        // ------------------------------------------------------------------ //
        //  Initialization
        // ------------------------------------------------------------------ //

        public void Initialize(IChessAI ai, IChessEngine engine,
            GameStateManager gameState, ChessColor aiColor)
        {
            CancelPendingMove();
            _ai        = ai;
            _engine    = engine;
            _gameState = gameState;
            _aiColor   = aiColor;
        }

        public void CancelPendingMove()
        {
            var prev = _cts;
            _cts = null;
            if (prev != null)
            {
                try { prev.Cancel(); } catch { }
                prev.Dispose();
            }
            _ai?.Stop();
        }

        public void TriggerAIMoveIfAITurn()
        {
            if (IsAITurn && _engine != null && !_engine.IsGameOver)
                TriggerAIMove();
        }

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //

        private void OnEnable()
        {
            EventBus.Subscribe<PieceMoveEvent>(OnPieceMoved);
            EventBus.Subscribe<GameStartedEvent>(OnGameStarted);
            EventBus.Subscribe<GameEndedEvent>(OnGameEnded);
            EventBus.Subscribe<GamePausedEvent>(OnGamePaused);
            EventBus.Subscribe<GameResumedEvent>(OnGameResumed);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PieceMoveEvent>(OnPieceMoved);
            EventBus.Unsubscribe<GameStartedEvent>(OnGameStarted);
            EventBus.Unsubscribe<GameEndedEvent>(OnGameEnded);
            EventBus.Unsubscribe<GamePausedEvent>(OnGamePaused);
            EventBus.Unsubscribe<GameResumedEvent>(OnGameResumed);
            CancelPendingMove();
        }

        private void OnDestroy()
        {
            CancelPendingMove();
        }

        // ------------------------------------------------------------------ //
        //  Event handlers
        // ------------------------------------------------------------------ //

        private void OnGameStarted(GameStartedEvent _)
        {
            if (IsAITurn) TriggerAIMove();
        }

        private void OnPieceMoved(PieceMoveEvent _)
        {
            if (!IsAITurn || _engine == null || _engine.IsGameOver) return;
            TriggerAIMove();
        }

        private void OnGameEnded(GameEndedEvent _) => CancelPendingMove();
        private void OnGamePaused(GamePausedEvent _) => CancelPendingMove();
        private void OnGameResumed(GameResumedEvent _) => TriggerAIMoveIfAITurn();

        // ------------------------------------------------------------------ //
        //  AI move trigger
        // ------------------------------------------------------------------ //

        private void TriggerAIMove()
        {
            CancelPendingMove();
            var cts = new CancellationTokenSource();
            _cts = cts;
            _ = RunAIMoveAsync(cts);
        }

        private async Task RunAIMoveAsync(CancellationTokenSource cts)
        {
            var ct = cts.Token;
            if (_ai == null || !_ai.IsReady || _engine == null || _gameState == null)
                return;

            bool publishedStart = false;
            try
            {
                // Brief visual delay so the AI doesn't respond instantly
                float delay = UnityEngine.Random.Range(_thinkDelayMin, _thinkDelayMax);
                if (delay > 0f)
                    await Task.Delay((int)(delay * 1000), ct);
                if (ct.IsCancellationRequested || !IsAITurn || _engine.IsGameOver) return;

                EventBus.Publish(new AIThinkingStartedEvent());
                publishedStart = true;

                string fen = _engine.CurrentFEN;
                string uciMove = await _ai.GetBestMoveAsync(fen, ct);

                if (ct.IsCancellationRequested || string.IsNullOrEmpty(uciMove) || uciMove == "(none)")
                    return;

                // Switch back to Unity main thread and validate against live engine before applying
                await UnityMainThreadDispatcher.RunAsync(() =>
                {
                    if (ct.IsCancellationRequested || !IsAITurn || _engine.IsGameOver) return;

                    var move = ParseUciMove(uciMove, _engine);
                    if (!move.From.IsValid || !_engine.IsLegalMove(move))
                    {
                        Debug.LogWarning($"[AITurnController] Rejected invalid/illegal AI move: '{uciMove}'");
                        return;
                    }

                    if (_gameState.ForceApplyMove(move))
                        EventBus.Publish(new AIThinkingEndedEvent(move));
                });
            }
            catch (System.OperationCanceledException)
            {
                // Expected on pause, restart, game end, or scene teardown.
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[AITurnController] AI move failed: {ex.Message}");
            }
            finally
            {
                if (publishedStart && ct.IsCancellationRequested)
                    EventBus.Publish(new AIThinkingEndedEvent(default));
            }
        }

        // ------------------------------------------------------------------ //
        //  UCI → ChessMove
        // ------------------------------------------------------------------ //

        public static ChessMove ParseUciMove(string uci, IChessEngine engine)
        {
            if (uci == null || engine == null || (uci.Length != 4 && uci.Length != 5))
                return new ChessMove(BoardSquare.Invalid, BoardSquare.Invalid);

            var from = BoardSquare.FromAlgebraic(uci.Substring(0, 2));
            var to   = BoardSquare.FromAlgebraic(uci.Substring(2, 2));

            if (!from.IsValid || !to.IsValid)
                return new ChessMove(BoardSquare.Invalid, BoardSquare.Invalid);

            var special = SpecialMoveType.None;
            var promo   = ChessPieceType.Queen;

            // Promotion (strictly q, r, b, or n)
            if (uci.Length == 5)
            {
                if (!ChessMove.TryParsePromotionChar(uci[4], out promo))
                    return new ChessMove(BoardSquare.Invalid, BoardSquare.Invalid);
                special = SpecialMoveType.PawnPromotion;
            }
            else
            {
                // Castling: king moving two files
                var piece = engine.GetPiece(from);
                if (piece.Type == ChessPieceType.King)
                {
                    int df = to.File - from.File;
                    if (df ==  2) special = SpecialMoveType.CastleKingside;
                    if (df == -2) special = SpecialMoveType.CastleQueenside;
                }

                // En passant: pawn moving diagonally to empty square
                if (piece.Type == ChessPieceType.Pawn
                    && from.File != to.File
                    && engine.GetPiece(to).IsEmpty)
                {
                    special = SpecialMoveType.EnPassant;
                }
            }

            return new ChessMove(from, to, special, promo);
        }
    }
}
