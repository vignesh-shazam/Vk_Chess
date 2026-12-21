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
            _ai        = ai;
            _engine    = engine;
            _gameState = gameState;
            _aiColor   = aiColor;
        }

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //

        private void OnEnable()
        {
            EventBus.Subscribe<PieceMoveEvent>(OnPieceMoved);
            EventBus.Subscribe<GameStartedEvent>(OnGameStarted);
            EventBus.Subscribe<GameEndedEvent>(OnGameEnded);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PieceMoveEvent>(OnPieceMoved);
            EventBus.Unsubscribe<GameStartedEvent>(OnGameStarted);
            EventBus.Unsubscribe<GameEndedEvent>(OnGameEnded);
            _cts?.Cancel();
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
            if (!IsAITurn || _engine.IsGameOver) return;
            TriggerAIMove();
        }

        private void OnGameEnded(GameEndedEvent _) => _cts?.Cancel();

        // ------------------------------------------------------------------ //
        //  AI move trigger
        // ------------------------------------------------------------------ //

        private void TriggerAIMove()
        {
            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            _ = RunAIMoveAsync(_cts.Token);
        }

        private async Task RunAIMoveAsync(CancellationToken ct)
        {
            if (_ai == null || !_ai.IsReady) return;

            // Brief visual delay so the AI doesn't respond instantly
            float delay = UnityEngine.Random.Range(_thinkDelayMin, _thinkDelayMax);
            await Task.Delay((int)(delay * 1000), ct);
            if (ct.IsCancellationRequested) return;

            string fen    = _engine.CurrentFEN;
            string uciMove = await _ai.GetBestMoveAsync(fen, ct);

            if (ct.IsCancellationRequested || string.IsNullOrEmpty(uciMove)) return;
            if (uciMove == "(none)") return; // Stockfish signals no legal move

            // Parse UCI and apply on main thread via dispatcher
            var move = ParseUciMove(uciMove, _engine);
            if (!move.From.IsValid) return;

            // Switch back to Unity main thread
            await UnityMainThreadDispatcher.RunAsync(() =>
            {
                if (ct.IsCancellationRequested || _engine.IsGameOver) return;
                _gameState.ForceApplyMove(move);
            });
        }

        // ------------------------------------------------------------------ //
        //  UCI → ChessMove
        // ------------------------------------------------------------------ //

        public static ChessMove ParseUciMove(string uci, IChessEngine engine)
        {
            if (uci == null || uci.Length < 4)
                return new ChessMove(BoardSquare.Invalid, BoardSquare.Invalid);

            var from = BoardSquare.FromAlgebraic(uci.Substring(0, 2));
            var to   = BoardSquare.FromAlgebraic(uci.Substring(2, 2));

            if (!from.IsValid || !to.IsValid)
                return new ChessMove(BoardSquare.Invalid, BoardSquare.Invalid);

            var special = SpecialMoveType.None;
            var promo   = ChessPieceType.Queen;

            // Promotion
            if (uci.Length == 5)
            {
                special = SpecialMoveType.PawnPromotion;
                promo   = uci[4] switch
                {
                    'q' => ChessPieceType.Queen,
                    'r' => ChessPieceType.Rook,
                    'b' => ChessPieceType.Bishop,
                    'n' => ChessPieceType.Knight,
                    _   => ChessPieceType.Queen
                };
            }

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

            return new ChessMove(from, to, special, promo);
        }
    }
}
