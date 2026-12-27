using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ChessRealms.Chess;

namespace ChessRealms.AI
{
    /// <summary>
    /// Lightweight managed fallback AI used when the native Stockfish binary
    /// is unavailable on the current platform/device.
    /// Evaluates legal moves from IChessEngine and prefers captures and promotions.
    /// </summary>
    public sealed class FallbackChessAI : IChessAI
    {
        private readonly IChessEngine _engine;
        private readonly Random _rng = new();

        public bool IsReady => _engine != null && !_engine.IsGameOver;
        public bool IsThinking { get; private set; }
        public AIDifficulty Difficulty { get; set; } = AIDifficulty.Easy;

        public FallbackChessAI(IChessEngine engine, AIDifficulty difficulty = AIDifficulty.Easy)
        {
            _engine = engine;
            Difficulty = difficulty;
        }

        public Task<string> GetBestMoveAsync(string fen, CancellationToken ct = default)
        {
            if (!IsReady || ct.IsCancellationRequested)
                return Task.FromResult<string>(null);

            IsThinking = true;
            try
            {
                var side = _engine.SideToMove;
                var candidates = new List<(string uci, int score)>();

                for (int f = 0; f < 8; f++)
                {
                    for (int r = 0; r < 8; r++)
                    {
                        var from = new BoardSquare(f, r);
                        var piece = _engine.GetPiece(from);
                        if (piece.Type == ChessPieceType.None || piece.Color != side)
                            continue;

                        var dests = _engine.GetLegalDestinations(from);
                        if (dests == null) continue;

                        foreach (var to in dests)
                        {
                            if (ct.IsCancellationRequested)
                                return Task.FromResult<string>(null);

                            int score = ScorePiece(_engine.GetPiece(to).Type);
                            string promo = "";
                            if (piece.Type == ChessPieceType.Pawn && (to.Rank == 0 || to.Rank == 7))
                            {
                                promo = "q";
                                score += 90;
                            }
                            candidates.Add(($"{from.Algebraic}{to.Algebraic}{promo}", score));
                        }
                    }
                }

                if (candidates.Count == 0)
                    return Task.FromResult("(none)");

                int bestScore = int.MinValue;
                foreach (var c in candidates)
                    if (c.score > bestScore) bestScore = c.score;

                var bestMoves = new List<string>();
                foreach (var c in candidates)
                    if (c.score == bestScore) bestMoves.Add(c.uci);

                return Task.FromResult(bestMoves[_rng.Next(bestMoves.Count)]);
            }
            finally
            {
                IsThinking = false;
            }
        }

        public void Stop() { }
        public void Dispose() { }

        private static int ScorePiece(ChessPieceType type) => type switch
        {
            ChessPieceType.Queen  => 90,
            ChessPieceType.Rook   => 50,
            ChessPieceType.Bishop => 33,
            ChessPieceType.Knight => 30,
            ChessPieceType.Pawn   => 10,
            _                     => 0
        };
    }
}
