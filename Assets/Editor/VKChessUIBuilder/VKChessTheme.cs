#if UNITY_EDITOR
using UnityEngine;

namespace VKing.Editor.UIBuilder
{
    public static class Theme
    {
        // Colors
        public static readonly Color BgPrimary   = Hex("#0D1017");
        public static readonly Color BgSurface   = Hex("#151B27");
        public static readonly Color BgElevated  = Hex("#1E2535");
        public static readonly Color BgCard      = Hex("#1A2030");

        public static readonly Color Gold        = Hex("#E5B85C");
        public static readonly Color GoldDark    = Hex("#B8882E");
        public static readonly Color GoldLight   = Hex("#F5D080");

        public static readonly Color TextPrimary   = Hex("#F0F2F8");
        public static readonly Color TextSecondary = Hex("#8A95AA");
        public static readonly Color TextDisabled  = Hex("#3D4560");

        public static readonly Color Success = Hex("#3DB87A");
        public static readonly Color Warning = Hex("#E5A048");
        public static readonly Color Error   = Hex("#E04B5A");
        public static readonly Color Info    = Hex("#4A8FD9");

        public static readonly Color Border     = Hex("#232D44");
        public static readonly Color BorderGold = new Color(0.9f, 0.72f, 0.36f, 0.3f);
        public static readonly Color ModalOverlay = new Color(0, 0, 0, 0.78f);
        public static readonly Color Transparent  = Color.clear;

        // Font sizes (landscape 1920x1080)
        public const float FontTitle = 32f;
        public const float FontH2    = 24f;
        public const float FontBody  = 18f;
        public const float FontSm    = 15f;
        public const float FontXs    = 12f;

        // Layout
        public const float ButtonH   = 56f;
        public const float ButtonHSm = 44f;
        public const float CardRadius = 12f;
        public const float BtnRadius  = 10f;
        public const float PadMd = 24f;
        public const float PadSm = 14f;

        // Reference resolution: landscape 1920x1080
        public const float RefW = 1920f;
        public const float RefH = 1080f;

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }
        public static Color Alpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
#endif