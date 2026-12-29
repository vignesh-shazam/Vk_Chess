using System.Collections.Generic;
using System.Text;
using ChessRealms.Chess.Engine;

namespace ChessRealms.Chess.Notation
{
    /// <summary>
    /// Generates PGN (Portable Game Notation) from a move list.
    /// Produces standard SAN (Standard Algebraic Notation) for each move.
    ///
    /// SAN rules implemented:
    /// - Piece letter prefix (omitted for pawns)
    /// - Disambiguation by file, rank or both when two same-type pieces can reach the same square
    /// - Capture marker 'x'
    /// - Check '+' and checkmate '#' suffix
    /// - Castling: O-O / O-O-O
    /// - Promotion: =Q / =R / =B / =N
    /// </summary>
    public static class PgnWriter
    {
        // ------------------------------------------------------------------ //
        //  PGN export
        // ------------------------------------------------------------------ //

        public static string ExportPGN(
            IReadOnlyList<ChessMove> moves,
            string fenStart,
            Dictionary<string, string> tags = null,
            string explicitResult = null)
        {
            // Replay moves first so we can derive accurate [Result] when not explicitly provided.
            var board = new ChessBoard();
            var state = FenParser.Parse(fenStart, board);
            int moveNum = state.FullMoveNumber;
            bool isWhite = state.SideToMove == ChessColor.White;

            var moveSb = new StringBuilder();
            bool needBlackEllipsis = !isWhite && moves.Count > 0;
            for (int i = 0; i < moves.Count; i++)
            {
                if (isWhite)
                {
                    moveSb.Append($"{moveNum}. ");
                }
                else if (needBlackEllipsis)
                {
                    moveSb.Append($"{moveNum}... ");
                    needBlackEllipsis = false;
                }

                var san = MoveToSan(moves[i], board, state);
                moveSb.Append(san);
                moveSb.Append(' ');

                MoveExecutor.ApplyMove(board, ref state, moves[i]);

                if (!isWhite) moveNum++;
                isWhite = !isWhite;
            }

            string derivedResult = explicitResult ?? DeriveResultTag(board, state);

            // Seven-tag roster
            var defaultTags = new Dictionary<string, string>
            {
                { "Event",  "VKing Chess Game" },
                { "Site",   "?" },
                { "Date",   System.DateTime.UtcNow.ToString("yyyy.MM.dd") },
                { "Round",  "?" },
                { "White",  "?" },
                { "Black",  "?" },
                { "Result", derivedResult }
            };

            if (tags != null)
                foreach (var kv in tags)
                    defaultTags[kv.Key] = kv.Value;

            var sb = new StringBuilder();
            foreach (var kv in defaultTags)
                sb.AppendLine($"[{kv.Key} \"{kv.Value}\"]");

            if (fenStart != FenParser.StartFen)
            {
                sb.AppendLine("[SetUp \"1\"]");
                sb.AppendLine($"[FEN \"{fenStart}\"]");
            }

            sb.AppendLine();
            sb.Append(moveSb);
            sb.Append(defaultTags["Result"]);
            return sb.ToString();
        }

        public static List<string> ExportSanMoves(IReadOnlyList<ChessMove> moves, string fenStart)
        {
            var result = new List<string>(moves.Count);
            var board = new ChessBoard();
            var state = FenParser.Parse(fenStart ?? FenParser.StartFen, board);
            for (int i = 0; i < moves.Count; i++)
            {
                result.Add(MoveToSan(moves[i], board, state));
                MoveExecutor.ApplyMove(board, ref state, moves[i]);
            }
            return result;
        }

        private static string DeriveResultTag(ChessBoard board, GameState state)
        {
            var legal = MoveGenerator.GenerateLegalMoves(board, state);
            if (legal.Count == 0)
            {
                var king = board.FindKing(state.SideToMove);
                bool inCheck = king.IsValid && board.IsAttackedBy(king, MoveGenerator.Opponent(state.SideToMove));
                if (inCheck)
                    return state.SideToMove == ChessColor.White ? "0-1" : "1-0";
                return "1/2-1/2";
            }
            if (state.HalfMoveClock >= 150) return "1/2-1/2";
            return "*";
        }

