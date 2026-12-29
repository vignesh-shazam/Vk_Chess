using System;
using ChessRealms.Chess.Engine;

namespace ChessRealms.Chess.Notation
{
    /// <summary>
    /// Parses and generates FEN (Forsyth-Edwards Notation) strings.
    /// FEN format: "ppbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1"
    /// </summary>
    public static class FenParser
    {
        public const string StartFen =
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

        // ------------------------------------------------------------------ //
        //  Parse
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Populates board and returns GameState from a FEN string.
        /// Throws FormatException on invalid FEN.
        /// </summary>
        public static GameState Parse(string fen, ChessBoard board)
        {
            if (string.IsNullOrWhiteSpace(fen))
                throw new FormatException("FEN string is null or empty.");

            var parts = fen.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 4 || parts.Length > 6)
                throw new FormatException($"FEN must have 4 to 6 fields, got {parts.Length}: '{fen}'");

            // 1. Piece placement
            board.Clear();
            ParsePiecePlacement(parts[0], board);

            // 2. Active color
            var side = ParseSide(parts[1]);

            // 3. Castling availability
            var castling = ParseCastling(parts[2]);

            // 4. En passant target (must be empty and on expected rank for side to move)
            var ep = ParseEnPassant(parts[3], side, board);

            // 5. Half-move clock (optional, must be >= 0)
            int halfMove = 0;
            if (parts.Length > 4)
            {
                if (!int.TryParse(parts[4], out halfMove) || halfMove < 0)
                    throw new FormatException($"Invalid half-move clock: '{parts[4]}'");
            }

            // 6. Full-move number (optional, must be >= 1)
            int fullMove = 1;
            if (parts.Length > 5)
            {
                if (!int.TryParse(parts[5], out fullMove) || fullMove < 1)
                    throw new FormatException($"Invalid full-move number: '{parts[5]}'");
            }

            return new GameState(side, castling, ep, halfMove, fullMove);
        }

        /// <summary>Validates that a parsed board contains exactly one king of each color.</summary>
        public static bool HasValidKings(ChessBoard board)
        {
            int wKings = 0, bKings = 0;
            for (int f = 0; f < 8; f++)
            {
                for (int r = 0; r < 8; r++)
                {
                    var p = board[f, r];
                    if (p.Type != ChessPieceType.King) continue;
                    if (p.Color == ChessColor.White) wKings++;
                    else bKings++;
                }
            }
            return wKings == 1 && bKings == 1;
        }

        // ------------------------------------------------------------------ //
        //  Generate
        // ------------------------------------------------------------------ //

        public static string Generate(ChessBoard board, GameState state)
        {
            return string.Join(" ", new[]
            {
                GeneratePiecePlacement(board),
                state.SideToMove == ChessColor.White ? "w" : "b",
                GenerateCastling(state.Castling),
                state.EnPassantTarget.IsValid ? state.EnPassantTarget.Algebraic : "-",
                state.HalfMoveClock.ToString(),
                state.FullMoveNumber.ToString()
            });
        }

        // ------------------------------------------------------------------ //
        //  Internals — parse
        // ------------------------------------------------------------------ //

        private static void ParsePiecePlacement(string placement, ChessBoard board)
        {
            var ranks = placement.Split('/');
            if (ranks.Length != 8)
                throw new FormatException($"FEN placement must have 8 ranks, got {ranks.Length}");

            for (int i = 0; i < 8; i++)
            {
                int rank = 7 - i;
                int file = 0;
                string rankStr = ranks[i];
                if (rankStr.Length == 0)
                    throw new FormatException($"FEN rank {8 - i} is empty");

                foreach (char c in rankStr)
                {
                    if (c >= '1' && c <= '8')
                    {
                        file += c - '0';
                        if (file > 8)
                            throw new FormatException($"FEN rank {8 - i} exceeds 8 squares: '{rankStr}'");
                    }
                    else
                    {
                        if (file >= 8)
                            throw new FormatException($"FEN placement out of bounds at char '{c}'");

                        var sq    = new BoardSquare(file, rank);
                        var color = char.IsUpper(c) ? ChessColor.White : ChessColor.Black;
                        var type  = CharToPieceType(char.ToLower(c));
                        board.SetPiece(sq, type, color);
                        file++;
                    }
                }

                if (file != 8)
                    throw new FormatException($"FEN rank {8 - i} has {file} squares instead of 8: '{rankStr}'");
            }
        }

