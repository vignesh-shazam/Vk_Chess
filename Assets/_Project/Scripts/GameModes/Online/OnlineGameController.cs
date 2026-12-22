using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.AI;
using ChessRealms.Auth;
using ChessRealms.Chess;
using ChessRealms.Chess.Engine;
using ChessRealms.Core;
using ChessRealms.Data;
using ChessRealms.Data.Match;
using ChessRealms.Networking;
using ChessRealms.Characters;

namespace ChessRealms.GameModes.Online
{
    /// <summary>
    /// Owns the online game session lifecycle:
    ///
    ///   Connect → Join queue → Match found → Game starts → Moves exchange
    ///   → Game ends → Disconnect
    ///
    /// Move validation rules:
    ///   - Local player taps a square → GameStateManager checks legality via
    ///     ChessEngine → if legal, sends move to server via MatchNetworkClient.
    ///   - Server confirms → OnlineGameController calls GameStateManager.ForceApplyMove.
    ///   - Server rejects → move is rolled back (highlight cleared, no board change).
    ///   - Opponent move received → GameStateManager.ForceApplyMove applied directly.
    ///
    /// The client NEVER applies a move unilaterally to the board.
    /// ChessEngine on the client is used only for legal-move highlighting and
    ///   pre-validation before sending to the server.
    /// </summary>
    public class OnlineGameController : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Dependencies
        // ------------------------------------------------------------------ //
        [SerializeField] private GameStateManager _gameStateManager;
        [SerializeField] private PieceSpawner     _pieceSpawner;
        [SerializeField] private MatchClock       _matchClock;

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        private MatchNetworkClient _net;
        private ChessEngine        _engine;
        private LiveMatchState     _liveMatch;
        private CancellationTokenSource _cts;

        // Pending move: sent to server, awaiting confirmation
        private string _pendingRequestId;
        private ChessMove _pendingMove;
        private bool      _hasPendingMove;

        public LiveMatchState LiveMatch => _liveMatch;
        public bool IsInMatch => _liveMatch?.Phase == MatchPhase.Active;

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //

        private void OnEnable()
        {
            EventBus.Subscribe<SquareSelectedEvent>(OnSquareSelected);
            EventBus.Subscribe<MatchFoundEvent>(OnMatchFound);
            EventBus.Subscribe<MatchStartedEvent>(OnMatchStarted);
            EventBus.Subscribe<ServerMoveConfirmedEvent>(OnMoveConfirmed);
            EventBus.Subscribe<ServerMoveRejectedEvent>(OnMoveRejected);
            EventBus.Subscribe<OpponentMoveReceivedEvent>(OnOpponentMove);
            EventBus.Subscribe<OnlineGameOverEvent>(OnGameOver);
            EventBus.Subscribe<StateSyncEvent>(OnStateSync);
            EventBus.Subscribe<OpponentDisconnectedEvent>(OnOpponentDisconnected);
            EventBus.Subscribe<OpponentReconnectedEvent>(OnOpponentReconnected);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SquareSelectedEvent>(OnSquareSelected);
            EventBus.Unsubscribe<MatchFoundEvent>(OnMatchFound);
            EventBus.Unsubscribe<MatchStartedEvent>(OnMatchStarted);
            EventBus.Unsubscribe<ServerMoveConfirmedEvent>(OnMoveConfirmed);
            EventBus.Unsubscribe<ServerMoveRejectedEvent>(OnMoveRejected);
            EventBus.Unsubscribe<OpponentMoveReceivedEvent>(OnOpponentMove);
            EventBus.Unsubscribe<OnlineGameOverEvent>(OnGameOver);
            EventBus.Unsubscribe<StateSyncEvent>(OnStateSync);
            EventBus.Unsubscribe<OpponentDisconnectedEvent>(OnOpponentDisconnected);
            EventBus.Unsubscribe<OpponentReconnectedEvent>(OnOpponentReconnected);
            _cts?.Cancel();
        }

        private void OnDestroy()
        {
            _net?.Dispose();
        }

        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        public async Task InitializeAsync(IAuthService auth, GameConfig config)
        {
            _cts = new CancellationTokenSource();
            _net = new MatchNetworkClient(auth, config);
            await _net.ConnectAsync(_cts.Token);
        }

        public async Task JoinQueueAsync(TimeControl tc) =>
            await _net.JoinQueueAsync(tc);

        public async Task LeaveQueueAsync() =>
            await _net.LeaveQueueAsync();

        public async Task ResignAsync()
        {
            await _net.ResignAsync();
        }

        public async Task OfferDrawAsync()  => await _net.OfferDrawAsync();
        public async Task AcceptDrawAsync() => await _net.AcceptDrawAsync();
        public async Task DeclineDrawAsync()=> await _net.DeclineDrawAsync();

        // ------------------------------------------------------------------ //
        //  Move flow
        // ------------------------------------------------------------------ //

        private BoardSquare _selectedSquare = BoardSquare.Invalid;

