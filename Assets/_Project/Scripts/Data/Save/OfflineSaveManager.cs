using System;
using System.IO;
using UnityEngine;

namespace ChessRealms.Data.Save
{
    /// <summary>
    /// Reads and writes OfflineSaveData to Application.persistentDataPath as JSON.
    ///
    /// Design decisions:
    /// - One save slot per game mode (keeps UX simple for MVP).
    /// - Save is written atomically: write to .tmp then rename so a crash
    ///   during write does not corrupt the existing save.
    /// - Save files are LOCAL ONLY and never uploaded. They must never affect
    ///   ranked online results.
    /// </summary>
    public static class OfflineSaveManager
    {
        private const string SaveFileName_AI        = "offline_vs_ai.json";
        private const string SaveFileName_PassPlay  = "offline_pass_play.json";
        private const string SaveVersion            = "1";

        // ------------------------------------------------------------------ //
        //  Save
        // ------------------------------------------------------------------ //

        public static void Save(OfflineSaveData data)
        {
            if (data == null) return;

            data.SaveVersion   = SaveVersion;
            data.SaveTimestamp = DateTime.UtcNow.ToString("o");
            if (string.IsNullOrEmpty(data.SaveId))
                data.SaveId = Guid.NewGuid().ToString();

            var path    = GetPath(data.GameMode);
            var tmpPath = path + ".tmp";

            try
            {
                var json = JsonUtility.ToJson(data, prettyPrint: false);
                File.WriteAllText(tmpPath, json);
                // Atomic rename — protects against crash during write
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmpPath, path);

                Debug.Log($"[OfflineSave] Saved to {path}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[OfflineSave] Save failed: {ex.Message}");
            }
        }

        // ------------------------------------------------------------------ //
        //  Load
        // ------------------------------------------------------------------ //

        public static OfflineSaveData Load(string gameMode)
        {
            var path = GetPath(gameMode);
            if (!File.Exists(path)) return null;

            try
            {
                var json = File.ReadAllText(path);
                var data = JsonUtility.FromJson<OfflineSaveData>(json);

                if (data == null || data.SaveVersion != SaveVersion)
                {
                    Debug.LogWarning($"[OfflineSave] Incompatible save version at {path} — discarding.");
                    Delete(gameMode);
                    return null;
                }

                Debug.Log($"[OfflineSave] Loaded from {path}");
                return data;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[OfflineSave] Load failed: {ex.Message}");
                return null;
            }
        }

        // ------------------------------------------------------------------ //
        //  Existence checks
        // ------------------------------------------------------------------ //

        public static bool HasSave(string gameMode) =>
            File.Exists(GetPath(gameMode));

        // ------------------------------------------------------------------ //
        //  Delete
        // ------------------------------------------------------------------ //

        public static void Delete(string gameMode)
        {
            var path = GetPath(gameMode);
            if (File.Exists(path))
            {
                File.Delete(path);
                Debug.Log($"[OfflineSave] Deleted {path}");
            }
        }

        // ------------------------------------------------------------------ //
        //  Helpers
        // ------------------------------------------------------------------ //

        private static string GetPath(string gameMode)
        {
            var file = gameMode == nameof(Chess.GameModeType.OfflineVsAI)
                ? SaveFileName_AI
                : SaveFileName_PassPlay;
            return Path.Combine(Application.persistentDataPath, file);
        }
    }
}
