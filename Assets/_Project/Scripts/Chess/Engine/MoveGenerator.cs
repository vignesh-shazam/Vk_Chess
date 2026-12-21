using System.Collections.Generic;

namespace ChessRealms.Chess.Engine
{
    /// <summary>
    /// Generates all pseudo-legal and legal moves for a given position.
    ///
    /// "Pseudo-legal" = geometrically correct but may leave own king in check.
    /// "Legal"        = pseudo-legal AND does not leave own king in check.
    ///
    /// All move generation is pure-C# with no Unity dependencies.
    /// </summary>
    public static class MoveGenerator
    {
        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        /// <summary>All legal moves for the side to move.</summary>
        public static List<ChessMove> GenerateLegalMoves(ChessBoard board, GameState state)
        {
            var pseudo = GeneratePseudoLegal(board, state);
            var legal  = new List<ChessMove>(pseudo.Count);

            foreach (var move in pseudo)
                if (IsLegal(board, state, move))
                    legal.Add(move);

            return legal;
        }

        /// <summary>All legal moves from a specific square.</summary>
        public static List<ChessMove> GenerateLegalMovesFrom(
            ChessBoard board, GameState state, BoardSquare from)
        {
            var piece = board[from];
            if (piece.IsEmpty || piece.Color != state.SideToMove)
                return new List<ChessMove>();

            var pseudo = new List<ChessMove>();
            GeneratePieceMovesInto(pseudo, board, state, from, piece);

            var legal = new List<ChessMove>(pseudo.Count);
            foreach (var m in pseudo)
                if (IsLegal(board, state, m))
                    legal.Add(m);

            return legal;
        }

        /// <summary>Returns true if the given move is legal in this position.</summary>
        public static bool IsLegal(ChessBoard board, GameState state, ChessMove move)
        {
            // Apply move on a copy, then check if own king is in check.
            var testBoard = new ChessBoard(board);
            ApplyMoveToBoard(testBoard, state, move);
            var kingSquare = testBoard.FindKing(state.SideToMove);
            if (!kingSquare.IsValid) return false;
            return !testBoard.IsAttackedBy(kingSquare, Opponent(state.SideToMove));
        }

        // ------------------------------------------------------------------ //
        //  Pseudo-legal generation
        // ------------------------------------------------------------------ //

        public static List<ChessMove> GeneratePseudoLegal(ChessBoard board, GameState state)
        {
            var moves = new List<ChessMove>(40);
            for (int f = 0; f < 8; f++)
                for (int r = 0; r < 8; r++)
                {
                    var sq    = new BoardSquare(f, r);
                    var piece = board[sq];
                    if (piece.IsEmpty || piece.Color != state.SideToMove) continue;
                    GeneratePieceMovesInto(moves, board, state, sq, piece);
                }
            return moves;
        }

        // ------------------------------------------------------------------ //
        //  Per-piece generators
        // ------------------------------------------------------------------ //

        private static void GeneratePieceMovesInto(
            List<ChessMove> moves, ChessBoard board, GameState state,
            BoardSquare from, ChessPiece piece)
        {
            switch (piece.Type)
            {
                case ChessPieceType.Pawn:   GeneratePawnMoves(moves, board, state, from, piece.Color);   break;
                case ChessPieceType.Knight: GenerateKnightMoves(moves, board, from, piece.Color);         break;
                case ChessPieceType.Bishop: GenerateSlidingMoves(moves, board, from, piece.Color, true,  false); break;
                case ChessPieceType.Rook:   GenerateSlidingMoves(moves, board, from, piece.Color, false, true);  break;
                case ChessPieceType.Queen:  GenerateSlidingMoves(moves, board, from, piece.Color, true,  true);  break;
                case ChessPieceType.King:   GenerateKingMoves(moves, board, state, from, piece.Color);    break;
            }
        }

        // ---- Pawn ----

