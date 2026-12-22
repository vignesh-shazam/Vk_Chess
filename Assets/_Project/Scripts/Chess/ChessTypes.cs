namespace ChessRealms.Chess
{
    // ------------------------------------------------------------------ //
    //  Fundamental chess types used across all systems
    // ------------------------------------------------------------------ //

    public enum ChessPieceType
    {
        None = 0,
        Pawn,
        Knight,
        Bishop,
        Rook,
        Queen,
        King
    }

    public enum ChessColor
    {
        White = 0,
        Black = 1
    }

    public enum GameResult
    {
        None,
        WhiteWins,
        BlackWins,
        Draw,
        Stalemate,
        Resigned,
        Timeout,
        Abandoned
    }

    public enum GameModeType
    {
        OfflineVsAI,
        LocalPassAndPlay,
        OnlineMatchmaking,
        PrivateRoom,
        ScheduledMatch,
        Practice
    }

    public enum DrawReason
    {
        None,
        Stalemate,
        InsufficientMaterial,
        ThreefoldRepetition,
        FiftyMoveRule,
        Agreement
    }

    public enum SpecialMoveType
    {
        None,
        EnPassant,
        CastleKingside,
        CastleQueenside,
        PawnPromotion
    }

    // ------------------------------------------------------------------ //
    //  Board square (file 0-7 = a-h, rank 0-7 = 1-8)
    // ------------------------------------------------------------------ //

    public readonly struct BoardSquare
    {
        public readonly int File;  // 0 = a, 7 = h
        public readonly int Rank;  // 0 = rank 1, 7 = rank 8

        public BoardSquare(int file, int rank)
        {
            File = file;
            Rank = rank;
        }

        public bool IsValid => File >= 0 && File <= 7 && Rank >= 0 && Rank <= 7;

        public static BoardSquare Invalid => new(-1, -1);

        /// <summary>Algebraic notation, e.g. "e4"</summary>
        public string Algebraic => IsValid ? $"{(char)('a' + File)}{Rank + 1}" : "??";

        /// <summary>Parse algebraic notation. Returns Invalid on parse failure.</summary>
        public static BoardSquare FromAlgebraic(string an)
        {
            if (an == null || an.Length < 2) return Invalid;
            int file = an[0] - 'a';
            if (!int.TryParse(an[1].ToString(), out int rankOneBased)) return Invalid;
            return new BoardSquare(file, rankOneBased - 1);
        }

        public override string ToString() => Algebraic;

        public bool Equals(BoardSquare other) => File == other.File && Rank == other.Rank;
        public override bool Equals(object obj) => obj is BoardSquare s && Equals(s);
        public override int GetHashCode() => File * 8 + Rank;

        public static bool operator ==(BoardSquare a, BoardSquare b) => a.Equals(b);
        public static bool operator !=(BoardSquare a, BoardSquare b) => !a.Equals(b);
    }

    // ------------------------------------------------------------------ //
    //  Chess piece
    // ------------------------------------------------------------------ //

    public readonly struct ChessPiece
    {
        public readonly ChessPieceType Type;
        public readonly ChessColor Color;

        public static readonly ChessPiece Empty = new(ChessPieceType.None, ChessColor.White);

        public ChessPiece(ChessPieceType type, ChessColor color)
        {
            Type = type;
            Color = color;
        }

        public bool IsEmpty => Type == ChessPieceType.None;

        public override string ToString() => IsEmpty ? "." : $"{Color}{Type}";
    }

    // ------------------------------------------------------------------ //
    //  Chess move
    // ------------------------------------------------------------------ //

    public readonly struct ChessMove
    {
        public readonly BoardSquare From;
        public readonly BoardSquare To;
        public readonly SpecialMoveType Special;
        public readonly ChessPieceType PromotionPiece;

        public ChessMove(BoardSquare from, BoardSquare to,
            SpecialMoveType special = SpecialMoveType.None,
            ChessPieceType promotion = ChessPieceType.Queen)
        {
            From = from;
            To = to;
            Special = special;
            PromotionPiece = promotion;
        }

        public bool IsPromotion => Special == SpecialMoveType.PawnPromotion;
        public bool IsCastle => Special == SpecialMoveType.CastleKingside
                             || Special == SpecialMoveType.CastleQueenside;
        public bool IsEnPassant => Special == SpecialMoveType.EnPassant;

        public override string ToString() =>
            $"{From.Algebraic}{To.Algebraic}" +
            (IsPromotion ? PromotionPiece.ToString()[0].ToString().ToLower() : "");
    }
}
