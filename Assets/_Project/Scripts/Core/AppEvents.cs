using ChessRealms.Chess;

namespace ChessRealms.Core
{
    // ------------------------------------------------------------------ //
    //  Game flow events
    // ------------------------------------------------------------------ //

    public readonly struct GameStartedEvent
    {
        public readonly GameModeType Mode;
        public GameStartedEvent(GameModeType mode) => Mode = mode;
    }

    public readonly struct GameEndedEvent
    {
        public readonly GameResult Result;
        public readonly string WinnerPlayerId;
        public GameEndedEvent(GameResult result, string winnerId = null)
        {
            Result = result;
            WinnerPlayerId = winnerId;
        }
    }

    public readonly struct GamePausedEvent  { }
    public readonly struct GameResumedEvent { }

    // ------------------------------------------------------------------ //
    //  Chess events
    // ------------------------------------------------------------------ //

    public readonly struct PieceMoveEvent
    {
        public readonly ChessMove Move;
        public readonly bool IsAnimated;
        public PieceMoveEvent(ChessMove move, bool animated = true)
        {
            Move = move;
            IsAnimated = animated;
        }
    }

    public readonly struct PieceCapturedEvent
    {
        public readonly ChessPieceType PieceType;
        public readonly ChessColor PieceColor;
        public readonly BoardSquare Square;
        public PieceCapturedEvent(ChessPieceType type, ChessColor color, BoardSquare square)
        {
            PieceType = type;
            PieceColor = color;
            Square = square;
        }
    }

    public readonly struct CheckEvent
    {
        public readonly ChessColor PlayerInCheck;
        public CheckEvent(ChessColor player) => PlayerInCheck = player;
    }

    public readonly struct CheckmateEvent
    {
        public readonly ChessColor LosingColor;
        public CheckmateEvent(ChessColor loser) => LosingColor = loser;
    }

    public readonly struct StalemateEvent { }

    public readonly struct PromotionRequestedEvent
    {
        public readonly BoardSquare TargetSquare;
        public readonly ChessColor Color;
        public PromotionRequestedEvent(BoardSquare sq, ChessColor c) { TargetSquare = sq; Color = c; }
    }

    // ------------------------------------------------------------------ //
    //  UI events
    // ------------------------------------------------------------------ //

    public readonly struct SquareSelectedEvent
    {
        public readonly BoardSquare Square;
        public SquareSelectedEvent(BoardSquare sq) => Square = sq;
    }

    public readonly struct SquareDeselectedEvent { }

    public readonly struct SettingsChangedEvent { }

    // ------------------------------------------------------------------ //
    //  Board / environment events
    // ------------------------------------------------------------------ //

    public readonly struct BoardThemeChangedEvent
    {
        public readonly ChessRealms.Data.BoardThemeData Theme;
        public BoardThemeChangedEvent(ChessRealms.Data.BoardThemeData theme) => Theme = theme;
    }

    // ------------------------------------------------------------------ //
    //  Offline / AI events
    // ------------------------------------------------------------------ //

    public readonly struct AIThinkingStartedEvent { }
    public readonly struct AIThinkingEndedEvent
    {
        public readonly ChessMove Move;
        public AIThinkingEndedEvent(ChessMove move) => Move = move;
    }

    public readonly struct GameSavedEvent   { }
    public readonly struct GameRestoredEvent { }

    // ------------------------------------------------------------------ //
    //  Auth / profile events
    // ------------------------------------------------------------------ //

    public readonly struct AuthStateChangedEvent
    {
        public readonly ChessRealms.Auth.AuthState State;
        public AuthStateChangedEvent(ChessRealms.Auth.AuthState s) => State = s;
    }

    public readonly struct AuthReadyEvent
    {
        public readonly ChessRealms.Auth.AuthSession Session;
        public AuthReadyEvent(ChessRealms.Auth.AuthSession s) => Session = s;
    }

    public readonly struct AuthSignedInEvent
    {
        public readonly ChessRealms.Auth.AuthSession Session;
        public AuthSignedInEvent(ChessRealms.Auth.AuthSession s) => Session = s;
    }

    public readonly struct AuthGuestStartedEvent
    {
        public readonly ChessRealms.Auth.AuthSession Session;
        public AuthGuestStartedEvent(ChessRealms.Auth.AuthSession s) => Session = s;
    }

    public readonly struct AuthSignedOutEvent { }

    public readonly struct ProfileLoadedEvent
    {
        public readonly ChessRealms.Data.Profile.PlayerProfile Profile;
        public ProfileLoadedEvent(ChessRealms.Data.Profile.PlayerProfile p) => Profile = p;
    }

    public readonly struct ProfileUpdatedEvent
    {
        public readonly ChessRealms.Data.Profile.PlayerProfile Profile;
        public ProfileUpdatedEvent(ChessRealms.Data.Profile.PlayerProfile p) => Profile = p;
    }
}