        private static ChessColor ParseSide(string s) =>
            s == "w" ? ChessColor.White :
            s == "b" ? ChessColor.Black :
            throw new FormatException($"Invalid active color: '{s}'");

        private static CastlingRights ParseCastling(string s)
        {
            if (string.IsNullOrEmpty(s))
                throw new FormatException("Castling availability field is empty.");
            if (s == "-") return CastlingRights.None;

            var r = CastlingRights.None;
            foreach (char c in s)
            {
                CastlingRights bit = c switch
                {
                    'K' => CastlingRights.WhiteKingside,
                    'Q' => CastlingRights.WhiteQueenside,
                    'k' => CastlingRights.BlackKingside,
                    'q' => CastlingRights.BlackQueenside,
                    _   => throw new FormatException($"Invalid castling char '{c}' in '{s}'")
                };
                if ((r & bit) != 0)
                    throw new FormatException($"Duplicate castling flag '{c}' in '{s}'");
                r |= bit;
            }
            return r;
        }

        private static BoardSquare ParseEnPassant(string s, ChessColor sideToMove, ChessBoard board)
        {
            if (s == "-") return BoardSquare.Invalid;
            var sq = BoardSquare.FromAlgebraic(s);
            if (!sq.IsValid)
                throw new FormatException($"Invalid en passant square: '{s}'");
            int expectedRank = sideToMove == ChessColor.White ? 5 : 2;
            if (sq.Rank != expectedRank)
                throw new FormatException($"Invalid en passant rank for {sideToMove}: '{s}'");
            if (!board[sq].IsEmpty)
                throw new FormatException($"En passant target square is occupied: '{s}'");
            return sq;
        }

        // ------------------------------------------------------------------ //
        //  Internals — generate
        // ------------------------------------------------------------------ //

        private static string GeneratePiecePlacement(ChessBoard board)
        {
            var sb = new System.Text.StringBuilder();
            for (int r = 7; r >= 0; r--)
            {
                int empty = 0;
                for (int f = 0; f < 8; f++)
                {
                    var p = board[f, r];
                    if (p.IsEmpty) { empty++; continue; }
                    if (empty > 0) { sb.Append(empty); empty = 0; }
                    sb.Append(PieceTypeToChar(p));
                }
                if (empty > 0) sb.Append(empty);
                if (r > 0) sb.Append('/');
            }
            return sb.ToString();
        }

        private static string GenerateCastling(CastlingRights r)
        {
            if (r == CastlingRights.None) return "-";
            var sb = new System.Text.StringBuilder();
            if ((r & CastlingRights.WhiteKingside)  != 0) sb.Append('K');
            if ((r & CastlingRights.WhiteQueenside) != 0) sb.Append('Q');
            if ((r & CastlingRights.BlackKingside)  != 0) sb.Append('k');
            if ((r & CastlingRights.BlackQueenside) != 0) sb.Append('q');
            return sb.ToString();
        }

        // ------------------------------------------------------------------ //
        //  Char ↔ PieceType helpers
        // ------------------------------------------------------------------ //

        private static ChessPieceType CharToPieceType(char c) => c switch
        {
            'p' => ChessPieceType.Pawn,
            'n' => ChessPieceType.Knight,
            'b' => ChessPieceType.Bishop,
            'r' => ChessPieceType.Rook,
            'q' => ChessPieceType.Queen,
            'k' => ChessPieceType.King,
            _   => throw new FormatException($"Unknown piece char: '{c}'")
        };

        private static char PieceTypeToChar(ChessPiece p)
        {
            char c = p.Type switch
            {
                ChessPieceType.Pawn   => 'p',
                ChessPieceType.Knight => 'n',
                ChessPieceType.Bishop => 'b',
                ChessPieceType.Rook   => 'r',
                ChessPieceType.Queen  => 'q',
                ChessPieceType.King   => 'k',
                _                     => '?'
            };
            return p.Color == ChessColor.White ? char.ToUpper(c) : c;
        }
    }
}
