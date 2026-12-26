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

            AssetDatabase.Refresh();
        }

        // ── Procedural Texture Builders ──────────────────────────────────────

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
