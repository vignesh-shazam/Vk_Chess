using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.Auth;
using ChessRealms.Chess;
using ChessRealms.Chess.Engine;
using ChessRealms.Core;
using ChessRealms.Data;
using ChessRealms.Data.Match;
using ChessRealms.Data.Room;
using ChessRealms.Networking;
using ChessRealms.Characters;

namespace ChessRealms.GameModes.PrivateRoom
{
    /// <summary>
    /// Owns the private-room session lifecycle:
    ///
    ///   Create room (host) OR join via code (guest)
    ///   → Lobby (color selection, ready state)
    ///   → Host starts match
    ///   → Game plays (same server-authoritative flow as OnlineGameController)
    ///   → Game ends → rematch option
    ///
    /// Security:
    ///   - Room codes are server-generated; the client never creates them.
    ///   - Room access is validated server-side on every join attempt.
    ///   - Duplicate joins, full-room joins, and expired codes are all
    ///     rejected with a RoomError message.
    ///   - The host can start only when both players are ready.
    /// </summary>
    public class PrivateRoomController : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Dependencies
        // ------------------------------------------------------------------ //
        [SerializeField] private GameStateManager _gameStateManager;
        [SerializeField] private PieceSpawner     _pieceSpawner;
        [SerializeField] private Networking.MatchClock _matchClock;

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public RoomState Room { get; private set; }

        private RoomNetworkClient _roomNet;
        private ChessEngine       _engine;
        private CancellationTokenSource _cts;

        // Pending move (same server-authority pattern as OnlineGameController)
        private string    _pendingRequestId;
        private ChessMove _pendingMove;
        private bool      _hasPendingMove;
        private BoardSquare _selectedSquare = BoardSquare.Invalid;

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //

        private void OnEnable()
        {
            EventBus.Subscribe<RoomCreatedEvent>(OnRoomCreated);
            EventBus.Subscribe<RoomJoinedEvent>(OnRoomJoined);
            EventBus.Subscribe<RoomGuestJoinedEvent>(OnGuestJoined);
            EventBus.Subscribe<RoomGuestLeftEvent>(OnGuestLeft);
            EventBus.Subscribe<RoomPlayerReadyEvent>(OnPlayerReady);
            EventBus.Subscribe<RoomColorChosenEvent>(OnColorChosen);
            EventBus.Subscribe<RoomMatchStartedEvent>(OnMatchStarted);
            EventBus.Subscribe<RematchRequestedEvent>(OnRematchRequested);
            EventBus.Subscribe<RematchAcceptedEvent>(OnRematchAccepted);
            EventBus.Subscribe<RoomHostDisconnectedEvent>(OnHostDisconnected);
            EventBus.Subscribe<RoomExpiredEvent>(OnRoomExpired);
            EventBus.Subscribe<RoomErrorEvent>(OnRoomError);
            EventBus.Subscribe<SquareSelectedEvent>(OnSquareSelected);
            EventBus.Subscribe<ServerMoveConfirmedEvent>(OnMoveConfirmed);
            EventBus.Subscribe<ServerMoveRejectedEvent>(OnMoveRejected);
            EventBus.Subscribe<OpponentMoveReceivedEvent>(OnOpponentMove);
            EventBus.Subscribe<OnlineGameOverEvent>(OnGameOver);
            EventBus.Subscribe<StateSyncEvent>(OnStateSync);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<RoomCreatedEvent>(OnRoomCreated);
            EventBus.Unsubscribe<RoomJoinedEvent>(OnRoomJoined);
            EventBus.Unsubscribe<RoomGuestJoinedEvent>(OnGuestJoined);
            EventBus.Unsubscribe<RoomGuestLeftEvent>(OnGuestLeft);
            EventBus.Unsubscribe<RoomPlayerReadyEvent>(OnPlayerReady);
            EventBus.Unsubscribe<RoomColorChosenEvent>(OnColorChosen);
            EventBus.Unsubscribe<RoomMatchStartedEvent>(OnMatchStarted);
            EventBus.Unsubscribe<RematchRequestedEvent>(OnRematchRequested);
            EventBus.Unsubscribe<RematchAcceptedEvent>(OnRematchAccepted);
            EventBus.Unsubscribe<RoomHostDisconnectedEvent>(OnHostDisconnected);
            EventBus.Unsubscribe<RoomExpiredEvent>(OnRoomExpired);
            EventBus.Unsubscribe<RoomErrorEvent>(OnRoomError);
            EventBus.Unsubscribe<SquareSelectedEvent>(OnSquareSelected);
            EventBus.Unsubscribe<ServerMoveConfirmedEvent>(OnMoveConfirmed);
            EventBus.Unsubscribe<ServerMoveRejectedEvent>(OnMoveRejected);
            EventBus.Unsubscribe<OpponentMoveReceivedEvent>(OnOpponentMove);
            EventBus.Unsubscribe<OnlineGameOverEvent>(OnGameOver);
            EventBus.Unsubscribe<StateSyncEvent>(OnStateSync);
            _cts?.Cancel();
        }

