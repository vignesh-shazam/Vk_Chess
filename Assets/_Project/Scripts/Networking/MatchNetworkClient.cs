using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.Auth;
using ChessRealms.Core;
using ChessRealms.Data;
using ChessRealms.Data.Match;

namespace ChessRealms.Networking
{
    /// <summary>
    /// High-level match network client.
    ///
    /// Owns the WebSocketClient and translates raw JSON messages into typed
    /// events published on the EventBus. All game-logic decisions remain in
    /// ChessEngine and GameStateManager — this class is transport only.
    ///
    /// Reconnect strategy:
    ///   On unexpected disconnect, retries ConnectAsync up to MaxAttempts times
    ///   with exponential back-off (1s, 2s, 4s, …, capped at 30s).
    ///   On successful reconnect, sends a Reconnect message so the server
    ///   re-transmits the authoritative StateSync.
    /// </summary>
    public sealed class MatchNetworkClient : IDisposable
    {
        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public bool  IsConnected      => _ws?.IsConnected ?? false;
        public bool  IsReconnecting   { get; private set; }
        public string ActiveMatchId   { get; private set; }

        private readonly WebSocketClient _ws = new();
        private readonly IAuthService    _auth;
        private readonly GameConfig      _config;

        private CancellationTokenSource _cts;
        private int   _reconnectAttempts;
        private bool  _intentionalDisconnect;

        // ------------------------------------------------------------------ //
        //  Constructor
        // ------------------------------------------------------------------ //

        public MatchNetworkClient(IAuthService auth, GameConfig config)
        {
            _auth   = auth;
            _config = config;

            _ws.OnConnected    += HandleConnected;
            _ws.OnMessage      += HandleMessage;
            _ws.OnError        += HandleError;
            _ws.OnDisconnected += HandleDisconnected;
        }

        // ------------------------------------------------------------------ //
        //  Connect / disconnect
        // ------------------------------------------------------------------ //

        public async Task ConnectAsync(CancellationToken ct = default)
        {
            _intentionalDisconnect = false;
            _reconnectAttempts     = 0;
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);

            if (!TryGetValidServiceUrl(out var url))
                return;
            await _ws.ConnectAsync(url, _cts.Token);
        }

        public async Task DisconnectAsync()
        {
            _intentionalDisconnect = true;
            _cts?.Cancel();
            await _ws.DisconnectAsync();
            ActiveMatchId = null;
        }

        // ------------------------------------------------------------------ //
        //  Matchmaking
        // ------------------------------------------------------------------ //

        public async Task JoinQueueAsync(TimeControl timeControl)
        {
            if (!IsConnected) { Debug.LogWarning("[MatchNet] Not connected."); return; }

#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
            if (_auth?.CurrentSession == null || _auth.CurrentSession.IsGuest || string.IsNullOrEmpty(_auth.CurrentSession.AccessToken))
            {
                Debug.LogWarning("[MatchNet] Online matchmaking requires an authenticated session.");
                EventBus.Publish(new MatchServiceErrorEvent("auth_required", "Please sign in with Google to play online."));
                return;
            }
#endif

            var msg = new JoinQueueMsg
            {
                playerId    = _auth.CurrentSession?.UserId,
                accessToken = _auth.CurrentSession?.AccessToken,
                timeControl = timeControl.ToString()
            };
            await SendAsync(msg);
            EventBus.Publish(new MatchmakingQueuedEvent(timeControl));
        }

        public async Task LeaveQueueAsync()
        {
            if (!IsConnected) return;
            await SendRawAsync($"{{\"type\":\"{MsgType.LeaveQueue}\"}}");
            EventBus.Publish(new MatchmakingCancelledEvent());
        }

        // ------------------------------------------------------------------ //
        //  In-match actions
        // ------------------------------------------------------------------ //

        public async Task SendMoveAsync(string uciMove, string requestId = null)
        {
            if (!IsConnected || ActiveMatchId == null) return;

            var msg = new MakeMoveMsg
            {
                matchId   = ActiveMatchId,
                uciMove   = uciMove,
                requestId = requestId ?? Guid.NewGuid().ToString()
            };
            await SendAsync(msg);
        }

        public async Task ResignAsync()
        {
            if (!IsConnected || ActiveMatchId == null) return;
            await SendAsync(new ResignMsg { matchId = ActiveMatchId });
        }

        public async Task OfferDrawAsync()
        {
            if (!IsConnected || ActiveMatchId == null) return;
            await SendAsync(new DrawOfferMsg { matchId = ActiveMatchId });
        }

        public async Task AcceptDrawAsync()
        {
            if (!IsConnected || ActiveMatchId == null) return;
            await SendAsync(new DrawResponseMsg
            {
                type    = MsgType.AcceptDraw,
                matchId = ActiveMatchId
            });
        }

        public async Task DeclineDrawAsync()
        {
            if (!IsConnected || ActiveMatchId == null) return;
            await SendAsync(new DrawResponseMsg
            {
                type    = MsgType.DeclineDraw,
                matchId = ActiveMatchId
            });
        }

        // ------------------------------------------------------------------ //
        //  Message handling
        // ------------------------------------------------------------------ //

        private void HandleConnected()
        {
            IsReconnecting     = false;
            _reconnectAttempts = 0;
            EventBus.Publish(new MatchServiceConnectedEvent());
        }

