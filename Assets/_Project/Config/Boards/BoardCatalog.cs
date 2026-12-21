using System.Collections.Generic;
using UnityEngine;
using ChessRealms.Data;

namespace ChessRealms.Board
{
    /// <summary>
    /// ScriptableObject that holds the ordered list of all available board themes.
    /// Acts as the single source of truth for the Marketplace and Preview scenes.
    ///
    /// Create one instance at Assets/_Project/Config/Boards/BoardCatalog.asset.
    /// Add new themes here as they are created — no code changes required.
    /// </summary>
    [CreateAssetMenu(menuName = "ChessRealms/Board Catalog", fileName = "BoardCatalog")]
    public class BoardCatalog : ScriptableObject
    {
        [Tooltip("All available board themes in display order. First entry must be the free default.")]
        public List<BoardThemeData> Themes = new();

        // ------------------------------------------------------------------ //
        //  Queries
        // ------------------------------------------------------------------ //

        public BoardThemeData GetDefault()
        {
            foreach (var t in Themes)
                if (t != null && t.IsFreeDefault) return t;
            return Themes.Count > 0 ? Themes[0] : null;
        }

        public BoardThemeData GetById(string id)
        {
            foreach (var t in Themes)
                if (t != null && t.ThemeId == id) return t;
            return null;
        }

        public List<BoardThemeData> GetFreeThemes()
        {
            var result = new List<BoardThemeData>();
            foreach (var t in Themes)
                if (t != null && t.IsFreeDefault) result.Add(t);
            return result;
        }

        public List<BoardThemeData> GetPremiumThemes()
        {
            var result = new List<BoardThemeData>();
            foreach (var t in Themes)
                if (t != null && !t.IsFreeDefault) result.Add(t);
            return result;
        }

        public bool IsValid()
        {
            if (Themes.Count == 0) return false;
            foreach (var t in Themes)
                if (t == null || string.IsNullOrEmpty(t.ThemeId)) return false;
            return true;
        }
    }
}
