namespace ChessRealms.Chess.Engine
{
    /// <summary>
    /// Applies a legal move to the board and updates all game-state variables:
    /// castling rights, en passant target, half-move clock, full-move number,
    /// and side to move.
    ///
    /// Separated from MoveGenerator so the generator can remain stateless.
    /// </summary>
    public static class MoveExecutor
    {
        /// <summary>Reversible snapshot for zero-allocation in-place move execution.</summary>
        public readonly struct MoveUndo
        {
            public readonly ChessPiece MovedPiece;
            public readonly ChessPiece CapturedPiece;
            public readonly BoardSquare CapturedSquare;
            public readonly GameState PrevState;

            public MoveUndo(ChessPiece moved, ChessPiece captured, BoardSquare capturedSq, GameState prevState)
            {
                MovedPiece = moved;
                CapturedPiece = captured;
                CapturedSquare = capturedSq;
                PrevState = prevState;
            }
        }

        public static void ApplyMove(ChessBoard board, ref GameState state, ChessMove move)
        {
            ApplyMoveInPlace(board, ref state, move);
        }

        /// <summary>Applies a move in place with zero heap allocation (aside from immutable GameState), returning undo info.</summary>
        public static MoveUndo ApplyMoveInPlace(ChessBoard board, ref GameState state, ChessMove move)
        {
            var prevState  = state;
            var piece      = board[move.From];
            bool isPawn    = piece.Type == ChessPieceType.Pawn;

            BoardSquare capSq = move.To;
            ChessPiece captured;
            if (move.IsEnPassant)
            {
                int dir = piece.Color == ChessColor.White ? -1 : 1;
                capSq = new BoardSquare(move.To.File, move.To.Rank + dir);
                captured = board[capSq];
            }
            else
            {
                captured = board[move.To];
            }

            bool isCapture = !captured.IsEmpty || move.IsEnPassant;

            // ---- Update board ----
            MoveGenerator.ApplyMoveToBoard(board, state, move);

            // ---- Castling rights ----
            var castling = UpdateCastlingRights(state.Castling, move.From, move.To);

            // ---- En passant target ----
            var ep = BoardSquare.Invalid;
            if (isPawn && System.Math.Abs(move.To.Rank - move.From.Rank) == 2)
            {
                int epRank = (move.From.Rank + move.To.Rank) / 2;
                ep = new BoardSquare(move.From.File, epRank);
            }

            // ---- Clocks ----
            int halfMove = (isPawn || isCapture) ? 0 : state.HalfMoveClock + 1;
            int fullMove = state.FullMoveNumber + (state.SideToMove == ChessColor.Black ? 1 : 0);

            // ---- Side to move ----
            var nextSide = MoveGenerator.Opponent(state.SideToMove);

            state = new GameState(nextSide, castling, ep, halfMove, fullMove);
            return new MoveUndo(piece, captured, capSq, prevState);
        }

        /// <summary>Reverses a move previously applied with ApplyMoveInPlace.</summary>
        public static void UnmakeMoveInPlace(ChessBoard board, ref GameState state, ChessMove move, in MoveUndo undo)
        {
            state = undo.PrevState;

            if (move.IsCastle)
            {
                bool kingside = move.Special == SpecialMoveType.CastleKingside;
                int  rank     = move.From.Rank;
                var  rookFrom = new BoardSquare(kingside ? 7 : 0, rank);
                var  rookTo   = new BoardSquare(kingside ? 5 : 3, rank);
                board.MovePiece(rookTo, rookFrom);
            }

            board[move.From] = undo.MovedPiece;

            if (move.IsEnPassant)
            {
                board[move.To] = ChessPiece.Empty;
                board[undo.CapturedSquare] = undo.CapturedPiece;
            }
            else
            {
                board[move.To] = undo.CapturedPiece;
            }
        }

        // ------------------------------------------------------------------ //
        //  Castling rights updates
        // ------------------------------------------------------------------ //

        private static CastlingRights UpdateCastlingRights(
            CastlingRights rights, BoardSquare from, BoardSquare to)
        {
            // If a king moves, lose both castling rights for that colour.
            // If a rook moves from its home square, lose that side's right.
            // If a rook is captured on its home square, lose that right.

            const int A1 = 0, H1 = 7, A8 = 56, H8 = 63;
            int fromIdx = from.File + from.Rank * 8;
            int toIdx   = to.File   + to.Rank   * 8;

            // King moves
            if (fromIdx == 4 + 0 * 8) // e1
                rights &= ~(CastlingRights.WhiteKingside | CastlingRights.WhiteQueenside);
            if (fromIdx == 4 + 7 * 8) // e8
                rights &= ~(CastlingRights.BlackKingside | CastlingRights.BlackQueenside);

            // Rook moves / captures
            if (fromIdx == A1 || toIdx == A1) rights &= ~CastlingRights.WhiteQueenside;
            if (fromIdx == H1 || toIdx == H1) rights &= ~CastlingRights.WhiteKingside;
            if (fromIdx == A8 || toIdx == A8) rights &= ~CastlingRights.BlackQueenside;
            if (fromIdx == H8 || toIdx == H8) rights &= ~CastlingRights.BlackKingside;

            return rights;
        }
    }
}
