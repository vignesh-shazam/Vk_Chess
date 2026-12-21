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
            Dictionary<string, string> tags = null)
        {
            var sb = new StringBuilder();

            // Seven-tag roster
            var defaultTags = new Dictionary<string, string>
            {
                { "Event",  "Chess Realms 3D Game" },
                { "Site",   "?" },
                { "Date",   System.DateTime.UtcNow.ToString("yyyy.MM.dd") },
                { "Round",  "?" },
                { "White",  "?" },
                { "Black",  "?" },
                { "Result", "*" }
            };

            if (tags != null)
                foreach (var kv in tags)
                    defaultTags[kv.Key] = kv.Value;

            foreach (var kv in defaultTags)
                sb.AppendLine($"[{kv.Key} \"{kv.Value}\"]");

            if (fenStart != FenParser.StartFen)
            {
                sb.AppendLine($"[SetUp \"1\"]");
                sb.AppendLine($"[FEN \"{fenStart}\"]");
            }

            sb.AppendLine();

            // Replay moves to generate SAN
            var board = new ChessBoard();
            var state = FenParser.Parse(fenStart, board);
            int moveNum = state.FullMoveNumber;
            bool isWhite = state.SideToMove == ChessColor.White;

            for (int i = 0; i < moves.Count; i++)
            {
                if (isWhite) sb.Append($"{moveNum}. ");

                var san = MoveToSan(moves[i], board, state);
                sb.Append(san);
                sb.Append(' ');

                // Apply move to track positions
                MoveExecutor.ApplyMove(board, ref state, moves[i]);

                if (!isWhite) moveNum++;
                isWhite = !isWhite;
            }

            sb.Append(defaultTags["Result"]);
            return sb.ToString();
        }

        // ------------------------------------------------------------------ //
        //  SAN generation
        // ------------------------------------------------------------------ //

        public static string MoveToSan(ChessMove move, ChessBoard board, GameState state)
        {
            var piece = board[move.From];
            if (piece.IsEmpty) return "??";

            // Castling
            if (move.Special == SpecialMoveType.CastleKingside)  return "O-O";
            if (move.Special == SpecialMoveType.CastleQueenside) return "O-O-O";

            var sb = new StringBuilder();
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
                // Pawn capture: include source file
                sb.Append((char)('a' + move.From.File));
            }

            if (isCapture) sb.Append('x');
            sb.Append(move.To.Algebraic);

            // Promotion
            if (move.IsPromotion)
                sb.Append('=').Append(PieceLetter(move.PromotionPiece));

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
