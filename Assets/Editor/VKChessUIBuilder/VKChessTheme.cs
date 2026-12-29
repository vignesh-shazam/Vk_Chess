#if UNITY_EDITOR
using UnityEngine;

namespace VKing.Editor.UIBuilder
{
    public static class Theme
    {
        // Colors (matched to VKing Chess black-and-gold UI/UX)
        public static readonly Color BgPrimary   = Hex("#07090F");
        public static readonly Color BgSurface   = Hex("#0D111C");
        public static readonly Color BgElevated  = Hex("#131826");
        public static readonly Color BgCard      = Hex("#111521");

        public static readonly Color Gold        = Hex("#F2C249");
        public static readonly Color GoldDark    = Hex("#C48F22");
        public static readonly Color GoldLight   = Hex("#FFE07D");

        public static readonly Color TextPrimary   = Hex("#F5F7FA");
        public static readonly Color TextSecondary = Hex("#9BA5B8");
        public static readonly Color TextDisabled  = Hex("#535D73");

        public static readonly Color Success = Hex("#3DB87A");
        public static readonly Color Warning = Hex("#F5A623");
        public static readonly Color Error   = Hex("#D9383A");
        public static readonly Color Info    = Hex("#4A90E2");

        public static readonly Color Border     = Hex("#232C42");
        public static readonly Color BorderGold = new Color(0.88f, 0.68f, 0.28f, 0.85f);
        public static readonly Color ModalOverlay = new Color(0, 0, 0, 0.82f);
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

        // Reference resolution: landscape 1920x1080 (16:9)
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