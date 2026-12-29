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
            var legal = new List<ChessMove>(40);
            GenerateLegalMovesInto(board, state, legal);
            return legal;
        }

        /// <summary>Populates <paramref name="legalMoves"/> with all legal moves using minimal allocations.</summary>
        public static void GenerateLegalMovesInto(
            ChessBoard board, GameState state, List<ChessMove> legalMoves,
            List<ChessMove> pseudoScratch = null, ChessBoard boardScratch = null)
        {
            legalMoves.Clear();
            var pseudo = pseudoScratch ?? new List<ChessMove>(64);
            GeneratePseudoLegalInto(board, state, pseudo);

            var scratch = boardScratch ?? new ChessBoard();
            for (int i = 0; i < pseudo.Count; i++)
            {
                var move = pseudo[i];
                if (IsLegalInternal(board, state, move, scratch))
                    legalMoves.Add(move);
            }
        }

        /// <summary>All legal moves from a specific square.</summary>
        public static List<ChessMove> GenerateLegalMovesFrom(
            ChessBoard board, GameState state, BoardSquare from)
        {
            var legal = new List<ChessMove>();
            if (!from.IsValid) return legal;

            var piece = board[from];
            if (piece.IsEmpty || piece.Color != state.SideToMove)
                return legal;

            var pseudo = new List<ChessMove>(16);
            GeneratePieceMovesInto(pseudo, board, state, from, piece);

            var scratch = new ChessBoard();
            for (int i = 0; i < pseudo.Count; i++)
            {
                var m = pseudo[i];
                if (IsLegalInternal(board, state, m, scratch))
                    legal.Add(m);
            }

            return legal;
        }

        /// <summary>Returns true if the side to move has at least one legal en passant capture.</summary>
        public static bool HasLegalEnPassantCapture(ChessBoard board, GameState state)
        {
            var ep = state.EnPassantTarget;
            if (!ep.IsValid || !board[ep].IsEmpty) return false;

            int attackerRank = state.SideToMove == ChessColor.White ? 4 : 3;
            int expectedEpRank = state.SideToMove == ChessColor.White ? 5 : 2;
            if (ep.Rank != expectedEpRank) return false;

            var capturedPawn = board[ep.File, attackerRank];
            if (capturedPawn.Type != ChessPieceType.Pawn || capturedPawn.Color == state.SideToMove)
                return false;

            var scratch = new ChessBoard();
            for (int df = -1; df <= 1; df += 2)
            {
                var from = new BoardSquare(ep.File + df, attackerRank);
                if (!from.IsValid) continue;
                var p = board[from];
                if (p.Type != ChessPieceType.Pawn || p.Color != state.SideToMove) continue;

                var move = new ChessMove(from, ep, SpecialMoveType.EnPassant);
                if (IsLegalInternal(board, state, move, scratch))
                    return true;
            }
            return false;
        }

        /// <summary>Counts leaf nodes at <paramref name="depth"/> using reversible in-place moves.</summary>
        public static long Perft(ChessBoard board, GameState state, int depth)
        {
            if (depth <= 0) return 1L;

            var workBoard = new ChessBoard(board);
            var legalBuffers = new List<ChessMove>[depth + 1];
            var pseudoBuffers = new List<ChessMove>[depth + 1];
            for (int i = 0; i <= depth; i++)
            {
                legalBuffers[i] = new List<ChessMove>(64);
                pseudoBuffers[i] = new List<ChessMove>(80);
            }
            var scratchBoard = new ChessBoard();
            return PerftRecursive(workBoard, state, depth, legalBuffers, pseudoBuffers, scratchBoard);
        }

        private static long PerftRecursive(
            ChessBoard board, GameState state, int depth,
            List<ChessMove>[] legalBuffers, List<ChessMove>[] pseudoBuffers, ChessBoard scratchBoard)
        {
            var moves = legalBuffers[depth];
            GenerateLegalMovesInto(board, state, moves, pseudoBuffers[depth], scratchBoard);
            if (depth == 1) return moves.Count;

            long nodes = 0;
            for (int i = 0; i < moves.Count; i++)
            {
                var move = moves[i];
                var undo = MoveExecutor.ApplyMoveInPlace(board, ref state, move);
                nodes += PerftRecursive(board, state, depth - 1, legalBuffers, pseudoBuffers, scratchBoard);
                MoveExecutor.UnmakeMoveInPlace(board, ref state, move, in undo);
            }
            return nodes;
        }

        /// <summary>Returns true if the given move is legal in this position.</summary>
        public static bool IsLegal(ChessBoard board, GameState state, ChessMove move)
        {
            if (!move.From.IsValid || !move.To.IsValid || move.From == move.To) return false;
            var piece = board[move.From];
            if (piece.IsEmpty || piece.Color != state.SideToMove) return false;

            // Never permit capturing the enemy king
            var target = board[move.To];
            if (!target.IsEmpty && (target.Color == state.SideToMove || target.Type == ChessPieceType.King))
                return false;

            if (move.IsPromotion && !IsValidPromotionPiece(move.PromotionPiece))
                return false;

            return IsLegalInternal(board, state, move, new ChessBoard());
        }

        private static bool IsLegalInternal(ChessBoard board, GameState state, ChessMove move, ChessBoard testBoard)
        {
            var target = board[move.To];
            if (target.Type == ChessPieceType.King) return false;

            if (move.IsPromotion && !IsValidPromotionPiece(move.PromotionPiece))
                return false;

            testBoard.CopyFrom(board);
            ApplyMoveToBoard(testBoard, state, move);
            var kingSquare = testBoard.FindKing(state.SideToMove);
            if (!kingSquare.IsValid) return false;
            return !testBoard.IsAttackedBy(kingSquare, Opponent(state.SideToMove));
        }

        public static bool IsValidPromotionPiece(ChessPieceType type) =>
            type == ChessPieceType.Queen ||
            type == ChessPieceType.Rook ||
            type == ChessPieceType.Bishop ||
            type == ChessPieceType.Knight;

        // ------------------------------------------------------------------ //
        //  Pseudo-legal generation
        // ------------------------------------------------------------------ //

        public static List<ChessMove> GeneratePseudoLegal(ChessBoard board, GameState state)
        {
            var moves = new List<ChessMove>(40);
            GeneratePseudoLegalInto(board, state, moves);
            return moves;
        }

        public static void GeneratePseudoLegalInto(ChessBoard board, GameState state, List<ChessMove> moves)
        {
            moves.Clear();
            for (int f = 0; f < 8; f++)
                for (int r = 0; r < 8; r++)
                {
                    var sq    = new BoardSquare(f, r);
                    var piece = board[sq];
                    if (piece.IsEmpty || piece.Color != state.SideToMove) continue;
                    GeneratePieceMovesInto(moves, board, state, sq, piece);
                }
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

            // Diagonal captures (zero allocation)
            for (int df = -1; df <= 1; df += 2)
            {
                var cap = new BoardSquare(from.File + df, from.Rank + dir);
                if (!cap.IsValid) continue;

                var target = board[cap];
                if (!target.IsEmpty && target.Color != color)
                {
                    if (target.Type != ChessPieceType.King)
                        AddPawnMove(moves, from, cap, promoRank);
                }
                else if (cap == state.EnPassantTarget && state.EnPassantTarget.IsValid && target.IsEmpty)
                {
                    int expectedEpRank = color == ChessColor.White ? 5 : 2;
                    var capturedPawn = board[cap.File, from.Rank];
                    if (cap.Rank == expectedEpRank &&
                        capturedPawn.Type == ChessPieceType.Pawn &&
                        capturedPawn.Color != color)
                    {
                        moves.Add(new ChessMove(from, cap, SpecialMoveType.EnPassant));
                    }
                }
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
                if (target.IsEmpty || (target.Color != color && target.Type != ChessPieceType.King))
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
                        if (target.Color != color && target.Type != ChessPieceType.King)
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
                if (target.IsEmpty || (target.Color != color && target.Type != ChessPieceType.King))
                    moves.Add(new ChessMove(from, to));
            }

            // Castling
            GenerateCastlingMoves(moves, board, state, from, color);
        }

        private static void GenerateCastlingMoves(
            List<ChessMove> moves, ChessBoard board, GameState state,
            BoardSquare kingSquare, ChessColor color)
        {
            var opp           = Opponent(color);
            int rank          = color == ChessColor.White ? 0 : 7;
            // King must actually be on its home square (e1 / e8)
            if (kingSquare.File != 4 || kingSquare.Rank != rank) return;

            var kingsideMask  = color == ChessColor.White
                ? CastlingRights.WhiteKingside  : CastlingRights.BlackKingside;
            var queensideMask = color == ChessColor.White
                ? CastlingRights.WhiteQueenside : CastlingRights.BlackQueenside;

            // King must not be in check
            if (board.IsAttackedBy(kingSquare, opp)) return;

            // Kingside: rook must sit on h-file, squares f and g empty and not attacked
            if ((state.Castling & kingsideMask) != 0)
            {
                var h1 = new BoardSquare(7, rank);
                var rook = board[h1];
                var f1 = new BoardSquare(5, rank);
                var g1 = new BoardSquare(6, rank);
                if (rook.Type == ChessPieceType.Rook && rook.Color == color &&
                    board[f1].IsEmpty && board[g1].IsEmpty &&
                    !board.IsAttackedBy(f1, opp) && !board.IsAttackedBy(g1, opp))
                {
                    moves.Add(new ChessMove(kingSquare, g1, SpecialMoveType.CastleKingside));
                }
            }

            // Queenside: rook must sit on a-file, squares b, c, d empty; c and d not attacked
            if ((state.Castling & queensideMask) != 0)
            {
                var a1 = new BoardSquare(0, rank);
                var rook = board[a1];
                var b1 = new BoardSquare(1, rank);
                var c1 = new BoardSquare(2, rank);
                var d1 = new BoardSquare(3, rank);
                if (rook.Type == ChessPieceType.Rook && rook.Color == color &&
                    board[b1].IsEmpty && board[c1].IsEmpty && board[d1].IsEmpty &&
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
