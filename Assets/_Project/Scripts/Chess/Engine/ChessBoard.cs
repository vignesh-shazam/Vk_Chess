using System;

namespace ChessRealms.Chess.Engine
{
    /// <summary>
    /// Pure-C# 8×8 board representation.
    /// Uses a flat array of 64 ChessPiece values indexed by file + rank*8.
    /// No Unity dependencies — fully testable in Edit Mode.
    /// </summary>
    public sealed class ChessBoard
    {
        // ------------------------------------------------------------------ //
        //  Storage
        // ------------------------------------------------------------------ //
        private readonly ChessPiece[] _squares = new ChessPiece[64];

        // ------------------------------------------------------------------ //
        //  Constructor
        // ------------------------------------------------------------------ //
        public ChessBoard() => Clear();

        // Deep-copy constructor
        public ChessBoard(ChessBoard source)
        {
            Array.Copy(source._squares, _squares, 64);
        }

        public void CopyFrom(ChessBoard source)
        {
            Array.Copy(source._squares, _squares, 64);
        }

        // ------------------------------------------------------------------ //
        //  Indexing
        // ------------------------------------------------------------------ //
        private static int Idx(int file, int rank) => file + rank * 8;
        private static int Idx(BoardSquare sq)      => sq.File + sq.Rank * 8;

        public ChessPiece this[BoardSquare sq]
        {
            get => sq.IsValid ? _squares[Idx(sq)] : ChessPiece.Empty;
            set { if (sq.IsValid) _squares[Idx(sq)] = value; }
        }

        public ChessPiece this[int file, int rank]
        {
            get => (file >= 0 && file < 8 && rank >= 0 && rank < 8)
                ? _squares[Idx(file, rank)]
                : ChessPiece.Empty;
            set { if (file >= 0 && file < 8 && rank >= 0 && rank < 8) _squares[Idx(file, rank)] = value; }
        }

        /// <summary>Official chessboard square color parity (a1 = dark, h1 = light).</summary>
        public static bool IsLightSquare(int file, int rank) => ((file + rank) & 1) != 0;

        // ------------------------------------------------------------------ //
        //  Utilities
        // ------------------------------------------------------------------ //
        public void Clear()
        {
            for (int i = 0; i < 64; i++)
                _squares[i] = ChessPiece.Empty;
        }

        public void MovePiece(BoardSquare from, BoardSquare to)
        {
            _squares[Idx(to)]   = _squares[Idx(from)];
            _squares[Idx(from)] = ChessPiece.Empty;
        }

        public void SetPiece(BoardSquare sq, ChessPieceType type, ChessColor color)
            => _squares[Idx(sq)] = new ChessPiece(type, color);

        public void RemovePiece(BoardSquare sq)
            => _squares[Idx(sq)] = ChessPiece.Empty;

        /// <summary>Find the square of a specific piece. Returns Invalid if not found.</summary>
        public BoardSquare FindKing(ChessColor color)
        {
            for (int f = 0; f < 8; f++)
                for (int r = 0; r < 8; r++)
                {
                    var sq = new BoardSquare(f, r);
                    var p  = _squares[Idx(sq)];
                    if (p.Type == ChessPieceType.King && p.Color == color) return sq;
                }
            return BoardSquare.Invalid;
        }

        /// <summary>Returns true if any piece of <paramref name="attackerColor"/> attacks <paramref name="sq"/>.</summary>
        public bool IsAttackedBy(BoardSquare sq, ChessColor attackerColor)
        {
            if (!sq.IsValid) return false;

            // Check all attacker pieces
            for (int f = 0; f < 8; f++)
                for (int r = 0; r < 8; r++)
                {
                    var from = new BoardSquare(f, r);
                    var p    = _squares[Idx(from)];
                    if (p.IsEmpty || p.Color != attackerColor) continue;
                    if (Attacks(from, sq, p.Type, attackerColor)) return true;
                }
            return false;
        }

        // ------------------------------------------------------------------ //
        //  Attack table (no legality — just geometric reach)
        // ------------------------------------------------------------------ //
        public bool Attacks(BoardSquare from, BoardSquare to, ChessPieceType type, ChessColor color)
        {
            if (!from.IsValid || !to.IsValid) return false;

            int df = to.File - from.File;
            int dr = to.Rank - from.Rank;

            return type switch
            {
                ChessPieceType.Pawn   => AttacksPawn(df, dr, color),
                ChessPieceType.Knight => AttacksKnight(df, dr),
                ChessPieceType.Bishop => AttacksBishop(from, to, df, dr),
                ChessPieceType.Rook   => AttacksRook(from, to, df, dr),
                ChessPieceType.Queen  => AttacksBishop(from, to, df, dr) || AttacksRook(from, to, df, dr),
                ChessPieceType.King   => AttacksKing(df, dr),
                _                     => false
            };
        }

        private static bool AttacksPawn(int df, int dr, ChessColor color)
        {
            int dir = color == ChessColor.White ? 1 : -1;
            return dr == dir && Math.Abs(df) == 1;
        }

        private static bool AttacksKnight(int df, int dr)
        {
            int adf = Math.Abs(df), adr = Math.Abs(dr);
            return (adf == 1 && adr == 2) || (adf == 2 && adr == 1);
        }

