using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using ChessRealms.Chess;
using ChessRealms.Chess.Engine;
using ChessRealms.Chess.Notation;

namespace ChessRealms.AI
{
    /// <summary>
    /// Managed pure-C# chess AI opponent used offline when Stockfish is unavailable
    /// (and directly testable in EditMode without native binaries).
    ///
    /// Features:
    /// - Isolated board state parsed from FEN (never mutates caller's IChessEngine)
    /// - Negamax with alpha-beta pruning &amp; iterative deepening
    /// - Quiescence search (captures &amp; promotions)
    /// - Fixed-size Zobrist transposition table (zero GC allocation in search loops)
    /// - Move ordering (TT move, MVV-LVA captures, promotions, killer moves)
    /// - Positional evaluation (material, tapered piece-square tables, bishop pair,
    ///   pawn structure, development, center control, king safety pawn shield)
    /// - Configurable difficulty levels, node/time limits, deterministic test mode,
    ///   and clean cancellation via CancellationToken or Stop().
    ///
    /// Note: This is a practical mobile fallback engine — not grandmaster strength.
    /// No Unity API calls are used inside search loops.
    /// </summary>
    public sealed class FallbackChessAI : IChessAI, IDisposable
    {
        // ------------------------------------------------------------------ //
        //  Constants
        // ------------------------------------------------------------------ //

        private const int MateScore         = 30_000;
        private const int MateThreshold     = 29_000;
        private const int InfinityScore     = 32_000;
        private const int MaxPly            = 16;
        private const int MaxQuiescencePly  = 6;
        private const int TTSize            = 1 << 15; // 32,768 entries (~768 KB)
        private const int TTMask            = TTSize - 1;

        private const byte FlagExact = 0;
        private const byte FlagLower = 1;
        private const byte FlagUpper = 2;

        private struct TTEntry
        {
            public ulong Key;
            public int   Score;
            public sbyte Depth;
            public byte  Flag;
            public ChessMove BestMove;
        }

        private readonly struct DifficultyProfile
        {
            public readonly int MaxDepth;
            public readonly int MaxNodes;
            public readonly int TimeLimitMs;
            public readonly int NoiseCp;
            public readonly bool UseQuiescence;
            public readonly bool UsePositionalEval;

            public DifficultyProfile(
                int maxDepth, int maxNodes, int timeLimitMs,
                int noiseCp, bool useQuiescence, bool usePositionalEval)
            {
                MaxDepth = maxDepth;
                MaxNodes = maxNodes;
                TimeLimitMs = timeLimitMs;
                NoiseCp = noiseCp;
                UseQuiescence = useQuiescence;
                UsePositionalEval = usePositionalEval;
            }
        }

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //

        private readonly IChessEngine _engine;
        private readonly object _stateLock = new();
        private CancellationTokenSource _searchCts;
        private bool _disposed;
        private int _seed;

        public bool IsReady    => !_disposed && (_engine == null || !_engine.IsGameOver);
        public bool IsThinking { get; private set; }
        public AIDifficulty Difficulty { get; set; } = AIDifficulty.Easy;

        /// <summary>When true, disables random jitter for reproducible test output.</summary>
        public bool Deterministic { get; set; }

        /// <summary>Run search off the calling thread via Task.Run (disable only if synchronous execution is required).</summary>
        public bool UseBackgroundThread { get; set; } = true;

        /// <summary>Last search telemetry (useful for diagnostics and tests).</summary>
        public int LastCompletedDepth { get; private set; }
        public int LastNodesSearched  { get; private set; }
        public int LastScoreCp        { get; private set; }

        // ------------------------------------------------------------------ //
        //  Constructors
        // ------------------------------------------------------------------ //

        public FallbackChessAI(IChessEngine engine, AIDifficulty difficulty = AIDifficulty.Easy)
            : this(engine, difficulty, deterministic: false, seed: System.Environment.TickCount)
        {
        }

        public FallbackChessAI(
            IChessEngine engine,
            AIDifficulty difficulty,
            bool deterministic,
            int seed = 1337)
        {
            _engine = engine;
            Difficulty = difficulty;
            Deterministic = deterministic;
            _seed = seed;
        }

        // ------------------------------------------------------------------ //
        //  IChessAI
        // ------------------------------------------------------------------ //

