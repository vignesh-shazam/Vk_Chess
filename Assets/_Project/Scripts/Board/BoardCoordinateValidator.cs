using UnityEngine;
using ChessRealms.Chess;

namespace ChessRealms.Board
{
    /// <summary>
    /// Stateless utility — verifies that the board geometry coordinate mapping
    /// is correct at runtime and in Edit Mode tests.
    ///
    /// All 64 squares must round-trip between algebraic notation and world-space
    /// positions with zero error. Called by Phase 03 tests and optionally by
    /// BoardController.Initialize() in development builds.
    /// </summary>
    public static class BoardCoordinateValidator
    {
        /// <summary>
        /// Verifies that WorldToSquare(SquareToWorld(sq)) == sq for every valid square.
        /// Returns the number of failures (0 = all good).
        /// </summary>
        public static int ValidateRoundTrip(BoardController board)
        {
            int failures = 0;
            for (int file = 0; file < BoardController.BoardSize; file++)
            {
                for (int rank = 0; rank < BoardController.BoardSize; rank++)
                {
                    var sq      = new BoardSquare(file, rank);
                    var world   = board.SquareToWorld(sq);
                    var back    = board.WorldToSquare(world);

                    if (back != sq)
                    {
                        Debug.LogError(
                            $"[CoordValidator] Round-trip FAILED: {sq.Algebraic} → " +
                            $"world{world} → {back.Algebraic}");
                        failures++;
                    }
                }
            }
            return failures;
        }

        /// <summary>
        /// Verifies that adjacent squares are exactly one square-size apart on
        /// the X (file) and Z (rank) axes.
        /// </summary>
        public static int ValidateAdjacentSpacing(BoardController board, float expectedSize)
        {
            int failures = 0;

            for (int file = 0; file < BoardController.BoardSize - 1; file++)
            {
                var a = board.SquareToWorld(new BoardSquare(file,     0));
                var b = board.SquareToWorld(new BoardSquare(file + 1, 0));
                float dx = Mathf.Abs(b.x - a.x);
                if (!Mathf.Approximately(dx, expectedSize))
                {
                    Debug.LogError(
                        $"[CoordValidator] File spacing error: file {file}→{file+1} " +
                        $"dx={dx:F4} expected={expectedSize}");
                    failures++;
                }
            }

            for (int rank = 0; rank < BoardController.BoardSize - 1; rank++)
            {
                var a = board.SquareToWorld(new BoardSquare(0, rank));
                var b = board.SquareToWorld(new BoardSquare(0, rank + 1));
                float dz = Mathf.Abs(b.z - a.z);
                if (!Mathf.Approximately(dz, expectedSize))
                {
                    Debug.LogError(
                        $"[CoordValidator] Rank spacing error: rank {rank}→{rank+1} " +
                        $"dz={dz:F4} expected={expectedSize}");
                    failures++;
                }
            }

            return failures;
        }

        /// <summary>
        /// Verifies that algebraic square names match engine convention.
        /// a1 = file 0, rank 0.  h8 = file 7, rank 7.
        /// </summary>
        public static int ValidateAlgebraicCorners()
        {
            int failures = 0;

            void Check(int file, int rank, string expected)
            {
                var sq = new BoardSquare(file, rank);
                if (sq.Algebraic != expected)
                {
                    Debug.LogError(
                        $"[CoordValidator] Algebraic mismatch: file={file} rank={rank} " +
                        $"got '{sq.Algebraic}' expected '{expected}'");
                    failures++;
                }
            }

            Check(0, 0, "a1");
            Check(7, 0, "h1");
            Check(0, 7, "a8");
            Check(7, 7, "h8");
            Check(4, 0, "e1");   // White king start
            Check(4, 7, "e8");   // Black king start

            return failures;
        }
    }
}
