using System;

namespace ChessRealms.Networking
{
    /// <summary>
    /// WebSocket message types and DTOs for the private-room protocol.
    /// Extends MatchProtocol — rooms use the same WebSocket connection.
    /// </summary>
    public static class RoomMsgType
    {
        // Client → Server
        public const string CreateRoom       = "create_room";
        public const string JoinRoom         = "join_room";
        public const string LeaveRoom        = "leave_room";
        public const string SetReady         = "set_ready";
        public const string ChooseColor      = "choose_color";
        public const string StartRoomMatch   = "start_room_match";
        public const string RequestRematch   = "request_rematch";
        public const string AcceptRematch    = "accept_rematch";
        public const string DeclineRematch   = "decline_rematch";

        // Server → Client
        public const string RoomCreated      = "room_created";
        public const string RoomJoined       = "room_joined";
        public const string GuestJoined      = "guest_joined";
        public const string GuestLeft        = "guest_left";
        public const string PlayerReady      = "player_ready";
        public const string ColorChosen      = "color_chosen";
        public const string RoomMatchStart   = "room_match_start";
        public const string RematchRequested = "rematch_requested";
        public const string RematchAccepted  = "rematch_accepted";
        public const string RematchDeclined  = "rematch_declined";
        public const string RoomError        = "room_error";
        public const string RoomExpired      = "room_expired";
        public const string HostDisconnected = "host_disconnected";
    }

    // ------------------------------------------------------------------ //
    //  DTOs
    // ------------------------------------------------------------------ //

    [Serializable]
    public sealed class CreateRoomMsg
    {
        public string type        = RoomMsgType.CreateRoom;
        public string accessToken;
        public string timeControl;
        public string colorChoice;    // "White" | "Black" | "Random"
    }

    [Serializable]
    public sealed class JoinRoomMsg
    {
        public string type        = RoomMsgType.JoinRoom;
        public string accessToken;
        public string roomCode;
    }

    [Serializable]
    public sealed class LeaveRoomMsg
    {
        public string type   = RoomMsgType.LeaveRoom;
        public string roomId;
    }

    [Serializable]
    public sealed class SetReadyMsg
    {
        public string type   = RoomMsgType.SetReady;
        public string roomId;
        public bool   ready;
    }

    [Serializable]
    public sealed class ChooseColorMsg
    {
        public string type        = RoomMsgType.ChooseColor;
        public string roomId;
        public string colorChoice;
    }

    [Serializable]
    public sealed class StartRoomMatchMsg
    {
        public string type   = RoomMsgType.StartRoomMatch;
        public string roomId;
    }

    [Serializable]
    public sealed class RematchResponseMsg
    {
        public string type;   // accept_rematch or decline_rematch
        public string roomId;
    }

    // Server → Client

    [Serializable]
    public sealed class RoomCreatedMsg
    {
        public string type;
        public string roomId;
        public string roomCode;
        public string hostPlayerId;
        public string hostUsername;
        public string timeControl;
        public string expiresAt;
    }

    [Serializable]
    public sealed class RoomJoinedMsg
    {
        public string type;
        public string roomId;
        public string roomCode;
        public string hostPlayerId;
        public string hostUsername;
        public string guestPlayerId;
        public string guestUsername;
        public string timeControl;
        public string hostColorChoice;
        public bool   hostReady;
    }

    [Serializable]
    public sealed class GuestJoinedMsg
    {
        public string type;
        public string roomId;
        public string guestPlayerId;
        public string guestUsername;
    }

    [Serializable]
    public sealed class PlayerReadyMsg
    {
        public string type;
        public string roomId;
        public string playerId;
        public bool   ready;
        public bool   bothReady;
    }

    [Serializable]
    public sealed class ColorChosenMsg
    {
        public string type;
        public string roomId;
        public string colorChoice;
    }

    [Serializable]
    public sealed class RoomMatchStartMsg
    {
        public string type;
        public string roomId;
        public string matchId;
        public string whitePlayerId;
        public string blackPlayerId;
        public string fen;
        public float  whiteClockSecs;
        public float  blackClockSecs;
    }

    [Serializable]
    public sealed class RoomErrorMsg
    {
        public string type;
        public string code;
        public string message;
    }
}
