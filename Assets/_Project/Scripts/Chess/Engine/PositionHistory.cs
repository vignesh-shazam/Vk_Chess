using System.Collections.Generic;

namespace ChessRealms.Chess.Engine
{
    /// <summary>
    /// Tracks position history for threefold-repetition detection and
    /// the undo stack.
    ///
    /// A position is defined by: board layout + side-to-move + castling rights
    /// + en-passant target. The FEN string captures all of this compactly.
    /// </summary>
    public sealed class PositionHistory
    {
        // Undo stack: each entry is a (board snapshot, game-state) pair.
        private readonly Stack<(ChessBoard board, GameState state)> _undoStack = new();

        // Repetition counter: maps position key → occurrence count.
        private readonly Dictionary<string, int> _repetitions = new();

        // ------------------------------------------------------------------ //
        //  Undo stack
        // ------------------------------------------------------------------ //

        public void Push(ChessBoard board, GameState state)
        {
            _undoStack.Push((new ChessBoard(board), state));
        }

        public bool TryPop(out ChessBoard board, out GameState state)
        {
            if (_undoStack.Count == 0)
            {
                board = null; state = null; return false;
            }
            (board, state) = _undoStack.Pop();
            return true;
        }

        public int UndoDepth => _undoStack.Count;

        // ------------------------------------------------------------------ //
        //  Repetition detection
        // ------------------------------------------------------------------ //

        /// <summary>Record the current position key; returns new occurrence count.</summary>
        public int RecordPosition(string positionKey)
        {
            if (!_repetitions.TryGetValue(positionKey, out int count))
                count = 0;
            _repetitions[positionKey] = ++count;
            return count;
        }

        /// <summary>Remove one occurrence (called on undo).</summary>
        public void RemovePosition(string positionKey)
        {
            if (!_repetitions.TryGetValue(positionKey, out int count)) return;
            if (count <= 1) _repetitions.Remove(positionKey);
            else _repetitions[positionKey] = count - 1;
        }

        public int GetRepetitionCount(string positionKey) =>
            _repetitions.TryGetValue(positionKey, out int c) ? c : 0;

        public bool IsThreefoldRepetition(string positionKey) =>
            GetRepetitionCount(positionKey) >= 3;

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