        // ------------------------------------------------------------------ //
        //  Initialization
        // ------------------------------------------------------------------ //

        public void Initialize(WebSocketClient ws, IAuthService auth)
        {
            _roomNet = new RoomNetworkClient(ws, auth);
            _cts     = new CancellationTokenSource();
        }

        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        public Task CreateRoomAsync(TimeControl tc, RoomColorChoice color) =>
            _roomNet.CreateRoomAsync(tc, color);

        public Task JoinRoomAsync(string code) =>
            _roomNet.JoinRoomAsync(code);

        public Task LeaveRoomAsync()
        {
            if (Room == null) return Task.CompletedTask;
            return _roomNet.LeaveRoomAsync(Room.RoomId);
        }

        public Task SetReadyAsync(bool ready)
        {
            if (Room == null) return Task.CompletedTask;
            return _roomNet.SetReadyAsync(Room.RoomId, ready);
        }

        public Task ChooseColorAsync(RoomColorChoice color)
        {
            if (Room == null || !Room.IsHost) return Task.CompletedTask;
            return _roomNet.ChooseColorAsync(Room.RoomId, color);
        }

        public Task StartMatchAsync()
        {
            if (Room == null || !Room.IsHost || !Room.BothReady) return Task.CompletedTask;
            return _roomNet.StartMatchAsync(Room.RoomId);
        }

        public Task RequestRematchAsync() => _roomNet.RequestRematchAsync(Room?.RoomId);
        public Task AcceptRematchAsync()  => _roomNet.AcceptRematchAsync(Room?.RoomId);
        public Task DeclineRematchAsync() => _roomNet.DeclineRematchAsync(Room?.RoomId);

        // ------------------------------------------------------------------ //
        //  Room event handlers
        // ------------------------------------------------------------------ //

        private void OnRoomCreated(RoomCreatedEvent evt)
        {
            Room = new RoomState
            {
                RoomId       = evt.Message.roomId,
                RoomCode     = evt.Message.roomCode,
                HostPlayerId = evt.Message.hostPlayerId,
                HostUsername = evt.Message.hostUsername,
                TimeControl  = evt.Message.timeControl,
                Phase        = RoomPhase.Lobby,
                LocalPlayerId = AuthManager.Instance?.Auth.CurrentSession?.UserId,
                ExpiresAt    = DateTime.TryParse(evt.Message.expiresAt, out var exp) ? exp : DateTime.UtcNow.AddHours(1)
            };
            Room.HostReady = false;
            Debug.Log($"[PrivateRoom] Room created. Code: {Room.RoomCode}");
        }

        private void OnRoomJoined(RoomJoinedEvent evt)
        {
            Room = new RoomState
            {
                RoomId        = evt.Message.roomId,
                RoomCode      = evt.Message.roomCode,
                HostPlayerId  = evt.Message.hostPlayerId,
                HostUsername  = evt.Message.hostUsername,
                GuestPlayerId = evt.Message.guestPlayerId,
                GuestUsername = evt.Message.guestUsername,
                TimeControl   = evt.Message.timeControl,
                Phase         = RoomPhase.Lobby,
                HostReady     = evt.Message.hostReady,
                LocalPlayerId = AuthManager.Instance?.Auth.CurrentSession?.UserId
            };
            if (Enum.TryParse<RoomColorChoice>(evt.Message.hostColorChoice, out var c))
                Room.HostColor = c;
            Debug.Log($"[PrivateRoom] Joined room: {Room.RoomCode}");
        }

        private void OnGuestJoined(RoomGuestJoinedEvent evt)
        {
            if (Room == null) return;
            Room.GuestPlayerId = evt.Message.guestPlayerId;
            Room.GuestUsername = evt.Message.guestUsername;
        }

        private void OnGuestLeft(RoomGuestLeftEvent _)
        {
            if (Room == null) return;
            Room.GuestPlayerId = null;
            Room.GuestUsername = null;
            Room.GuestReady    = false;
        }

        private void OnPlayerReady(RoomPlayerReadyEvent evt)
        {
            if (Room == null) return;
            if (evt.Message.playerId == Room.HostPlayerId)
                Room.HostReady = evt.Message.ready;
            else
                Room.GuestReady = evt.Message.ready;
        }

        private void OnColorChosen(RoomColorChosenEvent evt)
        {
            if (Room == null) return;
            if (Enum.TryParse<RoomColorChoice>(evt.Message.colorChoice, out var c))
                Room.HostColor = c;
        }

        private void OnMatchStarted(RoomMatchStartedEvent evt)
        {
            if (Room == null) return;
            Room.MatchId = evt.Message.matchId;
            Room.Phase   = RoomPhase.Active;

            _engine = new ChessEngine();
            _engine.LoadFEN(evt.Message.fen);

            bool isLocalWhite = Room.LocalPlayerId == evt.Message.whitePlayerId;
            var localColor = isLocalWhite ? ChessColor.White : ChessColor.Black;

            _gameStateManager.StartGame(_engine, GameModeType.PrivateRoom, localColor);
            _pieceSpawner?.SpawnFromEngine(_engine);

            Debug.Log($"[PrivateRoom] Match started. White: {evt.Message.whitePlayerId}");
        }

