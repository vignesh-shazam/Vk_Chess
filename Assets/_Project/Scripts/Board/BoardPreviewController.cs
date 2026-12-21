using System.Collections.Generic;
using UnityEngine;
using ChessRealms.Data;
using ChessRealms.Camera;

namespace ChessRealms.Board
{
    /// <summary>
    /// Drives the BoardPreview scene.
    /// Loads each theme in the catalog, switches between them on command,
    /// and exposes orbit/zoom for the user to inspect before purchasing.
    ///
    /// Wired to UI buttons by the Marketplace screen (Phase 11).
    /// Phase 03: standalone preview with catalog cycling.
    /// </summary>
    public class BoardPreviewController : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Inspector
        // ------------------------------------------------------------------ //
        [SerializeField] private BoardThemeController _themeController;
        [SerializeField] private GameplayCamera       _previewCamera;

        [Header("Board Theme Catalog")]
        [SerializeField] private List<BoardThemeData> _catalog = new();

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public BoardThemeData CurrentTheme { get; private set; }
        public int            CurrentIndex { get; private set; }

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //
        private void Start()
        {
            if (_catalog.Count == 0) return;

            // Start on the saved theme if present, else first in catalog.
            var savedId = BoardThemeController.SavedThemeId;
            CurrentIndex = _catalog.FindIndex(t => t != null && t.ThemeId == savedId);
            if (CurrentIndex < 0) CurrentIndex = 0;

            ShowTheme(CurrentIndex);
            _previewCamera?.SetMode(CameraMode.Orbit);
        }

        // ------------------------------------------------------------------ //
        //  Public API (wired to UI)
        // ------------------------------------------------------------------ //

        public void ShowNext()
        {
            CurrentIndex = (CurrentIndex + 1) % _catalog.Count;
            ShowTheme(CurrentIndex);
        }

        public void ShowPrevious()
        {
            CurrentIndex = (CurrentIndex - 1 + _catalog.Count) % _catalog.Count;
            ShowTheme(CurrentIndex);
        }

        public void ShowTheme(int index)
        {
            if (index < 0 || index >= _catalog.Count) return;
            CurrentTheme = _catalog[index];
            CurrentIndex = index;
            _themeController?.ApplyTheme(CurrentTheme);
        }

        public void ShowThemeById(string themeId)
        {
            int idx = _catalog.FindIndex(t => t != null && t.ThemeId == themeId);
            if (idx >= 0) ShowTheme(idx);
        }

        // Label for UI display
        public string CurrentThemeLabel =>
            CurrentTheme != null
                ? $"{CurrentTheme.DisplayName}" +
                  (CurrentTheme.IsFreeDefault ? " (Free)" : "")
                : "—";

        public int CatalogCount => _catalog.Count;
    }
}
