using System;
using System.Collections.Generic;
using ChessRealms.Chess.Notation;

namespace ChessRealms.Chess.Engine
{
    /// <summary>
    /// Complete implementation of IChessEngine.
    ///
    /// Implements all standard chess rules:
    /// - Legal move generation (all pieces including special moves)
    /// - Check, checkmate and stalemate detection
    /// - Castling (kingside and queenside) with all standard restrictions
    /// - En passant
    /// - Pawn promotion (all four pieces)
    /// - Fifty-move rule
    /// - Threefold repetition
    /// - Insufficient material (K vs K, K+B vs K, K+N vs K, K+B vs K+B same colour)
    /// - FEN serialisation / deserialisation
    /// - PGN export
    /// - Full undo (local play)
    ///
    /// No Unity dependencies — fully testable in Edit Mode.
    /// Thread safety: not thread-safe; use a dedicated instance per game session.
    /// </summary>
    public sealed class ChessEngine : IChessEngine
    {
        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        private ChessBoard      _board   = new();
        private GameState       _state   = GameState.StartPosition();
        private PositionHistory _history = new();

        private readonly List<ChessMove>  _moveHistory = new();
        private List<ChessMove>           _legalMovesCache;
        private bool                      _legalMovesDirty = true;
        private string                    _startFen;

        // ------------------------------------------------------------------ //
        //  Constructor
        // ------------------------------------------------------------------ //
        public ChessEngine() => Reset();

        // ------------------------------------------------------------------ //
        //  IChessEngine — State properties
        // ------------------------------------------------------------------ //

        public string CurrentFEN => FenParser.Generate(_board, _state);

        public ChessColor SideToMove => _state.SideToMove;

        public int HalfMoveClock  => _state.HalfMoveClock;

        public int FullMoveNumber => _state.FullMoveNumber;

        public bool IsInCheck =>
            _board.IsAttackedBy(
                _board.FindKing(_state.SideToMove),
                MoveGenerator.Opponent(_state.SideToMove));

        public bool IsCheckmate => GetLegalMoves().Count == 0 && IsInCheck;

        public bool IsStalemate => GetLegalMoves().Count == 0 && !IsInCheck;

        public bool IsDraw =>
            DrawReason != DrawReason.None && DrawReason != DrawReason.Stalemate;

        public DrawReason DrawReason
        {
            get
            {
                if (_state.HalfMoveClock >= 100)       return DrawReason.FiftyMoveRule;
                if (IsInsufficientMaterial())           return DrawReason.InsufficientMaterial;
                if (_history.IsThreefoldRepetition(CurrentFEN))
                                                        return DrawReason.ThreefoldRepetition;
                if (IsStalemate)                        return DrawReason.Stalemate;
                return DrawReason.None;
            }
        }

        public bool IsGameOver => IsCheckmate || DrawReason != DrawReason.None;

        public GameResult Result
        {
            get
            {
                if (IsCheckmate)
                    return _state.SideToMove == ChessColor.White
                        ? GameResult.BlackWins : GameResult.WhiteWins;
                var dr = DrawReason;
                if (dr == DrawReason.Stalemate) return GameResult.Stalemate;
                if (dr != DrawReason.None)      return GameResult.Draw;
                return GameResult.None;
            }
        }

        // ------------------------------------------------------------------ //
        //  IChessEngine — Board query
        // ------------------------------------------------------------------ //

        public ChessPiece GetPiece(BoardSquare square) => _board[square];

        public List<BoardSquare> GetLegalDestinations(BoardSquare from)
        {
            var moves = MoveGenerator.GenerateLegalMovesFrom(_board, _state, from);
            var dests = new List<BoardSquare>(moves.Count);
            foreach (var m in moves)
            {
                // Deduplicate destinations (multiple promotion choices share the same To square)
                if (!dests.Contains(m.To))
                    dests.Add(m.To);
            }
            return dests;
        }