        private void HandleMessage(string json)
        {
            try
            {
                var env = JsonUtility.FromJson<TypeEnvelope>(json);
                if (env == null) return;

                switch (env.type)
                {
                    case MsgType.MatchFound:
                    {
                        var msg = JsonUtility.FromJson<MatchFoundMsg>(json);
                        EventBus.Publish(new MatchFoundEvent(msg));
                        break;
                    }
                    case MsgType.MatchStart:
                    {
                        var msg = JsonUtility.FromJson<MatchStartMsg>(json);
                        ActiveMatchId = msg.matchId;
                        EventBus.Publish(new MatchStartedEvent(msg));
                        break;
                    }
                    case MsgType.MoveConfirmed:
                    {
                        var msg = JsonUtility.FromJson<MoveConfirmedMsg>(json);
                        EventBus.Publish(new ServerMoveConfirmedEvent(msg));
                        break;
                    }
                    case MsgType.MoveRejected:
                    {
                        var msg = JsonUtility.FromJson<MoveRejectedMsg>(json);
                        EventBus.Publish(new ServerMoveRejectedEvent(msg));
                        break;
                    }
                    case MsgType.OpponentMove:
                    {
                        var msg = JsonUtility.FromJson<OpponentMoveMsg>(json);
                        EventBus.Publish(new OpponentMoveReceivedEvent(msg));
                        break;
                    }
                    case MsgType.ClockUpdate:
                    {
                        var msg = JsonUtility.FromJson<ClockUpdateMsg>(json);
                        EventBus.Publish(new ClockUpdateEvent(msg));
                        break;
                    }
                    case MsgType.GameOver:
                    {
                        var msg = JsonUtility.FromJson<GameOverMsg>(json);
                        ActiveMatchId = null;
                        EventBus.Publish(new OnlineGameOverEvent(msg));
                        break;
                    }
                    case MsgType.DrawOffered:
                        EventBus.Publish(new DrawOfferedEvent());
                        break;
                    case MsgType.DrawAccepted:
                        EventBus.Publish(new DrawAcceptedEvent());
                        break;
                    case MsgType.DrawDeclined:
                        EventBus.Publish(new DrawDeclinedEvent());
                        break;
                    case MsgType.OpponentDisconnected:
                        EventBus.Publish(new OpponentDisconnectedEvent());
                        break;
                    case MsgType.OpponentReconnected:
                        EventBus.Publish(new OpponentReconnectedEvent());
                        break;
                    case MsgType.StateSync:
                    {
                        var msg = JsonUtility.FromJson<StateSyncMsg>(json);
                        EventBus.Publish(new StateSyncEvent(msg));
                        break;
                    }
                    case MsgType.Error:
                    {
                        var msg = JsonUtility.FromJson<ErrorMsg>(json);
                        Debug.LogWarning($"[MatchNet] Server error {msg.code}: {msg.message}");
                        EventBus.Publish(new MatchServiceErrorEvent(msg.code, msg.message));
                        break;
                    }
                    case MsgType.Pong:
                        // Heartbeat response — no action needed
                        break;
                    default:
                        Debug.LogWarning($"[MatchNet] Unknown message type: {env.type}");
                        break;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MatchNet] Message parse error: {ex.Message}\nJSON: {json}");
            }
        }

        private void HandleError(string error)
        {
            Debug.LogError($"[MatchNet] WebSocket error: {error}");
            EventBus.Publish(new MatchServiceErrorEvent("ws_error", error));
        }

        private void HandleDisconnected(bool wasClean)
        {
            if (_intentionalDisconnect) return;

            int max = _config?.MaxReconnectAttempts ?? 5;
            if (_reconnectAttempts < max)
                _ = ReconnectAsync();
            else
                EventBus.Publish(new MatchServiceDisconnectedEvent(wasClean));
        }

        // ------------------------------------------------------------------ //
        //  Reconnect
        // ------------------------------------------------------------------ //

        private async Task ReconnectAsync()
        {
            var ct = _cts?.Token ?? CancellationToken.None;
            IsReconnecting = true;
            EventBus.Publish(new MatchReconnectingEvent(_reconnectAttempts));

            try
            {
                int delaySecs = Math.Min((int)Math.Pow(2, _reconnectAttempts), 30);
                await Task.Delay(delaySecs * 1000, ct);

                if (_intentionalDisconnect || ct.IsCancellationRequested) return;

                _reconnectAttempts++;

                if (!TryGetValidServiceUrl(out var url))
                    return;
                await _ws.ConnectAsync(url, ct);

                if (IsConnected && ActiveMatchId != null)
                {
                    var reconnectMsg = new ReconnectMsg
                    {
                        matchId     = ActiveMatchId,
                        accessToken = _auth.CurrentSession?.AccessToken
                    };
                    await SendAsync(reconnectMsg);
                }
            }
            catch (OperationCanceledException)
            {
                // Expected on intentional disconnect or Dispose
            }
            finally
            {
                IsReconnecting = false;
            }
        }

        // ------------------------------------------------------------------ //
        //  Helpers
        // ------------------------------------------------------------------ //

        private bool TryGetValidServiceUrl(out string url)
        {
            url = _config?.MatchServiceUrl;
            if (!string.IsNullOrWhiteSpace(url) && !url.Contains("PLACEHOLDER"))
                return true;

            Debug.LogError("[MatchNet] MatchServiceUrl is not configured (missing GameConfig or placeholder URL).");
            EventBus.Publish(new MatchServiceErrorEvent("config_missing", "Online matchmaking server is not configured."));
            return false;
        }

        private Task SendAsync<T>(T msg) =>
            _ws.SendAsync(JsonUtility.ToJson(msg));

        private Task SendRawAsync(string json) =>
            _ws.SendAsync(json);

        // ------------------------------------------------------------------ //
        //  IDisposable
        // ------------------------------------------------------------------ //

        public void Dispose()
        {
            _intentionalDisconnect = true;
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;

            _ws.OnConnected    -= HandleConnected;
            _ws.OnMessage      -= HandleMessage;
            _ws.OnError        -= HandleError;
            _ws.OnDisconnected -= HandleDisconnected;
            _ws.Dispose();
        }
    }
}
