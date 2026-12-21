using System.Collections.Generic;

namespace ChessRealms.Chess
{
    /// <summary>
    /// Contract for the chess rules engine. All legal move generation, state
    /// queries and game-state transitions go through this interface.
    /// The implementation (Phase 05) must pass all unit tests defined in
    /// Assets/_Project/Tests/EditMode/ChessRulesTests.cs.
    ///
    /// IMPORTANT: The engine is the authority on legality. No other system
    /// (animation, UI, networking) may accept or reject moves independently.
    /// </summary>
    public interface IChessEngine
    {
        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //

        /// <summary>Current position as a FEN string.</summary>
        string CurrentFEN { get; }

        /// <summary>Side to move.</summary>
        ChessColor SideToMove { get; }

        /// <summary>Current half-move clock (for 50-move rule).</summary>
        int HalfMoveClock { get; }

        /// <summary>Full move number.</summary>
        int FullMoveNumber { get; }

        /// <summary>True when the side to move is in check.</summary>
        bool IsInCheck { get; }

        /// <summary>True when the position is checkmate.</summary>
        bool IsCheckmate { get; }

        /// <summary>True when the position is stalemate.</summary>
        bool IsStalemate { get; }

        /// <summary>True when a draw condition applies (excludes stalemate).</summary>
        bool IsDraw { get; }

        /// <summary>Reason for draw. None if game is ongoing.</summary>
        DrawReason DrawReason { get; }

        /// <summary>True when the game is over (mate, stalemate, draw).</summary>
        bool IsGameOver { get; }

        /// <summary>Result of the game, or GameResult.None if ongoing.</summary>
        GameResult Result { get; }

        // ------------------------------------------------------------------ //
        //  Board query
        // ------------------------------------------------------------------ //

        ChessPiece GetPiece(BoardSquare square);

        List<BoardSquare> GetLegalDestinations(BoardSquare from);

        bool IsLegalMove(ChessMove move);

        // ------------------------------------------------------------------ //
        //  Move execution
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Apply a legal move. Returns false if the move is illegal.
        /// Caller must check IsLegalMove or handle the false return.
        /// </summary>
        bool TryMakeMove(ChessMove move);

        // ------------------------------------------------------------------ //
        //  History & serialization
        // ------------------------------------------------------------------ //

        /// <summary>All moves played so far.</summary>
        IReadOnlyList<ChessMove> MoveHistory { get; }

        /// <summary>Undo the last move. Returns false if no moves to undo.</summary>
        bool TryUndoMove();

        /// <summary>Load a position from FEN. Returns false on parse error.</summary>
        bool LoadFEN(string fen);

        /// <summary>Load a game from PGN. Returns false on parse error.</summary>
        bool LoadPGN(string pgn);

        /// <summary>Export the game as PGN.</summary>
        string ExportPGN();

        // ------------------------------------------------------------------ //
        //  Reset
        // ------------------------------------------------------------------ //

        /// <summary>Reset to the standard starting position.</summary>
        void Reset();
    }
}