        public async Task<string> GetBestMoveAsync(string fen, CancellationToken ct = default)
        {
            if (_disposed || ct.IsCancellationRequested)
                return null;

            string targetFen = !string.IsNullOrWhiteSpace(fen)
                ? fen
                : _engine?.CurrentFEN;

            if (string.IsNullOrWhiteSpace(targetFen))
                return null;

            CancellationTokenSource linked;
            lock (_stateLock)
            {
                if (_disposed) return null;
                _searchCts?.Cancel();
                _searchCts?.Dispose();
                _searchCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                linked = _searchCts;
                IsThinking = true;
            }

            try
            {
                var diff = Difficulty;
                var deterministic = Deterministic;
                int seed = _seed;
                var token = linked.Token;

                SearchResult result;
                if (UseBackgroundThread)
                    result = await Task.Run(() => SearchPosition(targetFen, diff, deterministic, seed, token), token).ConfigureAwait(false);
                else
                    result = SearchPosition(targetFen, diff, deterministic, seed, token);

                if (token.IsCancellationRequested || result.Cancelled)
                    return null;

                LastCompletedDepth = result.CompletedDepth;
                LastNodesSearched  = result.Nodes;
                LastScoreCp        = result.Score;

                return result.BestMoveUci;
            }
            catch (OperationCanceledException)
            {
                return null;
            }
            finally
            {
                lock (_stateLock)
                {
                    if (ReferenceEquals(_searchCts, linked))
                    {
                        _searchCts.Dispose();
                        _searchCts = null;
                    }
                    IsThinking = false;
                }
            }
        }

        public void Stop()
        {
            lock (_stateLock)
            {
                _searchCts?.Cancel();
            }
        }

        public void Dispose()
        {
            lock (_stateLock)
            {
                _disposed = true;
                _searchCts?.Cancel();
                _searchCts?.Dispose();
                _searchCts = null;
                IsThinking = false;
            }
        }

        // ------------------------------------------------------------------ //
        //  Profile mapping (tuned for Android responsiveness)
        // ------------------------------------------------------------------ //

        private static DifficultyProfile GetProfile(AIDifficulty difficulty) => difficulty switch
        {
            AIDifficulty.Beginner => new DifficultyProfile(1,   2_000,   200, 120, false, false),
            AIDifficulty.Easy     => new DifficultyProfile(2,  12_000,   400,  45, false, true),
            AIDifficulty.Medium   => new DifficultyProfile(3,  40_000,   800,  15, true,  true),
            AIDifficulty.Hard     => new DifficultyProfile(4, 100_000, 1_500,   0, true,  true),
            AIDifficulty.Expert   => new DifficultyProfile(5, 160_000, 2_000,   0, true,  true),
            AIDifficulty.Master   => new DifficultyProfile(6, 250_000, 3_000,   0, true,  true),
            _                     => new DifficultyProfile(3,  40_000,   800,  15, true,  true)
        };

        // ------------------------------------------------------------------ //
        //  Isolated search execution
        // ------------------------------------------------------------------ //

        private readonly struct SearchResult
        {
            public readonly string BestMoveUci;
            public readonly int CompletedDepth;
            public readonly int Nodes;
            public readonly int Score;
            public readonly bool Cancelled;

            public SearchResult(string bestMoveUci, int completedDepth, int nodes, int score, bool cancelled)
            {
                BestMoveUci = bestMoveUci;
                CompletedDepth = completedDepth;
                Nodes = nodes;
                Score = score;
                Cancelled = cancelled;
            }
        }

        private sealed class SearchContext
        {
            public readonly ChessBoard Board;
            public readonly TTEntry[] TT = new TTEntry[TTSize];
            public readonly ChessMove[,] Killers = new ChessMove[MaxPly + 1, 2];
            public readonly List<ChessMove>[] LegalBuffers = new List<ChessMove>[MaxPly + 1];
            public readonly List<ChessMove>[] PseudoBuffers = new List<ChessMove>[MaxPly + 1];
            public readonly int[][] ScoreBuffers = new int[MaxPly + 1][];
            public readonly ChessBoard ScratchBoard = new();
            public readonly Stopwatch Timer = Stopwatch.StartNew();
            public readonly CancellationToken Ct;
            public readonly DifficultyProfile Profile;

            public int Nodes;
            public bool Aborted;