        private static void GeneratePawnMoves(
            List<ChessMove> moves, ChessBoard board, GameState state,
            BoardSquare from, ChessColor color)
        {
            int dir       = color == ChessColor.White ? 1 : -1;
            int startRank = color == ChessColor.White ? 1 : 6;
            int promoRank = color == ChessColor.White ? 7 : 0;

            // Single push
            var one = new BoardSquare(from.File, from.Rank + dir);
            if (one.IsValid && board[one].IsEmpty)
            {
                AddPawnMove(moves, from, one, promoRank);

                // Double push from start rank
                if (from.Rank == startRank)
                {
                    var two = new BoardSquare(from.File, from.Rank + 2 * dir);
                    if (two.IsValid && board[two].IsEmpty)
                        moves.Add(new ChessMove(from, two));
                }
            }

            // Diagonal captures
            foreach (int df in new[] { -1, 1 })
            {
                var cap = new BoardSquare(from.File + df, from.Rank + dir);
                if (!cap.IsValid) continue;

                var target = board[cap];
                if (!target.IsEmpty && target.Color != color)
                    AddPawnMove(moves, from, cap, promoRank);
                else if (cap == state.EnPassantTarget && state.EnPassantTarget.IsValid)
                    moves.Add(new ChessMove(from, cap, SpecialMoveType.EnPassant));
            }
        }

        private static void AddPawnMove(
            List<ChessMove> moves, BoardSquare from, BoardSquare to, int promoRank)
        {
            if (to.Rank == promoRank)
            {
                // Promotion — generate all 4 promotion piece options
                moves.Add(new ChessMove(from, to, SpecialMoveType.PawnPromotion, ChessPieceType.Queen));
                moves.Add(new ChessMove(from, to, SpecialMoveType.PawnPromotion, ChessPieceType.Rook));
                moves.Add(new ChessMove(from, to, SpecialMoveType.PawnPromotion, ChessPieceType.Bishop));
                moves.Add(new ChessMove(from, to, SpecialMoveType.PawnPromotion, ChessPieceType.Knight));
            }
            else
            {
                moves.Add(new ChessMove(from, to));
            }
        }

        // ---- Knight ----

        private static readonly (int df, int dr)[] KnightOffsets =
        {
            (1,2),(2,1),(2,-1),(1,-2),(-1,-2),(-2,-1),(-2,1),(-1,2)
        };

        private static void GenerateKnightMoves(
            List<ChessMove> moves, ChessBoard board, BoardSquare from, ChessColor color)
        {
            foreach (var (df, dr) in KnightOffsets)
            {
                var to = new BoardSquare(from.File + df, from.Rank + dr);
                if (!to.IsValid) continue;
                var target = board[to];
                if (target.IsEmpty || target.Color != color)
                    moves.Add(new ChessMove(from, to));
            }
        }

        // ---- Sliding (Bishop, Rook, Queen) ----

        private static readonly (int df, int dr)[] DiagonalDirs  = { (1,1),(1,-1),(-1,1),(-1,-1) };
        private static readonly (int df, int dr)[] StraightDirs  = { (1,0),(-1,0),(0,1),(0,-1) };

        private static void GenerateSlidingMoves(
            List<ChessMove> moves, ChessBoard board, BoardSquare from,
            ChessColor color, bool diagonal, bool straight)
        {
            if (diagonal) AddRayMoves(moves, board, from, color, DiagonalDirs);
            if (straight) AddRayMoves(moves, board, from, color, StraightDirs);
        }

        private static void AddRayMoves(
            List<ChessMove> moves, ChessBoard board, BoardSquare from,
            ChessColor color, (int df, int dr)[] dirs)
        {
            foreach (var (df, dr) in dirs)
            {
                int f = from.File + df, r = from.Rank + dr;
                while (f >= 0 && f < 8 && r >= 0 && r < 8)
                {
                    var to     = new BoardSquare(f, r);
                    var target = board[to];

                    if (target.IsEmpty)
                    {
                        moves.Add(new ChessMove(from, to));
                    }
                    else
                    {
                        if (target.Color != color)
                            moves.Add(new ChessMove(from, to));
                        break;  // blocked
                    }
                    f += df; r += dr;
                }
            }
        }

