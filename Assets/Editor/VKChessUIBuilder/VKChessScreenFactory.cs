#if UNITY_EDITOR
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VKing.UI;
using VKing.UI.Screens;

namespace VKing.Editor.UIBuilder
{
    /// <summary>
    /// Builds each of the 29 screen panels inside the provided parent transform.
    /// Reference resolution: 1080 × 1920 (Portrait).
    /// Y=0 is screen centre. Positive Y = up. Header sits at top (~y=+860), bottom nav at y=-930.
    /// </summary>
    public static class ScreenFactory
    {
        const float W  = Theme.RefW;   // 1080
        const float H  = Theme.RefH;   // 1920
        const float HH = H * 0.5f;     // 960  — half-height for placement helpers

        // ── Helper: attach screen component and stretch to fill parent ────────

        static T BuildScreen<T>(string name, Transform parent, string screenId)
            where T : UIScreen
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            var bg = go.AddComponent<Image>();
            bg.color = Theme.BgPrimary;

            var screen = go.AddComponent<T>();
            SetScreenId(screen, screenId);
            go.SetActive(false);
            return screen;
        }

        static void SetScreenId(UIScreen s, string id)
        {
            var field = typeof(UIScreen)
                .GetField("_screenId",
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance);
            field?.SetValue(s, id);
        }