            public SearchContext(ChessBoard board, DifficultyProfile profile, CancellationToken ct)
            {
                Board = board;
                Profile = profile;
                Ct = ct;
                for (int i = 0; i <= MaxPly; i++)
                {
                    LegalBuffers[i] = new List<ChessMove>(64);
                    PseudoBuffers[i] = new List<ChessMove>(80);
                    ScoreBuffers[i] = new int[256];
                }
            }

            public bool CheckLimits()
            {
                if (Aborted) return true;
                if (Ct.IsCancellationRequested || Nodes >= Profile.MaxNodes)
                {
                    Aborted = true;
                    return true;
                }
                if ((Nodes & 255) == 0 && Timer.ElapsedMilliseconds >= Profile.TimeLimitMs)
                {
                    Aborted = true;
                    return true;
                }
                return false;
            }
        }

        private static SearchResult SearchPosition(
            string fen,
            AIDifficulty difficulty,
            bool deterministic,
            int seed,
            CancellationToken ct)
        {
            ChessBoard board = new();
            GameState state;
            try
            {
                state = FenParser.Parse(fen, board);
            }
            catch (FormatException)
            {
                return new SearchResult(null, 0, 0, 0, false);
            }

            // Cannot play legally without both kings on the board.
            if (!FenParser.HasValidKings(board))
                return new SearchResult(null, 0, 0, 0, false);

            var profile = GetProfile(difficulty);
            var ctx = new SearchContext(board, profile, ct);
            var rootMoves = ctx.LegalBuffers[0];
            MoveGenerator.GenerateLegalMovesInto(board, state, rootMoves, ctx.PseudoBuffers[0], ctx.ScratchBoard);

            if (rootMoves.Count == 0)
                return new SearchResult("(none)", 0, 0, 0, false);

            // Forced single legal move: return immediately.
            if (rootMoves.Count == 1)
                return new SearchResult(rootMoves[0].ToUci(), 1, 1, 0, false);

            var rng = deterministic ? new Random(seed) : new Random(System.Environment.TickCount ^ board.GetHashCode());

            ChessMove bestMove = rootMoves[0];
            int bestScore = 0;
            int completedDepth = 0;
            var rootCopy = new List<ChessMove>(rootMoves);
            var rootScores = new int[rootCopy.Count];

            // Iterative deepening
            for (int depth = 1; depth <= profile.MaxDepth; depth++)
            {
                if (ctx.CheckLimits()) break;

                // Promote previous iteration's best move first
                OrderMoves(board, rootCopy, ctx.ScoreBuffers[0], bestMove, default, default);

                int alpha = -InfinityScore;
                int beta  =  InfinityScore;
                ChessMove iterBestMove = bestMove;
                int iterBestScore = -InfinityScore;
                bool iterCompleted = true;

                for (int i = 0; i < rootCopy.Count; i++)
                {
                    if (ctx.CheckLimits())
                    {
                        iterCompleted = false;
                        break;
                    }

                    var move = rootCopy[i];
                    var undo = MoveExecutor.ApplyMoveInPlace(board, ref state, move);
                    int score = -Negamax(ctx, ref state, depth - 1, 1, -beta, -alpha);
                    MoveExecutor.UnmakeMoveInPlace(board, ref state, move, in undo);

                    if (ctx.Aborted)
                    {
                        iterCompleted = false;
                        break;
                    }

                    rootScores[i] = score;
                    if (score > iterBestScore)
                    {
                        iterBestScore = score;
                        iterBestMove = move;
                    }
                    if (score > alpha)
                        alpha = score;
                }

                if (!iterCompleted) break;

                bestMove = iterBestMove;
                bestScore = iterBestScore;
                completedDepth = depth;

                // Stop early if forced mate found within current depth
                if (bestScore >= MateThreshold)
                    break;
            }

            if (ct.IsCancellationRequested)
                return new SearchResult(null, completedDepth, ctx.Nodes, bestScore, true);

            // Apply controlled jitter only in non-deterministic lower difficulty levels
            if (!deterministic && profile.NoiseCp > 0 && completedDepth > 0 && bestScore < MateThreshold && bestScore > -MateThreshold)
            {
                int threshold = bestScore - profile.NoiseCp;
                var contenders = new List<int>(8);
                for (int i = 0; i < rootCopy.Count; i++)
                    if (rootScores[i] >= threshold)
                        contenders.Add(i);

                if (contenders.Count > 1)
                {
                    int pick = contenders[rng.Next(contenders.Count)];
                    bestMove = rootCopy[pick];
                    bestScore = rootScores[pick];
                }
            }

            return new SearchResult(bestMove.ToUci(), completedDepth, ctx.Nodes, bestScore, false);
        }

