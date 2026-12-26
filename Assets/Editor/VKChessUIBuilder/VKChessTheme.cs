#if UNITY_EDITOR
using UnityEngine;

namespace VKing.Editor.UIBuilder
{
    /// <summary>
    /// Centralized design tokens for the VK Chess auto-generated UI.
    /// Change values here to restyle the entire generated UI.
    /// </summary>
    public static class Theme
    {
        // ── Colors ───────────────────────────────────────────────────────────
        public static readonly Color BgPrimary   = Hex("#10131C");
        public static readonly Color BgSurface   = Hex("#1B2130");
        public static readonly Color BgElevated  = Hex("#252D3E");
        public static readonly Color BgCard      = Hex("#1E2535");

        public static readonly Color Gold        = Hex("#E5B85C");
        public static readonly Color GoldDark    = Hex("#B8882E");
        public static readonly Color GoldLight   = Hex("#F5D080");

        public static readonly Color TextPrimary   = Hex("#F5F6FA");
        public static readonly Color TextSecondary = Hex("#A7AFBF");
        public static readonly Color TextDisabled  = Hex("#4A5168");

        public static readonly Color Success = Hex("#4CAF78");
        public static readonly Color Warning = Hex("#E5A048");
        public static readonly Color Error   = Hex("#E05B65");
        public static readonly Color Info    = Hex("#4A90D9");

        public static readonly Color Border     = Hex("#2C3650");
        public static readonly Color BorderGold = new Color(0.9f, 0.72f, 0.36f, 0.25f);

        public static readonly Color ModalOverlay = new Color(0, 0, 0, 0.72f);
        public static readonly Color Transparent  = Color.clear;

        // ── Sizes ────────────────────────────────────────────────────────────
        public const float FontTitle  = 28f;
        public const float FontH2     = 22f;
        public const float FontBody   = 16f;
        public const float FontSm     = 13f;
        public const float FontXs     = 11f;

        public const float ButtonH    = 52f;
        public const float ButtonHSm  = 40f;
        public const float CardRadius = 16f;
        public const float BtnRadius  = 12f;
        public const float PadMd      = 20f;
        public const float PadSm      = 12f;

        // ── Reference resolution (Portrait 1080×1920) ────────────────────────
        public const float RefW = 1080f;
        public const float RefH = 1920f;

        // ── Helpers ──────────────────────────────────────────────────────────
        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }

        public static Color Alpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
#endif