        private bool AttacksBishop(BoardSquare from, BoardSquare to, int df, int dr)
        {
            if (Math.Abs(df) != Math.Abs(dr) || df == 0) return false;
            return !IsBlockedDiagonal(from, to, df, dr);
        }

        private bool AttacksRook(BoardSquare from, BoardSquare to, int df, int dr)
        {
            if (df != 0 && dr != 0) return false;
            if (df == 0 && dr == 0) return false;
            return !IsBlockedStraight(from, to, df, dr);
        }

        private static bool AttacksKing(int df, int dr)
            => Math.Abs(df) <= 1 && Math.Abs(dr) <= 1 && (df != 0 || dr != 0);

        private bool IsBlockedDiagonal(BoardSquare from, BoardSquare to, int df, int dr)
        {
            int sf = Math.Sign(df), sr = Math.Sign(dr);
            int f = from.File + sf, r = from.Rank + sr;
            while (f != to.File || r != to.Rank)
            {
                if (!_squares[Idx(f, r)].IsEmpty) return true;
                f += sf; r += sr;
            }
            return false;
        }

        private bool IsBlockedStraight(BoardSquare from, BoardSquare to, int df, int dr)
        {
            int sf = Math.Sign(df), sr = Math.Sign(dr);
            int f = from.File + sf, r = from.Rank + sr;
            while (f != to.File || r != to.Rank)
            {
                if (!_squares[Idx(f, r)].IsEmpty) return true;
                f += sf; r += sr;
            }
            return false;
        }

        // ------------------------------------------------------------------ //
        //  Deterministic Zobrist hash (for AI transposition table)
        // ------------------------------------------------------------------ //

        private static readonly ulong[] ZobristPieces = new ulong[12 * 64];
        private static readonly ulong[] ZobristCastling = new ulong[16];
        private static readonly ulong[] ZobristEpFiles = new ulong[8];
        private static readonly ulong   ZobristBlackToMove;

        static ChessBoard()
        {
            ulong seed = 0x9E3779B97F4A7C15UL;
            for (int i = 0; i < ZobristPieces.Length; i++) ZobristPieces[i] = NextSplitMix64(ref seed);
            for (int i = 0; i < ZobristCastling.Length; i++) ZobristCastling[i] = NextSplitMix64(ref seed);
            for (int i = 0; i < ZobristEpFiles.Length; i++) ZobristEpFiles[i] = NextSplitMix64(ref seed);
            ZobristBlackToMove = NextSplitMix64(ref seed);
        }

        private static ulong NextSplitMix64(ref ulong state)
        {
            state += 0x9E3779B97F4A7C15UL;
            ulong z = state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        /// <summary>
        /// Computes a deterministic 64-bit Zobrist hash of piece placement,
        /// side to move, castling rights, and en passant file (only when legal EP exists).
        /// </summary>
        public ulong ComputeZobristHash(GameState state, bool includeEpOnlyIfLegal = true)
        {
            ulong hash = 0UL;
            for (int i = 0; i < 64; i++)
            {
                var p = _squares[i];
                if (p.IsEmpty) continue;
                int pieceIdx = ((int)p.Color * 6) + ((int)p.Type - 1);
                hash ^= ZobristPieces[pieceIdx * 64 + i];
            }

            if (state.SideToMove == ChessColor.Black)
                hash ^= ZobristBlackToMove;

            hash ^= ZobristCastling[(int)state.Castling & 0xF];

            if (state.EnPassantTarget.IsValid)
            {
                if (!includeEpOnlyIfLegal || MoveGenerator.HasLegalEnPassantCapture(this, state))
                    hash ^= ZobristEpFiles[state.EnPassantTarget.File];
            }

            return hash;
        }

        /// <summary>Builds a 4-field canonical FEN position key for collision-free repetition detection.</summary>
        public string BuildPlacementKey()
        {
            var sb = new System.Text.StringBuilder(72);
            for (int r = 7; r >= 0; r--)
            {
                int empty = 0;
                for (int f = 0; f < 8; f++)
                {
                    var p = _squares[Idx(f, r)];
                    if (p.IsEmpty) { empty++; continue; }
                    if (empty > 0) { sb.Append(empty); empty = 0; }
                    sb.Append(PieceChar(p));
                }
                if (empty > 0) sb.Append(empty);
                if (r > 0) sb.Append('/');
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------------ //
        //  Debug
        // ------------------------------------------------------------------ //
        public override string ToString()
        {
            var sb = new System.Text.StringBuilder();
            for (int r = 7; r >= 0; r--)
            {
                sb.Append($"{r + 1} ");
                for (int f = 0; f < 8; f++)
                {
                    var p = _squares[Idx(f, r)];
                    sb.Append(p.IsEmpty ? '.' : PieceChar(p));
                    sb.Append(' ');
                }
                sb.AppendLine();
            }
            sb.Append("  a b c d e f g h");
            return sb.ToString();
        }

        private static char PieceChar(ChessPiece p)
        {
            char c = p.Type switch
            {
                ChessPieceType.Pawn   => 'p',
                ChessPieceType.Knight => 'n',
                ChessPieceType.Bishop => 'b',
                ChessPieceType.Rook   => 'r',
                ChessPieceType.Queen  => 'q',
                ChessPieceType.King   => 'k',
                _                     => '?'
            };
            return p.Color == ChessColor.White ? char.ToUpper(c) : c;
        }
    }
}