        public bool IsLegalMove(ChessMove move)
        {
            // For promotion, any promotion piece is legal if the base move is legal.
            foreach (var legal in GetLegalMoves())
            {
                if (legal.From != move.From || legal.To != move.To) continue;
                if (legal.Special != move.Special) continue;
                if (move.IsPromotion && legal.PromotionPiece != move.PromotionPiece) continue;
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ //
        //  IChessEngine — Move execution
        // ------------------------------------------------------------------ //

        public bool TryMakeMove(ChessMove move)
        {
            if (!IsLegalMove(move)) return false;

            // Push undo snapshot before modifying state
            _history.Push(_board, _state);

            // Record position for repetition detection (before the move changes state)
            _history.RecordPosition(CurrentFEN);

            // Apply
            MoveExecutor.ApplyMove(_board, ref _state, move);

            _moveHistory.Add(move);
            _legalMovesDirty = true;
            return true;
        }

        // ------------------------------------------------------------------ //
        //  IChessEngine — History & serialisation
        // ------------------------------------------------------------------ //

        public IReadOnlyList<ChessMove> MoveHistory => _moveHistory;

        public bool TryUndoMove()
        {
            if (!_history.TryPop(out var prevBoard, out var prevState)) return false;

            // Remove the position we're leaving from repetition count
            _history.RemovePosition(CurrentFEN);

            _board = prevBoard;
            _state = prevState;
            _moveHistory.RemoveAt(_moveHistory.Count - 1);
            _legalMovesDirty = true;
            return true;
        }

        public bool LoadFEN(string fen)
        {
            try
            {
                var newBoard = new ChessBoard();
                var newState = FenParser.Parse(fen, newBoard);
                _board   = newBoard;
                _state   = newState;
                _startFen = fen;
                _history.Clear();
                _moveHistory.Clear();
                _legalMovesDirty = true;
                return true;
            }
            catch (FormatException) { return false; }
        }

        public bool LoadPGN(string pgn)
        {
            // Minimal PGN loader: extracts moves in UCI format and replays them.
            // Full SAN parsing is a future enhancement; this supports basic export/import.
            try
            {
                Reset();
                // Strip tags (lines starting with '[')
                var lines = pgn.Split('\n');
                var movesText = new System.Text.StringBuilder();
                foreach (var line in lines)
                    if (!line.TrimStart().StartsWith("[")) movesText.Append(line + " ");

                // Tokenise move text, skip move numbers and result tokens
                var tokens = movesText.ToString().Split(
                    new[] { ' ', '\t', '\r', '\n' },
                    StringSplitOptions.RemoveEmptyEntries);

                foreach (var token in tokens)
                {
                    if (token.Contains('.'))  continue; // move number e.g. "1."
                    if (token == "*"  || token == "1-0" ||
                        token == "0-1" || token == "1/2-1/2") break;

                    // Try to parse as UCI (e.g. e2e4, e7e8q)
                    if (token.Length >= 4)
                    {
                        var from = BoardSquare.FromAlgebraic(token.Substring(0, 2));
                        var to   = BoardSquare.FromAlgebraic(token.Substring(2, 2));
                        if (!from.IsValid || !to.IsValid) continue;

                        ChessPieceType promo = ChessPieceType.Queen;
                        SpecialMoveType special = SpecialMoveType.None;

                        if (token.Length == 5)
                        {
                            special = SpecialMoveType.PawnPromotion;
                            promo   = token[4] switch
                            {
                                'q' => ChessPieceType.Queen,
                                'r' => ChessPieceType.Rook,
                                'b' => ChessPieceType.Bishop,
                                'n' => ChessPieceType.Knight,
                                _   => ChessPieceType.Queen
                            };
                        }

                        var move = new ChessMove(from, to, special, promo);
                        TryMakeMove(move);
                    }
                }
                return true;
            }
            catch { return false; }
        }

        public string ExportPGN() =>
            PgnWriter.ExportPGN(_moveHistory, _startFen ?? FenParser.StartFen);

        // ------------------------------------------------------------------ //
        //  IChessEngine — Reset
        // ------------------------------------------------------------------ //

        public void Reset()
        {
            _board = new ChessBoard();
            _state = FenParser.Parse(FenParser.StartFen, _board);
            _startFen = FenParser.StartFen;
            _history.Clear();
            _moveHistory.Clear();
            _legalMovesDirty = true;
        }

        // ------------------------------------------------------------------ //
        //  Internals
        // ------------------------------------------------------------------ //

        private List<ChessMove> GetLegalMoves()
        {
            if (_legalMovesDirty || _legalMovesCache == null)
            {
                _legalMovesCache = MoveGenerator.GenerateLegalMoves(_board, _state);
                _legalMovesDirty = false;
            }
            return _legalMovesCache;
        }

        private bool IsInsufficientMaterial()
        {
            // Count non-king pieces
            int wBishops = 0, wKnights = 0, bBishops = 0, bKnights = 0;
            int wLight = 0, bLight = 0; // bishop square colour sums

            for (int f = 0; f < 8; f++)
            {
                for (int r = 0; r < 8; r++)
                {
                    var p = _board[f, r];
                    if (p.IsEmpty || p.Type == ChessPieceType.King) continue;

                    // Any pawn, rook or queen = sufficient material
                    if (p.Type == ChessPieceType.Pawn  ||
                        p.Type == ChessPieceType.Rook  ||
                        p.Type == ChessPieceType.Queen) return false;

                    if (p.Color == ChessColor.White)
                    {
                        if (p.Type == ChessPieceType.Bishop) { wBishops++; wLight += (f + r) % 2; }
                        if (p.Type == ChessPieceType.Knight)   wKnights++;
                    }
                    else
                    {
                        if (p.Type == ChessPieceType.Bishop) { bBishops++; bLight += (f + r) % 2; }
                        if (p.Type == ChessPieceType.Knight)   bKnights++;
                    }
                }
            }

            int wPieces = wBishops + wKnights;
            int bPieces = bBishops + bKnights;

            if (wPieces == 0 && bPieces == 0) return true;  // K vs K
            if (wPieces == 1 && bPieces == 0 &&
                (wBishops == 1 || wKnights == 1)) return true; // K+B/N vs K
            if (bPieces == 1 && wPieces == 0 &&
                (bBishops == 1 || bKnights == 1)) return true; // K vs K+B/N
            // K+B vs K+B same bishop square colour
            if (wBishops == 1 && bBishops == 1 && wKnights == 0 && bKnights == 0
                && wLight == bLight) return true;

            return false;
        }
    }
}
