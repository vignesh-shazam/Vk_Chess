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

        private readonly List<ChessMove>  _moveHistory    = new();
        private readonly List<ChessPiece> _capturedPieces = new();
        private List<ChessMove>           _legalMovesCache;
        private bool                      _legalMovesDirty = true;
        private string                    _startFen;
        private string                    _currentRepetitionKey;
        private bool                      _drawClaimed;
        private GameResult                _terminalResult = GameResult.None;
        private ChessColor?               _winnerColor;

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

        public bool IsInCheck => IsColorInCheck(_state.SideToMove);

        public bool IsColorInCheck(ChessColor color)
        {
            var kingSq = _board.FindKing(color);
            return kingSq.IsValid && _board.IsAttackedBy(kingSq, MoveGenerator.Opponent(color));
        }

        public bool IsCheckmate => GetLegalMoves().Count == 0 && IsInCheck;

        public bool IsStalemate => GetLegalMoves().Count == 0 && !IsInCheck;

        public bool IsAutomaticDraw
        {
            get
            {
                if (IsCheckmate) return false;
                if (IsStalemate) return true;
                if (_state.HalfMoveClock >= 150) return true;
                if (_history.IsFivefoldRepetition(GetRepetitionKey())) return true;
                if (IsInsufficientMaterial()) return true;
                return false;
            }
        }

        public bool IsClaimableDraw
        {
            get
            {
                if (_terminalResult != GameResult.None || _drawClaimed) return false;
                if (IsCheckmate || IsAutomaticDraw) return false;
                return _state.HalfMoveClock >= 100
                    || _history.IsThreefoldRepetition(GetRepetitionKey());
            }
        }

        public bool IsDraw =>
            _drawClaimed || (DrawReason != DrawReason.None && DrawReason != DrawReason.Stalemate);

        public DrawReason DrawReason
        {
            get
            {
                // Checkmate always takes precedence over draw counters (FIDE rules).
                if (IsCheckmate) return DrawReason.None;
                if (_drawClaimed) return _lastClaimedDrawReason;
                if (IsStalemate) return DrawReason.Stalemate;
                if (_state.HalfMoveClock >= 150) return DrawReason.SeventyFiveMoveRule;
                if (_history.IsFivefoldRepetition(GetRepetitionKey()))
                    return DrawReason.FivefoldRepetition;
                if (IsInsufficientMaterial()) return DrawReason.InsufficientMaterial;
                if (_state.HalfMoveClock >= 100) return DrawReason.FiftyMoveRule;
                if (_history.IsThreefoldRepetition(GetRepetitionKey()))
                    return DrawReason.ThreefoldRepetition;
                return DrawReason.None;
            }
        }

        private DrawReason _lastClaimedDrawReason = DrawReason.None;

        public bool IsGameOver
        {
            get
            {
                if (_terminalResult != GameResult.None || _drawClaimed) return true;
                if (IsCheckmate) return true;
                var dr = DrawReason;
                return dr == DrawReason.Stalemate
                    || dr == DrawReason.SeventyFiveMoveRule
                    || dr == DrawReason.FivefoldRepetition
                    || dr == DrawReason.InsufficientMaterial;
            }
        }

        public GameTerminationState TerminationState
        {
            get
            {
                if (_terminalResult == GameResult.Resigned)  return GameTerminationState.Resigned;
                if (_terminalResult == GameResult.Timeout)   return GameTerminationState.Timeout;
                if (_terminalResult == GameResult.Abandoned) return GameTerminationState.Abandoned;
                if (_drawClaimed)                            return GameTerminationState.ClaimableDraw;
                if (IsCheckmate)                             return GameTerminationState.Checkmate;
                if (IsStalemate)                             return GameTerminationState.Stalemate;
                if (IsAutomaticDraw)                         return GameTerminationState.AutomaticDraw;
                if (IsClaimableDraw)                         return GameTerminationState.ClaimableDraw;
                if (IsInCheck)                               return GameTerminationState.Check;
                return GameTerminationState.Active;
            }
        }

        public GameResult Result
        {
            get
            {
                if (_terminalResult != GameResult.None) return _terminalResult;
                if (_drawClaimed) return GameResult.Draw;
                if (IsCheckmate)
                    return _state.SideToMove == ChessColor.White
                        ? GameResult.BlackWins : GameResult.WhiteWins;
                var dr = DrawReason;
                if (dr == DrawReason.Stalemate) return GameResult.Stalemate;
                if (dr == DrawReason.SeventyFiveMoveRule ||
                    dr == DrawReason.FivefoldRepetition ||
                    dr == DrawReason.InsufficientMaterial)
                    return GameResult.Draw;
                return GameResult.None;
            }
        }

        public ChessColor? WinnerColor =>
            _winnerColor ?? (IsCheckmate ? MoveGenerator.Opponent(_state.SideToMove) : (ChessColor?)null);

        public IReadOnlyList<ChessPiece> CapturedPieces => _capturedPieces;

        // ------------------------------------------------------------------ //
        //  IChessEngine — Board query
        // ------------------------------------------------------------------ //

        public ChessPiece GetPiece(BoardSquare square) => _board[square];

        public IReadOnlyList<ChessMove> GetLegalMoves() => GetLegalMovesInternal();

        public List<ChessMove> GetLegalMovesFromSquare(BoardSquare from) =>
            IsGameOver ? new List<ChessMove>() : MoveGenerator.GenerateLegalMovesFrom(_board, _state, from);

        public List<BoardSquare> GetLegalDestinations(BoardSquare from)
        {
            if (IsGameOver) return new List<BoardSquare>();
            var moves = MoveGenerator.GenerateLegalMovesFrom(_board, _state, from);
            var dests = new List<BoardSquare>(moves.Count);
            foreach (var m in moves)
            {
                if (!dests.Contains(m.To))
                    dests.Add(m.To);
            }
            return dests;
        }

        public bool IsLegalMove(ChessMove move)
        {
            if (IsGameOver) return false;
            foreach (var legal in GetLegalMovesInternal())
            {
                if (legal.From != move.From || legal.To != move.To) continue;
                if (legal.Special != move.Special) continue;
                if (move.IsPromotion && legal.PromotionPiece != move.PromotionPiece) continue;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Resolves special move flags (castling, en passant, promotion) from the authoritative engine.
        /// Returns false if no legal move connects from -> to (with optional promotion piece).
        /// </summary>
        public bool TryResolveMove(
            BoardSquare from, BoardSquare to,
            ChessPieceType promotion,
            out ChessMove resolvedMove)
        {
            resolvedMove = default;
            if (IsGameOver || !from.IsValid || !to.IsValid) return false;

            foreach (var legal in GetLegalMovesInternal())
            {
                if (legal.From != from || legal.To != to) continue;
                if (legal.IsPromotion && legal.PromotionPiece != promotion) continue;
                resolvedMove = legal;
                return true;
            }
            return false;
        }

        public bool IsPromotionMove(BoardSquare from, BoardSquare to)
        {
            if (IsGameOver || !from.IsValid || !to.IsValid) return false;
            foreach (var legal in GetLegalMovesInternal())
                if (legal.From == from && legal.To == to && legal.IsPromotion) return true;
            return false;
        }

        public bool TryParseUciMove(string uci, out ChessMove move)
        {
            move = default;
            if (string.IsNullOrEmpty(uci) || (uci.Length != 4 && uci.Length != 5))
                return false;

            var from = BoardSquare.FromAlgebraic(uci.Substring(0, 2));
            var to   = BoardSquare.FromAlgebraic(uci.Substring(2, 2));
            if (!from.IsValid || !to.IsValid) return false;

            if (uci.Length == 5)
            {
                if (!ChessMove.TryParsePromotionChar(uci[4], out var promo)) return false;
                foreach (var legal in GetLegalMovesInternal())
                {
                    if (legal.From == from && legal.To == to && legal.IsPromotion && legal.PromotionPiece == promo)
                    {
                        move = legal;
                        return true;
                    }
                }
                return false;
            }

            foreach (var legal in GetLegalMovesInternal())
            {
                if (legal.From == from && legal.To == to && !legal.IsPromotion)
                {
                    move = legal;
                    return true;
                }
            }
            return false;
        }

        public bool TryMakeUciMove(string uci)
        {
            if (!TryParseUciMove(uci, out var move)) return false;
            return TryMakeMove(move);
        }

        // ------------------------------------------------------------------ //
        //  IChessEngine — Move execution & termination
        // ------------------------------------------------------------------ //

        public bool TryMakeMove(ChessMove move)
        {
            if (IsGameOver || !IsLegalMove(move)) return false;

            // Capture piece before mutating board
            ChessPiece captured;
            if (move.IsEnPassant)
            {
                var piece = _board[move.From];
                int dir = piece.Color == ChessColor.White ? -1 : 1;
                captured = _board[move.To.File, move.To.Rank + dir];
            }
            else
            {
                captured = _board[move.To];
            }

            // Apply move and compute post-move canonical repetition key
            var prevBoard = new ChessBoard(_board);
            var prevState = _state;
            MoveExecutor.ApplyMove(_board, ref _state, move);

            var postKey = PositionHistory.BuildRepetitionKey(_board, _state);
            _history.Push(prevBoard, prevState, captured, postKey);
            _history.RecordPosition(postKey);
            _currentRepetitionKey = postKey;

            if (!captured.IsEmpty)
                _capturedPieces.Add(captured);

            _moveHistory.Add(move);
            _legalMovesDirty = true;
            return true;
        }

        /// <summary>Claims an active draw (fifty-move rule or threefold repetition).</summary>
        public bool ClaimDraw()
        {
            if (!IsClaimableDraw) return false;
            _lastClaimedDrawReason = DrawReason;
            _drawClaimed = true;
            _terminalResult = GameResult.Draw;
            return true;
        }

        /// <summary>Marks the game ended by resignation of <paramref name="resigningColor"/>.</summary>
        public bool Resign(ChessColor resigningColor)
        {
            if (IsGameOver) return false;
            _winnerColor = MoveGenerator.Opponent(resigningColor);
            _terminalResult = resigningColor == ChessColor.White
                ? GameResult.BlackWins : GameResult.WhiteWins;
            return true;
        }

        /// <summary>Marks the game ended by timeout of <paramref name="flaggedColor"/>.</summary>
        public bool DeclareTimeout(ChessColor flaggedColor)
        {
            if (IsGameOver) return false;
            _winnerColor = MoveGenerator.Opponent(flaggedColor);
            _terminalResult = GameResult.Timeout;
            return true;
        }

        /// <summary>Replays a sequence of UCI moves from <paramref name="startFen"/> atomically.</summary>
        public bool ReplayFromMoves(string startFen, IEnumerable<string> uciMoves)
        {
            var backup = CaptureEngineState();
            if (!LoadFEN(string.IsNullOrWhiteSpace(startFen) ? FenParser.StartFen : startFen))
            {
                RestoreEngineState(backup);
                return false;
            }

            if (uciMoves != null)
            {
                foreach (var uci in uciMoves)
                {
                    if (string.IsNullOrWhiteSpace(uci)) continue;
                    if (!TryMakeUciMove(uci.Trim()))
                    {
                        RestoreEngineState(backup);
                        return false;
                    }
                }
            }
            return true;
        }

        // ------------------------------------------------------------------ //
        //  IChessEngine — History & serialisation
        // ------------------------------------------------------------------ //

        public IReadOnlyList<ChessMove> MoveHistory => _moveHistory;

        public string ExportFen() => CurrentFEN;
        public bool ImportFen(string fen) => LoadFEN(fen);
        public GameResult GetGameResult() => Result;

        public List<string> ExportMoveHistory()
        {
            var list = new List<string>(_moveHistory.Count);
            for (int i = 0; i < _moveHistory.Count; i++)
                list.Add(_moveHistory[i].ToUci());
            return list;
        }

        public List<string> ExportSanHistory() =>
            PgnWriter.ExportSanMoves(_moveHistory, _startFen ?? FenParser.StartFen);

        public string GetMoveSan(ChessMove move) => PgnWriter.MoveToSan(move, _board, _state);

        public string GetRepetitionKey() =>
            _currentRepetitionKey ?? PositionHistory.BuildRepetitionKey(_board, _state);

        public int GetRepetitionCount() => _history.GetRepetitionCount(GetRepetitionKey());

        public ulong GetZobristHash() => _board.ComputeZobristHash(_state);

        public ChessBoard GetBoardCopy() => new ChessBoard(_board);

        public GameState GetStateSnapshot() => _state;

        public bool TryUndoMove()
        {
            if (!_history.TryPop(out var prevBoard, out var prevState, out var captured, out var pushedKey))
                return false;

            _history.RemovePosition(pushedKey);
            _board = prevBoard;
            _state = prevState;
            _currentRepetitionKey = PositionHistory.BuildRepetitionKey(_board, _state);

            if (!captured.IsEmpty && _capturedPieces.Count > 0)
                _capturedPieces.RemoveAt(_capturedPieces.Count - 1);

            _moveHistory.RemoveAt(_moveHistory.Count - 1);
            _drawClaimed = false;
            _lastClaimedDrawReason = DrawReason.None;
            _terminalResult = GameResult.None;
            _winnerColor = null;
            _legalMovesDirty = true;
            return true;
        }

        public bool LoadFEN(string fen)
        {
            try
            {
                var newBoard = new ChessBoard();
                var newState = FenParser.Parse(fen, newBoard);
                _board = newBoard;
                _state = newState;
                _startFen = fen.Trim();
                _history.Clear();
                _moveHistory.Clear();
                _capturedPieces.Clear();
                _drawClaimed = false;
                _lastClaimedDrawReason = DrawReason.None;
                _terminalResult = GameResult.None;
                _winnerColor = null;
                _currentRepetitionKey = PositionHistory.BuildRepetitionKey(_board, _state);
                _history.RecordPosition(_currentRepetitionKey);
                _legalMovesDirty = true;
                return true;
            }
            catch (FormatException) { return false; }
        }

        public bool LoadPGN(string pgn)
        {
            if (string.IsNullOrWhiteSpace(pgn)) return false;

            var backup = CaptureEngineState();
            try
            {
                string fenTag = null;
                var lines = pgn.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                var movesText = new System.Text.StringBuilder();
                foreach (var rawLine in lines)
                {
                    var line = rawLine.Trim();
                    if (line.StartsWith("[") && line.EndsWith("]"))
                    {
                        if (line.StartsWith("[FEN \"") && line.Length > 8)
                        {
                            int endQuote = line.IndexOf('"', 6);
                            if (endQuote > 6) fenTag = line.Substring(6, endQuote - 6);
                        }
                        continue;
                    }
                    int semi = line.IndexOf(';');
                    if (semi >= 0) line = line.Substring(0, semi);
                    movesText.Append(line).Append(' ');
                }

                // Strip { comments } and ( variations )
                var cleaned = StripCommentsAndVariations(movesText.ToString());

                if (fenTag != null)
                {
                    if (!LoadFEN(fenTag)) { RestoreEngineState(backup); return false; }
                }
                else
                {
                    Reset();
                }

                var tokens = cleaned.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var raw in tokens)
                {
                    var token = raw.Trim();
                    if (token.Length == 0) continue;

                    if (token == "*" || token == "1-0" || token == "0-1" || token == "1/2-1/2")
                        break;

                    // Strip leading move number prefix (e.g. "1.", "1.e4", "12...Nf6")
                    int lastDot = token.LastIndexOf('.');
                    if (lastDot >= 0)
                    {
                        string prefix = token.Substring(0, lastDot).Replace(".", "");
                        bool allDigits = prefix.Length > 0;
                        for (int i = 0; i < prefix.Length; i++)
                            if (!char.IsDigit(prefix[i])) { allDigits = false; break; }
                        if (!allDigits) { RestoreEngineState(backup); return false; }
                        token = token.Substring(lastDot + 1);
                        if (token.Length == 0) continue;
                    }

                    // Try SAN first, then strict UCI fallback
                    if (PgnWriter.TryParseSan(token, _board, _state, out var sanMove))
                    {
                        if (!TryMakeMove(sanMove)) { RestoreEngineState(backup); return false; }
                    }
                    else if (TryParseUciMove(token, out var uciMove))
                    {
                        if (!TryMakeMove(uciMove)) { RestoreEngineState(backup); return false; }
                    }
                    else
                    {
                        RestoreEngineState(backup);
                        return false;
                    }
                }

                return true;
            }
            catch
            {
                RestoreEngineState(backup);
                return false;
            }
        }

        private static string StripCommentsAndVariations(string text)
        {
            var sb = new System.Text.StringBuilder(text.Length);
            bool inBrace = false;
            int parenDepth = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (inBrace)
                {
                    if (c == '}') inBrace = false;
                    continue;
                }
                if (c == '{') { inBrace = true; sb.Append(' '); continue; }
                if (c == '(') { parenDepth++; sb.Append(' '); continue; }
                if (c == ')') { if (parenDepth > 0) parenDepth--; sb.Append(' '); continue; }
                if (parenDepth == 0) sb.Append(c);
            }
            return sb.ToString();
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
            _capturedPieces.Clear();
            _drawClaimed = false;
            _lastClaimedDrawReason = DrawReason.None;
            _terminalResult = GameResult.None;
            _winnerColor = null;
            _currentRepetitionKey = PositionHistory.BuildRepetitionKey(_board, _state);
            _history.RecordPosition(_currentRepetitionKey);
            _legalMovesDirty = true;
        }

        // ------------------------------------------------------------------ //
        //  Internals
        // ------------------------------------------------------------------ //

        private List<ChessMove> GetLegalMovesInternal()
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
            int wLightBishops = 0, wDarkBishops = 0, wKnights = 0;
            int bLightBishops = 0, bDarkBishops = 0, bKnights = 0;

            for (int f = 0; f < 8; f++)
            {
                for (int r = 0; r < 8; r++)
                {
                    var p = _board[f, r];
                    if (p.IsEmpty || p.Type == ChessPieceType.King) continue;

                    if (p.Type == ChessPieceType.Pawn ||
                        p.Type == ChessPieceType.Rook ||
                        p.Type == ChessPieceType.Queen)
                        return false;

                    bool isLight = ChessBoard.IsLightSquare(f, r);
                    if (p.Color == ChessColor.White)
                    {
                        if (p.Type == ChessPieceType.Bishop) { if (isLight) wLightBishops++; else wDarkBishops++; }
                        else if (p.Type == ChessPieceType.Knight) wKnights++;
                    }
                    else
                    {
                        if (p.Type == ChessPieceType.Bishop) { if (isLight) bLightBishops++; else bDarkBishops++; }
                        else if (p.Type == ChessPieceType.Knight) bKnights++;
                    }
                }
            }

            int wBishops = wLightBishops + wDarkBishops;
            int bBishops = bLightBishops + bDarkBishops;
            int totalKnights = wKnights + bKnights;
            int totalBishops = wBishops + bBishops;

            // K vs K
            if (totalKnights == 0 && totalBishops == 0) return true;
            // K+N vs K or K vs K+N
            if (totalBishops == 0 && totalKnights == 1) return true;
            // Any number of bishops ALL on the same square color (covers K+B vs K, K+B vs K+B same color, K+B+B same color vs K)
            if (totalKnights == 0)
            {
                int totalLight = wLightBishops + bLightBishops;
                int totalDark  = wDarkBishops + bDarkBishops;
                if (totalLight == 0 || totalDark == 0) return true;
            }

            return false;
        }

        private (ChessBoard board, GameState state, PositionHistory history, List<ChessMove> moves, List<ChessPiece> captured, string startFen, string repKey, bool drawClaimed, DrawReason claimedReason, GameResult termResult, ChessColor? winner) CaptureEngineState()
        {
            // Lightweight state save used by LoadPGN/ReplayFromMoves rollback
            var copyMoves = new List<ChessMove>(_moveHistory);
            var copyCap = new List<ChessPiece>(_capturedPieces);
            return (new ChessBoard(_board), _state, _history, copyMoves, copyCap, _startFen, _currentRepetitionKey, _drawClaimed, _lastClaimedDrawReason, _terminalResult, _winnerColor);
        }

        private void RestoreEngineState((ChessBoard board, GameState state, PositionHistory history, List<ChessMove> moves, List<ChessPiece> captured, string startFen, string repKey, bool drawClaimed, DrawReason claimedReason, GameResult termResult, ChessColor? winner) backup)
        {
            _board = backup.board;
            _state = backup.state;
            _startFen = backup.startFen;
            _moveHistory.Clear();
            _moveHistory.AddRange(backup.moves);
            _capturedPieces.Clear();
            _capturedPieces.AddRange(backup.captured);
            _drawClaimed = backup.drawClaimed;
            _lastClaimedDrawReason = backup.claimedReason;
            _terminalResult = backup.termResult;
            _winnerColor = backup.winner;
            _history.Clear();
            var replayBoard = new ChessBoard();
            var replayState = FenParser.Parse(_startFen ?? FenParser.StartFen, replayBoard);
            var key = PositionHistory.BuildRepetitionKey(replayBoard, replayState);
            _history.RecordPosition(key);
            foreach (var m in _moveHistory)
            {
                var prevB = new ChessBoard(replayBoard);
                var prevS = replayState;
                ChessPiece cap = m.IsEnPassant
                    ? replayBoard[m.To.File, m.To.Rank + (replayBoard[m.From].Color == ChessColor.White ? -1 : 1)]
                    : replayBoard[m.To];
                MoveExecutor.ApplyMove(replayBoard, ref replayState, m);
                key = PositionHistory.BuildRepetitionKey(replayBoard, replayState);
                _history.Push(prevB, prevS, cap, key);
                _history.RecordPosition(key);
            }
            _currentRepetitionKey = backup.repKey;
            _legalMovesDirty = true;
        }
    }
}
