#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace VKing.Editor.UIBuilder
{
    /// <summary>
    /// Generates crisp, 9-sliced PNG sprites (rounded gold-bordered cards,
    /// gold & dark pill buttons, circular badges, radial glows, and chessboard
    /// thumbnails) into Assets/VKing/Art/GeneratedUI/ so all 29 screens match
    /// the VKing Chess black-and-gold UI/UX design.
    /// </summary>
    public static partial class SpriteGen
    {
        public const string OutputDir = "Assets/VKing/Art/GeneratedUI";

        public static Sprite CardDarkGold     { get; private set; }
        public static Sprite CardDarkSubtle   { get; private set; }
        public static Sprite PillGold         { get; private set; }
        public static Sprite PillDarkGold     { get; private set; }
        public static Sprite PillDanger       { get; private set; }
        public static Sprite CircleGold       { get; private set; }
        public static Sprite CircleDarkGold   { get; private set; }
        public static Sprite GlowGold         { get; private set; }
        public static Sprite BoardClassic     { get; private set; }
        public static Sprite BoardMarble      { get; private set; }
        public static Sprite BoardRoyal       { get; private set; }
        public static Sprite BoardGalaxy      { get; private set; }

        // Procedural vector-style white icons (tintable via Image.color)
        public static Sprite IconCrown        { get; private set; }
        public static Sprite IconKing         { get; private set; }
        public static Sprite IconKnight       { get; private set; }
        public static Sprite IconTrophy       { get; private set; }
        public static Sprite IconGift         { get; private set; }
        public static Sprite IconCoin         { get; private set; }
        public static Sprite IconBell         { get; private set; }
        public static Sprite IconSettings     { get; private set; }
        public static Sprite IconCheck        { get; private set; }
        public static Sprite IconLock         { get; private set; }
        public static Sprite IconBack         { get; private set; }
        public static Sprite IconPlay         { get; private set; }
        public static Sprite IconWifiErr      { get; private set; }
        public static Sprite IconDownload     { get; private set; }
        public static Sprite IconCalendar     { get; private set; }
        public static Sprite IconUsers        { get; private set; }
        public static Sprite IconShield       { get; private set; }

        // High-res shaded Splash artwork
        public static Sprite SplashBackdrop   { get; private set; }
        public static Sprite SplashRays       { get; private set; }
        public static Sprite SplashCrown      { get; private set; }
        public static Sprite SplashKing       { get; private set; }
        public static Sprite SplashQueen      { get; private set; }
        public static Sprite SplashKnight     { get; private set; }

        // Home Dashboard artwork & icons
        public static Sprite HomeHeroBackdrop     { get; private set; }
        public static Sprite CardCarouselSelected { get; private set; }
        public static Sprite CardQuickBtn         { get; private set; }
        public static Sprite PillPopular          { get; private set; }
        public static Sprite CircleGoldSolid      { get; private set; }
        public static Sprite BadgeRed             { get; private set; }
        public static Sprite IconGlobe            { get; private set; }
        public static Sprite IconLaptop           { get; private set; }
        public static Sprite IconCart             { get; private set; }
        public static Sprite IconCube3D           { get; private set; }
        public static Sprite IconPlus             { get; private set; }
        public static Sprite IconStar             { get; private set; }
        public static Sprite IconLaurel           { get; private set; }

        public static void EnsureAll()
        {
            if (!Directory.Exists(OutputDir))
                Directory.CreateDirectory(OutputDir);

            CardDarkGold   = EnsureRoundedRect("Card_DarkGold.png",   128, 128, 22, 3,
                new Color(0.067f, 0.082f, 0.129f, 0.96f), new Color(0.85f, 0.66f, 0.27f, 0.92f),
                new Vector4(28, 28, 28, 28));

            CardDarkSubtle = EnsureRoundedRect("Card_DarkSubtle.png", 128, 128, 20, 2,
                new Color(0.086f, 0.106f, 0.165f, 0.95f), new Color(0.22f, 0.27f, 0.39f, 0.75f),
                new Vector4(26, 26, 26, 26));

            PillGold       = EnsureRoundedGradientPill("Pill_Gold.png", 128, 64,
                new Color(0.98f, 0.82f, 0.35f, 1f), new Color(0.84f, 0.60f, 0.15f, 1f),
                new Vector4(31, 16, 31, 16));

            PillDarkGold   = EnsureRoundedRect("Pill_DarkGold.png", 128, 64, 31, 3,
                new Color(0.075f, 0.090f, 0.141f, 0.98f), new Color(0.88f, 0.68f, 0.28f, 0.95f),
                new Vector4(31, 16, 31, 16));

            PillDanger     = EnsureRoundedGradientPill("Pill_Danger.png", 128, 64,
                new Color(0.86f, 0.20f, 0.20f, 1f), new Color(0.64f, 0.10f, 0.12f, 1f),
                new Vector4(31, 16, 31, 16));

            CircleGold     = EnsureCircle("Circle_Gold.png", 128, 4,
                new Color(0.88f, 0.68f, 0.28f, 0.20f), new Color(0.94f, 0.76f, 0.36f, 1f));

            CircleDarkGold = EnsureCircle("Circle_DarkGold.png", 128, 3,
                new Color(0.075f, 0.090f, 0.141f, 0.98f), new Color(0.88f, 0.68f, 0.28f, 0.95f));

            GlowGold       = EnsureRadialGlow("Glow_Gold.png", 256,
                new Color(0.94f, 0.74f, 0.30f, 0.45f));

            BoardClassic   = EnsureChessBoard("Board_Classic.png", 256,
                new Color(0.93f, 0.85f, 0.69f, 1f), new Color(0.45f, 0.26f, 0.14f, 1f),
                new Color(0.82f, 0.63f, 0.24f, 1f));

            BoardMarble    = EnsureChessBoard("Board_Marble.png", 256,
                new Color(0.92f, 0.94f, 0.97f, 1f), new Color(0.24f, 0.30f, 0.40f, 1f),
                new Color(0.65f, 0.74f, 0.86f, 1f));

            BoardRoyal     = EnsureChessBoard("Board_Royal.png", 256,
                new Color(0.95f, 0.88f, 0.72f, 1f), new Color(0.38f, 0.12f, 0.24f, 1f),
                new Color(0.92f, 0.73f, 0.30f, 1f));

            BoardGalaxy    = EnsureChessBoard("Board_Galaxy.png", 256,
                new Color(0.24f, 0.28f, 0.48f, 1f), new Color(0.08f, 0.09f, 0.18f, 1f),
                new Color(0.55f, 0.45f, 0.92f, 1f));

            IconCrown      = EnsureIcon("Icon_Crown.png",    DrawCrown);
            IconKing       = EnsureIcon("Icon_King.png",     DrawKing);
            IconKnight     = EnsureIcon("Icon_Knight.png",   DrawKnight);
            IconTrophy     = EnsureIcon("Icon_Trophy.png",   DrawTrophy);
            IconGift       = EnsureIcon("Icon_Gift.png",     DrawGift);
            IconCoin       = EnsureMetallicCoin("Icon_Coin.png", 256);
            IconBell       = EnsureIcon("Icon_Bell.png",     DrawBell);
            IconSettings   = EnsureIcon("Icon_Settings.png", DrawSettings);
            IconCheck      = EnsureIcon("Icon_Check.png",    DrawCheck);
            IconLock       = EnsureIcon("Icon_Lock.png",     DrawLock);
            IconBack       = EnsureIcon("Icon_Back.png",     DrawBack);
            IconPlay       = EnsureIcon("Icon_Play.png",     DrawPlay);
            IconWifiErr    = EnsureIcon("Icon_WifiErr.png",  DrawWifiErr);
            IconDownload   = EnsureIcon("Icon_Download.png", DrawDownload);
            IconCalendar   = EnsureIcon("Icon_Calendar.png", DrawCalendar);
            IconUsers      = EnsureIcon("Icon_Users.png",    DrawUsers);
            IconShield     = EnsureIcon("Icon_Shield.png",   DrawShield);

            SplashBackdrop = LoadOptionalSprite("Assets/VKing/Art/Splash/Splash_Backdrop.png");
            SplashRays     = EnsureLightRays("Splash_Rays.png", 512, new Color(0.98f, 0.80f, 0.32f, 0.38f));
            SplashCrown    = EnsureMetallicGold("Splash_Crown.png",  256, DrawCrown);
            SplashKing     = EnsureMetallicGold("Splash_King.png",   256, DrawKing);
            SplashQueen    = EnsureMetallicGold("Splash_Queen.png",  256, DrawQueen);
            SplashKnight   = EnsureMetallicGold("Splash_Knight.png", 256, DrawKnight);

            HomeHeroBackdrop     = EnsureHomePortraitBackdrop("Home_ChessHero.png", 1080, 1920);
            CardCarouselSelected = EnsureRoundedRect("Card_CarouselSelected.png", 128, 128, 24, 4,
                new Color(0.11f, 0.06f, 0.19f, 0.94f), new Color(1.00f, 0.80f, 0.28f, 1.00f),
                new Vector4(30, 30, 30, 30));
            CardQuickBtn         = EnsureRoundedRect("Card_QuickBtn.png", 128, 128, 22, 3,
                new Color(0.14f, 0.07f, 0.14f, 0.94f), new Color(0.92f, 0.68f, 0.24f, 0.95f),
                new Vector4(28, 28, 28, 28));
            PillPopular          = EnsureRoundedGradientPill("Pill_Popular.png", 128, 48,
                new Color(0.24f, 0.74f, 0.28f, 1f), new Color(0.12f, 0.48f, 0.16f, 1f),
                new Vector4(22, 12, 22, 12));
            CircleGoldSolid      = EnsureCircle("Circle_GoldSolid.png", 128, 2,
                new Color(0.96f, 0.74f, 0.24f, 1f), new Color(1.0f, 0.90f, 0.55f, 1f));
            BadgeRed             = EnsureCircle("Badge_Red.png", 64, 2,
                new Color(0.90f, 0.18f, 0.18f, 1f), new Color(1f, 0.6f, 0.6f, 0.9f));

            IconGlobe   = EnsureIcon("Icon_Globe.png",   DrawGlobe);
            IconLaptop  = EnsureIcon("Icon_Laptop.png",  DrawLaptop);
            IconCart    = EnsureIcon("Icon_Cart.png",    DrawCart);
            IconCube3D  = EnsureIcon("Icon_Cube3D.png",  DrawCube3D);
            IconPlus    = EnsureIcon("Icon_Plus.png",    DrawPlus);
            IconStar    = EnsureIcon("Icon_Star.png",    DrawStar);
            IconLaurel  = EnsureMetallicGold("Icon_Laurel.png", 256, DrawLaurel);

            AssetDatabase.Refresh();
        }

        // Ã¢â€â‚¬Ã¢â€â‚¬ Procedural Texture Builders Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

        static Sprite EnsureRoundedRect(string fileName, int w, int h, float radius, float borderPx,
            Color fill, Color border, Vector4 sliceBorder)
        {
            string path = $"{OutputDir}/{fileName}";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var pixels = new Color[w * h];
                float halfW = w * 0.5f;
                float halfH = h * 0.5f;

                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        float d = SignedDistRoundedBox(x + 0.5f - halfW, y + 0.5f - halfH,
                            halfW - 1f, halfH - 1f, radius);
                        if (d > 1.0f)
                        {
                            pixels[y * w + x] = Color.clear;
                        }
                        else if (d > -borderPx)
                        {
                            float aa = Mathf.Clamp01(1.0f - d);
                            pixels[y * w + x] = new Color(border.r, border.g, border.b, border.a * aa);
                        }
                        else
                        {
                            pixels[y * w + x] = fill;
                        }
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            return ImportSprite(path, sliceBorder);
        }

        static Sprite EnsureRoundedGradientPill(string fileName, int w, int h,
            Color topColor, Color bottomColor, Vector4 sliceBorder)
        {
            string path = $"{OutputDir}/{fileName}";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var pixels = new Color[w * h];
                float halfW = w * 0.5f;
                float halfH = h * 0.5f;
                float radius = halfH - 1f;

                for (int y = 0; y < h; y++)
                {
                    float t = (float)y / (h - 1);
                    Color grad = Color.Lerp(bottomColor, topColor, t);
                    for (int x = 0; x < w; x++)
                    {
                        float d = SignedDistRoundedBox(x + 0.5f - halfW, y + 0.5f - halfH,
                            halfW - 1f, halfH - 1f, radius);
                        if (d > 1.0f)
                            pixels[y * w + x] = Color.clear;
                        else
                        {
                            float aa = Mathf.Clamp01(1.0f - d);
                            pixels[y * w + x] = new Color(grad.r, grad.g, grad.b, grad.a * aa);
                        }
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            return ImportSprite(path, sliceBorder);
        }

        static Sprite EnsureCircle(string fileName, int size, float borderPx, Color fill, Color border)
        {
            string path = $"{OutputDir}/{fileName}";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color[size * size];
                float c = size * 0.5f;
                float r = c - 1.5f;

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = x + 0.5f - c;
                        float dy = y + 0.5f - c;
                        float d = Mathf.Sqrt(dx * dx + dy * dy) - r;
                        if (d > 1.0f)
                            pixels[y * size + x] = Color.clear;
                        else if (d > -borderPx)
                        {
                            float aa = Mathf.Clamp01(1.0f - d);
                            pixels[y * size + x] = new Color(border.r, border.g, border.b, border.a * aa);
                        }
                        else
                            pixels[y * size + x] = fill;
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            return ImportSprite(path, Vector4.zero);
        }

        // Ã¢â€â‚¬Ã¢â€â‚¬ Procedural Icon Silhouette Builders (128x128 normalized [-1,1]) Ã¢â€â‚¬Ã¢â€â‚¬

        delegate float IconSdf(float x, float y);

        static Sprite EnsureIcon(string fileName, IconSdf sdf)
        {
            string path = $"{OutputDir}/{fileName}";
            if (!File.Exists(path))
            {
                const int sz = 128;
                var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                var pixels = new Color[sz * sz];
                for (int py = 0; py < sz; py++)
                {
                    float y = ((py + 0.5f) / sz) * 2f - 1f;
                    for (int px = 0; px < sz; px++)
                    {
                        float x = ((px + 0.5f) / sz) * 2f - 1f;
                        float d = sdf(x, y);
                        float a = Mathf.Clamp01(0.5f - d * (sz * 0.42f));
                        pixels[py * sz + px] = new Color(1f, 1f, 1f, a);
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            return ImportSprite(path, Vector4.zero);
        }

        static Sprite EnsureMetallicCoin(string fileName, int sz)
        {
            string path = $"{OutputDir}/{fileName}";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                var pixels = new Color[sz * sz];
                Color hi  = new Color(1.00f, 0.95f, 0.65f, 1f);
                Color mid = new Color(0.94f, 0.72f, 0.20f, 1f);
                Color lo  = new Color(0.46f, 0.28f, 0.05f, 1f);
                Color innerFace = new Color(0.82f, 0.58f, 0.14f, 1f);

                for (int py = 0; py < sz; py++)
                {
                    float y = ((py + 0.5f) / sz) * 2f - 1f;
                    for (int px = 0; px < sz; px++)
                    {
                        float x = ((px + 0.5f) / sz) * 2f - 1f;
                        float r = Mathf.Sqrt(x * x + y * y);
                        float dOuter = r - 0.92f;
                        float a = Mathf.Clamp01(0.5f - dOuter * (sz * 0.42f));
                        if (a <= 0.001f)
                        {
                            pixels[py * sz + px] = Color.clear;
                            continue;
                        }

                        // Top-left directional metallic reflection
                        float light = Mathf.Clamp01((-x * 0.55f + y * 0.65f) * 0.65f + 0.52f);
                        Color col;
                        if (r > 0.72f)
                        {
                            // Beveled outer gold rim
                            float bevel = Mathf.Clamp01((0.92f - r) / 0.20f);
                            col = Color.Lerp(lo, Color.Lerp(mid, hi, light), bevel * 0.75f + 0.25f);
                        }
                        else if (r > 0.66f)
                        {
                            // Recessed inner rim groove shadow
                            col = lo;
                        }
                        else
                        {
                            // Inner coin face with subtle radial sheen + embossed crown emblem
                            float sheen = Mathf.Clamp01(1f - Mathf.Sqrt((x + 0.18f) * (x + 0.18f) + (y - 0.20f) * (y - 0.20f)) * 0.9f);
                            col = Color.Lerp(innerFace, Color.Lerp(mid, hi, 0.7f), sheen * 0.85f);

                            float dCrown = DrawCrown(x * 1.95f, (y + 0.02f) * 1.95f);
                            if (dCrown < 0.04f)
                            {
                                float emboss = Mathf.Clamp01(0.5f - dCrown * 24f);
                                Color crownCol = Color.Lerp(mid, hi, Mathf.Clamp01(light + 0.2f));
                                col = Color.Lerp(col, crownCol, emboss);
                            }
                            else if (dCrown < 0.09f)
                            {
                                // Subtle shadow under embossed crown
                                col = Color.Lerp(col, lo, 0.45f);
                            }
                        }

                        col.a = a;
                        pixels[py * sz + px] = col;
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            return ImportSprite(path, Vector4.zero);
        }

        static Sprite EnsureMetallicGold(string fileName, int sz, IconSdf sdf)
        {
            string path = $"{OutputDir}/{fileName}";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                var pixels = new Color[sz * sz];
                Color hi  = new Color(1.00f, 0.94f, 0.66f, 1f);
                Color mid = new Color(0.92f, 0.71f, 0.24f, 1f);
                Color lo  = new Color(0.45f, 0.28f, 0.07f, 1f);

                for (int py = 0; py < sz; py++)
                {
                    float y = ((py + 0.5f) / sz) * 2f - 1f;
                    for (int px = 0; px < sz; px++)
                    {
                        float x = ((px + 0.5f) / sz) * 2f - 1f;
                        float d = sdf(x, y);
                        float a = Mathf.Clamp01(0.5f - d * (sz * 0.40f));
                        if (a <= 0.001f)
                        {
                            pixels[py * sz + px] = Color.clear;
                            continue;
                        }
                        // Cylindrical + top-left specular metallic shading
                        float spec = Mathf.Clamp01(1f - Mathf.Abs(x + 0.12f) * 1.5f) * 0.65f + (y * 0.25f + 0.25f);
                        float rim  = Mathf.Clamp01(-d * 6f);
                        Color col  = spec > 0.55f
                            ? Color.Lerp(mid, hi, (spec - 0.55f) / 0.45f)
                            : Color.Lerp(lo, mid, Mathf.Clamp01(spec / 0.55f));
                        col = Color.Lerp(lo, col, Mathf.Clamp01(rim + 0.35f));
                        col.a = a;
                        pixels[py * sz + px] = col;
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            return ImportSprite(path, Vector4.zero);
        }

        static Sprite EnsureLightRays(string fileName, int sz, Color tint)
        {
            string path = $"{OutputDir}/{fileName}";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                var pixels = new Color[sz * sz];
                float c = sz * 0.5f;
                for (int py = 0; py < sz; py++)
                {
                    for (int px = 0; px < sz; px++)
                    {
                        float dx = (px + 0.5f - c) / c;
                        float dy = (py + 0.5f - c) / c;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float radial = Mathf.Pow(Mathf.Clamp01(1f - dist), 1.8f);
                        float ang = Mathf.Atan2(dy, dx);
                        float rays = 0.55f + 0.45f * Mathf.Sin(ang * 12f) * Mathf.Cos(ang * 5f);
                        float a = radial * rays * tint.a;
                        pixels[py * sz + px] = new Color(tint.r, tint.g, tint.b, a);
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            return ImportSprite(path, Vector4.zero);
        }

        static Sprite EnsureHomePortraitBackdrop(string fileName, int w, int h)
        {
            string path = $"{OutputDir}/{fileName}";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var pixels = new Color[w * h];
                Color bgTop    = new Color(0.025f, 0.015f, 0.055f, 1f);
                Color bgPurple = new Color(0.110f, 0.045f, 0.200f, 1f);
                Color bgBot    = new Color(0.020f, 0.012f, 0.045f, 1f);
                Color goldGlow = new Color(0.95f, 0.72f, 0.22f, 1f);

                for (int py = 0; py < h; py++)
                {
                    float ny = (float)py / (h - 1); // 0=bottom, 1=top
                    Color baseCol = ny > 0.52f
                        ? Color.Lerp(bgPurple, bgTop, Mathf.Clamp01((ny - 0.52f) / 0.48f))
                        : Color.Lerp(bgBot, bgPurple, Mathf.Clamp01(ny / 0.52f));

                    // Perspective chessboard floor band around ny in [0.46, 0.60]
                    float boardBand = Mathf.Exp(-Mathf.Pow((ny - 0.535f) / 0.055f, 2f));

                    for (int px = 0; px < w; px++)
                    {
                        float nx = (float)px / (w - 1); // 0..1
                        float cx = (nx - 0.5f) * 2f;    // -1..1
                        float cy = (ny - 0.58f) * 2f;
                        float radial = Mathf.Exp(-(cx * cx * 1.4f + cy * cy * 2.8f));

                        Color col = Color.Lerp(baseCol, goldGlow * 0.42f, radial * 0.55f);

                        if (boardBand > 0.02f)
                        {
                            float persp = 1f / Mathf.Max(0.25f, 0.68f - ny * 0.7f);
                            float bx = (nx - 0.5f) * persp * 7.5f;
                            float bz = (0.62f - ny) * 24f;
                            int sq = (Mathf.FloorToInt(bx + 100f) + Mathf.FloorToInt(bz + 100f)) & 1;
                            Color sqCol = sq == 0 ? new Color(0.06f, 0.04f, 0.09f, 1f) : new Color(0.42f, 0.28f, 0.10f, 1f);
                            float edgeFade = Mathf.Clamp01(1f - Mathf.Abs(cx) * 0.75f);
                            col = Color.Lerp(col, sqCol, boardBand * edgeFade * 0.72f);
                        }

                        // Subtle golden light ribbons near upper sides and lower corners
                        float waveTop = Mathf.Exp(-Mathf.Pow((ny - (0.76f + 0.07f * Mathf.Abs(cx))) / 0.014f, 2f)) * Mathf.Clamp01(Mathf.Abs(cx) - 0.35f);
                        float waveBot = Mathf.Exp(-Mathf.Pow((ny - (0.04f + 0.05f * Mathf.Abs(cx))) / 0.012f, 2f)) * Mathf.Clamp01(Mathf.Abs(cx) - 0.25f);
                        col += goldGlow * ((waveTop + waveBot) * 0.55f);
                        col.a = 1f;
                        pixels[py * w + px] = col;
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            return ImportSprite(path, Vector4.zero);
        }

        static Sprite LoadOptionalSprite(string assetPath)
        {
            if (!File.Exists(assetPath)) return null;
            return ImportSprite(assetPath, Vector4.zero);
        }

        static Sprite EnsureRadialGlow(string fileName, int size, Color color)
        {
            string path = $"{OutputDir}/{fileName}";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color[size * size];
                float c = size * 0.5f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x + 0.5f - c) / c;
                        float dy = (y + 0.5f - c) / c;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float falloff = Mathf.Pow(Mathf.Clamp01(1f - dist), 2.2f);
                        pixels[y * size + x] = new Color(color.r, color.g, color.b, color.a * falloff);
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            return ImportSprite(path, Vector4.zero);
        }


        static Sprite EnsureChessBoard(string fileName, int size, Color lightSq, Color darkSq, Color frame)
        {
            string path = $"{OutputDir}/{fileName}";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color[size * size];
                int pad = 12;
                int inner = size - pad * 2;
                float sqSize = inner / 8f;

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        if (x < pad || x >= size - pad || y < pad || y >= size - pad)
                        {
                            pixels[y * size + x] = frame;
                        }
                        else
                        {
                            int col = Mathf.Clamp((int)((x - pad) / sqSize), 0, 7);
                            int row = Mathf.Clamp((int)((y - pad) / sqSize), 0, 7);
                            pixels[y * size + x] = ((row + col) % 2 == 0) ? darkSq : lightSq;
                        }
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            return ImportSprite(path, Vector4.zero);
        }

        static float SignedDistRoundedBox(float px, float py, float bx, float by, float r)
        {
            float qx = Mathf.Abs(px) - bx + r;
            float qy = Mathf.Abs(py) - by + r;
            return Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                 + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        static Sprite ImportSprite(string assetPath, Vector4 sliceBorder)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType         = TextureImporterType.Sprite;
                importer.spriteImportMode    = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.spriteBorder        = sliceBorder;
                importer.mipmapEnabled       = false;
                importer.filterMode          = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }
    }
}
#endif