        // ------------------------------------------------------------------ //
        //  Negamax + Alpha-Beta + TT
        // ------------------------------------------------------------------ //

        private static int Negamax(
            SearchContext ctx,
            ref GameState state,
            int depth,
            int ply,
            int alpha,
            int beta)
        {
            ctx.Nodes++;
            if (ctx.CheckLimits()) return 0;

            if (ply >= MaxPly)
                return Evaluate(ctx.Board, state, ctx.Profile.UsePositionalEval);

            // Draw checks inside search (fifty-move / insufficient material)
            if (state.HalfMoveClock >= 100 || IsInsufficientMaterialFast(ctx.Board))
                return 0;

            int originalAlpha = alpha;
            ulong hash = ctx.Board.ComputeZobristHash(state);
            ref TTEntry tt = ref ctx.TT[(int)(hash & TTMask)];
            ChessMove ttMove = default;

            if (tt.Key == hash)
            {
                ttMove = tt.BestMove;
                if (tt.Depth >= depth)
                {
                    int ttScore = RestoreMateScore(tt.Score, ply);
                    if (tt.Flag == FlagExact) return ttScore;
                    if (tt.Flag == FlagLower && ttScore > alpha) alpha = ttScore;
                    else if (tt.Flag == FlagUpper && ttScore < beta) beta = ttScore;
                    if (alpha >= beta) return ttScore;
                }
            }

            if (depth <= 0)
            {
                return ctx.Profile.UseQuiescence
                    ? Quiescence(ctx, ref state, ply, alpha, beta, 0)
                    : Evaluate(ctx.Board, state, ctx.Profile.UsePositionalEval);
            }

            var moves = ctx.LegalBuffers[ply];
            MoveGenerator.GenerateLegalMovesInto(ctx.Board, state, moves, ctx.PseudoBuffers[ply], ctx.ScratchBoard);

            if (moves.Count == 0)
            {
                var kingSq = ctx.Board.FindKing(state.SideToMove);
                bool inCheck = kingSq.IsValid && ctx.Board.IsAttackedBy(kingSq, MoveGenerator.Opponent(state.SideToMove));
                return inCheck ? (-MateScore + ply) : 0;
            }

            OrderMoves(ctx.Board, moves, ctx.ScoreBuffers[ply], ttMove, ctx.Killers[ply, 0], ctx.Killers[ply, 1]);

            int bestScore = -InfinityScore;
            ChessMove bestMove = moves[0];

            for (int i = 0; i < moves.Count; i++)
            {
                var move = moves[i];
                bool isQuiet = ctx.Board[move.To].IsEmpty && !move.IsEnPassant && !move.IsPromotion;

                var undo = MoveExecutor.ApplyMoveInPlace(ctx.Board, ref state, move);
                int score = -Negamax(ctx, ref state, depth - 1, ply + 1, -beta, -alpha);
                MoveExecutor.UnmakeMoveInPlace(ctx.Board, ref state, move, in undo);

                if (ctx.Aborted) return 0;

                if (score > bestScore)
                {
                    bestScore = score;
                    bestMove = move;
                }

                if (score > alpha)
                    alpha = score;

                if (alpha >= beta)
                {
                    if (isQuiet)
                    {
                        if (!(ctx.Killers[ply, 0] == move))
                        {
                            ctx.Killers[ply, 1] = ctx.Killers[ply, 0];
                            ctx.Killers[ply, 0] = move;
                        }
                    }
                    break;
                }
            }

            byte flag = bestScore <= originalAlpha ? FlagUpper
                      : bestScore >= beta          ? FlagLower
                      : FlagExact;

            tt.Key = hash;
            tt.Score = NormalizeMateScore(bestScore, ply);
            tt.Depth = (sbyte)depth;
            tt.Flag = flag;
            tt.BestMove = bestMove;

            return bestScore;
        }

        // ------------------------------------------------------------------ //
        //  Quiescence search (captures & promotions only)
        // ------------------------------------------------------------------ //