        // ------------------------------------------------------------------ //
        //  SAN generation
        // ------------------------------------------------------------------ //

        public static string MoveToSan(ChessMove move, ChessBoard board, GameState state)
        {
            var piece = board[move.From];
            if (piece.IsEmpty) return "??";

            var sb = new StringBuilder();

            // Castling (still append '+' or '#' check/mate suffix below)
            if (move.Special == SpecialMoveType.CastleKingside)
            {
                sb.Append("O-O");
            }
            else if (move.Special == SpecialMoveType.CastleQueenside)
            {
                sb.Append("O-O-O");
            }
            else
            {
                bool isCapture = !board[move.To].IsEmpty || move.IsEnPassant;

                // Piece letter
                if (piece.Type != ChessPieceType.Pawn)
                    sb.Append(PieceLetter(piece.Type));

                // Disambiguation
                if (piece.Type != ChessPieceType.Pawn)
                {
                    var ambig = FindAmbiguous(board, state, move, piece.Type, piece.Color);
                    if (ambig.needFile && ambig.needRank)
                    {
                        sb.Append((char)('a' + move.From.File));
                        sb.Append((char)('1' + move.From.Rank));
                    }
                    else if (ambig.needFile)
                        sb.Append((char)('a' + move.From.File));
                    else if (ambig.needRank)
                        sb.Append((char)('1' + move.From.Rank));
                }
                else if (isCapture)
                {
                    sb.Append((char)('a' + move.From.File));
                }

                if (isCapture) sb.Append('x');
                sb.Append(move.To.Algebraic);

                // Promotion
                if (move.IsPromotion)
                    sb.Append('=').Append(PieceLetter(move.PromotionPiece));
            }

            // Check / checkmate suffix — apply the move temporarily
            var testBoard = new ChessBoard(board);
            var testState = state;
            MoveExecutor.ApplyMove(testBoard, ref testState, move);

            var oppKing = testBoard.FindKing(testState.SideToMove);
            if (oppKing.IsValid && testBoard.IsAttackedBy(oppKing, MoveGenerator.Opponent(testState.SideToMove)))
            {
                var legalAfter = MoveGenerator.GenerateLegalMoves(testBoard, testState);
                sb.Append(legalAfter.Count == 0 ? '#' : '+');
            }

            return sb.ToString();
        }

        // ------------------------------------------------------------------ //
        //  SAN parsing
        // ------------------------------------------------------------------ //

