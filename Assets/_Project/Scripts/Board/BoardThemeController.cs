using UnityEngine;
using ChessRealms.Core;
using ChessRealms.Data;

namespace ChessRealms.Board
{
    /// <summary>
    /// Applies and transitions between board themes at runtime.
    /// Owns the environment prefab lifecycle (spawn/destroy) and
    /// skybox/ambient light switching.
    ///
    /// Single source of truth for which theme is currently active on this board.
    /// Persists the selection to AppSettings; Marketplace reads it back on boot.
    /// </summary>
    public class BoardThemeController : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Dependencies
        // ------------------------------------------------------------------ //
        [SerializeField] private BoardController    _boardController;
        [SerializeField] private Light              _mainDirectionalLight;
        [SerializeField] private Transform          _environmentAnchor;

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public BoardThemeData ActiveTheme { get; private set; }

        private GameObject _currentEnvironmentInstance;

        private const string PrefsKey = "board_active_theme_id";

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //
        private void Start()
        {
            // Themes are applied by the scene or Marketplace on start.
            // Nothing to do here until a theme is explicitly set.
        }

        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Apply a board theme immediately.
        /// Swaps board materials, environment prefab, skybox, and ambient lighting.
        /// </summary>
        public void ApplyTheme(BoardThemeData theme)
        {
            if (theme == null) return;
            ActiveTheme = theme;

            // Board square materials
            _boardController?.ApplyTheme(theme);

            // Environment prefab
            SwapEnvironment(theme.EnvironmentPrefab);

            // Skybox
            if (theme.SkyboxMaterial != null)
                RenderSettings.skybox = theme.SkyboxMaterial;

            // Ambient light
            RenderSettings.ambientLight     = theme.AmbientLightColor;
            RenderSettings.ambientIntensity = theme.AmbientLightIntensity;

            // Directional light tint
            if (_mainDirectionalLight != null)
                _mainDirectionalLight.color = theme.AmbientLightColor;

            // Persist selection
            PlayerPrefs.SetString(PrefsKey, theme.ThemeId);
            PlayerPrefs.Save();

            EventBus.Publish(new BoardThemeChangedEvent(theme));

            Debug.Log($"[BoardThemeController] Applied theme: {theme.DisplayName}");
        }

        /// <summary>Returns true if the given theme is the one currently displayed.</summary>
        public bool IsActive(BoardThemeData theme) =>
            ActiveTheme != null && theme != null && ActiveTheme.ThemeId == theme.ThemeId;

        /// <summary>Saved theme ID from PlayerPrefs, or empty string.</summary>
        public static string SavedThemeId => PlayerPrefs.GetString(PrefsKey, string.Empty);

        // ------------------------------------------------------------------ //
        //  Internals
        // ------------------------------------------------------------------ //

        private void SwapEnvironment(GameObject newPrefab)
        {
            if (_currentEnvironmentInstance != null)
                Destroy(_currentEnvironmentInstance);

            if (newPrefab == null) return;

            var anchor = _environmentAnchor != null ? _environmentAnchor : transform;
            _currentEnvironmentInstance = Instantiate(newPrefab, anchor.position, Quaternion.identity);
        }
    }
}