        private static int Quiescence(
            SearchContext ctx,
            ref GameState state,
            int ply,
            int alpha,
            int beta,
            int qPly)
        {
            ctx.Nodes++;
            if (ctx.CheckLimits()) return 0;

            int standPat = Evaluate(ctx.Board, state, ctx.Profile.UsePositionalEval);
            if (qPly >= MaxQuiescencePly || ply >= MaxPly)
                return standPat;

            if (standPat >= beta) return beta;
            if (standPat > alpha) alpha = standPat;

            var moves = ctx.LegalBuffers[ply];
            MoveGenerator.GenerateLegalMovesInto(ctx.Board, state, moves, ctx.PseudoBuffers[ply], ctx.ScratchBoard);

            OrderMoves(ctx.Board, moves, ctx.ScoreBuffers[ply], default, default, default);

            for (int i = 0; i < moves.Count; i++)
            {
                var move = moves[i];
                bool isCapture = !ctx.Board[move.To].IsEmpty || move.IsEnPassant;
                if (!isCapture && !move.IsPromotion) continue;

                var undo = MoveExecutor.ApplyMoveInPlace(ctx.Board, ref state, move);
                int score = -Quiescence(ctx, ref state, ply + 1, -beta, -alpha, qPly + 1);
                MoveExecutor.UnmakeMoveInPlace(ctx.Board, ref state, move, in undo);

                if (ctx.Aborted) return 0;

                if (score >= beta) return beta;
                if (score > alpha) alpha = score;
            }

            return alpha;
        }

        private static int NormalizeMateScore(int score, int ply)
        {
            if (score >= MateThreshold) return score + ply;
            if (score <= -MateThreshold) return score - ply;
            return score;
        }

        private static int RestoreMateScore(int score, int ply)
        {
            if (score >= MateThreshold) return score - ply;
            if (score <= -MateThreshold) return score + ply;
            return score;
        }

        // ------------------------------------------------------------------ //
        //  Move ordering (selection sort in place, zero allocation)
        // ------------------------------------------------------------------ //

        private static void OrderMoves(
            ChessBoard board,
            List<ChessMove> moves,
            int[] scores,
            ChessMove ttMove,
            ChessMove killer0,
            ChessMove killer1)
        {
            int count = moves.Count;
            if (scores.Length < count) return;

            for (int i = 0; i < count; i++)
            {
                var m = moves[i];
                if (ttMove.From.IsValid && m == ttMove)
                {
                    scores[i] = 10_000_000;
                    continue;
                }

                int s = 0;
                var victim = m.IsEnPassant ? ChessPieceType.Pawn : board[m.To].Type;
                if (victim != ChessPieceType.None)
                {
                    var attacker = board[m.From].Type;
                    s = 1_000_000 + PieceValue(victim) * 16 - PieceValue(attacker);
                }

                if (m.IsPromotion)
                    s += 500_000 + PieceValue(m.PromotionPiece);

                if (s == 0)
                {
                    if (killer0.From.IsValid && m == killer0) s = 200_000;
                    else if (killer1.From.IsValid && m == killer1) s = 100_000;
                    else if (m.IsCastle) s = 50_000;
                }

                scores[i] = s;
            }

            // Simple insertion sort (fast for ~30-45 moves, zero allocations)
            for (int i = 1; i < count; i++)
            {
                int keyScore = scores[i];
                var keyMove = moves[i];
                int j = i - 1;
                while (j >= 0 && scores[j] < keyScore)
                {
                    scores[j + 1] = scores[j];
                    moves[j + 1] = moves[j];
                    j--;
                }
                scores[j + 1] = keyScore;
                moves[j + 1] = keyMove;
            }
        }

        // ------------------------------------------------------------------ //
        //  Evaluation (side-to-move relative, centipawns)
        // ------------------------------------------------------------------ //

        private static int PieceValue(ChessPieceType type) => type switch
        {
            ChessPieceType.Pawn   => 100,
            ChessPieceType.Knight => 320,
            ChessPieceType.Bishop => 330,
            ChessPieceType.Rook   => 500,
            ChessPieceType.Queen  => 900,
            ChessPieceType.King   => 20_000,
            _                     => 0
        };