        /// <summary>Parses a single SAN move token against the current board and state.</summary>
        public static bool TryParseSan(string rawToken, ChessBoard board, GameState state, out ChessMove move)
        {
            move = default;
            if (string.IsNullOrWhiteSpace(rawToken)) return false;

            string token = rawToken.Trim().TrimEnd('+', '#', '!', '?');
            if (token.Length < 2) return false;

            var legal = MoveGenerator.GenerateLegalMoves(board, state);

            // Castling (letter O or digit 0)
            if (token == "O-O" || token == "0-0")
            {
                foreach (var m in legal)
                    if (m.Special == SpecialMoveType.CastleKingside) { move = m; return true; }
                return false;
            }
            if (token == "O-O-O" || token == "0-0-0")
            {
                foreach (var m in legal)
                    if (m.Special == SpecialMoveType.CastleQueenside) { move = m; return true; }
                return false;
            }

            // Optional promotion suffix (=Q or Q)
            ChessPieceType? promo = null;
            int eqIdx = token.IndexOf('=');
            if (eqIdx >= 0)
            {
                if (eqIdx != token.Length - 2) return false;
                if (!TryParseSanPiece(token[eqIdx + 1], out var pType) || pType == ChessPieceType.King || pType == ChessPieceType.Pawn)
                    return false;
                promo = pType;
                token = token.Substring(0, eqIdx);
            }
            else if (token.Length >= 3 && (token[token.Length - 1] == 'Q' || token[token.Length - 1] == 'R' ||
                                           token[token.Length - 1] == 'B' || token[token.Length - 1] == 'N'))
            {
                TryParseSanPiece(token[token.Length - 1], out var pType);
                promo = pType;
                token = token.Substring(0, token.Length - 1);
            }

            // Leading piece letter (defaults to Pawn)
            ChessPieceType pieceType = ChessPieceType.Pawn;
            int idx = 0;
            if (token.Length > 0 && TryParseSanPiece(token[0], out var leadPiece))
            {
                pieceType = leadPiece;
                idx = 1;
            }

            string body = token.Substring(idx).Replace("x", "");
            if (body.Length < 2) return false;

            var dest = BoardSquare.FromAlgebraic(body.Substring(body.Length - 2, 2));
            if (!dest.IsValid) return false;

            string disambig = body.Substring(0, body.Length - 2);
            int? fromFile = null;
            int? fromRank = null;
            if (disambig.Length == 1)
            {
                if (disambig[0] >= 'a' && disambig[0] <= 'h') fromFile = disambig[0] - 'a';
                else if (disambig[0] >= '1' && disambig[0] <= '8') fromRank = disambig[0] - '1';
                else return false;
            }
            else if (disambig.Length == 2)
            {
                var src = BoardSquare.FromAlgebraic(disambig);
                if (!src.IsValid) return false;
                fromFile = src.File;
                fromRank = src.Rank;
            }
            else if (disambig.Length > 2)
            {
                return false;
            }

            bool matched = false;
            ChessMove match = default;
            bool tokenHasCapture = rawToken.Contains("x");
            foreach (var m in legal)
            {
                var p = board[m.From];
                if (p.Type != pieceType) continue;
                if (m.To != dest) continue;
                if (fromFile.HasValue && m.From.File != fromFile.Value) continue;
                if (fromRank.HasValue && m.From.Rank != fromRank.Value) continue;

                bool isCapture = !board[m.To].IsEmpty || m.IsEnPassant;
                if (tokenHasCapture && !isCapture) continue;

                if (promo.HasValue)
                {
                    if (!m.IsPromotion || m.PromotionPiece != promo.Value) continue;
                }
                else if (m.IsPromotion)
                {
                    continue;
                }

                if (matched) return false; // ambiguous SAN token
                matched = true;
                match = m;
            }

            if (!matched) return false;
            move = match;
            return true;
        }

        private static bool TryParseSanPiece(char c, out ChessPieceType type)
        {
            switch (c)
            {
                case 'N': type = ChessPieceType.Knight; return true;
                case 'B': type = ChessPieceType.Bishop; return true;
                case 'R': type = ChessPieceType.Rook;   return true;
                case 'Q': type = ChessPieceType.Queen;  return true;
                case 'K': type = ChessPieceType.King;   return true;
                default:  type = ChessPieceType.None;   return false;
            }
        }

        // ------------------------------------------------------------------ //
        //  Helpers
        // ------------------------------------------------------------------ //

        private static (bool needFile, bool needRank) FindAmbiguous(
            ChessBoard board, GameState state,
            ChessMove move, ChessPieceType type, ChessColor color)
        {
            bool fileAmbig = false, rankAmbig = false;

            for (int f = 0; f < 8; f++)
            {
                for (int r = 0; r < 8; r++)
                {
                    var sq = new BoardSquare(f, r);
                    if (sq == move.From) continue;
                    var p = board[sq];
                    if (p.Type != type || p.Color != color) continue;

                    // Can this piece also reach move.To legally?
                    var legalMoves = MoveGenerator.GenerateLegalMovesFrom(board, state, sq);
                    bool canReach = false;
                    foreach (var m in legalMoves)
                        if (m.To == move.To) { canReach = true; break; }

                    if (!canReach) continue;

                    if (sq.File == move.From.File) rankAmbig = true;
                    else                            fileAmbig = true;
                }
            }
            return (fileAmbig, rankAmbig);
        }

        private static char PieceLetter(ChessPieceType t) => t switch
        {
            ChessPieceType.Knight => 'N',
            ChessPieceType.Bishop => 'B',
            ChessPieceType.Rook   => 'R',
            ChessPieceType.Queen  => 'Q',
            ChessPieceType.King   => 'K',
            _                     => '?'
        };
    }
}
