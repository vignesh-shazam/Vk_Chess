namespace ChessRealms.Chess.Engine
{
    /// <summary>
    /// Immutable snapshot of all game-state variables that are NOT on the board.
    /// Stored in the undo stack alongside a board snapshot so any position
    /// can be fully restored.
    /// </summary>
    public sealed class GameState
    {
        public ChessColor SideToMove      { get; }
        public CastlingRights Castling     { get; }
        public BoardSquare EnPassantTarget { get; }   // Invalid = no en passant
        public int HalfMoveClock          { get; }
        public int FullMoveNumber         { get; }

        public GameState(
            ChessColor     side,
            CastlingRights castling,
            BoardSquare    epTarget,
            int            halfMove,
            int            fullMove)
        {
            SideToMove      = side;
            Castling        = castling;
            EnPassantTarget = epTarget;
            HalfMoveClock   = halfMove;
            FullMoveNumber  = fullMove;
        }

        /// <summary>Standard starting position state.</summary>
        public static GameState StartPosition() => new(
            ChessColor.White,
            CastlingRights.All,
            BoardSquare.Invalid,
            0, 1);

        public GameState WithSide(ChessColor s)       => new(s, Castling, EnPassantTarget, HalfMoveClock, FullMoveNumber);
        public GameState WithCastling(CastlingRights c) => new(SideToMove, c, EnPassantTarget, HalfMoveClock, FullMoveNumber);
        public GameState WithEP(BoardSquare ep)       => new(SideToMove, Castling, ep, HalfMoveClock, FullMoveNumber);
        public GameState WithClocks(int half, int full) => new(SideToMove, Castling, EnPassantTarget, half, full);
    }

    /// <summary>Castling availability flags.</summary>
    [System.Flags]
    public enum CastlingRights
    {
        None          = 0,
        WhiteKingside  = 1 << 0,
        WhiteQueenside = 1 << 1,
        BlackKingside  = 1 << 2,
        BlackQueenside = 1 << 3,
        All            = WhiteKingside | WhiteQueenside | BlackKingside | BlackQueenside
    }
}
