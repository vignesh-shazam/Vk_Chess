using UnityEngine;
using ChessRealms.Core;
using ChessRealms.Data;

namespace ChessRealms.Environment
{
    /// <summary>
    /// Manages per-scene lighting, ambient settings, post-processing volume
    /// and environment particle effects driven by the active BoardThemeData.
    ///
    /// Phase 03: directional light + ambient colour switching.
    /// Phase 16: hooks into URP volume profiles for per-theme post-processing.
    /// </summary>
    public class EnvironmentController : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Inspector
        // ------------------------------------------------------------------ //
        [Header("Lighting")]
        [SerializeField] private Light _directionalLight;
        [SerializeField] private Color _defaultLightColor   = Color.white;
        [SerializeField] private float _defaultLightIntensity = 1f;

        [Header("Ambient")]
        [SerializeField] private Color _defaultAmbientColor = new Color(0.2f, 0.2f, 0.25f);

        [Header("Post Processing")]
        [Tooltip("URP Global Volume — assign in scene. Profile swapped per theme in Phase 16.")]
        [SerializeField] private UnityEngine.Object _globalVolume; // typed as Volume in Phase 16

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //
        private void OnEnable()
        {
            EventBus.Subscribe<BoardThemeChangedEvent>(OnThemeChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<BoardThemeChangedEvent>(OnThemeChanged);
        }

        private void Start() => ApplyDefaults();

        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        public void ApplyTheme(BoardThemeData theme)
        {
            if (theme == null) { ApplyDefaults(); return; }

            if (_directionalLight != null)
            {
                _directionalLight.color     = theme.AmbientLightColor;
                _directionalLight.intensity = theme.AmbientLightIntensity;
            }

            RenderSettings.ambientLight     = theme.AmbientLightColor;
            RenderSettings.ambientIntensity = theme.AmbientLightIntensity;

            if (theme.SkyboxMaterial != null)
                RenderSettings.skybox = theme.SkyboxMaterial;
        }

        // ------------------------------------------------------------------ //
        //  Internals
        // ------------------------------------------------------------------ //

        private void ApplyDefaults()
        {
            if (_directionalLight != null)
            {
                _directionalLight.color     = _defaultLightColor;
                _directionalLight.intensity = _defaultLightIntensity;
            }
            RenderSettings.ambientLight = _defaultAmbientColor;
        }

        private void OnThemeChanged(BoardThemeChangedEvent evt) => ApplyTheme(evt.Theme);
    }
}
