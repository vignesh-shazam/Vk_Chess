using System.Collections.Generic;

namespace ChessRealms.Chess.Engine
{
    /// <summary>
    /// Tracks position history for threefold/fivefold repetition detection and
    /// the undo stack.
    ///
    /// Repetition key uses FIDE 4-field identity:
    ///   piece placement + side to move + castling rights + en passant target
    ///   (included ONLY when a legal en passant capture is actually available).
    /// </summary>
    public sealed class PositionHistory
    {
        private readonly struct UndoEntry
        {
            public readonly ChessBoard Board;
            public readonly GameState State;
            public readonly ChessPiece Captured;
            public readonly string RepetitionKey;

            public UndoEntry(ChessBoard board, GameState state, ChessPiece captured, string repetitionKey)
            {
                Board = board;
                State = state;
                Captured = captured;
                RepetitionKey = repetitionKey;
            }
        }

        // Undo stack: each entry stores board snapshot, game state, captured piece, and pushed position key.
        private readonly Stack<UndoEntry> _undoStack = new();

        // Repetition counter: maps canonical 4-field position key → occurrence count.
        private readonly Dictionary<string, int> _repetitions = new();

        // ------------------------------------------------------------------ //
        //  Undo stack
        // ------------------------------------------------------------------ //

        public void Push(ChessBoard board, GameState state)
            => Push(board, state, ChessPiece.Empty, null);

        public void Push(ChessBoard board, GameState state, ChessPiece captured, string repetitionKey)
        {
            _undoStack.Push(new UndoEntry(new ChessBoard(board), state, captured, repetitionKey));
        }

        public bool TryPop(out ChessBoard board, out GameState state)
            => TryPop(out board, out state, out _, out _);

        public bool TryPop(
            out ChessBoard board,
            out GameState state,
            out ChessPiece captured,
            out string repetitionKey)
        {
            if (_undoStack.Count == 0)
            {
                board = null;
                state = null;
                captured = ChessPiece.Empty;
                repetitionKey = null;
                return false;
            }

            var entry = _undoStack.Pop();
            board = entry.Board;
            state = entry.State;
            captured = entry.Captured;
            repetitionKey = entry.RepetitionKey;
            return true;
        }

        public int UndoDepth => _undoStack.Count;

        // ------------------------------------------------------------------ //
        //  Repetition detection
        // ------------------------------------------------------------------ //

        /// <summary>Builds a canonical 4-field FIDE position key.</summary>
        public static string BuildRepetitionKey(ChessBoard board, GameState state)
        {
            string side = state.SideToMove == ChessColor.White ? "w" : "b";
            string castling = FormatCastling(state.Castling);
            string ep = (state.EnPassantTarget.IsValid && MoveGenerator.HasLegalEnPassantCapture(board, state))
                ? state.EnPassantTarget.Algebraic
                : "-";
            return $"{board.BuildPlacementKey()} {side} {castling} {ep}";
        }

        private static string FormatCastling(CastlingRights r)
        {
            if (r == CastlingRights.None) return "-";
            char[] buf = new char[4];
            int n = 0;
            if ((r & CastlingRights.WhiteKingside)  != 0) buf[n++] = 'K';
            if ((r & CastlingRights.WhiteQueenside) != 0) buf[n++] = 'Q';
            if ((r & CastlingRights.BlackKingside)  != 0) buf[n++] = 'k';
            if ((r & CastlingRights.BlackQueenside) != 0) buf[n++] = 'q';
            return new string(buf, 0, n);
        }

        /// <summary>Record the current position key; returns new occurrence count.</summary>
        public int RecordPosition(string positionKey)
        {
            if (string.IsNullOrEmpty(positionKey)) return 0;
            if (!_repetitions.TryGetValue(positionKey, out int count))
                count = 0;
            _repetitions[positionKey] = ++count;
            return count;
        }

        /// <summary>Remove one occurrence (called on undo).</summary>
        public void RemovePosition(string positionKey)
        {
            if (string.IsNullOrEmpty(positionKey)) return;
            if (!_repetitions.TryGetValue(positionKey, out int count)) return;
            if (count <= 1) _repetitions.Remove(positionKey);
            else _repetitions[positionKey] = count - 1;
        }

        public int GetRepetitionCount(string positionKey) =>
            !string.IsNullOrEmpty(positionKey) && _repetitions.TryGetValue(positionKey, out int c) ? c : 0;

        public bool IsThreefoldRepetition(string positionKey) =>
            GetRepetitionCount(positionKey) >= 3;

        public bool IsFivefoldRepetition(string positionKey) =>
            GetRepetitionCount(positionKey) >= 5;

        // ------------------------------------------------------------------ //
        //  Reset
        // ------------------------------------------------------------------ //

        public void Clear()
        {
            _undoStack.Clear();
            _repetitions.Clear();
        }
    }
}
