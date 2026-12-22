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

    // ------------------------------------------------------------------ //
    //  Online matchmaking / network events
    // ------------------------------------------------------------------ //

    public readonly struct MatchServiceConnectedEvent    { }
    public readonly struct MatchServiceDisconnectedEvent
    {
        public readonly bool WasClean;
        public MatchServiceDisconnectedEvent(bool clean) => WasClean = clean;
    }
    public readonly struct MatchServiceErrorEvent
    {
        public readonly string Code;
        public readonly string Message;
        public MatchServiceErrorEvent(string code, string msg) { Code = code; Message = msg; }
    }

    public readonly struct MatchmakingQueuedEvent
    {
        public readonly ChessRealms.Data.Match.TimeControl TimeControl;
        public MatchmakingQueuedEvent(ChessRealms.Data.Match.TimeControl tc) => TimeControl = tc;
    }
    public readonly struct MatchmakingCancelledEvent { }
    public readonly struct MatchReconnectingEvent
    {
        public readonly int Attempt;
        public MatchReconnectingEvent(int attempt) => Attempt = attempt;
    }

    public readonly struct MatchFoundEvent
    {
        public readonly ChessRealms.Networking.MatchFoundMsg Message;
        public MatchFoundEvent(ChessRealms.Networking.MatchFoundMsg m) => Message = m;
    }
    public readonly struct MatchStartedEvent
    {
        public readonly ChessRealms.Networking.MatchStartMsg Message;
        public MatchStartedEvent(ChessRealms.Networking.MatchStartMsg m) => Message = m;
    }
    public readonly struct ServerMoveConfirmedEvent
    {
        public readonly ChessRealms.Networking.MoveConfirmedMsg Message;
        public ServerMoveConfirmedEvent(ChessRealms.Networking.MoveConfirmedMsg m) => Message = m;
    }
    public readonly struct ServerMoveRejectedEvent
    {
        public readonly ChessRealms.Networking.MoveRejectedMsg Message;
        public ServerMoveRejectedEvent(ChessRealms.Networking.MoveRejectedMsg m) => Message = m;
    }
    public readonly struct OpponentMoveReceivedEvent
    {
        public readonly ChessRealms.Networking.OpponentMoveMsg Message;
        public OpponentMoveReceivedEvent(ChessRealms.Networking.OpponentMoveMsg m) => Message = m;
    }
    public readonly struct ClockUpdateEvent
    {
        public readonly ChessRealms.Networking.ClockUpdateMsg Message;
        public ClockUpdateEvent(ChessRealms.Networking.ClockUpdateMsg m) => Message = m;
    }
    public readonly struct OnlineGameOverEvent
    {
        public readonly ChessRealms.Networking.GameOverMsg Message;
        public OnlineGameOverEvent(ChessRealms.Networking.GameOverMsg m) => Message = m;
    }
    public readonly struct StateSyncEvent
    {
        public readonly ChessRealms.Networking.StateSyncMsg Message;
        public StateSyncEvent(ChessRealms.Networking.StateSyncMsg m) => Message = m;
    }
    public readonly struct DrawOfferedEvent    { }
    public readonly struct DrawAcceptedEvent   { }
    public readonly struct DrawDeclinedEvent   { }
    public readonly struct OpponentDisconnectedEvent { }
    public readonly struct OpponentReconnectedEvent  { }

    // ------------------------------------------------------------------ //
    //  Private room events
    // ------------------------------------------------------------------ //

    public readonly struct RoomCreatedEvent
    {
        public readonly ChessRealms.Networking.RoomCreatedMsg Message;
        public RoomCreatedEvent(ChessRealms.Networking.RoomCreatedMsg m) => Message = m;
    }
    public readonly struct RoomJoinedEvent
    {
        public readonly ChessRealms.Networking.RoomJoinedMsg Message;
        public RoomJoinedEvent(ChessRealms.Networking.RoomJoinedMsg m) => Message = m;
    }
    public readonly struct RoomGuestJoinedEvent
    {
        public readonly ChessRealms.Networking.GuestJoinedMsg Message;
        public RoomGuestJoinedEvent(ChessRealms.Networking.GuestJoinedMsg m) => Message = m;
    }
    public readonly struct RoomGuestLeftEvent    { }
    public readonly struct RoomPlayerReadyEvent
    {
        public readonly ChessRealms.Networking.PlayerReadyMsg Message;
        public RoomPlayerReadyEvent(ChessRealms.Networking.PlayerReadyMsg m) => Message = m;
    }
    public readonly struct RoomColorChosenEvent
    {
        public readonly ChessRealms.Networking.ColorChosenMsg Message;
        public RoomColorChosenEvent(ChessRealms.Networking.ColorChosenMsg m) => Message = m;
    }
    public readonly struct RoomMatchStartedEvent
    {
        public readonly ChessRealms.Networking.RoomMatchStartMsg Message;
        public RoomMatchStartedEvent(ChessRealms.Networking.RoomMatchStartMsg m) => Message = m;
    }
    public readonly struct RematchRequestedEvent { }
    public readonly struct RematchAcceptedEvent  { }
    public readonly struct RematchDeclinedEvent  { }
    public readonly struct RoomHostDisconnectedEvent { }
    public readonly struct RoomExpiredEvent      { }
    public readonly struct RoomErrorEvent
    {
        public readonly string Code;
        public readonly string Message;
        public RoomErrorEvent(string code, string msg) { Code = code; Message = msg; }
    }
    public readonly struct RoomMoveRequestedEvent
    {
        public readonly ChessRealms.Chess.ChessMove Move;
        public readonly string RequestId;
        public RoomMoveRequestedEvent(ChessRealms.Chess.ChessMove m, string r) { Move = m; RequestId = r; }
    }

    // ------------------------------------------------------------------ //
    //  Scheduled match events
    // ------------------------------------------------------------------ //

    public readonly struct ScheduleLoadedEvent
    {
        public readonly System.Collections.Generic.List<ChessRealms.Data.Schedule.ScheduledMatchInvite> Invites;
        public ScheduleLoadedEvent(System.Collections.Generic.List<ChessRealms.Data.Schedule.ScheduledMatchInvite> i) => Invites = i;
    }
    public readonly struct InviteCreatedEvent
    {
        public readonly ChessRealms.Data.Schedule.ScheduledMatchInvite Invite;
        public InviteCreatedEvent(ChessRealms.Data.Schedule.ScheduledMatchInvite i) => Invite = i;
    }
    public readonly struct InviteAcceptedEvent
    {
        public readonly ChessRealms.Data.Schedule.ScheduledMatchInvite Invite;
        public InviteAcceptedEvent(ChessRealms.Data.Schedule.ScheduledMatchInvite i) => Invite = i;
    }
    public readonly struct InviteDeclinedEvent
    {
        public readonly ChessRealms.Data.Schedule.ScheduledMatchInvite Invite;
        public InviteDeclinedEvent(ChessRealms.Data.Schedule.ScheduledMatchInvite i) => Invite = i;
    }
    public readonly struct InviteRescheduledEvent
    {
        public readonly ChessRealms.Data.Schedule.ScheduledMatchInvite Invite;
        public InviteRescheduledEvent(ChessRealms.Data.Schedule.ScheduledMatchInvite i) => Invite = i;
    }
    public readonly struct InviteCancelledEvent
    {
        public readonly ChessRealms.Data.Schedule.ScheduledMatchInvite Invite;
        public InviteCancelledEvent(ChessRealms.Data.Schedule.ScheduledMatchInvite i) => Invite = i;
    }
    public readonly struct ScheduledLobbyEnteredEvent
    {
        public readonly ChessRealms.Data.Schedule.ScheduledMatchInvite Invite;
        public ScheduledLobbyEnteredEvent(ChessRealms.Data.Schedule.ScheduledMatchInvite i) => Invite = i;
    }
    public readonly struct ScheduledLobbyJoinedEvent    { }
    public readonly struct ScheduledLobbyOpponentReadyEvent { }
    public readonly struct ScheduledLobbyExpiredEvent   { }
    public readonly struct ScheduledLobbyLeftEvent      { }

    // ------------------------------------------------------------------ //
    //  Marketplace / inventory events
    // ------------------------------------------------------------------ //

    public readonly struct InventoryLoadedEvent
    {
        public readonly ChessRealms.Data.Inventory.PlayerInventory Inventory;
        public InventoryLoadedEvent(ChessRealms.Data.Inventory.PlayerInventory i) => Inventory = i;
    }
    public readonly struct BoardEquippedEvent
    {
        public readonly string ThemeId;
        public BoardEquippedEvent(string id) => ThemeId = id;
    }
    public readonly struct ItemPurchasedEvent
    {
        public readonly string ItemId;
        public ItemPurchasedEvent(string id) => ItemId = id;
    }
    public readonly struct ItemTrialGrantedEvent
    {
        public readonly string   ItemId;
        public readonly System.DateTime ExpiresAt;
        public ItemTrialGrantedEvent(string id, System.DateTime exp) { ItemId = id; ExpiresAt = exp; }
    }
    public readonly struct ItemRevokedEvent
    {
        public readonly string ItemId;
        public ItemRevokedEvent(string id) => ItemId = id;
    }
    public readonly struct MarketplacePreviewChangedEvent
    {
        public readonly ChessRealms.Marketplace.CatalogEntry Entry;
        public MarketplacePreviewChangedEvent(ChessRealms.Marketplace.CatalogEntry e) => Entry = e;
    }

    // ------------------------------------------------------------------ //
    //  Rewarded ads events
    // ------------------------------------------------------------------ //

    public readonly struct AdStartedEvent
    {
        public readonly ChessRealms.Data.Ads.RewardType RewardType;
        public AdStartedEvent(ChessRealms.Data.Ads.RewardType t) => RewardType = t;
    }
    public readonly struct AdRewardGrantedEvent
    {
        public readonly ChessRealms.Data.Ads.AdReward Reward;
        public AdRewardGrantedEvent(ChessRealms.Data.Ads.AdReward r) => Reward = r;
    }
    public readonly struct AdSkippedOrFailedEvent
    {
        public readonly ChessRealms.Data.Ads.RewardType RewardType;
        public readonly ChessRealms.Ads.AdResult        Result;
        public AdSkippedOrFailedEvent(ChessRealms.Data.Ads.RewardType t, ChessRealms.Ads.AdResult r)
        { RewardType = t; Result = r; }
    }

    // ------------------------------------------------------------------ //
    //  Purchase events
    // ------------------------------------------------------------------ //

    public readonly struct PurchaseStartedEvent
    {
        public readonly string ProductId;
        public PurchaseStartedEvent(string id) => ProductId = id;
    }
    public readonly struct PurchaseCompletedEvent
    {
        public readonly ChessRealms.Data.Purchases.PurchaseRecord Record;
        public PurchaseCompletedEvent(ChessRealms.Data.Purchases.PurchaseRecord r) => Record = r;
    }
    public readonly struct PurchaseCancelledEvent
    {
        public readonly string ProductId;
        public PurchaseCancelledEvent(string id) => ProductId = id;
    }
    public readonly struct PurchaseFailedEvent
    {
        public readonly string ProductId;
        public readonly string Reason;
        public PurchaseFailedEvent(string id, string r) { ProductId = id; Reason = r; }
    }
    public readonly struct PurchasePendingEvent
    {
        public readonly string ProductId;
        public PurchasePendingEvent(string id) => ProductId = id;
    }
    public readonly struct PurchaseRevokedEvent
    {
        public readonly string ProductId;
        public PurchaseRevokedEvent(string id) => ProductId = id;
    }
    public readonly struct PurchaseRestoreCompletedEvent
    {
        public readonly int RestoredCount;
        public PurchaseRestoreCompletedEvent(int n) => RestoredCount = n;
    }

    // ------------------------------------------------------------------ //
    //  Competitive / rating events
    // ------------------------------------------------------------------ //

    public readonly struct RatingLoadedEvent
    {
        public readonly ChessRealms.Data.Competitive.RatingSnapshot Snapshot;
        public RatingLoadedEvent(ChessRealms.Data.Competitive.RatingSnapshot s) => Snapshot = s;
    }
    public readonly struct RatingChangedEvent
    {
        public readonly ChessRealms.Data.Competitive.RatingChange Change;
        public RatingChangedEvent(ChessRealms.Data.Competitive.RatingChange c) => Change = c;
    }
    public readonly struct LeaderboardFetchedEvent
    {
        public readonly ChessRealms.Data.Competitive.LeaderboardPage Page;
        public LeaderboardFetchedEvent(ChessRealms.Data.Competitive.LeaderboardPage p) => Page = p;
    }
    public readonly struct AchievementsLoadedEvent
    {
        public readonly System.Collections.Generic.List<ChessRealms.Data.Competitive.PlayerAchievement> Achievements;
        public AchievementsLoadedEvent(System.Collections.Generic.List<ChessRealms.Data.Competitive.PlayerAchievement> a) => Achievements = a;
    }
    public readonly struct AchievementUnlockedEvent
    {
        public readonly string AchievementId;
        public readonly string DisplayName;
        public readonly int    CoinsGranted;
        public AchievementUnlockedEvent(string id, string name, int coins)
        { AchievementId = id; DisplayName = name; CoinsGranted = coins; }
    }
    public readonly struct TournamentsLoadedEvent
    {
        public readonly System.Collections.Generic.List<ChessRealms.Data.Competitive.TournamentDefinition> Tournaments;
        public TournamentsLoadedEvent(System.Collections.Generic.List<ChessRealms.Data.Competitive.TournamentDefinition> t) => Tournaments = t;
    }
    public readonly struct TournamentRegisteredEvent
    {
        public readonly string TournamentId;
        public TournamentRegisteredEvent(string id) => TournamentId = id;
    }
    public readonly struct TournamentUnregisteredEvent
    {
        public readonly string TournamentId;
        public TournamentUnregisteredEvent(string id) => TournamentId = id;
    }

    // ------------------------------------------------------------------ //
    //  Social events
    // ------------------------------------------------------------------ //

    public readonly struct FriendsLoadedEvent
    {
        public readonly System.Collections.Generic.List<ChessRealms.Data.Social.FriendProfile> Friends;
        public FriendsLoadedEvent(System.Collections.Generic.List<ChessRealms.Data.Social.FriendProfile> f) => Friends = f;
    }
    public readonly struct FriendRequestSentEvent
    {
        public readonly ChessRealms.Data.Social.FriendRequest Request;
        public FriendRequestSentEvent(ChessRealms.Data.Social.FriendRequest r) => Request = r;
    }
    public readonly struct FriendRequestReceivedEvent
    {
        public readonly ChessRealms.Data.Social.FriendRequest Request;
        public FriendRequestReceivedEvent(ChessRealms.Data.Social.FriendRequest r) => Request = r;
    }
    public readonly struct FriendRequestAcceptedEvent
    {
        public readonly ChessRealms.Data.Social.FriendRequest Request;
        public FriendRequestAcceptedEvent(ChessRealms.Data.Social.FriendRequest r) => Request = r;
    }
    public readonly struct FriendRequestDeclinedEvent
    {
        public readonly ChessRealms.Data.Social.FriendRequest Request;
        public FriendRequestDeclinedEvent(ChessRealms.Data.Social.FriendRequest r) => Request = r;
    }
    public readonly struct FriendRemovedEvent
    {
        public readonly string PlayerId;
        public FriendRemovedEvent(string id) => PlayerId = id;
    }
    public readonly struct FriendPresenceChangedEvent
    {
        public readonly string                             PlayerId;
        public readonly ChessRealms.Data.Social.PresenceStatus Presence;
        public FriendPresenceChangedEvent(string id, ChessRealms.Data.Social.PresenceStatus p)
        { PlayerId = id; Presence = p; }
    }
    public readonly struct PlayerBlockedEvent
    {
        public readonly string PlayerId;
        public PlayerBlockedEvent(string id) => PlayerId = id;
    }
    public readonly struct PlayerUnblockedEvent
    {
        public readonly string PlayerId;
        public PlayerUnblockedEvent(string id) => PlayerId = id;
    }
    public readonly struct PlayerReportedEvent
    {
        public readonly ChessRealms.Data.Social.PlayerReport Report;
        public PlayerReportedEvent(ChessRealms.Data.Social.PlayerReport r) => Report = r;
    }
    public readonly struct ChatMessageSentEvent
    {
        public readonly ChessRealms.Data.Social.ChatMessage Message;
        public ChatMessageSentEvent(ChessRealms.Data.Social.ChatMessage m) => Message = m;
    }
    public readonly struct ChatMessageReceivedEvent
    {
        public readonly ChessRealms.Data.Social.ChatMessage Message;
        public ChatMessageReceivedEvent(ChessRealms.Data.Social.ChatMessage m) => Message = m;
    }

    // ------------------------------------------------------------------ //
    //  Economy / Coin Wallet events
    // ------------------------------------------------------------------ //

    public readonly struct CoinsEarnedEvent
    {
        public readonly int    Amount;
        public readonly string Reason;
        public readonly int    NewBalance;
        public CoinsEarnedEvent(int amount, string reason, int balance)
        { Amount = amount; Reason = reason; NewBalance = balance; }
    }
    public readonly struct CoinsSpentEvent
    {
        public readonly int    Amount;
        public readonly string Reason;
        public readonly int    NewBalance;
        public CoinsSpentEvent(int amount, string reason, int balance)
        { Amount = amount; Reason = reason; NewBalance = balance; }
    }
    public readonly struct CoinsInsufficientEvent
    {
        public readonly int Required;
        public readonly int Available;
        public CoinsInsufficientEvent(int req, int avail) { Required = req; Available = avail; }
    }
    public readonly struct WalletSyncedEvent
    {
        public readonly int Balance;
        public WalletSyncedEvent(int b) => Balance = b;
    }

    // ------------------------------------------------------------------ //
    //  Daily reward events
    // ------------------------------------------------------------------ //

    public readonly struct DailyRewardClaimedEvent
    {
        public readonly ChessRealms.Economy.DailyRewardResult Result;
        public DailyRewardClaimedEvent(ChessRealms.Economy.DailyRewardResult r) => Result = r;
    }

    // ------------------------------------------------------------------ //
    //  Post-match reward events
    // ------------------------------------------------------------------ //

    public readonly struct PostMatchRewardReadyEvent
    {
        public readonly ChessRealms.Economy.PostMatchRewardState State;
        public PostMatchRewardReadyEvent(ChessRealms.Economy.PostMatchRewardState s) => State = s;
    }
    public readonly struct PostMatchAdBonusGrantedEvent
    {
        public readonly int CoinsGranted;
        public PostMatchAdBonusGrantedEvent(int c) => CoinsGranted = c;
    }
    public readonly struct PostMatchAdDeclinedEvent { }

    // ------------------------------------------------------------------ //
    //  Performance / graphics events
    // ------------------------------------------------------------------ //

    public readonly struct QualityPresetChangedEvent
    {
        public readonly ChessRealms.Data.Performance.GraphicsPreset Preset;
        public QualityPresetChangedEvent(ChessRealms.Data.Performance.GraphicsPreset p) => Preset = p;
    }
    public readonly struct PerformanceWarningEvent
    {
        public readonly string Reason;   // e.g. "Low FPS", "High Memory"
        public readonly int    SuggestedQualityLevel;
        public PerformanceWarningEvent(string r, int q) { Reason = r; SuggestedQualityLevel = q; }
    }

    // ------------------------------------------------------------------ //
    //  Remote config events (Phase 17 / real-time APK sync)
    // ------------------------------------------------------------------ //

    public readonly struct RemoteConfigUpdatedEvent
    {
        public readonly ChessRealms.Services.RemoteConfigService Config;
        public RemoteConfigUpdatedEvent(ChessRealms.Services.RemoteConfigService c) => Config = c;
    }
    public readonly struct MaintenanceModeChangedEvent
    {
        public readonly bool   IsEnabled;
        public readonly string Message;
        public MaintenanceModeChangedEvent(bool e, string m) { IsEnabled = e; Message = m; }
    }
}