        private void OnSquareSelected(SquareSelectedEvent evt)
        {
            if (!IsInMatch) return;
            if (_hasPendingMove) return;  // block input while waiting for server
            if (_engine == null) return;

            var localColor = _liveMatch.IsLocalWhite ? ChessColor.White : ChessColor.Black;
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

                if (!_engine.IsLegalMove(move))
                {
                    // Maybe re-selecting
                    var piece = _engine.GetPiece(sq);
                    if (!piece.IsEmpty && piece.Color == localColor)
                        _selectedSquare = sq;
                    return;
                }

                // Send to server — do NOT apply locally yet
                _pendingMove      = move;
                _pendingRequestId = Guid.NewGuid().ToString();
                _hasPendingMove   = true;

                _ = _net.SendMoveAsync(move.ToString(), _pendingRequestId);
            }
        }

        private ChessMove BuildMove(BoardSquare from, BoardSquare to)
        {
            var piece   = _engine.GetPiece(from);
            var special = SpecialMoveType.None;
            var promo   = ChessPieceType.Queen;

            if (piece.Type == ChessPieceType.King)
            {
                int df = to.File - from.File;
                if (df == 2)  special = SpecialMoveType.CastleKingside;
                if (df == -2) special = SpecialMoveType.CastleQueenside;
            }

            if (piece.Type == ChessPieceType.Pawn
                && from.File != to.File
                && _engine.GetPiece(to).IsEmpty)
                special = SpecialMoveType.EnPassant;

            int promoRank = piece.Color == ChessColor.White ? 7 : 0;
            if (piece.Type == ChessPieceType.Pawn && to.Rank == promoRank)
                special = SpecialMoveType.PawnPromotion;

            return new ChessMove(from, to, special, promo);
        }

        // ------------------------------------------------------------------ //
        //  Network event handlers
        // ------------------------------------------------------------------ //

        private void OnMatchFound(MatchFoundEvent evt)
        {
            _liveMatch = new LiveMatchState
            {
                MatchId       = evt.Message.matchId,
                WhitePlayerId = evt.Message.whitePlayerId,
                BlackPlayerId = evt.Message.blackPlayerId,
                WhiteUsername = evt.Message.whiteUsername,
                BlackUsername = evt.Message.blackUsername,
                TimeControl   = Enum.TryParse<TimeControl>(
                    evt.Message.timeControl, out var tc) ? tc : TimeControl.Blitz5,
                Phase         = MatchPhase.WaitingForOpponent,
                LocalPlayerId = AuthManager.Instance?.Auth.CurrentSession?.UserId
            };
            _liveMatch.IsLocalWhite =
                _liveMatch.LocalPlayerId == _liveMatch.WhitePlayerId;
        }

        private void OnMatchStarted(MatchStartedEvent evt)
        {
            if (_liveMatch == null) return;

            _engine = new ChessEngine();
            _engine.LoadFEN(evt.Message.fen);

            _liveMatch.Phase      = MatchPhase.Active;
            _liveMatch.CurrentFEN = evt.Message.fen;
            _liveMatch.IsWhiteTurn = true;

            var localColor = _liveMatch.IsLocalWhite
                ? ChessColor.White : ChessColor.Black;

            _gameStateManager.StartGame(_engine, GameModeType.OnlineMatchmaking, localColor);
            _pieceSpawner?.SpawnFromEngine(_engine);
        }

        private void OnMoveConfirmed(ServerMoveConfirmedEvent evt)
        {
            if (!_hasPendingMove) return;
            if (evt.Message.requestId != _pendingRequestId) return;

            _hasPendingMove = false;
            _liveMatch.CurrentFEN = evt.Message.fenAfter;

            // Apply the confirmed move through the game state manager
            _gameStateManager.ForceApplyMove(_pendingMove);
            _engine.TryMakeMove(_pendingMove);
        }

        private void OnMoveRejected(ServerMoveRejectedEvent evt)
        {
            if (evt.Message.requestId != _pendingRequestId) return;

            _hasPendingMove = false;
            _selectedSquare = BoardSquare.Invalid;
            EventBus.Publish(new SquareDeselectedEvent());

            Debug.LogWarning($"[OnlineGame] Move rejected: {evt.Message.reason}");
        }

        private void OnOpponentMove(OpponentMoveReceivedEvent evt)
        {
            var move = AI.AITurnController.ParseUciMove(evt.Message.uciMove, _engine);
            if (!move.From.IsValid) return;

            _liveMatch.CurrentFEN  = evt.Message.fenAfter;
            _liveMatch.IsWhiteTurn = !_liveMatch.IsWhiteTurn;

            _gameStateManager.ForceApplyMove(move);
            _engine.TryMakeMove(move);
        }

        private void OnGameOver(OnlineGameOverEvent evt)
        {
            if (_liveMatch != null)
                _liveMatch.Phase = MatchPhase.Completed;

            if (Enum.TryParse<Chess.GameResult>(evt.Message.result, out var result))
                _gameStateManager.EndGame(result, evt.Message.winnerPlayerId);
        }

        private void OnStateSync(StateSyncEvent evt)
        {
            // Authoritative re-sync after reconnect
            if (_engine == null) return;
            _engine.LoadFEN(evt.Message.fen);
            _liveMatch.CurrentFEN  = evt.Message.fen;
            _liveMatch.IsWhiteTurn = evt.Message.isWhiteTurn;

            _hasPendingMove = false;
            _pieceSpawner?.SpawnFromEngine(_engine);

            Debug.Log($"[OnlineGame] State synced. FEN: {evt.Message.fen}");
        }

        private void OnOpponentDisconnected(OpponentDisconnectedEvent _)
        {
            if (_liveMatch != null)
                _liveMatch.Phase = MatchPhase.Paused;
            EventBus.Publish(new GamePausedEvent());
        }

        private void OnOpponentReconnected(OpponentReconnectedEvent _)
        {
            if (_liveMatch != null)
                _liveMatch.Phase = MatchPhase.Active;
            EventBus.Publish(new GameResumedEvent());
        }
    }
}
