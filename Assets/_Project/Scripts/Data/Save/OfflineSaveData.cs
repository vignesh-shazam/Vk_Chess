using System;

namespace ChessRealms.Data.Save
{
    /// <summary>
    /// Serialisable snapshot of an offline game session.
    /// Stored as JSON in Application.persistentDataPath.
    ///
    /// Intentionally simple — no nested objects so Unity's
    /// JsonUtility can serialise it without custom converters.
    /// </summary>
    [Serializable]
    public class OfflineSaveData
    {
        // ------------------------------------------------------------------ //
        //  Identity
        // ------------------------------------------------------------------ //
        public string SaveId;           // GUID
        public string SaveVersion = "1";
        public string SaveTimestamp;    // ISO 8601 UTC

        // ------------------------------------------------------------------ //
        //  Game mode
        // ------------------------------------------------------------------ //
        public string GameMode;         // "OfflineVsAI" | "LocalPassAndPlay"
        public string PlayerColor;      // "White" | "Black"  (AI mode only)
        public string AIDifficulty;     // "Beginner" … "Master"

        // ------------------------------------------------------------------ //
        //  Position
        // ------------------------------------------------------------------ //
        /// <summary>Current position as FEN — single source of truth for the board.</summary>
        public string CurrentFEN;

        /// <summary>All moves played since start, in UCI format, space-separated.</summary>
        public string MoveHistoryUCI;

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public bool  IsPaused;
        public string SideToMove;       // "White" | "Black"
        public int   HalfMoveClock;
        public int   FullMoveNumber;
    }
}
