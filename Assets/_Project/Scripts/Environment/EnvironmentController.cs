using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;  // Add for URP Volume/VolumeProfile
using ChessRealms.Core;
using ChessRealms.Data;

namespace ChessRealms.Environment
{
    /// <summary>
    /// Manages per-scene lighting, ambient settings, and post-processing
    /// driven by the active BoardThemeData.
    ///
    /// Phase 03: directional light + ambient colour switching.
    /// Phase 16: URP Global Volume profile swapping per theme + quality-aware
    ///           lighting reduction on Low preset.
    /// </summary>
    public class EnvironmentController : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Inspector
        // ------------------------------------------------------------------ //
        [Header("Lighting")]
        [SerializeField] private Light  _directionalLight;
        [SerializeField] private Color  _defaultLightColor    = Color.white;
        [SerializeField] private float  _defaultLightIntensity = 1f;

        [Header("Ambient")]
        [SerializeField] private Color  _defaultAmbientColor  = new Color(0.2f, 0.2f, 0.25f);

        [Header("Post Processing — Phase 16")]
        [Tooltip("URP Global Volume — assign in scene. Profile is swapped per board theme.")]
        [SerializeField] private Volume _globalVolume;

        [Tooltip("Default URP Volume Profile used when no theme override exists.")]
        [SerializeField] private VolumeProfile _defaultProfile;

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //

        private void OnEnable()
        {
            EventBus.Subscribe<BoardThemeChangedEvent>(OnThemeChanged);
            EventBus.Subscribe<QualityPresetChangedEvent>(OnQualityChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<BoardThemeChangedEvent>(OnThemeChanged);
            EventBus.Unsubscribe<QualityPresetChangedEvent>(OnQualityChanged);
        }

        private void Start()
        {
            ApplyDefaults();
            ApplyQualityLighting(AppSettings.QualityLevel);
        }

        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        public void ApplyTheme(BoardThemeData theme)
        {
            if (theme == null) { ApplyDefaults(); return; }

            // Directional light
            if (_directionalLight != null)
            {
                _directionalLight.color     = theme.AmbientLightColor;
                _directionalLight.intensity = theme.AmbientLightIntensity;
            }

            // Ambient
            RenderSettings.ambientLight     = theme.AmbientLightColor;
            RenderSettings.ambientIntensity = theme.AmbientLightIntensity;

            // Skybox
            if (theme.SkyboxMaterial != null)
                RenderSettings.skybox = theme.SkyboxMaterial;

            // URP Volume Profile (Phase 16)
            // BoardThemeData.EnvironmentPrefab is used for scene-level environment.
            // Volume profile override can be added to BoardThemeData in a future iteration.
            // For now, restore the default profile per theme change.
            if (_globalVolume != null && _defaultProfile != null)
                _globalVolume.profile = _defaultProfile;
        }

        // ------------------------------------------------------------------ //
        //  Quality-aware lighting reduction (Phase 16)
        // ------------------------------------------------------------------ //

        public void ApplyQualityLighting(int qualityLevel)
        {
            if (_directionalLight == null) return;

            switch (qualityLevel)
            {
                case 0: // Low — reduce shadows and intensity to save fill rate
                    _directionalLight.shadows           = LightShadows.None;
                    _directionalLight.intensity         = Mathf.Min(_directionalLight.intensity, 0.8f);
                    RenderSettings.ambientIntensity     = 0.6f;
                    if (_globalVolume != null) _globalVolume.weight = 0.3f;
                    break;

                case 1: // Medium
                    _directionalLight.shadows           = LightShadows.Hard;
                    _directionalLight.intensity         = _defaultLightIntensity;
                    RenderSettings.ambientIntensity     = 1.0f;
                    if (_globalVolume != null) _globalVolume.weight = 0.7f;
                    break;

                case 2: // High — full lighting + post-processing
                    _directionalLight.shadows           = LightShadows.Soft;
                    _directionalLight.intensity         = _defaultLightIntensity;
                    RenderSettings.ambientIntensity     = 1.0f;
                    if (_globalVolume != null) _globalVolume.weight = 1.0f;
                    break;
            }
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

        private void OnQualityChanged(QualityPresetChangedEvent evt) =>
            ApplyQualityLighting((int)evt.Preset);
    }
}