        // ══════════════════════════════════════════════════════════════════════
        // 01 — SPLASH SCREEN  (cinematic black-and-gold premium layout)
        //
        // Portrait 1080×1920 layout (Y=0 at centre):
        //  +960  ┌──────────────────────┐
        //        │   [VignetteEdge TL]  │
        //  +680  │  ┌──────────────┐    │  ← Logo panel (shield bg)
        //        │  │  ♛ VKing     │    │
        //  +480  │  │ Rule Every   │    │
        //        │  └──────────────┘    │
        //   +80  │  [King chess piece]  │  ← Centre art
        //  -300  │  [Knight] [Knight]   │
        //        │  [Chessboard floor]  │
        //  -600  │  👑 Loading...       │  ← Loading section
        //  -680  │  ████████████  72%   │
        //  -750  │  v0.1.0              │
        //  -960  └──────────────────────┘
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildSplash(Transform parent)
        {
            var s = BuildScreen<SplashScreen>("SplashScreen", parent, ScreenIds.Splash);
            var t = s.transform;

            // ── 0. Screen fade overlay (black, starts opaque, fades to transparent) ──
            var fadeGO = new GameObject("ScreenFade", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            fadeGO.transform.SetParent(t, false);
            SetStretchRT(fadeGO);
            fadeGO.GetComponent<Image>().color   = Color.black;
            var fadeCG = fadeGO.GetComponent<CanvasGroup>();
            fadeCG.alpha                         = 1f;
            fadeCG.blocksRaycasts                = false;

            // ── 1. Background — dark gradient via two rects ───────────────────
            // Deep black at top
            var bgTop = new GameObject("BgTop", typeof(RectTransform), typeof(Image));
            bgTop.transform.SetParent(t, false);
            var bgTopRt = bgTop.GetComponent<RectTransform>();
            bgTopRt.anchorMin = new Vector2(0, 0.5f); bgTopRt.anchorMax = Vector2.one;
            bgTopRt.offsetMin = bgTopRt.offsetMax = Vector2.zero;
            bgTop.GetComponent<Image>().color = new Color(0.03f, 0.03f, 0.04f, 1f);

            // Slightly warmer bottom half
            var bgBottom = new GameObject("BgBottom", typeof(RectTransform), typeof(Image));
            bgBottom.transform.SetParent(t, false);
            var bgBottomRt = bgBottom.GetComponent<RectTransform>();
            bgBottomRt.anchorMin = Vector2.zero; bgBottomRt.anchorMax = new Vector2(1, 0.5f);
            bgBottomRt.offsetMin = bgBottomRt.offsetMax = Vector2.zero;
            bgBottom.GetComponent<Image>().color = new Color(0.04f, 0.03f, 0.02f, 1f);

            // ── 2. Chessboard floor (bottom strip, faux 3D via squashed rect) ──
            var floor = new GameObject("ChessboardFloor", typeof(RectTransform), typeof(Image));
            floor.transform.SetParent(t, false);
            var floorRt = floor.GetComponent<RectTransform>();
            floorRt.anchorMin        = new Vector2(0, 0); floorRt.anchorMax = new Vector2(1, 0);
            floorRt.pivot            = new Vector2(0.5f, 0);
            floorRt.sizeDelta        = new Vector2(0, 400);
            floorRt.anchoredPosition = Vector2.zero;
            // Checkerboard colour approximation — dark gold tint
            floor.GetComponent<Image>().color = new Color(0.12f, 0.09f, 0.03f, 0.7f);

            // Checkerboard grid lines (simple gold semi-transparent overlay)
            for (int row = 0; row < 4; row++)
            {
                var line = new GameObject($"FloorLine_H{row}", typeof(RectTransform), typeof(Image));
                line.transform.SetParent(floor.transform, false);
                var lrt = line.GetComponent<RectTransform>();
                lrt.anchorMin = new Vector2(0, 0); lrt.anchorMax = new Vector2(1, 0);
                lrt.pivot = new Vector2(0.5f, 0);
                lrt.sizeDelta = new Vector2(0, 1);
                lrt.anchoredPosition = new Vector2(0, row * 90 + 20);
                line.GetComponent<Image>().color = Theme.Alpha(Theme.Gold, 0.12f);
            }
            for (int col = 0; col < 9; col++)
            {
                var line = new GameObject($"FloorLine_V{col}", typeof(RectTransform), typeof(Image));
                line.transform.SetParent(floor.transform, false);
                var lrt = line.GetComponent<RectTransform>();
                lrt.anchorMin = new Vector2(0, 0); lrt.anchorMax = new Vector2(0, 1);
                lrt.pivot = new Vector2(0, 0.5f);
                lrt.sizeDelta = new Vector2(1, 0);
                lrt.anchoredPosition = new Vector2(col * 120, 0);
                line.GetComponent<Image>().color = Theme.Alpha(Theme.Gold, 0.10f);
            }

            // ── 3. Gold ambient glow circle (behind chess pieces) ─────────────
            var glow = new GameObject("AmbientGlow", typeof(RectTransform), typeof(Image));
            glow.transform.SetParent(t, false);
            var glowRt = glow.GetComponent<RectTransform>();
            glowRt.sizeDelta        = new Vector2(900, 900);
            glowRt.anchorMin        = new Vector2(0.5f, 0.5f);
            glowRt.anchorMax        = new Vector2(0.5f, 0.5f);
            glowRt.anchoredPosition = new Vector2(0, -60);
            glow.GetComponent<Image>().color = Theme.Alpha(Theme.Gold, 0.055f);

            // ── 4. Knight pieces (left and right silhouettes) ─────────────────
            MakeChessPiece("KnightLeft",  t, "♞", 160, Theme.Alpha(Theme.TextDisabled, 0.55f), new Vector2(-340, -120));
            MakeChessPiece("KnightRight", t, "♞", 160, Theme.Alpha(Theme.TextDisabled, 0.55f), new Vector2( 340, -120));

            // ── 5. King piece (centre, gold, largest) ─────────────────────────
            MakeChessPiece("KingCentre", t, "♚", 220, Theme.Gold, new Vector2(0, 20));
            // King glow (radial behind king)
            var kingGlow = new GameObject("KingGlow", typeof(RectTransform), typeof(Image));
            kingGlow.transform.SetParent(t, false);
            var kgRt = kingGlow.GetComponent<RectTransform>();
            kgRt.sizeDelta        = new Vector2(500, 500);
            kgRt.anchorMin        = new Vector2(0.5f, 0.5f);
            kgRt.anchorMax        = new Vector2(0.5f, 0.5f);
            kgRt.anchoredPosition = new Vector2(0, 20);
            kingGlow.GetComponent<Image>().color = Theme.Alpha(Theme.Gold, 0f); // faded in by animator

            // ── 6. Floating gold particles (8 small dots) ─────────────────────
            var particles = new RectTransform[8];
            for (int i = 0; i < particles.Length; i++)
            {
                var p = new GameObject($"Particle_{i}", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                p.transform.SetParent(t, false);
                float size = UnityEngine.Random.Range(4f, 10f);
                var prt = p.GetComponent<RectTransform>();
                prt.sizeDelta        = new Vector2(size, size);
                prt.anchorMin        = new Vector2(0.5f, 0.5f);
                prt.anchorMax        = new Vector2(0.5f, 0.5f);
                prt.anchoredPosition = new Vector2(UnityEngine.Random.Range(-420f, 420f),
                                                   UnityEngine.Random.Range(-500f, 300f));
                p.GetComponent<Image>().color = Theme.Alpha(Theme.Gold, 0.5f);
                p.GetComponent<CanvasGroup>().alpha = 0.6f;
                particles[i] = prt;
            }

            // ── 7. Gold edge curves / vignette (decorative corner arcs) ───────
            MakeEdgeCurve("CurveTopLeft",     t, new Vector2(-540, 0),  new Vector2(300, 900), 0f);
            MakeEdgeCurve("CurveBottomRight", t, new Vector2( 540, 0),  new Vector2(300, 900), 0f);

            // ── 8. Logo panel (shield-shaped background + branding) ───────────
            // Shield bg
            var shieldBg = new GameObject("ShieldBg", typeof(RectTransform), typeof(Image));
            shieldBg.transform.SetParent(t, false);
            var sbRt = shieldBg.GetComponent<RectTransform>();
            sbRt.sizeDelta        = new Vector2(760, 420);
            sbRt.anchorMin        = new Vector2(0.5f, 0.5f);
            sbRt.anchorMax        = new Vector2(0.5f, 0.5f);
            sbRt.anchoredPosition = new Vector2(0, 630);
            shieldBg.GetComponent<Image>().color = new Color(0.06f, 0.05f, 0.02f, 0.88f);

            // Shield gold border
            var shieldBorder = new GameObject("ShieldBorder", typeof(RectTransform), typeof(Image));
            shieldBorder.transform.SetParent(shieldBg.transform, false);
            var sbBrtRt = shieldBorder.GetComponent<RectTransform>();
            sbBrtRt.anchorMin = Vector2.zero; sbBrtRt.anchorMax = Vector2.one;
            sbBrtRt.offsetMin = new Vector2(-3, -3); sbBrtRt.offsetMax = new Vector2(3, 3);
            shieldBorder.GetComponent<Image>().color = Theme.Alpha(Theme.Gold, 0.6f);

            // Crown icon above logo text
            var crownLogo = new GameObject("CrownAboveLogo", typeof(RectTransform));
            crownLogo.transform.SetParent(shieldBg.transform, false);
            var clTmp = crownLogo.AddComponent<TMPro.TextMeshProUGUI>();
            clTmp.text      = "♔";
            clTmp.fontSize  = 48;
            clTmp.color     = Theme.Gold;
            clTmp.alignment = TMPro.TextAlignmentOptions.Center;
            var clRt = crownLogo.GetComponent<RectTransform>();
            clRt.sizeDelta        = new Vector2(760, 60);
            clRt.anchorMin        = new Vector2(0.5f, 0.5f);
            clRt.anchorMax        = new Vector2(0.5f, 0.5f);
            clRt.anchoredPosition = new Vector2(0, 160);

            // Try to load real logo sprite
            const string logoPath = "Assets/VKing/Art/Branding/VKing_SplashLogo.png";
            var logoSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(logoPath);

            var logoGO = new GameObject("LogoImage", typeof(RectTransform), typeof(Image));
            logoGO.transform.SetParent(shieldBg.transform, false);
            var logoRt = logoGO.GetComponent<RectTransform>();
            logoRt.sizeDelta        = new Vector2(600, 180);
            logoRt.anchorMin        = new Vector2(0.5f, 0.5f);
            logoRt.anchorMax        = new Vector2(0.5f, 0.5f);
            logoRt.anchoredPosition = new Vector2(0, 30);
            var logoImg = logoGO.GetComponent<Image>();
            if (logoSprite != null)
            {
                logoImg.sprite         = logoSprite;
                logoImg.preserveAspect = true;
                logoImg.color          = Color.white;
            }
            else
            {
                // Fallback: styled text logo
                logoImg.color = Color.clear;
                var logoTextGO = new GameObject("LogoText", typeof(RectTransform));
                logoTextGO.transform.SetParent(shieldBg.transform, false);
                var ltTmp = logoTextGO.AddComponent<TMPro.TextMeshProUGUI>();
                ltTmp.text      = "VKing";
                ltTmp.fontSize  = 88;
                ltTmp.color     = Color.white;
                ltTmp.fontStyle = TMPro.FontStyles.Bold;
                ltTmp.alignment = TMPro.TextAlignmentOptions.Center;
                var ltRt = logoTextGO.GetComponent<RectTransform>();
                ltRt.sizeDelta        = new Vector2(680, 120);
                ltRt.anchorMin        = new Vector2(0.5f, 0.5f);
                ltRt.anchorMax        = new Vector2(0.5f, 0.5f);
                ltRt.anchoredPosition = new Vector2(0, 30);
            }

            // Tagline — "— Rule Every Move —"
            var taglineGO = new GameObject("Tagline", typeof(RectTransform));
            taglineGO.transform.SetParent(shieldBg.transform, false);
            var tlTmp = taglineGO.AddComponent<TMPro.TextMeshProUGUI>();
            tlTmp.text      = "— Rule Every Move —";
            tlTmp.fontSize  = 22;
            tlTmp.color     = Theme.TextSecondary;
            tlTmp.alignment = TMPro.TextAlignmentOptions.Center;
            var tlRt = taglineGO.GetComponent<RectTransform>();
            tlRt.sizeDelta        = new Vector2(680, 50);
            tlRt.anchorMin        = new Vector2(0.5f, 0.5f);
            tlRt.anchorMax        = new Vector2(0.5f, 0.5f);
            tlRt.anchoredPosition = new Vector2(0, -100);

            // Laurel decoration lines either side of tagline
            MakeDividerLine("LaurelLeft",  taglineGO.transform, new Vector2(-180, 0), new Vector2(100, 1));
            MakeDividerLine("LaurelRight", taglineGO.transform, new Vector2( 180, 0), new Vector2(100, 1));

            // ── 9. CanvasGroup wrappers for animator ──────────────────────────
            var logoCG = shieldBg.AddComponent<CanvasGroup>();  logoCG.alpha = 0f;
            var tagCG  = new GameObject("TaglineCG", typeof(RectTransform), typeof(CanvasGroup));
            tagCG.transform.SetParent(t, false);  // separate CG so it fades independently

            // ── 10. Loading section ───────────────────────────────────────────
            var loadingRoot = new GameObject("LoadingSection", typeof(RectTransform), typeof(CanvasGroup));
            loadingRoot.transform.SetParent(t, false);
            var lrRt = loadingRoot.GetComponent<RectTransform>();
            lrRt.sizeDelta        = new Vector2(900, 200);
            lrRt.anchorMin        = new Vector2(0.5f, 0.5f);
            lrRt.anchorMax        = new Vector2(0.5f, 0.5f);
            lrRt.anchoredPosition = new Vector2(0, -660);
            var loadCG = loadingRoot.GetComponent<CanvasGroup>();
            loadCG.alpha = 0f;

            // Crown icon above bar
            var crownBar = new GameObject("CrownIcon", typeof(RectTransform));
            crownBar.transform.SetParent(loadingRoot.transform, false);
            var cbTmp = crownBar.AddComponent<TMPro.TextMeshProUGUI>();
            cbTmp.text      = "♔";
            cbTmp.fontSize  = 32;
            cbTmp.color     = Theme.Gold;
            cbTmp.alignment = TMPro.TextAlignmentOptions.Center;
            var cbRt = crownBar.GetComponent<RectTransform>();
            cbRt.sizeDelta        = new Vector2(200, 44);
            cbRt.anchorMin        = new Vector2(0.5f, 0.5f);
            cbRt.anchorMax        = new Vector2(0.5f, 0.5f);
            cbRt.anchoredPosition = new Vector2(-200, 80);

            // "Loading..." label
            var loadLabel = new GameObject("LoadingLabel", typeof(RectTransform));
            loadLabel.transform.SetParent(loadingRoot.transform, false);
            var llTmp = loadLabel.AddComponent<TMPro.TextMeshProUGUI>();
            llTmp.text      = "Loading...";
            llTmp.fontSize  = Theme.FontBody;
            llTmp.color     = Theme.TextSecondary;
            llTmp.alignment = TMPro.TextAlignmentOptions.Center;
            var llRt = loadLabel.GetComponent<RectTransform>();
            llRt.sizeDelta        = new Vector2(900, 44);
            llRt.anchorMin        = new Vector2(0.5f, 0.5f);
            llRt.anchorMax        = new Vector2(0.5f, 0.5f);
            llRt.anchoredPosition = new Vector2(0, 80);

            // Bar background track
            var barBg = new GameObject("LoadingBarBg", typeof(RectTransform), typeof(Image));
            barBg.transform.SetParent(loadingRoot.transform, false);
            var barRt = barBg.GetComponent<RectTransform>();
            barRt.sizeDelta        = new Vector2(880, 14);
            barRt.anchorMin        = new Vector2(0.5f, 0.5f);
            barRt.anchorMax        = new Vector2(0.5f, 0.5f);
            barRt.anchoredPosition = new Vector2(0, 20);
            barBg.GetComponent<Image>().color = new Color(0.12f, 0.11f, 0.09f, 1f);

            // Fill rect
            var fillGO = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGO.transform.SetParent(barBg.transform, false);
            var fillRt = fillGO.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = new Vector2(0f, 1f);
            fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;
            var fillImg = fillGO.GetComponent<Image>();
            fillImg.color = Theme.Gold;

            // Slider
            var slider = barBg.AddComponent<Slider>();
            slider.direction    = Slider.Direction.LeftToRight;
            slider.minValue     = 0f;
            slider.maxValue     = 1f;
            slider.value        = 0f;
            slider.interactable = false;
            slider.fillRect     = fillRt;

            SetField(s, "_loadingBar", slider);

            // Percentage row: left = "0%" label, right = percentage number
            var pctGO = new GameObject("PercentText", typeof(RectTransform));
            pctGO.transform.SetParent(loadingRoot.transform, false);
            var pctTmp = pctGO.AddComponent<TMPro.TextMeshProUGUI>();
            pctTmp.text               = "0%";
            pctTmp.fontSize           = Theme.FontSm;
            pctTmp.color              = Theme.Gold;
            pctTmp.alignment          = TMPro.TextAlignmentOptions.Right;
            pctTmp.enableWordWrapping = false;
            var pctRt = pctGO.GetComponent<RectTransform>();
            pctRt.sizeDelta        = new Vector2(880, 36);
            pctRt.anchorMin        = new Vector2(0.5f, 0.5f);
            pctRt.anchorMax        = new Vector2(0.5f, 0.5f);
            pctRt.anchoredPosition = new Vector2(0, -20);

            SetField(s, "_percentText", pctTmp);
            SetField(s, "_loadingLabel", llTmp);

            // ── 11. Version text ──────────────────────────────────────────────
            var verGO = new GameObject("Version", typeof(RectTransform));
            verGO.transform.SetParent(loadingRoot.transform, false);
            var verTmp = verGO.AddComponent<TMPro.TextMeshProUGUI>();
            verTmp.text      = "v0.1.0";
            verTmp.fontSize  = Theme.FontXs;
            verTmp.color     = Theme.TextDisabled;
            verTmp.alignment = TMPro.TextAlignmentOptions.Center;
            var verRt = verGO.GetComponent<RectTransform>();
            verRt.sizeDelta        = new Vector2(880, 32);
            verRt.anchorMin        = new Vector2(0.5f, 0.5f);
            verRt.anchorMax        = new Vector2(0.5f, 0.5f);
            verRt.anchoredPosition = new Vector2(0, -60);

            // ── 12. Attach SplashScreenAnimator and wire all refs ─────────────
            var anim = s.gameObject.AddComponent<SplashScreenAnimator>();

            SetField(anim, "_logoGroup",      logoCG);
            SetField(anim, "_logoTransform",  shieldBg.GetComponent<RectTransform>());
            SetField(anim, "_logoGlow",       kingGlow.GetComponent<Image>());
            SetField(anim, "_taglineGroup",   logoCG);      // tagline is inside shield, same CG
            SetField(anim, "_loadingGroup",   loadCG);
            SetField(anim, "_barFillImage",   fillImg);
            SetField(anim, "_particles",      particles);
            SetField(anim, "_screenFade",     fadeCG);

            SetField(s, "_animator", anim);

            Debug.Log("[UIBuilder] Built: SplashScreen (cinematic premium)");
        }

        // ── Splash helpers ────────────────────────────────────────────────────

        static void MakeChessPiece(string name, Transform parent, string glyph,
            float fontSize, Color color, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TMPro.TextMeshProUGUI>();
            tmp.text      = glyph;
            tmp.fontSize  = fontSize;
            tmp.color     = color;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta        = new Vector2(fontSize * 1.4f, fontSize * 1.6f);
            rt.anchorMin        = new Vector2(0.5f, 0.5f);
            rt.anchorMax        = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
        }

        static void MakeEdgeCurve(string name, Transform parent, Vector2 pos, Vector2 size, float rotation)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta        = size;
            rt.anchorMin        = new Vector2(0.5f, 0.5f);
            rt.anchorMax        = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.localRotation    = Quaternion.Euler(0, 0, rotation);
            go.GetComponent<Image>().color = Theme.Alpha(Theme.Gold, 0.18f);
        }

        static void MakeDividerLine(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta        = size;
            rt.anchorMin        = new Vector2(0.5f, 0.5f);
            rt.anchorMax        = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            go.GetComponent<Image>().color = Theme.Alpha(Theme.Gold, 0.4f);
        }

        static void SetStretchRT(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        // ══════════════════════════════════════════════════════════════════════
        // 02-04 — ONBOARDING SCREENS
        // ══════════════════════════════════════════════════════════════════════
        static void BuildOnboardingSlide(Transform parent, string screenId,
            string title, string body, string icon, bool isFinal)
        {
            var s = BuildScreen<OnboardingScreen>(screenId, parent, screenId);
            var t = s.transform;

            var ico = UIComponents.CenteredText("Icon", t, icon, 96, Theme.Gold);
            ico.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 320);

            var ttl = UIComponents.CenteredText("Title", t, title, Theme.FontTitle, Theme.TextPrimary, bold: true);
            ttl.GetComponent<RectTransform>().sizeDelta = new Vector2(880, 80);
            ttl.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 180);

            var bdy = UIComponents.CenteredText("Body", t, body, Theme.FontBody, Theme.TextSecondary);
            bdy.GetComponent<RectTransform>().sizeDelta = new Vector2(880, 120);
            bdy.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 60);

