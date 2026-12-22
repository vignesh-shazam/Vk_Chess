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

            var parts = fen.Trim().Split(' ');
            if (parts.Length < 4)
                throw new FormatException($"FEN has fewer than 4 fields: '{fen}'");

            // 1. Piece placement
            board.Clear();
            ParsePiecePlacement(parts[0], board);

            // 2. Active color
            var side = ParseSide(parts[1]);

            // 3. Castling availability
            var castling = ParseCastling(parts[2]);

            // 4. En passant target
            var ep = ParseEnPassant(parts[3]);

            // 5. Half-move clock (optional)
            int halfMove = 0;
            if (parts.Length > 4 && int.TryParse(parts[4], out int hm)) halfMove = hm;

            // 6. Full-move number (optional)
            int fullMove = 1;
            if (parts.Length > 5 && int.TryParse(parts[5], out int fm)) fullMove = fm;

            return new GameState(side, castling, ep, halfMove, fullMove);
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
            int rank = 7, file = 0;
            foreach (char c in placement)
            {
                if (c == '/')
                {
                    rank--;
                    file = 0;
                }
                else if (char.IsDigit(c))
                {
                    file += c - '0';
                }
                else
                {
                    if (file >= 8 || rank < 0)
                        throw new FormatException($"FEN placement out of bounds at char '{c}'");

                    var sq    = new BoardSquare(file, rank);
                    var color = char.IsUpper(c) ? ChessColor.White : ChessColor.Black;
                    var type  = CharToPieceType(char.ToLower(c));
                    board.SetPiece(sq, type, color);
                    file++;
                }
            }
        }

        private static ChessColor ParseSide(string s) =>
            s == "w" ? ChessColor.White :
            s == "b" ? ChessColor.Black :
            throw new FormatException($"Invalid active color: '{s}'");

        private static CastlingRights ParseCastling(string s)
        {
            if (s == "-") return CastlingRights.None;
            var r = CastlingRights.None;
            if (s.Contains('K')) r |= CastlingRights.WhiteKingside;
            if (s.Contains('Q')) r |= CastlingRights.WhiteQueenside;
            if (s.Contains('k')) r |= CastlingRights.BlackKingside;
            if (s.Contains('q')) r |= CastlingRights.BlackQueenside;
            return r;
        }

        private static BoardSquare ParseEnPassant(string s)
        {
            if (s == "-") return BoardSquare.Invalid;
            var sq = BoardSquare.FromAlgebraic(s);
            if (!sq.IsValid) throw new FormatException($"Invalid en passant square: '{s}'");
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
