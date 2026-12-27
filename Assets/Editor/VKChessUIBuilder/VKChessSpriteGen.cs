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
    public static class SpriteGen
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

        // â”€â”€ Procedural Texture Builders â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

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

        // â”€â”€ Procedural Icon Silhouette Builders (128x128 normalized [-1,1]) â”€â”€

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

        static float SdCircle(float x, float y, float cx, float cy, float r)
            => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;

        static float SdBox(float x, float y, float cx, float cy, float hw, float hh, float r = 0f)
            => SignedDistRoundedBox(x - cx, y - cy, hw, hh, r);

        static float SdSegment(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
            float h = Mathf.Clamp01((pax * bax + pay * bay) / (bax * bax + bay * bay + 1e-6f));
            return Mathf.Sqrt((pax - bax * h) * (pax - bax * h) + (pay - bay * h) * (pay - bay * h)) - r;
        }

        static float SdTri(float x, float y, float ax, float ay, float bx, float by, float cx, float cy)
        {
            float d1 = SdEdge(x, y, ax, ay, bx, by);
            float d2 = SdEdge(x, y, bx, by, cx, cy);
            float d3 = SdEdge(x, y, cx, cy, ax, ay);
            bool inside = (d1 <= 0 && d2 <= 0 && d3 <= 0) || (d1 >= 0 && d2 >= 0 && d3 >= 0);
            float minDist = Mathf.Min(SdSegment(x, y, ax, ay, bx, by, 0f),
                Mathf.Min(SdSegment(x, y, bx, by, cx, cy, 0f), SdSegment(x, y, cx, cy, ax, ay, 0f)));
            return inside ? -minDist : minDist;
        }

        static float SdEdge(float px, float py, float ax, float ay, float bx, float by)
            => (px - ax) * (by - ay) - (py - ay) * (bx - ax);

        static float DrawCrown(float x, float y)
        {
            float band     = SdBox(x, y, 0f, -0.36f, 0.50f, 0.08f, 0.04f);
            float baseBody = SdBox(x, y, 0f, -0.14f, 0.44f, 0.14f, 0.03f);
            float pL = SdTri(x, y, -0.48f, -0.06f, -0.60f, 0.34f, -0.14f, 0.02f);
            float pM = SdTri(x, y, -0.22f, -0.06f, 0f, 0.46f, 0.22f, -0.06f);
            float pR = SdTri(x, y, 0.14f, 0.02f, 0.60f, 0.34f, 0.48f, -0.06f);
            float jL = SdCircle(x, y, -0.60f, 0.36f, 0.075f);
            float jM = SdCircle(x, y, 0f, 0.50f, 0.085f);
            float jR = SdCircle(x, y, 0.60f, 0.36f, 0.075f);
            return Mathf.Min(Mathf.Min(band, baseBody), Mathf.Min(Mathf.Min(pL, pM), Mathf.Min(pR, Mathf.Min(jL, Mathf.Min(jM, jR)))));
        }

        static float DrawKing(float x, float y)
        {
            // Sculpted Staunton King silhouette
            float base1  = SdBox(x, y, 0f, -0.70f, 0.46f, 0.085f, 0.055f);
            float base2  = SdBox(x, y, 0f, -0.56f, 0.37f, 0.07f, 0.045f);
            float waistW = 0.13f + 0.14f * Mathf.Pow(Mathf.Clamp01((-y + 0.15f) / 0.65f), 1.6f);
            float stem   = SdBox(x, y, 0f, -0.14f, waistW, 0.36f, 0.04f);
            float collar = SdBox(x, y, 0f, 0.22f, 0.26f, 0.055f, 0.035f);
            float crownB = SdBox(x, y, 0f, 0.38f, 0.24f, 0.14f, 0.06f);
            float crossV = SdBox(x, y, 0f, 0.66f, 0.055f, 0.15f, 0.02f);
            float crossH = SdBox(x, y, 0f, 0.70f, 0.14f, 0.052f, 0.02f);
            return Mathf.Min(Mathf.Min(base1, base2), Mathf.Min(Mathf.Min(stem, collar), Mathf.Min(crownB, Mathf.Min(crossV, crossH))));
        }

        static float DrawKnight(float x, float y)
        {
            // Sculpted Staunton Knight profile
            float base1  = SdBox(x, y, 0f, -0.68f, 0.42f, 0.085f, 0.055f);
            float base2  = SdBox(x, y, 0f, -0.54f, 0.33f, 0.065f, 0.04f);
            float chest  = SdSegment(x, y, -0.02f, -0.46f, 0.14f, 0.10f, 0.21f);
            float mane   = SdSegment(x, y, 0.16f, -0.38f, 0.24f, 0.34f, 0.13f);
            float head   = SdSegment(x, y, 0.14f, 0.28f, -0.32f, 0.12f, 0.135f);
            float muzzle = SdCircle(x, y, -0.32f, 0.10f, 0.095f);
            float ear    = SdTri(x, y, 0.02f, 0.38f, 0.18f, 0.68f, 0.26f, 0.34f);
            return Mathf.Min(Mathf.Min(base1, base2), Mathf.Min(Mathf.Min(chest, mane), Mathf.Min(head, Mathf.Min(muzzle, ear))));
        }

        static float DrawTrophy(float x, float y)
        {
            float base1 = SdBox(x, y, 0f, -0.64f, 0.36f, 0.09f, 0.04f);
            float stem  = SdBox(x, y, 0f, -0.38f, 0.09f, 0.20f, 0.02f);
            float cup   = SdBox(x, y, 0f, 0.20f, 0.38f, 0.34f, 0.16f);
            float hL    = Mathf.Abs(SdCircle(x, y, -0.42f, 0.24f, 0.18f)) - 0.05f;
            float hR    = Mathf.Abs(SdCircle(x, y, 0.42f, 0.24f, 0.18f)) - 0.05f;
            return Mathf.Min(Mathf.Min(base1, stem), Mathf.Min(cup, Mathf.Min(hL, hR)));
        }

        static float DrawGift(float x, float y)
        {
            float box = SdBox(x, y, 0f, -0.16f, 0.50f, 0.40f, 0.06f);
            float lid = SdBox(x, y, 0f, 0.32f, 0.56f, 0.12f, 0.05f);
            float bL  = Mathf.Abs(SdCircle(x, y, -0.18f, 0.56f, 0.14f)) - 0.05f;
            float bR  = Mathf.Abs(SdCircle(x, y, 0.18f, 0.56f, 0.14f)) - 0.05f;
            return Mathf.Min(Mathf.Min(box, lid), Mathf.Min(bL, bR));
        }

        static float DrawCoin(float x, float y)
        {
            float outer = SdCircle(x, y, 0f, 0f, 0.64f);
            float ring  = Mathf.Abs(SdCircle(x, y, 0f, 0f, 0.46f)) - 0.03f;
            return Mathf.Max(outer, -ring);
        }

        static float DrawBell(float x, float y)
        {
            float dome = SdCircle(x, y, 0f, 0.14f, 0.38f);
            float body = SdBox(x, y, 0f, -0.06f, 0.38f, 0.28f, 0.04f);
            float rim  = SdBox(x, y, 0f, -0.34f, 0.52f, 0.08f, 0.04f);
            float clap = SdCircle(x, y, 0f, -0.50f, 0.12f);
            return Mathf.Min(Mathf.Min(dome, body), Mathf.Min(rim, clap));
        }

        static float DrawSettings(float x, float y)
        {
            float ring = Mathf.Max(SdCircle(x, y, 0f, 0f, 0.52f), -SdCircle(x, y, 0f, 0f, 0.22f));
            float teeth = 1e6f;
            for (int i = 0; i < 8; i++)
            {
                float ang = i * Mathf.PI / 4f;
                teeth = Mathf.Min(teeth, SdCircle(x, y, Mathf.Cos(ang) * 0.56f, Mathf.Sin(ang) * 0.56f, 0.13f));
            }
            return Mathf.Min(ring, teeth);
        }

        static float DrawCheck(float x, float y)
        {
            float s1 = SdSegment(x, y, -0.45f, -0.02f, -0.12f, -0.36f, 0.09f);
            float s2 = SdSegment(x, y, -0.12f, -0.36f, 0.50f, 0.38f, 0.09f);
            return Mathf.Min(s1, s2);
        }

        static float DrawLock(float x, float y)
        {
            float body = SdBox(x, y, 0f, -0.22f, 0.44f, 0.34f, 0.08f);
            float arc  = Mathf.Max(Mathf.Abs(SdCircle(x, y, 0f, 0.22f, 0.28f)) - 0.08f, -y + 0.10f);
            return Mathf.Min(body, arc);
        }

        static float DrawBack(float x, float y)
        {
            float shaft = SdSegment(x, y, -0.42f, 0f, 0.46f, 0f, 0.08f);
            float top   = SdSegment(x, y, -0.44f, 0f, -0.06f, 0.38f, 0.08f);
            float bot   = SdSegment(x, y, -0.44f, 0f, -0.06f, -0.38f, 0.08f);
            return Mathf.Min(shaft, Mathf.Min(top, bot));
        }

        static float DrawPlay(float x, float y)
            => SdTri(x, y, -0.34f, 0.48f, -0.34f, -0.48f, 0.52f, 0f);

        static float DrawWifiErr(float x, float y)
        {
            float a1 = Mathf.Max(Mathf.Abs(SdCircle(x, y, 0f, -0.35f, 0.72f)) - 0.06f, -y - 0.05f);
            float a2 = Mathf.Max(Mathf.Abs(SdCircle(x, y, 0f, -0.35f, 0.46f)) - 0.06f, -y - 0.10f);
            float dot = SdCircle(x, y, 0f, -0.38f, 0.10f);
            float slash = SdSegment(x, y, -0.52f, -0.48f, 0.52f, 0.52f, 0.07f);
            return Mathf.Min(Mathf.Min(a1, a2), Mathf.Min(dot, slash));
        }

        static float DrawDownload(float x, float y)
        {
            float shaft = SdSegment(x, y, 0f, 0.52f, 0f, -0.24f, 0.08f);
            float l = SdSegment(x, y, 0f, -0.26f, -0.30f, 0.06f, 0.08f);
            float r = SdSegment(x, y, 0f, -0.26f, 0.30f, 0.06f, 0.08f);
            float tray = SdBox(x, y, 0f, -0.50f, 0.50f, 0.07f, 0.03f);
            return Mathf.Min(Mathf.Min(shaft, tray), Mathf.Min(l, r));
        }

        static float DrawCalendar(float x, float y)
        {
            float frame = Mathf.Max(SdBox(x, y, 0f, -0.06f, 0.52f, 0.46f, 0.08f),
                -SdBox(x, y, 0f, -0.14f, 0.38f, 0.28f, 0.03f));
            float top = SdBox(x, y, 0f, 0.26f, 0.52f, 0.12f, 0.05f);
            float pL = SdBox(x, y, -0.26f, 0.46f, 0.06f, 0.12f, 0.03f);
            float pR = SdBox(x, y, 0.26f, 0.46f, 0.06f, 0.12f, 0.03f);
            return Mathf.Min(Mathf.Min(frame, top), Mathf.Min(pL, pR));
        }

        static float DrawUsers(float x, float y)
        {
            float h1 = SdCircle(x, y, -0.16f, 0.24f, 0.20f);
            float b1 = SdBox(x, y, -0.16f, -0.26f, 0.30f, 0.20f, 0.14f);
            float h2 = SdCircle(x, y, 0.28f, 0.18f, 0.15f);
            float b2 = SdBox(x, y, 0.28f, -0.24f, 0.22f, 0.16f, 0.10f);
            return Mathf.Min(Mathf.Min(h1, b1), Mathf.Min(h2, b2));
        }

        static float DrawShield(float x, float y)
        {
            float top = SdBox(x, y, 0f, 0.16f, 0.44f, 0.34f, 0.08f);
            float bot = SdTri(x, y, -0.44f, -0.06f, 0f, -0.62f, 0.44f, -0.06f);
            return Mathf.Min(top, bot);
        }

        static float DrawQueen(float x, float y)
        {
            float base1  = SdBox(x, y, 0f, -0.66f, 0.44f, 0.10f, 0.05f);
            float base2  = SdBox(x, y, 0f, -0.50f, 0.34f, 0.08f, 0.04f);
            float stem   = SdBox(x, y, 0f, -0.10f, 0.18f, 0.34f, 0.06f);
            float collar = SdBox(x, y, 0f, 0.22f, 0.28f, 0.06f, 0.03f);
            float crown  = DrawCrown(x * 1.15f, (y - 0.42f) * 1.25f) * 0.85f;
            return Mathf.Min(Mathf.Min(base1, base2), Mathf.Min(Mathf.Min(stem, collar), crown));
        }

        static float DrawGlobe(float x, float y)
        {
            float outer = Mathf.Abs(SdCircle(x, y, 0f, 0f, 0.64f)) - 0.055f;
            float eq    = SdBox(x, y, 0f, 0f, 0.64f, 0.04f);
            float lat1  = SdBox(x, y, 0f, 0.32f, 0.54f, 0.035f);
            float lat2  = SdBox(x, y, 0f, -0.32f, 0.54f, 0.035f);
            float mer0  = SdBox(x, y, 0f, 0f, 0.04f, 0.64f);
            float mer1  = Mathf.Max(Mathf.Abs(SdCircle(x * 1.75f, y, 0f, 0f, 0.64f)) - 0.055f, SdCircle(x, y, 0f, 0f, 0.66f));
            return Mathf.Min(Mathf.Min(outer, eq), Mathf.Min(Mathf.Min(lat1, lat2), Mathf.Min(mer0, mer1)));
        }

        static float DrawLaptop(float x, float y)
        {
            float screenOuter = SdBox(x, y, 0f, 0.16f, 0.54f, 0.36f, 0.06f);
            float screenInner = SdBox(x, y, 0f, 0.16f, 0.42f, 0.25f, 0.02f);
            float frame       = Mathf.Max(screenOuter, -screenInner);
            float baseDeck    = SdBox(x, y, 0f, -0.30f, 0.68f, 0.07f, 0.035f);
            return Mathf.Min(frame, baseDeck);
        }

        static float DrawCart(float x, float y)
        {
            float basket = SdBox(x, y, 0.06f, 0.12f, 0.46f, 0.24f, 0.05f);
            float handle = SdSegment(x, y, -0.62f, 0.48f, -0.40f, 0.34f, 0.06f);
            float stem   = SdSegment(x, y, -0.40f, 0.34f, -0.32f, -0.14f, 0.06f);
            float bar    = SdBox(x, y, 0.04f, -0.22f, 0.42f, 0.05f, 0.02f);
            float w1     = SdCircle(x, y, -0.24f, -0.44f, 0.11f);
            float w2     = SdCircle(x, y, 0.32f, -0.44f, 0.11f);
            return Mathf.Min(Mathf.Min(basket, handle), Mathf.Min(Mathf.Min(stem, bar), Mathf.Min(w1, w2)));
        }

        static float DrawCube3D(float x, float y)
        {
            float board = SdBox(x, y, 0f, -0.10f, 0.56f, 0.44f, 0.06f);
            float cut1  = SdBox(x, y, -0.26f, -0.26f, 0.14f, 0.12f, 0.02f);
            float cut2  = SdBox(x, y, 0.26f, 0.06f, 0.14f, 0.12f, 0.02f);
            float top   = SdBox(x, y, 0f, 0.44f, 0.22f, 0.12f, 0.04f);
            return Mathf.Min(Mathf.Max(board, -Mathf.Min(cut1, cut2)), top);
        }

        static float DrawPlus(float x, float y)
        {
            float h = SdBox(x, y, 0f, 0f, 0.46f, 0.10f, 0.04f);
            float v = SdBox(x, y, 0f, 0f, 0.10f, 0.46f, 0.04f);
            return Mathf.Min(h, v);
        }

        static float DrawStar(float x, float y)
        {
            float t1 = SdTri(x, y, 0f, 0.62f, -0.48f, -0.36f, 0.48f, -0.36f);
            float t2 = SdTri(x, y, 0f, -0.56f, -0.54f, 0.24f, 0.54f, 0.24f);
            return Mathf.Min(t1, t2);
        }

        static float DrawLaurel(float x, float y)
        {
            // Curved golden laurel wreath half-branch (6 sculpted leaves along an arc)
            float arcDist = Mathf.Abs(SdCircle(x, y, 0.52f, 0.08f, 0.78f)) - 0.032f;
            float stemMask = Mathf.Max(y - 0.62f, -y - 0.62f);
            float stem = Mathf.Max(arcDist, Mathf.Max(stemMask, x - 0.32f));
            float leaves = 1e6f;
            for (int i = 0; i < 6; i++)
            {
                float t = i / 5f;
                float ang = Mathf.Lerp(2.38f, 3.88f, t);
                float sx = 0.52f + Mathf.Cos(ang) * 0.78f;
                float sy = 0.08f + Mathf.Sin(ang) * 0.78f;
                // Leaf angled outward-upward
                float lx = x - (sx - 0.10f);
                float ly = y - (sy + 0.06f);
                float rx = lx * 0.82f + ly * 0.57f;
                float ry = -lx * 0.57f + ly * 0.82f;
                leaves = Mathf.Min(leaves, SdCircle(rx * 1.15f, ry * 2.1f, 0f, 0f, 0.145f));
            }
            return Mathf.Min(stem, leaves);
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
