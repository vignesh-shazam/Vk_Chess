using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.Auth;
using ChessRealms.Core;
using ChessRealms.Data.Match;

namespace ChessRealms.Networking
{
    /// <summary>
    /// Private-room network client.
    /// Reuses the shared WebSocketClient from MatchNetworkClient — private
    /// rooms and matchmaking share the same WebSocket connection to the
    /// match service.
    ///
    /// All room messages are routed here by MatchNetworkClient.HandleMessage
    /// after inspecting the "type" discriminator.
    /// </summary>
    public sealed class RoomNetworkClient
    {
        private readonly WebSocketClient _ws;
        private readonly IAuthService    _auth;

        public RoomNetworkClient(WebSocketClient ws, IAuthService auth)
        {
            _ws   = ws;
            _auth = auth;
        }

        // ------------------------------------------------------------------ //
        //  Room actions
        // ------------------------------------------------------------------ //

        public Task CreateRoomAsync(TimeControl tc, Data.Room.RoomColorChoice color)
        {
            var msg = new CreateRoomMsg
            {
                accessToken = _auth.CurrentSession?.AccessToken,
                timeControl = tc.ToString(),
                colorChoice = color.ToString()
            };
            return SendAsync(msg);
        }

        public Task JoinRoomAsync(string roomCode)
        {
            var msg = new JoinRoomMsg
            {
                accessToken = _auth.CurrentSession?.AccessToken,
                roomCode    = roomCode.ToUpperInvariant()
            };
            return SendAsync(msg);
        }

        public Task LeaveRoomAsync(string roomId) =>
            SendAsync(new LeaveRoomMsg { roomId = roomId });

        public Task SetReadyAsync(string roomId, bool ready) =>
            SendAsync(new SetReadyMsg { roomId = roomId, ready = ready });

        public Task ChooseColorAsync(string roomId, Data.Room.RoomColorChoice choice) =>
            SendAsync(new ChooseColorMsg { roomId = roomId, colorChoice = choice.ToString() });

        public Task StartMatchAsync(string roomId) =>
            SendAsync(new StartRoomMatchMsg { roomId = roomId });

        public Task RequestRematchAsync(string roomId) =>
            _ws.SendAsync(UnityEngine.JsonUtility.ToJson(
                new RematchResponseMsg { type = RoomMsgType.RequestRematch, roomId = roomId }));

        public Task AcceptRematchAsync(string roomId) =>
            SendAsync(new RematchResponseMsg { type = RoomMsgType.AcceptRematch, roomId = roomId });

        public Task DeclineRematchAsync(string roomId) =>
            SendAsync(new RematchResponseMsg { type = RoomMsgType.DeclineRematch, roomId = roomId });

        // ------------------------------------------------------------------ //
        //  Incoming message routing (called by MatchNetworkClient)
        // ------------------------------------------------------------------ //

        public void HandleRoomMessage(string msgType, string json)
        {
            switch (msgType)
            {
                case RoomMsgType.RoomCreated:
                {
                    var msg = JsonUtility.FromJson<RoomCreatedMsg>(json);
                    EventBus.Publish(new RoomCreatedEvent(msg));
                    break;
                }
                case RoomMsgType.RoomJoined:
                {
                    var msg = JsonUtility.FromJson<RoomJoinedMsg>(json);
                    EventBus.Publish(new RoomJoinedEvent(msg));
                    break;
                }
                case RoomMsgType.GuestJoined:
                {
                    var msg = JsonUtility.FromJson<GuestJoinedMsg>(json);
                    EventBus.Publish(new RoomGuestJoinedEvent(msg));
                    break;
                }
                case RoomMsgType.GuestLeft:
                    EventBus.Publish(new RoomGuestLeftEvent());
                    break;
                case RoomMsgType.PlayerReady:
                {
                    var msg = JsonUtility.FromJson<PlayerReadyMsg>(json);
                    EventBus.Publish(new RoomPlayerReadyEvent(msg));
                    break;
                }
                case RoomMsgType.ColorChosen:
                {
                    var msg = JsonUtility.FromJson<ColorChosenMsg>(json);
                    EventBus.Publish(new RoomColorChosenEvent(msg));
                    break;
                }
                case RoomMsgType.RoomMatchStart:
                {
                    var msg = JsonUtility.FromJson<RoomMatchStartMsg>(json);
                    EventBus.Publish(new RoomMatchStartedEvent(msg));
                    break;
                }
                case RoomMsgType.RematchRequested:
                    EventBus.Publish(new RematchRequestedEvent());
                    break;
                case RoomMsgType.RematchAccepted:
                    EventBus.Publish(new RematchAcceptedEvent());
                    break;
                case RoomMsgType.RematchDeclined:
                    EventBus.Publish(new RematchDeclinedEvent());
                    break;
                case RoomMsgType.HostDisconnected:
                    EventBus.Publish(new RoomHostDisconnectedEvent());
                    break;
                case RoomMsgType.RoomExpired:
                    EventBus.Publish(new RoomExpiredEvent());
                    break;
                case RoomMsgType.RoomError:
                {
                    var msg = JsonUtility.FromJson<RoomErrorMsg>(json);
                    Debug.LogWarning($"[RoomNet] Error {msg.code}: {msg.message}");
                    EventBus.Publish(new RoomErrorEvent(msg.code, msg.message));
                    break;
                }
            }
        }

        private Task SendAsync<T>(T msg) =>
            _ws.SendAsync(JsonUtility.ToJson(msg));
    }
}
