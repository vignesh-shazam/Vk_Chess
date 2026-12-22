using System;

namespace ChessRealms.Networking
{
    // ------------------------------------------------------------------ //
    //  Message types for the WebSocket match protocol.
    //  Client → Server and Server → Client messages are enumerated here.
    //  All messages are JSON-serialised with a "type" discriminator field.
    // ------------------------------------------------------------------ //

    public static class MsgType
    {
        // Client → Server
        public const string JoinQueue    = "join_queue";
        public const string LeaveQueue   = "leave_queue";
        public const string MakeMove     = "make_move";
        public const string Resign       = "resign";
        public const string OfferDraw    = "offer_draw";
        public const string AcceptDraw   = "accept_draw";
        public const string DeclineDraw  = "decline_draw";
        public const string Ping         = "ping";
        public const string Reconnect    = "reconnect";

        // Server → Client
        public const string Queued           = "queued";
        public const string MatchFound       = "match_found";
        public const string MatchStart       = "match_start";
        public const string MoveConfirmed    = "move_confirmed";
        public const string MoveRejected     = "move_rejected";
        public const string OpponentMove     = "opponent_move";
        public const string ClockUpdate      = "clock_update";
        public const string CheckDetected    = "check_detected";
        public const string GameOver         = "game_over";
        public const string DrawOffered      = "draw_offered";
        public const string DrawAccepted     = "draw_accepted";
        public const string DrawDeclined     = "draw_declined";
        public const string OpponentDisconnected = "opponent_disconnected";
        public const string OpponentReconnected  = "opponent_reconnected";
        public const string Pong             = "pong";
        public const string Error            = "error";
        public const string StateSync        = "state_sync";
    }

    // ------------------------------------------------------------------ //
    //  Serialisable message DTOs
    //  Use JsonUtility — keep flat, no inheritance, no interfaces.
    // ------------------------------------------------------------------ //

    [Serializable]
    public sealed class JoinQueueMsg
    {
        public string type        = MsgType.JoinQueue;
        public string playerId;
        public string accessToken;
        public string timeControl;   // TimeControl enum name
    }

    [Serializable]
    public sealed class MakeMoveMsg
    {
        public string type    = MsgType.MakeMove;
        public string matchId;
        public string uciMove;       // e.g. "e2e4", "e7e8q"
        public string requestId;     // idempotency key (client-generated UUID)
    }

    [Serializable]
    public sealed class ResignMsg
    {
        public string type    = MsgType.Resign;
        public string matchId;
    }

    [Serializable]
    public sealed class DrawOfferMsg
    {
        public string type    = MsgType.OfferDraw;
        public string matchId;
    }

    [Serializable]
    public sealed class DrawResponseMsg
    {
        public string type;          // accept_draw or decline_draw
        public string matchId;
    }

    [Serializable]
    public sealed class PingMsg
    {
        public string type      = MsgType.Ping;
        public long   timestamp;
    }

    [Serializable]
    public sealed class ReconnectMsg
    {
        public string type        = MsgType.Reconnect;
        public string matchId;
        public string accessToken;
    }

    // Server → Client

    [Serializable]
    public sealed class MatchFoundMsg
    {
        public string type;
        public string matchId;
        public string whitePlayerId;
        public string blackPlayerId;
        public string whiteUsername;
        public string blackUsername;
        public string timeControl;
    }

    [Serializable]
    public sealed class MatchStartMsg
    {
        public string type;
        public string matchId;
        public string fen;
        public float  whiteClockSecs;
        public float  blackClockSecs;
    }

    [Serializable]
    public sealed class MoveConfirmedMsg
    {
        public string type;
        public string matchId;
        public string uciMove;
        public string fenAfter;
        public float  whiteClockSecs;
        public float  blackClockSecs;
        public string requestId;
    }

    [Serializable]
    public sealed class MoveRejectedMsg
    {
        public string type;
        public string matchId;
        public string reason;
        public string requestId;
    }

    [Serializable]
    public sealed class OpponentMoveMsg
    {
        public string type;
        public string matchId;
        public string uciMove;
        public string fenAfter;
        public float  whiteClockSecs;
        public float  blackClockSecs;
    }

    [Serializable]
    public sealed class ClockUpdateMsg
    {
        public string type;
        public string matchId;
        public float  whiteClockSecs;
        public float  blackClockSecs;
    }

    [Serializable]
    public sealed class GameOverMsg
    {
        public string type;
        public string matchId;
        public string result;        // GameResult enum name
        public string reason;        // "checkmate" | "timeout" | "resign" | "draw" | "abandoned"
        public string winnerPlayerId;
        public int    whiteRatingAfter;
        public int    blackRatingAfter;
    }

    [Serializable]
    public sealed class StateSyncMsg
    {
        public string type;
        public string matchId;
        public string fen;
        public string moveHistoryUCI;
        public float  whiteClockSecs;
        public float  blackClockSecs;
        public bool   isWhiteTurn;
    }

    [Serializable]
    public sealed class ErrorMsg
    {
        public string type;
        public string code;
        public string message;
    }

    [Serializable]
    public sealed class PongMsg
    {
        public string type;
        public long   timestamp;
        public long   serverTime;
    }

    /// <summary>
    /// Minimal discriminator-only deserialization helper.
    /// JsonUtility cannot polymorphically deserialise; we first read "type"
    /// then deserialise to the concrete DTO.
    /// </summary>
    [Serializable]
    public sealed class TypeEnvelope
    {
        public string type;
    }
}
