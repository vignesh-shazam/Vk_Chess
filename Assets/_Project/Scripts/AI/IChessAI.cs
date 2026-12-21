using System;
using System.Threading;
using System.Threading.Tasks;
using ChessRealms.Chess;

namespace ChessRealms.AI
{
    /// <summary>
    /// Contract for a chess AI engine.
    /// The implementation (StockfishBridge) is the only concrete class;
    /// this interface allows swapping or mocking in tests.
    ///
    /// All move requests are async so the Unity main thread stays unblocked.
    /// The caller must apply the returned move through IChessEngine.TryMakeMove —
    /// the AI never modifies game state directly.
    /// </summary>
    public interface IChessAI
    {
        bool IsReady       { get; }
        bool IsThinking    { get; }
        AIDifficulty Difficulty { get; set; }

        /// <summary>
        /// Request the best move for the given FEN position.
        /// Returns a UCI move string (e.g. "e2e4", "e7e8q") or null on failure.
        /// </summary>
        Task<string> GetBestMoveAsync(string fen, CancellationToken ct = default);

        /// <summary>Cancel any in-progress search.</summary>
        void Stop();

        /// <summary>Release all native resources.</summary>
        void Dispose();
    }
}