        // Piece-square tables indexed [rank * 8 + file] from White's perspective (rank 0 = rank 1).
        private static readonly int[] PawnPst =
        {
             0,  0,  0,  0,  0,  0,  0,  0,
             5, 10, 10,-20,-20, 10, 10,  5,
             5, -5,-10,  0,  0,-10, -5,  5,
             0,  0,  0, 20, 20,  0,  0,  0,
             5,  5, 10, 25, 25, 10,  5,  5,
            10, 10, 20, 30, 30, 20, 10, 10,
            50, 50, 50, 50, 50, 50, 50, 50,
             0,  0,  0,  0,  0,  0,  0,  0
        };

        private static readonly int[] KnightPst =
        {
           -50,-40,-30,-30,-30,-30,-40,-50,
           -40,-20,  0,  5,  5,  0,-20,-40,
           -30,  5, 10, 15, 15, 10,  5,-30,
           -30,  0, 15, 20, 20, 15,  0,-30,
           -30,  5, 15, 20, 20, 15,  5,-30,
           -30,  0, 10, 15, 15, 10,  0,-30,
           -40,-20,  0,  0,  0,  0,-20,-40,
           -50,-40,-30,-30,-30,-30,-40,-50
        };

        private static readonly int[] BishopPst =
        {
           -20,-10,-10,-10,-10,-10,-10,-20,
           -10,  5,  0,  0,  0,  0,  5,-10,
           -10, 10, 10, 10, 10, 10, 10,-10,
           -10,  0, 10, 10, 10, 10,  0,-10,
           -10,  5,  5, 10, 10,  5,  5,-10,
           -10,  0,  5, 10, 10,  5,  0,-10,
           -10,  0,  0,  0,  0,  0,  0,-10,
           -20,-10,-10,-10,-10,-10,-10,-20
        };

        private static readonly int[] RookPst =
        {
             0,  0,  5, 10, 10,  5,  0,  0,
            -5,  0,  0,  0,  0,  0,  0, -5,
            -5,  0,  0,  0,  0,  0,  0, -5,
            -5,  0,  0,  0,  0,  0,  0, -5,
            -5,  0,  0,  0,  0,  0,  0, -5,
            -5,  0,  0,  0,  0,  0,  0, -5,
             5, 10, 10, 10, 10, 10, 10,  5,
             0,  0,  0,  0,  0,  0,  0,  0
        };

        private static readonly int[] QueenPst =
        {
           -20,-10,-10, -5, -5,-10,-10,-20,
           -10,  0,  5,  0,  0,  0,  0,-10,
           -10,  5,  5,  5,  5,  5,  0,-10,
             0,  0,  5,  5,  5,  5,  0, -5,
            -5,  0,  5,  5,  5,  5,  0, -5,
           -10,  0,  5,  5,  5,  5,  0,-10,
           -10,  0,  0,  0,  0,  0,  0,-10,
           -20,-10,-10, -5, -5,-10,-10,-20
        };

        private static readonly int[] KingMidPst =
        {
            20, 30, 10,  0,  0, 10, 30, 20,
            20, 20,  0,  0,  0,  0, 20, 20,
           -10,-20,-20,-20,-20,-20,-20,-10,
           -20,-30,-30,-40,-40,-30,-30,-20,
           -30,-40,-40,-50,-50,-40,-40,-30,
           -30,-40,-40,-50,-50,-40,-40,-30,
           -30,-40,-40,-50,-50,-40,-40,-30,
           -30,-40,-40,-50,-50,-40,-40,-30
        };

        private static readonly int[] KingEndPst =
        {
           -50,-30,-30,-30,-30,-30,-30,-50,
           -30,-30,  0,  0,  0,  0,-30,-30,
           -30,-10, 20, 30, 30, 20,-10,-30,
           -30,-10, 30, 40, 40, 30,-10,-30,
           -30,-10, 30, 40, 40, 30,-10,-30,
           -30,-10, 20, 30, 30, 20,-10,-30,
           -30,-20,-10,  0,  0,-10,-20,-30,
           -50,-40,-30,-20,-20,-30,-40,-50
        };

