using UnityEngine;

namespace ChessRealms.Data
{
    /// <summary>
    /// Persisted player preferences. Saved/loaded via PlayerPrefs.
    /// Add new settings here; call Save() after any change.
    /// </summary>
    public static class AppSettings
    {
        // ------------------------------------------------------------------ //
        //  Keys
        // ------------------------------------------------------------------ //
        private const string KEY_QUALITY      = "settings_quality";
        private const string KEY_MUSIC_VOL    = "settings_music_vol";
        private const string KEY_SFX_VOL      = "settings_sfx_vol";
        private const string KEY_ANIM_SPEED   = "settings_anim_speed";
        private const string KEY_SHOW_HINTS   = "settings_show_hints";
        private const string KEY_REDUCE_ANIM  = "settings_reduce_anim";
        private const string KEY_BOARD_FLIP   = "settings_board_flip";
        // Phase 16
        private const string KEY_ADAPTIVE_GFX = "settings_adaptive_gfx";
        private const string KEY_TARGET_60FPS  = "settings_target_60fps";

        // ------------------------------------------------------------------ //
        //  Properties
        // ------------------------------------------------------------------ //

        /// <summary>0 = Low, 1 = Medium, 2 = High</summary>
        public static int QualityLevel
        {
            get => PlayerPrefs.GetInt(KEY_QUALITY, 1);
            set { PlayerPrefs.SetInt(KEY_QUALITY, Mathf.Clamp(value, 0, 2)); Save(); }
        }

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(KEY_MUSIC_VOL, 0.8f);
            set { PlayerPrefs.SetFloat(KEY_MUSIC_VOL, Mathf.Clamp01(value)); Save(); }
        }

        public static float SFXVolume
        {
            get => PlayerPrefs.GetFloat(KEY_SFX_VOL, 1f);
            set { PlayerPrefs.SetFloat(KEY_SFX_VOL, Mathf.Clamp01(value)); Save(); }
        }

        /// <summary>Animation speed multiplier: 0.5 (slow), 1.0 (normal), 2.0 (fast)</summary>
        public static float AnimationSpeed
        {
            get => PlayerPrefs.GetFloat(KEY_ANIM_SPEED, 1f);
            set { PlayerPrefs.SetFloat(KEY_ANIM_SPEED, Mathf.Clamp(value, 0.5f, 3f)); Save(); }
        }

        /// <summary>Show legal move hints on the board.</summary>
        public static bool ShowMoveHints
        {
            get => PlayerPrefs.GetInt(KEY_SHOW_HINTS, 1) == 1;
            set { PlayerPrefs.SetInt(KEY_SHOW_HINTS, value ? 1 : 0); Save(); }
        }

        /// <summary>Accessibility: reduce complex animations.</summary>
        public static bool ReduceAnimations
        {
            get => PlayerPrefs.GetInt(KEY_REDUCE_ANIM, 0) == 1;
            set { PlayerPrefs.SetInt(KEY_REDUCE_ANIM, value ? 1 : 0); Save(); }
        }

        /// <summary>Flip the board so black plays from the bottom.</summary>
        public static bool FlipBoardForBlack
        {
            get => PlayerPrefs.GetInt(KEY_BOARD_FLIP, 0) == 1;
            set { PlayerPrefs.SetInt(KEY_BOARD_FLIP, value ? 1 : 0); Save(); }
        }

        // ------------------------------------------------------------------ //
        //  Phase 16 — Graphics
        // ------------------------------------------------------------------ //

        /// <summary>Allow the system to automatically lower quality when FPS drops.</summary>
        public static bool AdaptiveGraphics
        {
            get => PlayerPrefs.GetInt(KEY_ADAPTIVE_GFX, 1) == 1;
            set { PlayerPrefs.SetInt(KEY_ADAPTIVE_GFX, value ? 1 : 0); Save(); }
        }

        /// <summary>Target 60 FPS when true; 30 FPS when false (extends battery life).</summary>
        public static bool Target60FPS
        {
            get => PlayerPrefs.GetInt(KEY_TARGET_60FPS, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(KEY_TARGET_60FPS, value ? 1 : 0);
                Application.targetFrameRate = value ? 60 : 30;
                Save();
            }
        }

        // ------------------------------------------------------------------ //
        //  IO
        // ------------------------------------------------------------------ //

        public static void Save() => PlayerPrefs.Save();

        public static void ResetToDefaults()
        {
            PlayerPrefs.DeleteKey(KEY_QUALITY);
            PlayerPrefs.DeleteKey(KEY_MUSIC_VOL);
            PlayerPrefs.DeleteKey(KEY_SFX_VOL);
            PlayerPrefs.DeleteKey(KEY_ANIM_SPEED);
            PlayerPrefs.DeleteKey(KEY_SHOW_HINTS);
            PlayerPrefs.DeleteKey(KEY_REDUCE_ANIM);
            PlayerPrefs.DeleteKey(KEY_BOARD_FLIP);
            PlayerPrefs.DeleteKey(KEY_ADAPTIVE_GFX);
            PlayerPrefs.DeleteKey(KEY_TARGET_60FPS);
            PlayerPrefs.Save();
        }
    }
}
