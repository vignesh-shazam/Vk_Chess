using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.Auth;
using ChessRealms.Core;
using ChessRealms.Data.Match;
using ChessRealms.Data.Schedule;
using ChessRealms.GameModes.Online;

namespace ChessRealms.GameModes.Scheduled
{
    /// <summary>
    /// Controls the scheduled-match lobby.
    ///
    /// When a scheduled match lobby opens (10 min before scheduled time),
    /// both players are shown a lobby screen. The first to connect waits;
    /// when both are present, the match starts automatically.
    ///
    /// The lobby reuses the same WebSocket infrastructure as online matchmaking
    /// (Phase 08) — the server creates a private room for the two invited players
    /// and sends a room_match_start once both join.
    ///
    /// If one player doesn't join within the lobby expiry window (30 min after
    /// scheduled time), the other player is released and the invite is marked
    /// Expired.
    ///
    /// Basic scheduled play is NEVER blocked by ad-viewing. Ads may grant
    /// bonus scheduling tokens (Phase 12), but the core feature is always free.
    /// </summary>
    public class ScheduledMatchLobbyController : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Dependencies
        // ------------------------------------------------------------------ //
        [SerializeField] private OnlineGameController _onlineController;

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public ScheduledMatchInvite ActiveInvite { get; private set; }
        public LobbyState           State        { get; private set; } = LobbyState.Idle;

        public enum LobbyState
        {
            Idle,
            WaitingForOpponent,
            BothPresent,
            MatchStarting,
            Expired
        }

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //

        private void OnEnable()
        {
            EventBus.Subscribe<ScheduledLobbyJoinedEvent>(OnLobbyJoined);
            EventBus.Subscribe<ScheduledLobbyOpponentReadyEvent>(OnOpponentReady);
            EventBus.Subscribe<ScheduledLobbyExpiredEvent>(OnLobbyExpired);
            EventBus.Subscribe<MatchStartedEvent>(OnMatchStarted);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ScheduledLobbyJoinedEvent>(OnLobbyJoined);
            EventBus.Unsubscribe<ScheduledLobbyOpponentReadyEvent>(OnOpponentReady);
            EventBus.Unsubscribe<ScheduledLobbyExpiredEvent>(OnLobbyExpired);
            EventBus.Unsubscribe<MatchStartedEvent>(OnMatchStarted);
        }

        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Enter the lobby for a scheduled match.
        /// Call when the lobby open window is reached (CanJoinLobby returns true).
        /// </summary>
        public async Task EnterLobbyAsync(
            ScheduledMatchInvite invite, IAuthService auth, Data.GameConfig config)
        {
            if (State != LobbyState.Idle) return;

            ActiveInvite = invite;
            State        = LobbyState.WaitingForOpponent;

            EventBus.Publish(new ScheduledLobbyEnteredEvent(invite));
            Debug.Log($"[ScheduledLobby] Entering lobby for invite {invite.InviteId}");

            // Connect to match service if not already connected,
            // then signal presence for this invite
            await _onlineController.InitializeAsync(auth, config);

            // Server handles presence tracking and starts match when both join
        }

        public void LeaveLobby()
        {
            if (State == LobbyState.Idle) return;
            ActiveInvite = null;
            State        = LobbyState.Idle;
            EventBus.Publish(new ScheduledLobbyLeftEvent());
        }

        // ------------------------------------------------------------------ //
        //  Event handlers
        // ------------------------------------------------------------------ //

        private void OnLobbyJoined(ScheduledLobbyJoinedEvent _)
        {
            State = LobbyState.WaitingForOpponent;
            Debug.Log("[ScheduledLobby] Joined lobby — waiting for opponent.");
        }

        private void OnOpponentReady(ScheduledLobbyOpponentReadyEvent _)
        {
            State = LobbyState.BothPresent;
            Debug.Log("[ScheduledLobby] Opponent present — match starting shortly.");
        }

        private void OnMatchStarted(MatchStartedEvent _)
        {
            State = LobbyState.MatchStarting;
        }

        private void OnLobbyExpired(ScheduledLobbyExpiredEvent _)
        {
            State = LobbyState.Expired;
            ActiveInvite = null;
            Debug.Log("[ScheduledLobby] Lobby expired — no opponent joined in time.");
        }
    }
}