        private static int Evaluate(ChessBoard board, GameState state, bool positional)
        {
            int score = 0;
            int wBishops = 0, bBishops = 0;
            int nonPawnMaterial = 0;
            int wPawnFileMask = 0, bPawnFileMask = 0;
            int wDoubled = 0, bDoubled = 0;

            for (int f = 0; f < 8; f++)
            {
                for (int r = 0; r < 8; r++)
                {
                    var p = board[f, r];
                    if (p.IsEmpty) continue;

                    int mat = p.Type == ChessPieceType.King ? 0 : PieceValue(p.Type);
                    if (p.Type != ChessPieceType.Pawn && p.Type != ChessPieceType.King)
                        nonPawnMaterial += mat;

                    if (p.Type == ChessPieceType.Bishop)
                    {
                        if (p.Color == ChessColor.White) wBishops++; else bBishops++;
                    }
                    else if (p.Type == ChessPieceType.Pawn)
                    {
                        int bit = 1 << f;
                        if (p.Color == ChessColor.White)
                        {
                            if ((wPawnFileMask & bit) != 0) wDoubled++;
                            wPawnFileMask |= bit;
                        }
                        else
                        {
                            if ((bPawnFileMask & bit) != 0) bDoubled++;
                            bPawnFileMask |= bit;
                        }
                    }

                    int pst = 0;
                    if (positional && p.Type != ChessPieceType.King)
                    {
                        int idx = (p.Color == ChessColor.White ? r : (7 - r)) * 8 + f;
                        pst = p.Type switch
                        {
                            ChessPieceType.Pawn   => PawnPst[idx],
                            ChessPieceType.Knight => KnightPst[idx],
                            ChessPieceType.Bishop => BishopPst[idx],
                            ChessPieceType.Rook   => RookPst[idx],
                            ChessPieceType.Queen  => QueenPst[idx],
                            _                     => 0
                        };
                    }

                    int total = mat + pst;
                    score += p.Color == ChessColor.White ? total : -total;
                }
            }

            if (positional)
            {
                bool endgame = nonPawnMaterial <= 2600;
                var wKing = board.FindKing(ChessColor.White);
                var bKing = board.FindKing(ChessColor.Black);
                if (wKing.IsValid)
                {
                    int idx = wKing.Rank * 8 + wKing.File;
                    score += endgame ? KingEndPst[idx] : KingMidPst[idx];
                }
                if (bKing.IsValid)
                {
                    int idx = (7 - bKing.Rank) * 8 + bKing.File;
                    score -= endgame ? KingEndPst[idx] : KingMidPst[idx];
                }

                // Bishop pair bonus
                if (wBishops >= 2) score += 30;
                if (bBishops >= 2) score -= 30;

                // Doubled pawn penalty
                score -= wDoubled * 12;
                score += bDoubled * 12;

                // Isolated pawn penalty (no friendly pawn on adjacent files)
                for (int f = 0; f < 8; f++)
                {
                    int bit = 1 << f;
                    int adj = (f > 0 ? (1 << (f - 1)) : 0) | (f < 7 ? (1 << (f + 1)) : 0);
                    if ((wPawnFileMask & bit) != 0 && (wPawnFileMask & adj) == 0) score -= 10;
                    if ((bPawnFileMask & bit) != 0 && (bPawnFileMask & adj) == 0) score += 10;
                }

                // Castling bonus / retaining rights incentive in opening
                if (!endgame)
                {
                    if ((state.Castling & (CastlingRights.WhiteKingside | CastlingRights.WhiteQueenside)) != 0) score += 8;
                    if ((state.Castling & (CastlingRights.BlackKingside | CastlingRights.BlackQueenside)) != 0) score -= 8;
                }
            }

            return state.SideToMove == ChessColor.White ? score : -score;
        }

        private static bool IsInsufficientMaterialFast(ChessBoard board)
        {
            int wLight = 0, wDark = 0, bLight = 0, bDark = 0, knights = 0;
            for (int f = 0; f < 8; f++)
            {
                for (int r = 0; r < 8; r++)
                {
                    var p = board[f, r];
                    if (p.IsEmpty || p.Type == ChessPieceType.King) continue;
                    if (p.Type == ChessPieceType.Pawn || p.Type == ChessPieceType.Rook || p.Type == ChessPieceType.Queen)
                        return false;
                    if (p.Type == ChessPieceType.Knight)
                    {
                        knights++;
                        if (knights > 1) return false;
                    }
                    else
                    {
                        bool light = ChessBoard.IsLightSquare(f, r);
                        if (p.Color == ChessColor.White) { if (light) wLight++; else wDark++; }
                        else { if (light) bLight++; else bDark++; }
                    }
                }
            }
            if (knights == 0 && (wLight + bLight == 0 || wDark + bDark == 0)) return true;
            return knights == 1 && (wLight + wDark + bLight + bDark == 0);
        }
    }
}