            // Progress dots
            var dots = new GameObject("Dots", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            dots.transform.SetParent(t, false);
            var drt = dots.GetComponent<RectTransform>();
            drt.anchoredPosition = new Vector2(0, -100);
            drt.sizeDelta = new Vector2(80, 14);
            dots.GetComponent<HorizontalLayoutGroup>().spacing = 10;
            dots.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            for (int d = 0; d < 3; d++)
                UIComponents.Rect($"Dot{d}", dots.transform, 12, 12,
                    d == System.Array.IndexOf(
                        new[]{ ScreenIds.Onboarding1, ScreenIds.Onboarding2, ScreenIds.Onboarding3 }, screenId)
                    ? Theme.Gold : Theme.Alpha(Theme.Gold, 0.3f));

            var nextBtn = UIComponents.PrimaryButton(
                isFinal ? "GetStartedBtn" : "NextBtn", t,
                isFinal ? "Get Started →" : "Next →", 600, 60);
            nextBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -260);

            if (!isFinal)
            {
                var skipBtn = UIComponents.SecondaryButton("SkipBtn", t, "Skip", 200, 48);
                skipBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -360);
            }

            Debug.Log($"[UIBuilder] Built: {screenId}");
        }

        public static void BuildOnboarding(Transform parent)
        {
            BuildOnboardingSlide(parent, ScreenIds.Onboarding1,
                "Play Chess Your Way",
                "Offline, Online, or with Friends anytime.", "♟", false);
            BuildOnboardingSlide(parent, ScreenIds.Onboarding2,
                "Compete & Rank Up",
                "Climb the leaderboards and prove your skills.", "🏆", false);
            BuildOnboardingSlide(parent, ScreenIds.Onboarding3,
                "Earn Rewards",
                "Complete daily challenges and earn exclusive items.", "🎁", true);
        }

        // ══════════════════════════════════════════════════════════════════════
        // 05 — HOME DASHBOARD
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildHome(Transform parent)
        {
            var s = BuildScreen<HomeScreen>("HomeScreen", parent, ScreenIds.Home);
            var t = s.transform;

            // Top bar — anchored to top
            var topBar = UIComponents.StretchRect("TopBar", t, Theme.BgElevated, 0, 0, 0, 0);
            var tbrt = topBar.GetComponent<RectTransform>();
            tbrt.anchorMin = new Vector2(0, 1); tbrt.anchorMax = new Vector2(1, 1);
            tbrt.pivot = new Vector2(0.5f, 1);
            tbrt.sizeDelta = new Vector2(0, 90);
            tbrt.offsetMin = new Vector2(0, tbrt.offsetMin.y);
            tbrt.offsetMax = new Vector2(0, tbrt.offsetMax.y);
            UIComponents.Text("AppTitle", topBar.transform, "♛ VKing", Theme.FontH2, Theme.Gold,
                TextAlignmentOptions.Left, 400, 90, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(80, 0);
            UIComponents.CoinBadge(topBar.transform, "🪙 1,250")
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(-100, 0);

            // Daily reward banner
            var banner = UIComponents.Rect("DailyRewardBanner", t, 960, 80, Theme.Alpha(Theme.Gold, 0.12f));
            banner.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 700);
            UIComponents.CenteredText("BannerText", banner.transform,
                "🎁  Daily reward available! Tap to claim.", Theme.FontSm, Theme.Gold);
            banner.AddComponent<Button>();

            // Main play button
            var playBtn = UIComponents.PrimaryButton("PlayChessBtn", t, "▶  Play Chess", 800, 80);
            playBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 540);

            // Mode cards — stacked vertically for portrait
            string[] modes = { "⚡ Offline", "🌐 Online", "📅 Scheduled" };
            for (int i = 0; i < modes.Length; i++)
            {
                var c = UIComponents.Card($"Card_{modes[i]}", t, 900, 120);
                c.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 340 - i * 150);
                UIComponents.CenteredText("ModeLabel", c.transform, modes[i], Theme.FontBody, Theme.TextPrimary);
                c.AddComponent<Button>();
            }

            // Bottom nav
            UIComponents.BottomNavBar(t,
                new[]{ "🏠", "👥", "🎁", "🛒", "👤" },
                new[]{ ScreenIds.Home, ScreenIds.Friends, ScreenIds.DailyRewards,
                       ScreenIds.BoardShop, ScreenIds.Profile });

            Debug.Log("[UIBuilder] Built: HomeScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 06 — PLAY MODES
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildPlayModes(Transform parent)
        {
            var s = BuildScreen<PlayModesScreen>("PlayModesScreen", parent, ScreenIds.PlayModes);
            var t = s.transform;
            UIComponents.Header("Play Chess", t);

            string[] labels = { "⚡ Quick Match", "🤖 vs AI", "🏠 Create Room", "🔑 Join Room", "📅 Scheduled" };
            for (int i = 0; i < labels.Length; i++)
            {
                var btn = UIComponents.PrimaryButton($"ModeBtn{i}", t, labels[i], 800, 72);
                btn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 400 - i * 110);
            }
            Debug.Log("[UIBuilder] Built: PlayModesScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 07 — DIFFICULTY
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildDifficulty(Transform parent)
        {
            var s = BuildScreen<DifficultyScreen>("DifficultyScreen", parent, ScreenIds.Difficulty);
            var t = s.transform;
            UIComponents.Header("Choose Difficulty", t);

            var diff = new[]{
                ("🟢 Easy","Beginner"), ("🟡 Medium","Casual"),
                ("🟠 Advanced","Advanced"), ("🔴 Hard","Expert"), ("⚫ Master","Master")
            };
            for (int i = 0; i < diff.Length; i++)
            {
                var c = UIComponents.Card($"Diff_{diff[i].Item2}", t, 900, 90);
                c.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 400 - i * 120);
                UIComponents.Text("DiffLabel", c.transform,
                    $"{diff[i].Item1}  {diff[i].Item2}",
                    Theme.FontBody, Theme.TextPrimary, TextAlignmentOptions.Left, 700, 90);
                c.AddComponent<Button>();
            }

            var startBtn = UIComponents.PrimaryButton("StartBtn", t, "▶  Start Game", 800, 68);
            startBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -380);
            Debug.Log("[UIBuilder] Built: DifficultyScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 08 — MATCHMAKING
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildMatchmaking(Transform parent)
        {
            var s = BuildScreen<MatchmakingScreen>("MatchmakingScreen", parent, ScreenIds.Matchmaking);
            var t = s.transform;
            UIComponents.Header("Finding Opponent", t);
            UIComponents.LoadingSpinner("Searching for a suitable player...", t);
            UIComponents.SecondaryButton("CancelBtn", t, "Cancel", 400, 60)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -400);
            Debug.Log("[UIBuilder] Built: MatchmakingScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 09 — GAME RESULT
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildGameResult(Transform parent)
        {
            var s = BuildScreen<GameResultScreen>("GameResultScreen", parent, ScreenIds.GameResult);
            var t = s.transform;

            var ico = UIComponents.CenteredText("ResultIcon", t, "🏆", 100, Theme.Gold);
            ico.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 500);

            var heading = UIComponents.CenteredText("ResultHeading", t, "You Won!", Theme.FontTitle, Theme.Gold, bold: true);
            heading.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 360);

            var sub = UIComponents.CenteredText("ResultSub", t, "Checkmate in 24 moves", Theme.FontBody, Theme.TextSecondary);
            sub.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 280);

            var coinCard = UIComponents.Card("CoinCard", t, 800, 100);
            coinCard.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 120);
            UIComponents.CenteredText("CoinText", coinCard.transform,
                "🪙 +10 Coins Earned", Theme.FontBody, Theme.Gold);

            var adCard = UIComponents.Card("AdCard", t, 800, 100);
            adCard.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -20);
            UIComponents.CenteredText("AdText", adCard.transform,
                "▶  Watch Ad  →  +40 🪙  (Optional)", Theme.FontSm, Theme.TextSecondary);
            adCard.AddComponent<Button>();

            UIComponents.PrimaryButton("RematchBtn", t, "🔁 Rematch", 380, 64)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -200);
            UIComponents.SecondaryButton("HomeBtn", t, "🏠 Menu", 380, 64)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -300);
            Debug.Log("[UIBuilder] Built: GameResultScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 10 — PAUSE MENU
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildPauseMenu(Transform parent)
        {
            var s = BuildScreen<PauseMenuScreen>("PauseMenuScreen", parent, ScreenIds.PauseMenu);
            var t = s.transform;

            var card = UIComponents.Card("PauseCard", t, 900, 680);
            var ttl = UIComponents.CenteredText("Title", card.transform,
                "Game Paused", Theme.FontH2, Theme.TextPrimary, bold: true);
            ttl.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 260);

            var btns = new[]{
                ("▶  Resume","Resume"), ("↺  Restart","Restart"),
                ("⚙  Game Settings","Settings"), ("↩  Replay","Replay"),
                ("🏳  Surrender","Surrender"), ("🏠  Exit to Home","Exit")
            };
            for (int i = 0; i < btns.Length; i++)
            {
                var b = UIComponents.SecondaryButton($"Btn_{btns[i].Item2}", card.transform, btns[i].Item1, 760, 60);
                b.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 160 - i * 80);
            }
            Debug.Log("[UIBuilder] Built: PauseMenuScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 11 — REPLAY
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildReplay(Transform parent)
        {
            var s = BuildScreen<ReplayScreen>("ReplayScreen", parent, ScreenIds.Replay);
            var t = s.transform;
            UIComponents.Header("Game Replay", t);

            // Square board placeholder — fits portrait width
            var boardPlaceholder = UIComponents.Rect("BoardPlaceholder", t, 960, 960, Theme.BgCard);
            boardPlaceholder.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 180);
            UIComponents.CenteredText("BoardLabel", boardPlaceholder.transform,
                "♛ Chess Board\n(Gameplay View)", Theme.FontBody, Theme.TextDisabled);

            var moveCounter = UIComponents.CenteredText("MoveCounter", t, "Move 1 / 24", Theme.FontSm, Theme.TextSecondary);
            moveCounter.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -340);

            var ctrlRow = new GameObject("Controls", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            ctrlRow.transform.SetParent(t, false);
            ctrlRow.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -440);
            ctrlRow.GetComponent<RectTransform>().sizeDelta = new Vector2(800, 68);
            ctrlRow.GetComponent<HorizontalLayoutGroup>().spacing = 20;
            ctrlRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;

            foreach (var lbl in new[]{ "|◀", "◀", "▶", "▶|" })
                UIComponents.SecondaryButton($"Ctrl_{lbl}", ctrlRow.transform, lbl, 160, 60);

            Debug.Log("[UIBuilder] Built: ReplayScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 12 — GAME HISTORY
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildGameHistory(Transform parent)
        {
            var s = BuildScreen<GameHistoryScreen>("GameHistoryScreen", parent, ScreenIds.GameHistory);
            var t = s.transform;
            UIComponents.Header("Game History", t);

            var (_, content) = UIComponents.ScrollList("HistoryList", t, 0, 0, 90, 0);
            for (int i = 0; i < 5; i++)
            {
                var row = UIComponents.Card($"HistoryRow{i}", content, W - 32, 100);
                UIComponents.Text($"RowText{i}", row.transform,
                    $"Win vs Opponent  |  24 moves  |  2h ago",
                    Theme.FontSm, i == 0 ? Theme.Success : Theme.Error,
                    TextAlignmentOptions.Left, 700, 100);
                UIComponents.SecondaryButton($"ReplayBtn{i}", row.transform, "Replay", 160, 48)
                    .GetComponent<RectTransform>().anchorMin = new Vector2(1, 0.5f);
            }
            Debug.Log("[UIBuilder] Built: GameHistoryScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 13 — PLAYER PROFILE
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildProfile(Transform parent)
        {
            var s = BuildScreen<PlayerProfileScreen>("PlayerProfileScreen", parent, ScreenIds.Profile);
            var t = s.transform;
            UIComponents.Header("My Profile", t);

            var card = UIComponents.Card("ProfileCard", t, 900, 260);
            card.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 540);
            UIComponents.Rect("AvatarCircle", card.transform, 110, 110, Theme.Gold);
            UIComponents.CenteredText("Username", card.transform, "Player", Theme.FontH2, Theme.TextPrimary, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -40);
            UIComponents.CenteredText("Level", card.transform, "Level 1  •  Rating: 1200", Theme.FontSm, Theme.TextSecondary)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -90);

            // Stat cards — 3 across
            var stats = new[]{ ("Wins","0"), ("Losses","0"), ("Draws","0") };
            for (int i = 0; i < stats.Length; i++)
            {
                var sc = UIComponents.Card($"Stat{i}", t, 290, 120);
                sc.GetComponent<RectTransform>().anchoredPosition =
                    new Vector2(-290 + i * 290, 220);
                UIComponents.CenteredText($"StatVal{i}", sc.transform, stats[i].Item2, 36, Theme.Gold, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 20);
                UIComponents.CenteredText($"StatLbl{i}", sc.transform, stats[i].Item1, Theme.FontXs, Theme.TextSecondary)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -20);
            }

            UIComponents.PrimaryButton("EditBtn", t, "Edit Profile", 420, 60)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 60);
            UIComponents.SecondaryButton("AchievementsBtn", t, "Achievements", 420, 60)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -40);
            Debug.Log("[UIBuilder] Built: PlayerProfileScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 14 — FRIENDS
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildFriends(Transform parent)
        {
            var s = BuildScreen<FriendsScreen>("FriendsScreen", parent, ScreenIds.Friends);
            var t = s.transform;
            UIComponents.Header("Friends & Invite", t);

            UIComponents.InputField("SearchField", t, "Search by username...", 900, 60)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 680);
            UIComponents.PrimaryButton("AddFriendBtn", t, "Add Friend", 400, 60)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 580);
            UIComponents.TabBar("FriendsTabs", t, new[]{ "My Friends (12)", "Requests (2)" }, 900, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 490);
            UIComponents.EmptyState("No friends yet. Search above to add someone.", t);
            Debug.Log("[UIBuilder] Built: FriendsScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 15 — LEADERBOARD
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildLeaderboard(Transform parent)
        {
            var s = BuildScreen<LeaderboardScreen>("LeaderboardScreen", parent, ScreenIds.Leaderboard);
            var t = s.transform;
            UIComponents.Header("Leaderboard", t);
            UIComponents.TabBar("LeaderboardTabs", t, new[]{ "Global", "Regional" }, 700, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 740);

            var (_, content) = UIComponents.ScrollList("PlayerList", t, 0, 0, 170, 0);
            for (int i = 0; i < 8; i++)
            {
                var row = UIComponents.Card($"PlayerRow{i}", content, W - 32, 90);
                UIComponents.Text($"Rank{i}", row.transform,
                    $"#{i+1}  Rahul M.  •  {1980 - i * 30} ELO", Theme.FontSm,
                    i == 0 ? Theme.Gold : Theme.TextPrimary, TextAlignmentOptions.Left, 900, 90);
            }
            Debug.Log("[UIBuilder] Built: LeaderboardScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 16 — DAILY REWARDS
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildDailyRewards(Transform parent)
        {
            var s = BuildScreen<DailyRewardsScreen>("DailyRewardsScreen", parent, ScreenIds.DailyRewards);
            var t = s.transform;
            UIComponents.Header("Daily Rewards", t);

            var streak = UIComponents.CenteredText("StreakTitle", t, "Day 3 Streak 🔥🔥🔥", Theme.FontH2, Theme.Gold, bold: true);
            streak.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 680);

            var freeCard = UIComponents.Card("FreeCard", t, 900, 140);
            freeCard.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 460);
            UIComponents.CenteredText("FreeTitle", freeCard.transform, "🪙 Free: +25 Coins", Theme.FontBody, Theme.Success, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 30);
            UIComponents.PrimaryButton("ClaimFreeBtn", freeCard.transform, "Claim Now", 500, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -30);

            var adCard = UIComponents.Card("AdCard", t, 900, 140);
            adCard.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 280);
            UIComponents.CenteredText("AdTitle", adCard.transform, "▶  Watch Ad: +100 Coins", Theme.FontBody, Theme.Gold, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 30);
            UIComponents.SecondaryButton("WatchAdBtn", adCard.transform, "Watch Ad", 500, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -30);

            // 7-day streak dots
            var dotsRow = new GameObject("StreakDots", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            dotsRow.transform.SetParent(t, false);
            dotsRow.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 80);
            dotsRow.GetComponent<RectTransform>().sizeDelta = new Vector2(700, 60);
            dotsRow.GetComponent<HorizontalLayoutGroup>().spacing = 12;
            dotsRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            for (int d = 0; d < 7; d++)
                UIComponents.Rect($"Dot{d}", dotsRow.transform, 60, 60,
                    d < 3 ? Theme.Gold : Theme.Alpha(Theme.Gold, 0.25f));

            Debug.Log("[UIBuilder] Built: DailyRewardsScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 17 — COINS & REWARDS
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildCoinsRewards(Transform parent)
        {
            var s = BuildScreen<CoinsRewardsScreen>("CoinsRewardsScreen", parent, ScreenIds.CoinsRewards);
            var t = s.transform;
            UIComponents.Header("Coins & Rewards", t);

            var balCard = UIComponents.Card("BalanceCard", t, 700, 140);
            balCard.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 650);
            UIComponents.CenteredText("Balance", balCard.transform, "🪙 12,540", 52, Theme.Gold, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 25);
            UIComponents.CenteredText("BalSub", balCard.transform, "Your Coins", Theme.FontSm, Theme.TextSecondary)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -30);

            var actions = new[]{
                ("Watch Ad: +50 🪙", true),
                ("Daily Reward", false),
                ("Invite Friends: +1000 🪙", false)
            };
            for (int i = 0; i < actions.Length; i++)
            {
                var c = UIComponents.Card($"Action{i}", t, 900, 90);
                c.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 400 - i * 120);
                UIComponents.CenteredText($"AText{i}", c.transform, actions[i].Item1, Theme.FontBody,
                    actions[i].Item2 ? Theme.Gold : Theme.TextPrimary);
                c.AddComponent<Button>();
            }
            Debug.Log("[UIBuilder] Built: CoinsRewardsScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 18 — BOARD SHOP
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildBoardShop(Transform parent)
        {
            var s = BuildScreen<BoardShopScreen>("BoardShopScreen", parent, ScreenIds.BoardShop);
            var t = s.transform;
            UIComponents.Header("Board & Theme Shop", t);
            UIComponents.TabBar("ShopTabs", t, new[]{ "Boards", "Pieces" }, 700, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 730);
            UIComponents.CoinBadge(t, "🪙 1,250")
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(360, 800);

            // 2-column grid for portrait
            var themes = new[]{
                ("Classic Wood","Owned","#4CAF78"), ("Royal Gold","▶ Ad Trial","#E5B85C"),
                ("Crystal Ice","▶ Ad Trial","#4A90D9"), ("Dark Fantasy","▶ Ad Trial","#A855F7")
            };
            for (int i = 0; i < themes.Length; i++)
            {
                int row = i / 2, col = i % 2;
                var c = UIComponents.Card($"Theme_{themes[i].Item1}", t, 460, 220);
                c.GetComponent<RectTransform>().anchoredPosition =
                    new Vector2(-250 + col * 500, 440 - row * 260);
                UIComponents.CenteredText($"ThemeName{i}", c.transform, themes[i].Item1,
                    Theme.FontSm, Theme.TextPrimary, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 30);
                UIComponents.CenteredText($"ThemeStatus{i}", c.transform, themes[i].Item2,
                    Theme.FontXs, Theme.Hex(themes[i].Item3))
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -30);
                c.AddComponent<Button>();
            }
            Debug.Log("[UIBuilder] Built: BoardShopScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 19 — PIECE THEME
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildPieceTheme(Transform parent)
        {
            var s = BuildScreen<PieceThemeScreen>("PieceThemeScreen", parent, ScreenIds.PieceTheme);
            var t = s.transform;
            UIComponents.Header("Piece Themes", t);
            UIComponents.TabBar("PieceTabs", t, new[]{ "Boards", "Pieces" }, 700, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 730);

            var pieces = new[]{ "Classic", "Marble", "Royal", "Steel" };
            for (int i = 0; i < pieces.Length; i++)
            {
                int row = i / 2, col = i % 2;
                var c = UIComponents.Card($"Piece_{pieces[i]}", t, 460, 220);
                c.GetComponent<RectTransform>().anchoredPosition =
                    new Vector2(-250 + col * 500, 440 - row * 260);
                UIComponents.CenteredText($"PieceIcon{i}", c.transform, "♛", 48, Theme.Gold)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 30);
                UIComponents.CenteredText($"PieceName{i}", c.transform, pieces[i],
                    Theme.FontSm, Theme.TextPrimary, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -30);
                c.AddComponent<Button>();
            }
            Debug.Log("[UIBuilder] Built: PieceThemeScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 20 — SETTINGS
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildSettings(Transform parent)
        {
            var s = BuildScreen<SettingsScreen>("SettingsScreen", parent, ScreenIds.Settings);
            var t = s.transform;
            UIComponents.Header("Settings", t);

            var (_, content) = UIComponents.ScrollList("SettingsList", t, 0, 0, 90, 0);
            UIComponents.SettingsRow("Sound & Music",     content, withToggle: true);
            UIComponents.SettingsRow("Vibration",         content, withToggle: true);
            UIComponents.SettingsRow("Graphics Quality",  content, withChevron: true);
            UIComponents.SettingsRow("Controls & Touch",  content, withChevron: true);
            UIComponents.SettingsRow("Language",          content, withChevron: true);
            UIComponents.SettingsRow("Notifications",     content, withToggle: true);
            UIComponents.Divider(content);
            UIComponents.SettingsRow("Privacy Policy",    content);
            UIComponents.SettingsRow("Help & Support",    content);
            UIComponents.SettingsRow("Delete Account",    content);

            UIComponents.PrimaryButton("SaveBtn", t, "Save Settings", 600, 60)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -840);
            Debug.Log("[UIBuilder] Built: SettingsScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 21 — ACHIEVEMENTS
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildAchievements(Transform parent)
        {
            var s = BuildScreen<AchievementsScreen>("AchievementsScreen", parent, ScreenIds.Achievements);
            var t = s.transform;
            UIComponents.Header("Achievements", t);

            var count = UIComponents.CenteredText("UnlockedCount", t, "0 / 36 Unlocked",
                Theme.FontBody, Theme.TextSecondary);
            count.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 740);

            var (_, content) = UIComponents.ScrollList("AchievementsList", t, 0, 0, 170, 0);
            string[] names = { "First Win", "Win Streak", "Online Champion", "Rank Up",
                                "Scholar's Hunter", "Endgame Expert" };
            for (int i = 0; i < names.Length; i++)
            {
                var row = UIComponents.Card($"Ach{i}", content, W - 32, 110);
                UIComponents.Text($"AchLabel{i}", row.transform,
                    $"🏆  {names[i]}  —  Win your first match",
                    Theme.FontSm, Theme.TextPrimary, TextAlignmentOptions.Left, 900, 110);
            }
            Debug.Log("[UIBuilder] Built: AchievementsScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 22 — SCHEDULED PLAY
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildScheduledPlay(Transform parent)
        {
            var s = BuildScreen<ScheduledPlayScreen>("ScheduledPlayScreen", parent, ScreenIds.ScheduledPlay);
            var t = s.transform;
            UIComponents.Header("Schedule a Match", t);

            // Date card
            var dateCard = UIComponents.Card("DateCard", t, 900, 110);
            dateCard.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 540);
            UIComponents.CenteredText("DateLabel", dateCard.transform,
                "📅  Friday, Dec 26", Theme.FontH2, Theme.TextPrimary, bold: true);

            // Time card
            var timeCard = UIComponents.Card("TimeCard", t, 900, 110);
            timeCard.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 400);
            UIComponents.CenteredText("TimeLabel", timeCard.transform,
                "🕗  08:00 PM", Theme.FontH2, Theme.TextPrimary, bold: true);

            UIComponents.PrimaryButton("ScheduleBtn", t, "📅  Schedule Match", 800, 68)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 220);
            Debug.Log("[UIBuilder] Built: ScheduledPlayScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 23 — NOTIFICATIONS
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildNotifications(Transform parent)
        {
            var s = BuildScreen<NotificationsScreen>("NotificationsScreen", parent, ScreenIds.Notifications);
            var t = s.transform;
            UIComponents.Header("Notifications", t);

            var notifs = new[]{
                ("Match Invite",  "Arjun K. invited you to play"),
                ("Reward Earned", "You received 200 coins"),
                ("Game Update",   "New features are available"),
                ("Support Update","Your ticket has been resolved"),
                ("New Opponent",  "A ranked player is waiting")
            };
            var (_, content) = UIComponents.ScrollList("NotifList", t, 0, 0, 90, 0);
            foreach (var n in notifs)
            {
                var row = UIComponents.Card($"Notif_{n.Item1}", content, W - 32, 110);
                UIComponents.Text("NotifTitle", row.transform,
                    $"🔔  {n.Item1}\n{n.Item2}",
                    Theme.FontSm, Theme.TextPrimary, TextAlignmentOptions.Left, W - 64, 110);
            }
            Debug.Log("[UIBuilder] Built: NotificationsScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 24 — SUPPORT
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildSupport(Transform parent)
        {
            var s = BuildScreen<SupportScreen>("SupportScreen", parent, ScreenIds.Support);
            var t = s.transform;
            UIComponents.Header("Help & Support", t);

            var catLabel = UIComponents.CenteredText("CatLabel", t, "Issue Category",
                Theme.FontSm, Theme.TextSecondary);
            catLabel.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 620);

            UIComponents.InputField("DescField", t, "Describe your issue...", 900, 200)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 400);
            UIComponents.PrimaryButton("SubmitBtn", t, "Submit Ticket", 600, 60)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 180);
            Debug.Log("[UIBuilder] Built: SupportScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 25 — PRIVACY POLICY
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildPrivacyPolicy(Transform parent)
        {
            var s = BuildScreen<PrivacyPolicyScreen>("PrivacyPolicyScreen", parent, ScreenIds.PrivacyPolicy);
            var t = s.transform;
            UIComponents.Header("Privacy Policy", t);

            var (_, content) = UIComponents.ScrollList("PolicyList", t, 0, 0, 90, 0);
            var sects = new[]{
                "1. Information We Collect", "2. How We Use Your Data",
                "3. Data Storage & Security", "4. Data Retention",
                "5. Your Rights",             "6. Contact Us"
            };
            foreach (var sec in sects)
                UIComponents.Text($"Sec_{sec}", content, sec, Theme.FontSm,
                    Theme.TextSecondary, TextAlignmentOptions.Left, W - 64, 70);

            UIComponents.SecondaryButton("OpenWebBtn", t, "Open in Browser", 600, 60)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -840);
            Debug.Log("[UIBuilder] Built: PrivacyPolicyScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 26 — DELETE ACCOUNT
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildDeleteAccount(Transform parent)
        {
            var s = BuildScreen<DeleteAccountScreen>("DeleteAccountScreen", parent, ScreenIds.DeleteAccount);
            var t = s.transform;
            UIComponents.Header("Delete Account", t);

            UIComponents.CenteredText("WarningIcon", t, "⚠️", 80, Theme.Error)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 400);

            var warning = UIComponents.CenteredText("WarningText", t,
                "Your profile and all game data will be permanently\ndeleted. This action cannot be undone.",
                Theme.FontBody, Theme.TextSecondary);
            warning.GetComponent<RectTransform>().sizeDelta = new Vector2(880, 160);
            warning.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 220);

            var toggle = new GameObject("ConfirmToggle", typeof(RectTransform), typeof(Toggle));
            toggle.transform.SetParent(t, false);
            toggle.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 60);

            UIComponents.DangerButton("DeleteBtn", t, "Request Account Deletion", 700, 64)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -80);
            UIComponents.SecondaryButton("CancelBtn", t, "Cancel", 400, 56)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -180);
            Debug.Log("[UIBuilder] Built: DeleteAccountScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 27 — CONNECTION ERROR
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildConnectionError(Transform parent)
        {
            var s = BuildScreen<ConnectionErrorScreen>("ConnectionErrorScreen", parent, ScreenIds.ConnectionError);
            var t = s.transform;

            UIComponents.CenteredText("Icon", t, "📡", 100, Theme.TextDisabled)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 240);

            UIComponents.CenteredText("Title", t, "Connection Error", Theme.FontH2, Theme.TextPrimary, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 100);

            var body = UIComponents.CenteredText("Body", t,
                "Unable to connect to the server.\nCheck your internet connection and try again.",
                Theme.FontBody, Theme.TextSecondary);
            body.GetComponent<RectTransform>().sizeDelta = new Vector2(880, 120);
            body.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -40);

            UIComponents.PrimaryButton("RetryBtn", t, "Retry", 600, 60)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -220);
            UIComponents.SecondaryButton("ExitBtn", t, "Exit to Home", 600, 60)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -320);
            Debug.Log("[UIBuilder] Built: ConnectionErrorScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 28 — UPDATE PROMPT
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildUpdatePrompt(Transform parent)
        {
            var s = BuildScreen<UpdatePromptScreen>("UpdatePromptScreen", parent, ScreenIds.UpdatePrompt);
            var t = s.transform;

            var card = UIComponents.Card("UpdateCard", t, 900, 480);
            UIComponents.CenteredText("Title", card.transform,
                "Update Available ⬇️", Theme.FontH2, Theme.TextPrimary, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 160);
            UIComponents.CenteredText("VersionText", card.transform,
                "A new version of VKing is ready.", Theme.FontBody, Theme.TextSecondary)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 70);
            UIComponents.PrimaryButton("UpdateBtn", card.transform, "Update Now", 600, 60)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -60);
            UIComponents.SecondaryButton("LaterBtn", card.transform, "Later", 400, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -150);
            Debug.Log("[UIBuilder] Built: UpdatePromptScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 29 — GAMEPLAY HUD
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildGameplayHUD(Transform parent)
        {
            var s = BuildScreen<GameplayHUDScreen>("GameplayHUDScreen", parent, ScreenIds.GameplayHUD);
            var t = s.transform;

            // Opponent info bar — anchored to top
            var oppBar = UIComponents.Rect("OpponentBar", t, W, 80, Theme.BgElevated);
            var opprt = oppBar.GetComponent<RectTransform>();
            opprt.anchorMin = new Vector2(0, 1); opprt.anchorMax = new Vector2(1, 1);
            opprt.pivot = new Vector2(0.5f, 1);
            opprt.sizeDelta = new Vector2(0, 80);
            UIComponents.Text("OppName", oppBar.transform, "Opponent",
                Theme.FontBody, Theme.TextPrimary, TextAlignmentOptions.Left, 500, 80)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(80, 0);
            UIComponents.Text("OppClock", oppBar.transform, "09:58",
                Theme.FontH2, Theme.Error, TextAlignmentOptions.Right, 200, 80, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(-20, 0);

            // Square board — fills portrait width
            var board = UIComponents.Rect("BoardArea", t, 1040, 1040, Theme.BgCard);
            board.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 0);
            UIComponents.CenteredText("BoardPlaceholder", board.transform,
                "♛  Chess Board\n(3D Gameplay Renders Here)", Theme.FontBody, Theme.TextDisabled);

            // Player info bar — anchored to bottom
            var playerBar = UIComponents.Rect("PlayerBar", t, W, 80, Theme.BgElevated);
            var pbrt = playerBar.GetComponent<RectTransform>();
            pbrt.anchorMin = Vector2.zero; pbrt.anchorMax = new Vector2(1, 0);
            pbrt.pivot = new Vector2(0.5f, 0);
            pbrt.sizeDelta = new Vector2(0, 80);
            UIComponents.Text("PlayerName", playerBar.transform, "You (White)",
                Theme.FontBody, Theme.TextPrimary, TextAlignmentOptions.Left, 500, 80)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(80, 0);
            UIComponents.Text("PlayerClock", playerBar.transform, "05:00",
                Theme.FontH2, Theme.Success, TextAlignmentOptions.Right, 200, 80, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(-20, 0);

            // HUD action buttons — right side, vertically stacked
            var btns = new[]{ "↩", "🏳", "⚙", "💡" };
            for (int i = 0; i < btns.Length; i++)
            {
                var b = UIComponents.SecondaryButton($"HUDBtn{i}", t, btns[i], 72, 72);
                b.GetComponent<RectTransform>().anchorMin = new Vector2(1, 0.5f);
                b.GetComponent<RectTransform>().anchorMax = new Vector2(1, 0.5f);
                b.GetComponent<RectTransform>().pivot     = new Vector2(1, 0.5f);
                b.GetComponent<RectTransform>().anchoredPosition =
                    new Vector2(-12, 120 + i * 90);
            }

            Debug.Log("[UIBuilder] Built: GameplayHUDScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // CONFIRM MODAL
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildConfirmModal(Transform parent)
        {
            var s = BuildScreen<VKingModal>("ConfirmModal", parent, ScreenIds.ConfirmModal);
            var t = s.transform;

            var card = UIComponents.Card("ModalCard", t, 880, 420);
            UIComponents.CenteredText("ModalTitle", card.transform,
                "Are you sure?", Theme.FontH2, Theme.TextPrimary, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 120);
            UIComponents.CenteredText("ModalBody", card.transform,
                "This action cannot be undone.", Theme.FontBody, Theme.TextSecondary)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 30);
            UIComponents.PrimaryButton("ConfirmBtn", card.transform, "Confirm", 380, 60)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(-210, -100);
            UIComponents.SecondaryButton("CancelBtn", card.transform, "Cancel", 380, 60)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(210, -100);
            Debug.Log("[UIBuilder] Built: ConfirmModal");
        }

        // ── Reflection helper (wire serialized fields from Editor code) ───────

        static void SetField(object obj, string fieldName, object value)
        {
            if (obj == null) return;
            var type  = obj.GetType();
            var flags = System.Reflection.BindingFlags.NonPublic |
                        System.Reflection.BindingFlags.Public    |
                        System.Reflection.BindingFlags.Instance;
            System.Reflection.FieldInfo field = null;
            var t = type;
            while (field == null && t != null) { field = t.GetField(fieldName, flags); t = t.BaseType; }
            if (field == null)
                Debug.LogWarning($"[ScreenFactory] SetField: '{fieldName}' not found on {type.Name}");
            else
                field.SetValue(obj, value);
        }
    }
}
#endif
