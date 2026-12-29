using UnityEngine;

namespace VKing.UI
{
    /// <summary>
    /// Single source of truth for VKing's visual design tokens.
    /// Reference this class from all UI scripts instead of hardcoding values.
    /// Swap any value here to update the entire UI consistently.
    /// </summary>
    public static class DS
    {
        // ── Colors ──────────────────────────────────────────────────────────

        /// <summary>Deep near-black background (#0A0A12)</summary>
        public static readonly Color BgPrimary   = Hex("#0A0A12");
        /// <summary>Slightly lighter surface card (#13131F)</summary>
        public static readonly Color BgSurface   = Hex("#13131F");
        /// <summary>Elevated panel (#1C1C2E)</summary>
        public static readonly Color BgElevated  = Hex("#1C1C2E");

        /// <summary>Metallic gold — primary accent (#F5A623)</summary>
        public static readonly Color Gold        = Hex("#F5A623");
        /// <summary>Dark bronze — secondary accent (#C07D0D)</summary>
        public static readonly Color GoldDark    = Hex("#C07D0D");
        /// <summary>Light gold — hover/highlight (#FFD166)</summary>
        public static readonly Color GoldLight   = Hex("#FFD166");

        /// <summary>Primary body text (#FFFFFF)</summary>
        public static readonly Color TextPrimary   = Color.white;
        /// <summary>Secondary / muted text (#9999AA)</summary>
        public static readonly Color TextSecondary = Hex("#9999AA");
        /// <summary>Disabled text (#555566)</summary>
        public static readonly Color TextDisabled  = Hex("#555566");

        /// <summary>Success green (#22C55E)</summary>
        public static readonly Color Success = Hex("#22C55E");
        /// <summary>Warning amber (#F59E0B)</summary>
        public static readonly Color Warning = Hex("#F59E0B");
        /// <summary>Error red (#EF4444)</summary>
        public static readonly Color Error   = Hex("#EF4444");
        /// <summary>Info blue (#3B82F6)</summary>
        public static readonly Color Info    = Hex("#3B82F6");

        /// <summary>Subtle border/divider (#2A2A3E)</summary>
        public static readonly Color Border = Hex("#2A2A3E");
        /// <summary>Gold-tinted border (#F5A62333)</summary>
        public static readonly Color BorderGold = new Color(0.96f, 0.65f, 0.14f, 0.2f);

        // ── Overlay ─────────────────────────────────────────────────────────

        public static readonly Color ModalOverlay = new Color(0, 0, 0, 0.75f);

        // ── Typography ──────────────────────────────────────────────────────

        // Font sizes (points, applied to TMP components)
        public const float FontXS   = 10f;
        public const float FontSM   = 12f;
        public const float FontBase = 14f;
        public const float FontMD   = 16f;
        public const float FontLG   = 20f;
        public const float FontXL   = 24f;
        public const float FontXXL  = 32f;
        public const float FontHero = 48f;

        // ── Spacing ─────────────────────────────────────────────────────────

        public const float SpaceXS  = 4f;
        public const float SpaceSM  = 8f;
        public const float SpaceMD  = 16f;
        public const float SpaceLG  = 24f;
        public const float SpaceXL  = 32f;
        public const float SpaceXXL = 48f;

        // ── Corner radius ────────────────────────────────────────────────────

        public const float RadiusSM  = 6f;
        public const float RadiusMD  = 12f;
        public const float RadiusLG  = 20f;
        public const float RadiusXL  = 32f;
        public const float RadiusFull = 999f;  // pill shape

        // ── Button dimensions ────────────────────────────────────────────────

        public const float ButtonHeightPrimary   = 52f;
        public const float ButtonHeightSecondary = 44f;
        public const float ButtonHeightSmall     = 36f;
        public const float ButtonMinWidth        = 120f;

        // ── Card dimensions ──────────────────────────────────────────────────

        public const float CardPadding = 16f;

        // ── Animation ────────────────────────────────────────────────────────

        public const float AnimFast   = 0.15f;
        public const float AnimNormal = 0.25f;
        public const float AnimSlow   = 0.4f;

        // ── Reference resolution (canvas scaler: landscape 1920x1080) ────────

        public const float RefWidth  = 1920f;
        public const float RefHeight = 1080f;

        // ── Helpers ──────────────────────────────────────────────────────────

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }

        /// <summary>Returns a color with modified alpha.</summary>
        public static Color WithAlpha(Color c, float alpha) =>
            new Color(c.r, c.g, c.b, alpha);
    }
}