        private void OnRematchRequested(RematchRequestedEvent _) =>
            Debug.Log("[PrivateRoom] Opponent requests rematch.");

        private void OnRematchAccepted(RematchAcceptedEvent _) =>
            Debug.Log("[PrivateRoom] Rematch accepted — starting new match.");

        private void OnHostDisconnected(RoomHostDisconnectedEvent _)
        {
            if (Room != null) Room.Phase = RoomPhase.Lobby;
            Debug.Log("[PrivateRoom] Host disconnected.");
        }

        private void OnRoomExpired(RoomExpiredEvent _)
        {
            if (Room != null) Room.Phase = RoomPhase.Expired;
            Debug.Log("[PrivateRoom] Room expired.");
        }

        private void OnRoomError(RoomErrorEvent evt) =>
            Debug.LogWarning($"[PrivateRoom] Error {evt.Code}: {evt.Message}");

        // ------------------------------------------------------------------ //
        //  Move flow (identical pattern to OnlineGameController)
        // ------------------------------------------------------------------ //

        private void OnSquareSelected(SquareSelectedEvent evt)
        {
            if (Room?.Phase != RoomPhase.Active || _hasPendingMove || _engine == null) return;

            var localColor = Room.LocalPlayerId == GetWhitePlayerId()
                ? ChessColor.White : ChessColor.Black;
            if (_engine.SideToMove != localColor) return;

            var sq = evt.Square;
            if (!_selectedSquare.IsValid)
            {
                var piece = _engine.GetPiece(sq);
                if (!piece.IsEmpty && piece.Color == localColor)
                    _selectedSquare = sq;
            }
            else
            {
                var move = BuildMove(_selectedSquare, sq);
                _selectedSquare = BoardSquare.Invalid;
                if (!_engine.IsLegalMove(move)) return;

                _pendingMove      = move;
                _pendingRequestId = Guid.NewGuid().ToString();
                _hasPendingMove   = true;

                // Route through shared match network client (Phase 08)
                EventBus.Publish(new RoomMoveRequestedEvent(move, _pendingRequestId));
            }
        }

        private void OnMoveConfirmed(ServerMoveConfirmedEvent evt)
        {
            if (!_hasPendingMove || evt.Message.requestId != _pendingRequestId) return;
            _hasPendingMove = false;
            _gameStateManager.ForceApplyMove(_pendingMove);
            _engine.TryMakeMove(_pendingMove);
        }

        private void OnMoveRejected(ServerMoveRejectedEvent evt)
        {
            if (evt.Message.requestId != _pendingRequestId) return;
            _hasPendingMove = false;
            _selectedSquare = BoardSquare.Invalid;
            EventBus.Publish(new SquareDeselectedEvent());
        }

        private void OnOpponentMove(OpponentMoveReceivedEvent evt)
        {
            var move = AI.AITurnController.ParseUciMove(evt.Message.uciMove, _engine);
            if (!move.From.IsValid) return;
            _gameStateManager.ForceApplyMove(move);
            _engine.TryMakeMove(move);
        }

        private void OnGameOver(OnlineGameOverEvent evt)
        {
            if (Room != null) Room.Phase = RoomPhase.Completed;
            if (Enum.TryParse<Chess.GameResult>(evt.Message.result, out var result))
                _gameStateManager.EndGame(result, evt.Message.winnerPlayerId);
        }

        private void OnStateSync(StateSyncEvent evt)
        {
            if (_engine == null) return;
            _engine.LoadFEN(evt.Message.fen);
            _hasPendingMove = false;
            _pieceSpawner?.SpawnFromEngine(_engine);
        }

        // ------------------------------------------------------------------ //
        //  Helpers
        // ------------------------------------------------------------------ //

        private ChessMove BuildMove(BoardSquare from, BoardSquare to)
        {
            var piece   = _engine.GetPiece(from);
            var special = SpecialMoveType.None;
            var promo   = ChessPieceType.Queen;

            if (piece.Type == ChessPieceType.King)
            {
                int df = to.File - from.File;
                if (df ==  2) special = SpecialMoveType.CastleKingside;
                if (df == -2) special = SpecialMoveType.CastleQueenside;
            }
            if (piece.Type == ChessPieceType.Pawn && from.File != to.File
                && _engine.GetPiece(to).IsEmpty)
                special = SpecialMoveType.EnPassant;

            int promoRank = piece.Color == ChessColor.White ? 7 : 0;
            if (piece.Type == ChessPieceType.Pawn && to.Rank == promoRank)
                special = SpecialMoveType.PawnPromotion;

            return new ChessMove(from, to, special, promo);
        }

        private string GetWhitePlayerId() =>
            Room?.MatchId != null ? Room.HostPlayerId : null; // set properly in OnMatchStarted
    }
}