        // ---- King ----

        private static readonly (int df, int dr)[] KingOffsets =
        {
            (1,0),(-1,0),(0,1),(0,-1),(1,1),(1,-1),(-1,1),(-1,-1)
        };

        private static void GenerateKingMoves(
            List<ChessMove> moves, ChessBoard board, GameState state,
            BoardSquare from, ChessColor color)
        {
            // Normal moves
            foreach (var (df, dr) in KingOffsets)
            {
                var to = new BoardSquare(from.File + df, from.Rank + dr);
                if (!to.IsValid) continue;
                var target = board[to];
                if (target.IsEmpty || target.Color != color)
                    moves.Add(new ChessMove(from, to));
            }

            // Castling
            GenerateCastlingMoves(moves, board, state, from, color);
        }

        private static void GenerateCastlingMoves(
            List<ChessMove> moves, ChessBoard board, GameState state,
            BoardSquare kingSquare, ChessColor color)
        {
            var opp         = Opponent(color);
            int rank        = color == ChessColor.White ? 0 : 7;
            var kingsideMask  = color == ChessColor.White
                ? CastlingRights.WhiteKingside  : CastlingRights.BlackKingside;
            var queensideMask = color == ChessColor.White
                ? CastlingRights.WhiteQueenside : CastlingRights.BlackQueenside;

            // King must not be in check
            if (board.IsAttackedBy(kingSquare, opp)) return;

            // Kingside: squares f and g must be empty and not attacked
            if ((state.Castling & kingsideMask) != 0)
            {
                var f1 = new BoardSquare(5, rank);
                var g1 = new BoardSquare(6, rank);
                if (board[f1].IsEmpty && board[g1].IsEmpty &&
                    !board.IsAttackedBy(f1, opp) && !board.IsAttackedBy(g1, opp))
                {
                    moves.Add(new ChessMove(kingSquare, g1, SpecialMoveType.CastleKingside));
                }
            }

            // Queenside: squares b, c, d must be empty; c and d not attacked
            if ((state.Castling & queensideMask) != 0)
            {
                var b1 = new BoardSquare(1, rank);
                var c1 = new BoardSquare(2, rank);
                var d1 = new BoardSquare(3, rank);
                if (board[b1].IsEmpty && board[c1].IsEmpty && board[d1].IsEmpty &&
                    !board.IsAttackedBy(c1, opp) && !board.IsAttackedBy(d1, opp))
                {
                    moves.Add(new ChessMove(kingSquare, c1, SpecialMoveType.CastleQueenside));
                }
            }
        }

        // ------------------------------------------------------------------ //
        //  Apply move to a board (for legality check only)
        // ------------------------------------------------------------------ //

        public static void ApplyMoveToBoard(ChessBoard board, GameState state, ChessMove move)
        {
            var piece = board[move.From];

            // En passant capture
            if (move.IsEnPassant)
            {
                int dir       = piece.Color == ChessColor.White ? -1 : 1;
                var capSq     = new BoardSquare(move.To.File, move.To.Rank + dir);
                board.RemovePiece(capSq);
            }

            // Castling: also move rook
            if (move.IsCastle)
            {
                bool kingside = move.Special == SpecialMoveType.CastleKingside;
                int  rank     = move.From.Rank;
                var  rookFrom = new BoardSquare(kingside ? 7 : 0, rank);
                var  rookTo   = new BoardSquare(kingside ? 5 : 3, rank);
                board.MovePiece(rookFrom, rookTo);
            }

            // Move piece
            board.MovePiece(move.From, move.To);

            // Promotion: replace pawn with promoted piece
            if (move.IsPromotion)
                board.SetPiece(move.To, move.PromotionPiece, piece.Color);
        }

        // ------------------------------------------------------------------ //
        //  Helpers
        // ------------------------------------------------------------------ //

        public static ChessColor Opponent(ChessColor c) =>
            c == ChessColor.White ? ChessColor.Black : ChessColor.White;
    }
}
