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
        Agreement,
        SeventyFiveMoveRule,
        FivefoldRepetition
    }

    public enum GameTerminationState
    {
        Active,
        Check,
        Checkmate,
        Stalemate,
        ClaimableDraw,
        AutomaticDraw,
        Resigned,
        Timeout,
        Abandoned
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

        /// <summary>Parse strict 2-character algebraic notation (e.g. "e4"). Returns Invalid on parse failure.</summary>
        public static BoardSquare FromAlgebraic(string an)
        {
            if (an == null || an.Length != 2) return Invalid;
            char fc = an[0];
            char rc = an[1];
            if (fc < 'a' || fc > 'h' || rc < '1' || rc > '8') return Invalid;
            return new BoardSquare(fc - 'a', rc - '1');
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

        public bool Equals(ChessPiece other) => Type == other.Type && Color == other.Color;
        public override bool Equals(object obj) => obj is ChessPiece p && Equals(p);
        public override int GetHashCode() => ((int)Type * 2) + (int)Color;
        public static bool operator ==(ChessPiece a, ChessPiece b) => a.Equals(b);
        public static bool operator !=(ChessPiece a, ChessPiece b) => !a.Equals(b);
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

        public string ToUci() =>
            $"{From.Algebraic}{To.Algebraic}" +
            (IsPromotion ? PromotionChar(PromotionPiece) : "");

        public override string ToString() => ToUci();

        public static bool TryParsePromotionChar(char c, out ChessPieceType type)
        {
            switch (c)
            {
                case 'q': type = ChessPieceType.Queen;  return true;
                case 'r': type = ChessPieceType.Rook;   return true;
                case 'b': type = ChessPieceType.Bishop; return true;
                case 'n': type = ChessPieceType.Knight; return true;
                default:  type = ChessPieceType.None;   return false;
            }
        }

        private static string PromotionChar(ChessPieceType type) => type switch
        {
            ChessPieceType.Queen  => "q",
            ChessPieceType.Rook   => "r",
            ChessPieceType.Bishop => "b",
            ChessPieceType.Knight => "n",
            _                     => "q"
        };

        public bool Equals(ChessMove other) =>
            From == other.From &&
            To == other.To &&
            Special == other.Special &&
            (!IsPromotion || PromotionPiece == other.PromotionPiece);

        public override bool Equals(object obj) => obj is ChessMove m && Equals(m);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = From.GetHashCode();
                hash = (hash * 397) ^ To.GetHashCode();
                hash = (hash * 397) ^ (int)Special;
                if (IsPromotion) hash = (hash * 397) ^ (int)PromotionPiece;
                return hash;
            }
        }

        public static bool operator ==(ChessMove a, ChessMove b) => a.Equals(b);
        public static bool operator !=(ChessMove a, ChessMove b) => !a.Equals(b);
    }
}
