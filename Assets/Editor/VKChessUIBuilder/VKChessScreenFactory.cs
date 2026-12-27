#if UNITY_EDITOR
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VKing.UI;
using VKing.UI.Components;
using VKing.UI.Screens;

namespace VKing.Editor.UIBuilder
{
    /// <summary>
    /// Builds all VKing screen panels for Portrait Full HD 1080x1920 (9:16).
    /// Origin (0,0) = screen centre. Right = +x, Up = +y.
    /// </summary>
    public static class ScreenFactory
    {
        const float W = Theme.RefW;   // 1080
        const float H = Theme.RefH;   // 1920

        // ════════════════════════════════════════════════════════════════════
        // Core helpers
        // ════════════════════════════════════════════════════════════════════

        static T BuildScreen<T>(string name, Transform parent, string screenId) where T : UIScreen
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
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
            var f = typeof(UIScreen).GetField("_screenId",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            f?.SetValue(s, id);
        }

        static void SetField(object obj, string fieldName, object value)
        {
            if (obj == null) return;
            var t = obj.GetType();
            System.Reflection.FieldInfo f = null;
            while (f == null && t != null)
            {
                f = t.GetField(fieldName,
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.Instance);
                t = t.BaseType;
            }
            if (f == null) Debug.LogWarning("[ScreenFactory] Field not found: " + fieldName);
            else f.SetValue(obj, value);
        }

        static void Place(GameObject go, Vector2 pos)
            => go.GetComponent<RectTransform>().anchoredPosition = pos;

        static void Stretch(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static TextMeshProUGUI MakeGlyph(string name, Transform parent, string glyph,
            float size, Color color, Vector2 pos)
        {
            var tmp = UIComponents.Text(name, parent, glyph, size, color,
                TextAlignmentOptions.Center, size * 1.5f, size * 1.5f);
            tmp.GetComponent<RectTransform>().anchoredPosition = pos;
            return tmp;
        }

        static GameObject MakeIcon(string name, Transform parent, Sprite sprite,
            float size, Color color, Vector2 pos)
        {
            var go = UIComponents.Rect(name, parent, size, size, color);
            UIComponents.ApplySprite(go, sprite, color, Image.Type.Simple);
            go.GetComponent<Image>().raycastTarget = false;
            Place(go, pos);
            return go;
        }

        static GameObject MakeGlow(string name, Transform parent, float size, Vector2 pos, float alpha = 0.55f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = pos;
            var img = go.GetComponent<Image>();
            img.sprite = SpriteGen.GlowGold;
            img.color  = new Color(1f, 1f, 1f, alpha);
            img.raycastTarget = false;
            return go;
        }

        static GameObject MakeCircleBadge(string name, Transform parent, float size,
            Sprite iconSprite, float glyphSize, Color glyphColor, Vector2 pos, bool goldRing = true)
        {
            var go = UIComponents.Rect(name, parent, size, size, Color.white);
            UIComponents.ApplySprite(go, goldRing ? SpriteGen.CircleDarkGold : SpriteGen.CircleGold,
                Color.white, Image.Type.Simple);
            Place(go, pos);
            if (iconSprite != null)
                MakeIcon("Icon", go.transform, iconSprite, glyphSize, glyphColor, Vector2.zero);
            return go;
        }

        static GameObject MakeCircleLabel(string name, Transform parent, float size,
            string label, float fontSize, Color textColor, Vector2 pos)
        {
            var go = UIComponents.Rect(name, parent, size, size, Color.white);
            UIComponents.ApplySprite(go, SpriteGen.CircleDarkGold, Color.white, Image.Type.Simple);
            Place(go, pos);
            var txt = UIComponents.Text("Icon", go.transform, label, fontSize, textColor,
                TextAlignmentOptions.Center, size, size, bold: true);
            Stretch(txt.gameObject);
            return go;
        }

        static GameObject MakeProgressBar(string name, Transform parent, float w, float h,
            float fillRatio, Vector2 pos)
        {
            var track = UIComponents.Rect(name, parent, w, h, Color.white);
            UIComponents.ApplySprite(track, SpriteGen.PillDarkGold, Color.white, Image.Type.Sliced);
            Place(track, pos);

            var fill = UIComponents.Rect("Fill", track.transform, w * Mathf.Clamp01(fillRatio), h - 6, Color.white);
            UIComponents.ApplySprite(fill, SpriteGen.PillGold, Color.white, Image.Type.Sliced);
            var frt = fill.GetComponent<RectTransform>();
            frt.anchorMin = new Vector2(0, 0.5f);
            frt.anchorMax = new Vector2(0, 0.5f);
            frt.pivot     = new Vector2(0, 0.5f);
            frt.anchoredPosition = new Vector2(3, 0);
            return track;
        }

        static void MakeListCard(Transform parent, string name, float w, float h, Vector2 pos,
            Sprite icon, Color iconColor, string title, string subtitle, string rightText = ">",
            Color? rightColor = null, bool goldBorder = true)
        {
            var card = UIComponents.Card(name, parent, w, h, goldBorder);
            Place(card, pos);

            MakeCircleBadge("Badge", card.transform, h - 22, icon, (h - 22) * 0.52f, iconColor,
                new Vector2(-w * 0.5f + h * 0.5f + 6, 0));

            float textLeft = h + 20;
            var t = UIComponents.Text("Title", card.transform, title, Theme.FontH2,
                Theme.TextPrimary, TextAlignmentOptions.Left, w - textLeft - 140, 34, bold: true);
            t.GetComponent<RectTransform>().anchoredPosition = new Vector2(textLeft * 0.5f - 45, 13);

            var sub = UIComponents.Text("Subtitle", card.transform, subtitle, Theme.FontSm,
                Theme.TextSecondary, TextAlignmentOptions.Left, w - textLeft - 140, 28);
            sub.GetComponent<RectTransform>().anchoredPosition = new Vector2(textLeft * 0.5f - 45, -16);

            if (!string.IsNullOrEmpty(rightText))
            {
                var rt = UIComponents.Text("Right", card.transform, rightText, Theme.FontH2,
                    rightColor ?? Theme.TextSecondary, TextAlignmentOptions.Right, 140, 40, bold: true);
                rt.GetComponent<RectTransform>().anchoredPosition = new Vector2(w * 0.5f - 90, 0);
            }
            card.AddComponent<Button>().targetGraphic = card.GetComponent<Image>();
        }

        // ════════════════════════════════════════════════════════════════════
        // 01 — SPLASH SCREEN
        // ════════════════════════════════════════════════════════════════════
        public static void BuildSplash(Transform parent)
        {
            var s = BuildScreen<SplashScreen>("SplashScreen", parent, ScreenIds.Splash);
            var t = s.transform;

            // 1. Full-screen cinematic background (fills any landscape aspect ratio)
            if (SpriteGen.SplashBackdrop != null)
            {
                var bgGO = new GameObject("SplashBackdrop", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
                bgGO.transform.SetParent(t, false);
                Stretch(bgGO);
                var bgImg = bgGO.GetComponent<Image>();
                bgImg.sprite = SpriteGen.SplashBackdrop;
                bgImg.color  = Color.white;
                bgImg.raycastTarget = false;
                var arf = bgGO.GetComponent<AspectRatioFitter>();
                arf.aspectMode  = AspectRatioFitter.AspectMode.EnvelopeParent;
                arf.aspectRatio = 16f / 9f;
            }
            else
            {
                var bgTop = new GameObject("BgTop", typeof(RectTransform), typeof(Image));
                bgTop.transform.SetParent(t, false);
                var bgTopRt = bgTop.GetComponent<RectTransform>();
                bgTopRt.anchorMin = new Vector2(0, 0.4f); bgTopRt.anchorMax = Vector2.one;
                bgTopRt.offsetMin = bgTopRt.offsetMax = Vector2.zero;
                bgTop.GetComponent<Image>().color = new Color(0.06f, 0.03f, 0.12f, 1f);

                var bgBot = new GameObject("BgBottom", typeof(RectTransform), typeof(Image));
                bgBot.transform.SetParent(t, false);
                var bgBotRt = bgBot.GetComponent<RectTransform>();
                bgBotRt.anchorMin = Vector2.zero; bgBotRt.anchorMax = new Vector2(1, 0.4f);
                bgBotRt.offsetMin = bgBotRt.offsetMax = Vector2.zero;
                bgBot.GetComponent<Image>().color = new Color(0.035f, 0.024f, 0.055f, 1f);
            }

            // 2. Soft golden light rays + radial aura behind central King
            var raysGO = new GameObject("LightRays", typeof(RectTransform), typeof(Image));
            raysGO.transform.SetParent(t, false);
            var raysRt = raysGO.GetComponent<RectTransform>();
            raysRt.sizeDelta = new Vector2(1150, 1150);
            raysRt.anchoredPosition = new Vector2(0, -10);
            var raysImg = raysGO.GetComponent<Image>();
            raysImg.sprite = SpriteGen.SplashRays;
            raysImg.color  = new Color(1f, 0.90f, 0.55f, 0.55f);
            raysImg.raycastTarget = false;

            MakeGlow("Glow", t, 820, new Vector2(0, -20), 0.78f);

            var kingGlow = new GameObject("KingGlow", typeof(RectTransform), typeof(Image));
            kingGlow.transform.SetParent(t, false);
            var kgRt = kingGlow.GetComponent<RectTransform>();
            kgRt.sizeDelta = new Vector2(560, 560); kgRt.anchoredPosition = new Vector2(0, -25);
            kingGlow.GetComponent<Image>().sprite = SpriteGen.GlowGold;
            kingGlow.GetComponent<Image>().color  = Theme.Alpha(Theme.Gold, 0.55f);
            kingGlow.GetComponent<Image>().raycastTarget = false;

            // 3. Hero chess pieces composition (central King + smaller flanking pieces)
            var heroPieces = new GameObject("HeroPieces", typeof(RectTransform), typeof(CanvasGroup));
            heroPieces.transform.SetParent(t, false);
            var hpRt = heroPieces.GetComponent<RectTransform>();
            hpRt.sizeDelta = new Vector2(920, 440);
            hpRt.anchoredPosition = new Vector2(0, -10);
            var kingCG = heroPieces.GetComponent<CanvasGroup>();

            MakeIcon("QueenFarL",  heroPieces.transform, SpriteGen.SplashQueen,  120, new Color(0.75f, 0.65f, 0.50f, 0.60f), new Vector2(-340, -75));
            MakeIcon("KnightFarR", heroPieces.transform, SpriteGen.SplashKnight, 115, new Color(0.75f, 0.65f, 0.50f, 0.60f), new Vector2(340, -80));
            MakeIcon("QueenL",     heroPieces.transform, SpriteGen.SplashQueen,  185, new Color(0.92f, 0.84f, 0.70f, 0.90f), new Vector2(-205, -45));
            MakeIcon("KnightR",    heroPieces.transform, SpriteGen.SplashKnight, 175, new Color(0.92f, 0.84f, 0.70f, 0.90f), new Vector2(205, -50));
            MakeIcon("KingPiece",  heroPieces.transform, SpriteGen.SplashKing,   340, Color.white, Vector2.zero);

            // 4. Floating golden bokeh particles (soft glow sprites, CanvasGroup attached)
            var particles = new RectTransform[16];
            for (int i = 0; i < 16; i++)
            {
                var p = new GameObject($"Particle_{i}", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                p.transform.SetParent(t, false);
                var prt = p.GetComponent<RectTransform>();
                float sz = Random.Range(10f, 22f);
                prt.sizeDelta = new Vector2(sz, sz);
                prt.anchoredPosition = new Vector2(Random.Range(-460f, 460f), Random.Range(-720f, 640f));
                var pImg = p.GetComponent<Image>();
                pImg.sprite = SpriteGen.GlowGold;
                pImg.color  = Theme.Alpha(Theme.GoldLight, Random.Range(0.35f, 0.85f));
                pImg.raycastTarget = false;
                particles[i] = prt;
            }

            // 5. Logo panel (Large Golden Crown + VKing CHESS)
            var logoPanel = new GameObject("LogoPanel", typeof(RectTransform), typeof(CanvasGroup));
            logoPanel.transform.SetParent(t, false);
            var lpRt = logoPanel.GetComponent<RectTransform>();
            lpRt.anchorMin = new Vector2(0.5f, 1f);
            lpRt.anchorMax = new Vector2(0.5f, 1f);
            lpRt.pivot     = new Vector2(0.5f, 1f);
            lpRt.sizeDelta = new Vector2(760, 290);
            lpRt.anchoredPosition = new Vector2(0, -140);
            var logoCG = logoPanel.GetComponent<CanvasGroup>();

            MakeIcon("Crown", logoPanel.transform, SpriteGen.SplashCrown, 132, Color.white, new Vector2(0, 74));
            var brand = UIComponents.Text("BrandTitle", logoPanel.transform, "VKing", 102,
                Theme.Gold, TextAlignmentOptions.Center, 680, 115, bold: true);
            brand.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -24);

            var sub = UIComponents.Text("BrandSub", logoPanel.transform, "C H E S S", 30,
                Theme.TextPrimary, TextAlignmentOptions.Center, 520, 42, bold: true);
            sub.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -98);

            // 6. Elegant gold loading bar anchored near bottom
            var loadGroup = new GameObject("LoadingGroup", typeof(RectTransform), typeof(CanvasGroup));
            loadGroup.transform.SetParent(t, false);
            var lgRt = loadGroup.GetComponent<RectTransform>();
            lgRt.anchorMin = new Vector2(0.5f, 0f);
            lgRt.anchorMax = new Vector2(0.5f, 0f);
            lgRt.pivot     = new Vector2(0.5f, 0f);
            lgRt.sizeDelta = new Vector2(820, 96);
            lgRt.anchoredPosition = new Vector2(0, 120);
            var loadCG = loadGroup.GetComponent<CanvasGroup>();

            var loadLbl = UIComponents.Text("LoadingLabel", loadGroup.transform, "Loading...",
                Theme.FontBody, Theme.TextSecondary, TextAlignmentOptions.Left, 300, 34);
            loadLbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(-240, 24);

            var sliderGO = new GameObject("LoadingBar", typeof(RectTransform), typeof(Slider));
            sliderGO.transform.SetParent(loadGroup.transform, false);
            var sRt = sliderGO.GetComponent<RectTransform>();
            sRt.sizeDelta = new Vector2(780, 18); sRt.anchoredPosition = new Vector2(0, -10);

            var barBg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            barBg.transform.SetParent(sliderGO.transform, false);
            Stretch(barBg);
            UIComponents.ApplySprite(barBg, SpriteGen.PillDarkGold, Color.white, Image.Type.Sliced);

            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGO.transform, false);
            var faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero; faRt.anchorMax = Vector2.one;
            faRt.offsetMin = new Vector2(3, 3); faRt.offsetMax = new Vector2(-3, -3);

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            Stretch(fill);
            var fillImg = fill.GetComponent<Image>();
            fillImg.sprite = SpriteGen.PillGold;
            fillImg.type   = Image.Type.Sliced;
            fillImg.color  = Color.white;

            var slider = sliderGO.GetComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.minValue = 0; slider.maxValue = 1; slider.value = 0;
            slider.interactable = false;
            SetField(s, "_loadingBar", slider);

            var pctTmp = UIComponents.Text("PercentText", loadGroup.transform, "0%",
                Theme.FontBody, Theme.Gold, TextAlignmentOptions.Right, 140, 34, bold: true);
            pctTmp.GetComponent<RectTransform>().anchoredPosition = new Vector2(320, 24);
            pctTmp.enableWordWrapping = false;
            SetField(s, "_percentText", pctTmp);

            // 7. Screen fade overlay (on top for smooth fade-in and fade-out)
            var fadeGO = new GameObject("ScreenFade", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            fadeGO.transform.SetParent(t, false);
            Stretch(fadeGO);
            fadeGO.GetComponent<Image>().color = Color.black;
            var fadeCG = fadeGO.GetComponent<CanvasGroup>();
            fadeCG.alpha = 1f;
            fadeCG.blocksRaycasts = false;

            var anim = s.gameObject.AddComponent<SplashScreenAnimator>();
            SetField(anim, "_logoGroup",     logoCG);
            SetField(anim, "_logoTransform", lpRt);
            SetField(anim, "_logoGlow",      kingGlow.GetComponent<Image>());
            SetField(anim, "_kingGroup",     kingCG);
            SetField(anim, "_kingTransform", hpRt);
            SetField(anim, "_raysTransform", raysRt);
            SetField(anim, "_taglineGroup",  logoCG);
            SetField(anim, "_loadingGroup",  loadCG);
            SetField(anim, "_barFillImage",  fillImg);
            SetField(anim, "_particles",     particles);
            SetField(anim, "_screenFade",    fadeCG);
            SetField(s, "_animator",         anim);
        }

        // ════════════════════════════════════════════════════════════════════
        // 02 — HOME DASHBOARD
        // ════════════════════════════════════════════════════════════════════
        public static void BuildHome(Transform parent)
        {
            var s = BuildScreen<HomeScreen>("HomeScreen", parent, ScreenIds.Home);
            var t = s.transform;

            // 1. Full-screen portrait dark-purple / black + chessboard backdrop
            var bgGO = new GameObject("HomeBackdrop", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
            bgGO.transform.SetParent(t, false);
            Stretch(bgGO);
            var bgImg = bgGO.GetComponent<Image>();
            bgImg.sprite = SpriteGen.HomeHeroBackdrop;
            bgImg.color  = Color.white;
            bgImg.raycastTarget = false;
            var arf = bgGO.GetComponent<AspectRatioFitter>();
            arf.aspectMode  = AspectRatioFitter.AspectMode.EnvelopeParent;
            arf.aspectRatio = 9f / 16f;

            // Subtle ambient floating particles
            for (int i = 0; i < 10; i++)
            {
                var p = new GameObject($"AmbientDot_{i}", typeof(RectTransform), typeof(Image));
                p.transform.SetParent(t, false);
                var prt = p.GetComponent<RectTransform>();
                float sz = Random.Range(8f, 16f);
                prt.sizeDelta = new Vector2(sz, sz);
                prt.anchoredPosition = new Vector2(Random.Range(-470f, 470f), Random.Range(80f, 760f));
                var pImg = p.GetComponent<Image>();
                pImg.sprite = SpriteGen.GlowGold;
                pImg.color  = Theme.Alpha(Theme.GoldLight, Random.Range(0.25f, 0.65f));
                pImg.raycastTarget = false;
            }

            // 2. Top Player Header (anchored to top safe area)
            var topBar = new GameObject("TopBar", typeof(RectTransform));
            topBar.transform.SetParent(t, false);
            var tbrt = topBar.GetComponent<RectTransform>();
            tbrt.anchorMin = new Vector2(0, 1); tbrt.anchorMax = new Vector2(1, 1);
            tbrt.pivot     = new Vector2(0.5f, 1);
            tbrt.sizeDelta = new Vector2(0, 120);
            tbrt.anchoredPosition = new Vector2(0, -24);

            // Avatar (left)
            var avatarGO = MakeCircleBadge("AvatarBtn", topBar.transform, 84, SpriteGen.IconKing, 44, Theme.Gold, new Vector2(-446, 0));
            var avatarBtn = avatarGO.AddComponent<Button>();
            avatarBtn.targetGraphic = avatarGO.GetComponent<Image>();
            SetField(s, "_avatarButton", avatarBtn);

            var nameTxt = UIComponents.Text("PlayerName", topBar.transform, "Vignesh", 30,
                Theme.TextPrimary, TextAlignmentOptions.Left, 260, 38, bold: true);
            nameTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(-255, 16);
            SetField(s, "_usernameText", nameTxt);

            MakeIcon("LevelStar", topBar.transform, SpriteGen.IconStar, 24, Theme.Gold, new Vector2(-372, -20));
            var lvlTxt = UIComponents.Text("PlayerLevel", topBar.transform, "Level 12", 22,
                Theme.TextPrimary, TextAlignmentOptions.Left, 200, 30, bold: true);
            lvlTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(-252, -20);
            SetField(s, "_levelText", lvlTxt);

            // Currency pill + Plus (+) button
            var coinPill = UIComponents.Rect("CoinPill", topBar.transform, 310, 62, Color.white);
            UIComponents.ApplySprite(coinPill, SpriteGen.PillDarkGold, Color.white, Image.Type.Sliced);
            Place(coinPill, new Vector2(158, 0));
            MakeCircleBadge("CoinIcon", coinPill.transform, 48, SpriteGen.IconCoin, 42, Color.white, new Vector2(-118, 0), goldRing: false);

            var coinsTxt = UIComponents.Text("CoinsText", coinPill.transform, "12,540", 28,
                Theme.TextPrimary, TextAlignmentOptions.Center, 150, 40, bold: true);
            coinsTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(-6, 0);
            SetField(s, "_coinsText", coinsTxt);

            var plusGO = UIComponents.Rect("AddCoinsBtn", coinPill.transform, 46, 46, Color.white);
            UIComponents.ApplySprite(plusGO, SpriteGen.CircleGoldSolid, Color.white, Image.Type.Simple);
            Place(plusGO, new Vector2(118, 0));
            MakeIcon("PlusIcon", plusGO.transform, SpriteGen.IconPlus, 22, Theme.BgPrimary, Vector2.zero);
            var plusBtn = plusGO.AddComponent<Button>();
            plusBtn.targetGraphic = plusGO.GetComponent<Image>();
            SetField(s, "_addCoinsButton", plusBtn);

            // Vertical divider
            var vdiv = UIComponents.Rect("HeaderDivider", topBar.transform, 2, 48, Theme.Alpha(Theme.TextSecondary, 0.35f));
            Place(vdiv, new Vector2(358, 0));

            // Notification Bell + Badge
            var bellGO = UIComponents.Rect("NotificationsBtn", topBar.transform, 64, 64, Theme.Gold);
            UIComponents.ApplySprite(bellGO, SpriteGen.IconBell, Theme.Gold, Image.Type.Simple);
            Place(bellGO, new Vector2(432, 0));
            var bellBtn = bellGO.AddComponent<Button>();
            bellBtn.targetGraphic = bellGO.GetComponent<Image>();
            SetField(s, "_notificationsButton", bellBtn);

            var badgeGO = UIComponents.Rect("NotifBadge", bellGO.transform, 28, 28, Color.white);
            UIComponents.ApplySprite(badgeGO, SpriteGen.BadgeRed, Color.white, Image.Type.Simple);
            Place(badgeGO, new Vector2(22, 22));
            var badgeTxt = UIComponents.Text("Count", badgeGO.transform, "1", 16,
                Theme.TextPrimary, TextAlignmentOptions.Center, 28, 28, bold: true);
            Stretch(badgeTxt.gameObject);
            SetField(s, "_notificationBadge",     badgeGO);
            SetField(s, "_notificationCountText", badgeTxt);

            // 3. Center Branding & Chess Artwork
            MakeIcon("Crown", t, SpriteGen.SplashCrown, 118, Color.white, new Vector2(0, 720));
            var brand = UIComponents.Text("BrandTitle", t, "<size=110>V</size><size=86>King</size>", 96,
                Theme.Gold, TextAlignmentOptions.Center, 600, 115, bold: true);
            brand.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 612);

            var sub = UIComponents.Text("BrandSub", t, "C H E S S", 28,
                Theme.Gold, TextAlignmentOptions.Center, 300, 38, bold: true);
            sub.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 542);
            MakeIcon("LaurelL", t, SpriteGen.IconLaurel, 96, Color.white, new Vector2(-190, 558));
            var laurelR = MakeIcon("LaurelR", t, SpriteGen.IconLaurel, 96, Color.white, new Vector2(190, 558));
            laurelR.GetComponent<RectTransform>().localScale = new Vector3(-1f, 1f, 1f);

            // Chess scene pieces standing on chessboard floor
            MakeGlow("KingAura", t, 540, new Vector2(0, 260), 0.72f);
            MakeIcon("BgRookL",   t, SpriteGen.SplashQueen,  125, new Color(0.75f, 0.58f, 0.25f, 0.48f), new Vector2(-430, 285));
            MakeIcon("BgRookR",   t, SpriteGen.SplashQueen,  125, new Color(0.75f, 0.58f, 0.25f, 0.48f), new Vector2(430, 285));
            MakeIcon("HeroKnightL", t, SpriteGen.SplashKnight, 175, new Color(0.95f, 0.85f, 0.65f, 0.92f), new Vector2(-260, 250));
            var knightR = MakeIcon("HeroKnightR", t, SpriteGen.SplashKnight, 175, new Color(0.95f, 0.85f, 0.65f, 0.92f), new Vector2(260, 250));
            knightR.GetComponent<RectTransform>().localScale = new Vector3(-1f, 1f, 1f);
            MakeIcon("HeroKing", t, SpriteGen.SplashKing, 285, Color.white, new Vector2(0, 265));

            // 4. Game Mode Infinite Looping Carousel (no arrows, no separate Play button)
            var carouselGO = new GameObject("ModeCarousel", typeof(RectTransform), typeof(Image), typeof(HomeModeCarousel));
            carouselGO.transform.SetParent(t, false);
            var crt = carouselGO.GetComponent<RectTransform>();
            crt.sizeDelta = new Vector2(W, 290);
            crt.anchoredPosition = new Vector2(0, -110);
            var cImg = carouselGO.GetComponent<Image>();
            cImg.color = Theme.Transparent; // catches swipe drags across entire carousel strip
            var carousel = carouselGO.GetComponent<HomeModeCarousel>();

            (string id, string title, string desc, Sprite icon, bool hasPopular)[] modes = {
                ("online",    "Online Chess",      "Play with real players around the world.", SpriteGen.IconGlobe,  true),
                ("offline",   "Offline Chess",     "", SpriteGen.IconLaptop, false),
                ("friends",   "Play with Friends", "", SpriteGen.IconUsers,  false),
                ("ai_bot",    "AI Bot",            "", SpriteGen.IconKnight, false),
                ("3d_chess",  "3D Chess",          "", SpriteGen.IconCube3D, false)
            };

            var cardEntries = new HomeModeCarousel.ModeCardEntry[modes.Length];
            for (int i = 0; i < modes.Length; i++)
            {
                var cardGO = UIComponents.Rect($"Card_{modes[i].id}", carouselGO.transform, 470, 260, Color.white);
                UIComponents.ApplySprite(cardGO,
                    i == 0 ? SpriteGen.CardCarouselSelected : SpriteGen.CardDarkGold,
                    Color.white, Image.Type.Sliced);
                var cg = cardGO.AddComponent<CanvasGroup>();

                GameObject popGO = null;
                if (modes[i].hasPopular)
                {
                    popGO = UIComponents.Rect("PopularBadge", cardGO.transform, 155, 38, Color.white);
                    UIComponents.ApplySprite(popGO, SpriteGen.PillPopular, Color.white, Image.Type.Sliced);
                    Place(popGO, new Vector2(-128, 92));
                    MakeIcon("Star", popGO.transform, SpriteGen.IconStar, 18, Theme.GoldLight, new Vector2(-50, 0));
                    var popTxt = UIComponents.Text("PopLbl", popGO.transform, "Popular", 18,
                        Theme.TextPrimary, TextAlignmentOptions.Center, 100, 32, bold: true);
                    popTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(12, 0);
                }

                MakeIcon("ModeIcon", cardGO.transform, modes[i].icon, 106, Theme.Gold,
                    new Vector2(modes[i].hasPopular ? -130 : 0, modes[i].hasPopular ? -18 : 36));

                var mTitle = UIComponents.Text("ModeTitle", cardGO.transform, modes[i].title,
                    modes[i].hasPopular ? 34 : 26, Theme.TextPrimary,
                    modes[i].hasPopular ? TextAlignmentOptions.Left : TextAlignmentOptions.Center,
                    modes[i].hasPopular ? 270 : 380, 48, bold: true);
                mTitle.GetComponent<RectTransform>().anchoredPosition =
                    modes[i].hasPopular ? new Vector2(78, 18) : new Vector2(0, -68);

                GameObject descGO = null;
                if (!string.IsNullOrEmpty(modes[i].desc))
                {
                    var dTxt = UIComponents.Text("ModeDesc", cardGO.transform, modes[i].desc, 20,
                        Theme.TextSecondary, TextAlignmentOptions.Left, 270, 64);
                    dTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(78, -44);
                    descGO = dTxt.gameObject;
                }

                var btn = cardGO.AddComponent<Button>();
                btn.targetGraphic = cardGO.GetComponent<Image>();
                int capturedIdx = i;
                btn.onClick.AddListener(() => carousel.OnCardTapped(capturedIdx));

                cardEntries[i] = new HomeModeCarousel.ModeCardEntry
                {
                    ModeId         = modes[i].id,
                    Rect           = cardGO.GetComponent<RectTransform>(),
                    CanvasGroup    = cg,
                    Background     = cardGO.GetComponent<Image>(),
                    PopularBadge   = popGO,
                    DescriptionObj = descGO
                };
            }

            // 5 Pagination dots below carousel
            var dotsGO = new GameObject("PaginationDots", typeof(RectTransform));
            dotsGO.transform.SetParent(t, false);
            dotsGO.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -295);
            var dotImages = new Image[modes.Length];
            for (int i = 0; i < modes.Length; i++)
            {
                var dot = UIComponents.Rect($"Dot_{i}", dotsGO.transform, 16, 16, Color.white);
                UIComponents.ApplySprite(dot, SpriteGen.CircleGoldSolid, Color.white, Image.Type.Simple);
                Place(dot, new Vector2((i - 2) * 34, 0));
                dotImages[i] = dot.GetComponent<Image>();
            }

            SetField(carousel, "_cards",                cardEntries);
            SetField(carousel, "_dots",                 dotImages);
            SetField(carousel, "_selectedCardSprite",   SpriteGen.CardCarouselSelected);
            SetField(carousel, "_unselectedCardSprite", SpriteGen.CardDarkGold);
            SetField(s, "_carousel", carousel);

            // 5. Quick Access 2x2 Grid (Rewards, Leaderboard, Shop, Settings) — NO bottom nav bar
            (string label, Sprite icon, string fieldName)[] quickBtns = {
                ("Rewards",     SpriteGen.IconGift,     "_rewardsButton"),
                ("Leaderboard", SpriteGen.IconTrophy,   "_leaderboardButton"),
                ("Shop",        SpriteGen.IconCart,     "_shopButton"),
                ("Settings",    SpriteGen.IconSettings, "_settingsButton")
            };

            for (int i = 0; i < quickBtns.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float qx = col == 0 ? -245f : 245f;
                float qy = row == 0 ? -420f : -555f;

                var qCard = UIComponents.Rect($"Quick_{quickBtns[i].label}", t, 466, 112, Color.white);
                UIComponents.ApplySprite(qCard, SpriteGen.CardQuickBtn, Color.white, Image.Type.Sliced);
                Place(qCard, new Vector2(qx, qy));

                MakeIcon("Icon", qCard.transform, quickBtns[i].icon, 54, Theme.Gold, new Vector2(-148, 0));
                var qLbl = UIComponents.Text("Label", qCard.transform, quickBtns[i].label, 30,
                    Theme.TextPrimary, TextAlignmentOptions.Left, 280, 44, bold: true);
                qLbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(46, 0);

                var qBtn = qCard.AddComponent<Button>();
                qBtn.targetGraphic = qCard.GetComponent<Image>();
                SetField(s, quickBtns[i].fieldName, qBtn);
            }

            // 6. Footer (anchored to bottom safe area)
            var footer = new GameObject("Footer", typeof(RectTransform));
            footer.transform.SetParent(t, false);
            var frt = footer.GetComponent<RectTransform>();
            frt.anchorMin = new Vector2(0.5f, 0); frt.anchorMax = new Vector2(0.5f, 0);
            frt.pivot     = new Vector2(0.5f, 0);
            frt.sizeDelta = new Vector2(720, 110);
            frt.anchoredPosition = new Vector2(0, 42);

            var lineL = UIComponents.Rect("LineL", footer.transform, 110, 2, Theme.Gold);
            Place(lineL, new Vector2(-215, 22));
            var lineR = UIComponents.Rect("LineR", footer.transform, 110, 2, Theme.Gold);
            Place(lineR, new Vector2(215, 22));

            var creator = UIComponents.Text("CreatorText", footer.transform,
                "Created by <color=#F2C249><b>Vignesh</b></color>", 26,
                Theme.TextPrimary, TextAlignmentOptions.Center, 340, 40);
            creator.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 22);

            var ver = UIComponents.Text("VersionText", footer.transform, "v1.0.0", 20,
                Theme.TextSecondary, TextAlignmentOptions.Center, 200, 30);
            ver.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -18);
        }

        // ════════════════════════════════════════════════════════════════════
        // 06 — PLAY MODES
        // ════════════════════════════════════════════════════════════════════
        public static void BuildPlayModes(Transform parent)
        {
            var s = BuildScreen<PlayModesScreen>("PlayModesScreen", parent, ScreenIds.PlayModes);
            var t = s.transform;
            UIComponents.Header("Play Chess", t);

            (string title, string sub, Sprite icon)[] modes = {
                ("Quick Match",    "Play with a random opponent", SpriteGen.IconPlay),
                ("Create Room",    "Create a private match",      SpriteGen.IconCrown),
                ("Join Room",      "Enter a room code",           SpriteGen.IconUsers),
                ("Scheduled Play", "Set a time and play later",   SpriteGen.IconCalendar)
            };

            for (int i = 0; i < modes.Length; i++)
            {
                var pos = new Vector2(0, 260 - i * 200);
                MakeListCard(t, $"Mode_{modes[i].title}", 940, 168, pos,
                    modes[i].icon, Theme.Gold, modes[i].title, modes[i].sub);
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // 07 — DIFFICULTY / AI
        // ════════════════════════════════════════════════════════════════════
        public static void BuildDifficulty(Transform parent)
        {
            var s = BuildScreen<DifficultyScreen>("DifficultyScreen", parent, ScreenIds.Difficulty);
            var t = s.transform;
            UIComponents.Header("Choose Opponent", t);

            (string title, string sub, Color badge)[] bots = {
                ("Bot - Easy",   "For beginners",          Theme.Success),
                ("Bot - Medium", "Balanced challenge",     Theme.Gold),
                ("Bot - Hard",   "For experienced players",Theme.Warning),
                ("Bot - Expert", "A real test of your skill", Theme.Error)
            };

            for (int i = 0; i < bots.Length; i++)
            {
                var pos = new Vector2(0, 260 - i * 200);
                MakeListCard(t, $"Diff_{i}", 940, 168, pos,
                    SpriteGen.IconShield, bots[i].badge, bots[i].title, bots[i].sub);
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // 08 — MATCHMAKING
        // ════════════════════════════════════════════════════════════════════
        public static void BuildMatchmaking(Transform parent)
        {
            var s = BuildScreen<MatchmakingScreen>("MatchmakingScreen", parent, ScreenIds.Matchmaking);
            var t = s.transform;
            UIComponents.Header("Finding Opponent", t);

            MakeGlow("RingGlow", t, 460, new Vector2(0, 60), 0.75f);
            MakeCircleBadge("KnightRing", t, 220, SpriteGen.IconKnight, 114, Theme.Gold, new Vector2(0, 60));

            var msg = UIComponents.Text("MatchingMsg", t, "Matching you with a suitable player...",
                Theme.FontH2, Theme.TextPrimary, TextAlignmentOptions.Center, 720, 60);
            msg.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -130);

            var cancel = UIComponents.SecondaryButton("CancelBtn", t, "Cancel", 300, 58);
            Place(cancel.gameObject, new Vector2(0, -250));
        }

        // ════════════════════════════════════════════════════════════════════
        // 09 — GAME RESULT
        // ════════════════════════════════════════════════════════════════════
        public static void BuildGameResult(Transform parent)
        {
            var s = BuildScreen<GameResultScreen>("GameResultScreen", parent, ScreenIds.GameResult);
            var t = s.transform;

            MakeGlow("WinGlow", t, 520, new Vector2(0, 260), 0.65f);
            MakeIcon("Crown", t, SpriteGen.IconCrown, 86, Theme.Gold, new Vector2(0, 360));
            var heading = UIComponents.Text("Heading", t, "You Won!", 56, Theme.Gold,
                TextAlignmentOptions.Center, 600, 72, bold: true);
            heading.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 265);
            var sub = UIComponents.Text("Subtitle", t, "Checkmate", Theme.FontH2,
                Theme.TextPrimary, TextAlignmentOptions.Center, 400, 40, bold: true);
            sub.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 205);

            var vsCard = UIComponents.Card("VSCard", t, 820, 210);
            Place(vsCard, new Vector2(0, 45));
            MakeCircleBadge("P1Avatar", vsCard.transform, 96, SpriteGen.IconKing, 48, Theme.Gold, new Vector2(-240, 20));
            UIComponents.Text("P1Name", vsCard.transform, "Vignesh  1450", Theme.FontBody,
                Theme.TextPrimary, TextAlignmentOptions.Center, 240, 36, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(-240, -56);

            UIComponents.Text("VS", vsCard.transform, "VS", 38, Theme.Gold,
                TextAlignmentOptions.Center, 100, 50, bold: true);

            MakeCircleBadge("P2Avatar", vsCard.transform, 96, SpriteGen.IconKnight, 48, Theme.TextSecondary, new Vector2(240, 20));
            UIComponents.Text("P2Name", vsCard.transform, "Arjun K.  1420", Theme.FontBody,
                Theme.TextPrimary, TextAlignmentOptions.Center, 240, 36, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(240, -56);

            var rematch = UIComponents.PrimaryButton("RematchBtn", t, "Rematch", 380, 62);
            Place(rematch.gameObject, new Vector2(0, -140));
            var replay = UIComponents.SecondaryButton("ViewReplayBtn", t, "View Replay", 380, 56);
            Place(replay.gameObject, new Vector2(0, -218));
            var home = UIComponents.SecondaryButton("HomeBtn", t, "Back to Home", 380, 56);
            Place(home.gameObject, new Vector2(0, -292));
        }

        // ════════════════════════════════════════════════════════════════════
        // 10 — PAUSE MENU
        // ════════════════════════════════════════════════════════════════════
        public static void BuildPauseMenu(Transform parent)
        {
            var s = BuildScreen<PauseMenuScreen>("PauseMenuScreen", parent, ScreenIds.PauseMenu);
            var t = s.transform;
            UIComponents.StretchRect("Overlay", t, Theme.Alpha(Color.black, 0.72f));

            var card = UIComponents.Card("PauseCard", t, 560, 620);
            Place(card, Vector2.zero);

            var title = UIComponents.Text("Title", card.transform, "Game Paused", Theme.FontTitle,
                Theme.TextPrimary, TextAlignmentOptions.Center, 440, 56, bold: true);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 245);

            var resume = UIComponents.PrimaryButton("ResumeBtn", card.transform, "Resume", 420, 58);
            Place(resume.gameObject, new Vector2(0, 155));

            (string label, Color txtColor)[] items = {
                ("Restart",       Theme.TextPrimary),
                ("Game Settings", Theme.TextPrimary),
                ("Replay",        Theme.TextPrimary),
                ("Surrender",     Theme.Error),
                ("Exit to Home",  Theme.TextPrimary)
            };
            for (int i = 0; i < items.Length; i++)
            {
                var btn = UIComponents.SecondaryButton($"Btn_{i}", card.transform, items[i].label, 420, 54);
                Place(btn.gameObject, new Vector2(0, 72 - i * 68));
                btn.GetComponentInChildren<TextMeshProUGUI>().color = items[i].txtColor;
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // 11 — REPLAY
        // ════════════════════════════════════════════════════════════════════
        public static void BuildReplay(Transform parent)
        {
            var s = BuildScreen<ReplayScreen>("ReplayScreen", parent, ScreenIds.Replay);
            var t = s.transform;
            UIComponents.Header("Game Replay", t);

            var board = UIComponents.Rect("BoardPreview", t, 540, 540, Color.white);
            UIComponents.ApplySprite(board, SpriteGen.BoardClassic, Color.white, Image.Type.Simple);
            Place(board, new Vector2(0, 30));

            var counter = UIComponents.Text("MoveCounter", t, "24 / 42", Theme.FontH2,
                Theme.Gold, TextAlignmentOptions.Center, 220, 40, bold: true);
            counter.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -280);

            string[] ctrls = { "<<", "<", ">", ">|", ">>" };
            for (int i = 0; i < ctrls.Length; i++)
            {
                bool isPlay = i == 2;
                float x = (i - 2) * 110;
                var btn = isPlay
                    ? UIComponents.PrimaryButton($"Ctrl_{i}", t, ctrls[i], 86, 62)
                    : UIComponents.SecondaryButton($"Ctrl_{i}", t, ctrls[i], 86, 56);
                Place(btn.gameObject, new Vector2(x, -360));
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // 12 — GAME HISTORY
        // ════════════════════════════════════════════════════════════════════
        public static void BuildGameHistory(Transform parent)
        {
            var s = BuildScreen<GameHistoryScreen>("GameHistoryScreen", parent, ScreenIds.GameHistory);
            var t = s.transform;
            UIComponents.Header("Game History", t);

            (string res, Color col, string opp, Sprite ic)[] rows = {
                ("Won",  Theme.Success,       "vs Arjun K.  -  2 min ago",  SpriteGen.IconCheck),
                ("Lost", Theme.Error,         "vs Rakesh  -  28 min ago",   SpriteGen.IconShield),
                ("Won",  Theme.Success,       "vs Priya S.  -  1 hr ago",   SpriteGen.IconCheck),
                ("Draw", Theme.TextSecondary, "vs Karthik  -  2 hr ago",    SpriteGen.IconKing)
            };
            for (int i = 0; i < rows.Length; i++)
            {
                MakeListCard(t, $"Hist_{i}", 940, 136, new Vector2(0, 280 - i * 165),
                    rows[i].ic, rows[i].col, rows[i].res, rows[i].opp);
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // 13 — PLAYER PROFILE
        // ════════════════════════════════════════════════════════════════════
        public static void BuildProfile(Transform parent)
        {
            var s = BuildScreen<PlayerProfileScreen>("PlayerProfileScreen", parent, ScreenIds.Profile);
            var t = s.transform;
            UIComponents.Header("My Profile", t);

            var leftCard = UIComponents.Card("ProfileCard", t, 900, 440);
            Place(leftCard, new Vector2(0, 340));
            MakeCircleBadge("Avatar", leftCard.transform, 150, SpriteGen.IconKing, 76, Theme.Gold, new Vector2(0, 115));
            UIComponents.Text("Name", leftCard.transform, "Vignesh", 40, Theme.TextPrimary,
                TextAlignmentOptions.Center, 400, 52, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 0);
            UIComponents.Text("Level", leftCard.transform, "Level 12", Theme.FontH2, Theme.Gold,
                TextAlignmentOptions.Center, 300, 38, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -48);
            MakeProgressBar("XPBar", leftCard.transform, 520, 22, 0.735f, new Vector2(0, -108));
            UIComponents.Text("XPText", leftCard.transform, "7,350 / 10,000 XP", Theme.FontSm,
                Theme.TextSecondary, TextAlignmentOptions.Center, 300, 30)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -148);

            var statsCard = UIComponents.Card("StatsCard", t, 900, 240);
            Place(statsCard, new Vector2(0, -50));
            (string val, string lbl, Color col)[] stats = {
                ("152", "Wins",   Theme.Success),
                ("48",  "Losses", Theme.Error),
                ("12",  "Draws",  Theme.TextSecondary)
            };
            for (int i = 0; i < 3; i++)
            {
                float sx = (i - 1) * 260;
                UIComponents.Text($"StatV_{i}", statsCard.transform, stats[i].val, 52, stats[i].col,
                    TextAlignmentOptions.Center, 180, 66, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(sx, 26);
                UIComponents.Text($"StatL_{i}", statsCard.transform, stats[i].lbl, Theme.FontH2,
                    Theme.TextSecondary, TextAlignmentOptions.Center, 180, 36)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(sx, -40);
            }

            var editBtn = UIComponents.PrimaryButton("EditProfileBtn", t, "Edit Profile", 410, 64);
            Place(editBtn.gameObject, new Vector2(-225, -260));
            var achBtn = UIComponents.SecondaryButton("AchievementsBtn", t, "Achievements", 410, 64);
            Place(achBtn.gameObject, new Vector2(225, -260));
        }

        // ════════════════════════════════════════════════════════════════════
        // 14 — FRIENDS
        // ════════════════════════════════════════════════════════════════════
        public static void BuildFriends(Transform parent)
        {
            var s = BuildScreen<FriendsScreen>("FriendsScreen", parent, ScreenIds.Friends);
            var t = s.transform;
            UIComponents.Header("Friends", t);

            var tabs = UIComponents.TabBar("FriendTabs", t, new[] { "My Friends (12)", "Requests (3)" }, 640, 52);
            Place(tabs, new Vector2(0, 330));

            (string name, string rating, string status, Color col)[] friends = {
                ("Arjun K.",  "1410 ELO", "Online",  Theme.Success),
                ("Priya S.",  "1390 ELO", "Online",  Theme.Success),
                ("Karthik R.","1330 ELO", "Offline", Theme.TextDisabled)
            };
            for (int i = 0; i < friends.Length; i++)
            {
                MakeListCard(t, $"Friend_{i}", 940, 136, new Vector2(0, 200 - i * 165),
                    SpriteGen.IconUsers, Theme.Gold, friends[i].name, friends[i].rating, friends[i].status, friends[i].col);
            }

            var add = UIComponents.PrimaryButton("AddFriendBtn", t, "Add Friend", 380, 62);
            Place(add.gameObject, new Vector2(0, -340));
        }

        // ════════════════════════════════════════════════════════════════════
        // 15 — LEADERBOARD
        // ════════════════════════════════════════════════════════════════════
        public static void BuildLeaderboard(Transform parent)
        {
            var s = BuildScreen<LeaderboardScreen>("LeaderboardScreen", parent, ScreenIds.Leaderboard);
            var t = s.transform;
            UIComponents.Header("Leaderboard", t);

            var tabs = UIComponents.TabBar("LBTabs", t, new[] { "Global", "Regional", "Friends" }, 680, 52);
            Place(tabs, new Vector2(0, 335));

            (string rank, string name, string elo, bool highlight)[] rows = {
                ("1", "Rahul M.",  "1930", false),
                ("2", "Ananya S.", "1925", false),
                ("3", "Karthik R.","1890", false),
                ("4", "Vignesh",   "1450", true),
                ("5", "Deepak V.", "1428", false)
            };
            for (int i = 0; i < rows.Length; i++)
            {
                var card = UIComponents.Card($"LB_{i}", t, 940, 118, rows[i].highlight || i < 3);
                Place(card, new Vector2(0, 240 - i * 138));
                MakeCircleLabel("Rank", card.transform, 78, rows[i].rank, 32,
                    rows[i].highlight ? Theme.Gold : Theme.TextPrimary, new Vector2(-410, 0));
                UIComponents.Text("Title", card.transform, rows[i].name, Theme.FontH2,
                    Theme.TextPrimary, TextAlignmentOptions.Left, 460, 36, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(-100, 14);
                UIComponents.Text("Sub", card.transform, rows[i].highlight ? "You" : "Ranked Player", Theme.FontSm,
                    Theme.TextSecondary, TextAlignmentOptions.Left, 360, 28)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(-150, -18);
                UIComponents.Text("Elo", card.transform, rows[i].elo, Theme.FontH2,
                    Theme.Gold, TextAlignmentOptions.Right, 140, 40, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(380, 0);
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // 16 — DAILY REWARDS
        // ════════════════════════════════════════════════════════════════════
        public static void BuildDailyRewards(Transform parent)
        {
            var s = BuildScreen<DailyRewardsScreen>("DailyRewardsScreen", parent, ScreenIds.DailyRewards);
            var t = s.transform;
            UIComponents.Header("Daily Rewards", t);

            int[] coins = { 100, 150, 200, 250, 300, 350 };
            for (int i = 0; i < 6; i++)
            {
                int col = i % 3, row = i / 3;
                bool claimed = i < 3;
                var card = UIComponents.Card($"Day_{i + 1}", t, 290, 200, goldBorder: !claimed);
                Place(card, new Vector2((col - 1) * 320, row == 0 ? 220 : -20));

                UIComponents.Text("DayLbl", card.transform, $"Day {i + 1}", Theme.FontH2,
                    Theme.TextPrimary, TextAlignmentOptions.Center, 260, 36, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 50);
                MakeIcon("StatusIcon", card.transform, claimed ? SpriteGen.IconCheck : SpriteGen.IconCoin,
                    44, claimed ? Theme.Success : Theme.Gold, Vector2.zero);
                UIComponents.Text("Amt", card.transform, $"+{coins[i]}", Theme.FontH2,
                    Theme.Gold, TextAlignmentOptions.Center, 220, 36, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -50);
            }

            var day7 = UIComponents.Card("Day_7", t, 930, 140);
            Place(day7, new Vector2(0, -225));
            MakeIcon("D7Gift", day7.transform, SpriteGen.IconGift, 64, Theme.Gold, new Vector2(-320, 0));
            UIComponents.Text("D7Title", day7.transform, "Day 7 — Special Reward", Theme.FontTitle,
                Theme.Gold, TextAlignmentOptions.Center, 600, 50, bold: true);

            var claim = UIComponents.PrimaryButton("ClaimBtn", t, "Claim Reward", 420, 62);
            Place(claim.gameObject, new Vector2(0, -350));
        }

        // ════════════════════════════════════════════════════════════════════
        // 17 — COINS & REWARDS
        // ════════════════════════════════════════════════════════════════════
        public static void BuildCoinsRewards(Transform parent)
        {
            var s = BuildScreen<CoinsRewardsScreen>("CoinsRewardsScreen", parent, ScreenIds.CoinsRewards);
            var t = s.transform;
            UIComponents.Header("Coins & Rewards", t);

            UIComponents.Text("BalanceLbl", t, "Your Coins", Theme.FontH2,
                Theme.TextSecondary, TextAlignmentOptions.Center, 400, 36)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 290);
            MakeIcon("CoinHero", t, SpriteGen.IconCoin, 64, Theme.Gold, new Vector2(-180, 225));
            UIComponents.Text("BalanceVal", t, "12,540", 56,
                Theme.Gold, TextAlignmentOptions.Left, 340, 72, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(60, 225);

            MakeListCard(t, "WatchAdCard", 940, 145, new Vector2(0, 60),
                SpriteGen.IconPlay, Theme.Gold, "Watch Ad & Get", "+500 Coins");
            MakeListCard(t, "DailyBonusCard", 940, 145, new Vector2(0, -110),
                SpriteGen.IconTrophy, Theme.Gold, "Daily Bonus", "Claim Now!");
            MakeListCard(t, "InviteCard", 940, 145, new Vector2(0, -280),
                SpriteGen.IconUsers, Theme.Gold, "Invite Friends", "+1,000 Coins");
        }

        // ════════════════════════════════════════════════════════════════════
        // 18 — BOARD SHOP
        // ════════════════════════════════════════════════════════════════════
        public static void BuildBoardShop(Transform parent)
        {
            var s = BuildScreen<BoardShopScreen>("BoardShopScreen", parent, ScreenIds.BoardShop);
            var t = s.transform;
            UIComponents.Header("Board Themes", t);

            var tabs = UIComponents.TabBar("ShopTabs", t, new[] { "Boards", "Pieces", "Themes" }, 680, 52);
            Place(tabs, new Vector2(0, 340));

            (string name, string price, Sprite sprite, Color pCol)[] items = {
                ("Classic", "Owned",    SpriteGen.BoardClassic, Theme.Success),
                ("Marble",  "500",      SpriteGen.BoardMarble,  Theme.TextPrimary),
                ("Royal",   "1,000",    SpriteGen.BoardRoyal,   Theme.Gold),
                ("Galaxy",  "Watch Ad", SpriteGen.BoardGalaxy,  Theme.GoldLight)
            };
            for (int i = 0; i < 4; i++)
            {
                int col = i % 2, row = i / 2;
                var card = UIComponents.Card($"Board_{items[i].name}", t, 460, 340);
                Place(card, new Vector2(col == 0 ? -245 : 245, row == 0 ? 120 : -250));

                var thumb = UIComponents.Rect("Preview", card.transform, 210, 210, Color.white);
                UIComponents.ApplySprite(thumb, items[i].sprite, Color.white, Image.Type.Simple);
                Place(thumb, new Vector2(0, 42));

                UIComponents.Text("Title", card.transform, items[i].name, Theme.FontTitle,
                    Theme.TextPrimary, TextAlignmentOptions.Center, 360, 44, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -88);
                UIComponents.Text("Price", card.transform, items[i].price, Theme.FontH2,
                    items[i].pCol, TextAlignmentOptions.Center, 360, 38, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -132);
                card.AddComponent<Button>().targetGraphic = card.GetComponent<Image>();
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // 19 — PIECE THEME
        // ════════════════════════════════════════════════════════════════════
        public static void BuildPieceTheme(Transform parent)
        {
            var s = BuildScreen<PieceThemeScreen>("PieceThemeScreen", parent, ScreenIds.PieceTheme);
            var t = s.transform;
            UIComponents.Header("Piece Theme", t);

            var tabs = UIComponents.TabBar("PieceTabs", t, new[] { "Boards", "Pieces" }, 520, 52);
            Place(tabs, new Vector2(0, 340));

            (string name, string price, Color tint, Color pCol)[] items = {
                ("Classic", "Owned",    Theme.GoldLight,     Theme.Success),
                ("Royal",   "800",      Theme.Gold,          Theme.TextPrimary),
                ("Crystal", "1,200",    Theme.Info,          Theme.Gold),
                ("Steel",   "Watch Ad", Theme.TextSecondary, Theme.GoldLight)
            };
            for (int i = 0; i < 4; i++)
            {
                int col = i % 2, row = i / 2;
                var card = UIComponents.Card($"Piece_{items[i].name}", t, 460, 340);
                Place(card, new Vector2(col == 0 ? -245 : 245, row == 0 ? 120 : -250));

                MakeIcon("PieceKing", card.transform, SpriteGen.IconKing, 120, items[i].tint, new Vector2(-45, 42));
                MakeIcon("PieceKnight", card.transform, SpriteGen.IconKnight, 96, items[i].tint, new Vector2(45, 34));
                UIComponents.Text("Title", card.transform, items[i].name, Theme.FontTitle,
                    Theme.TextPrimary, TextAlignmentOptions.Center, 360, 44, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -88);
                UIComponents.Text("Price", card.transform, items[i].price, Theme.FontH2,
                    items[i].pCol, TextAlignmentOptions.Center, 360, 38, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -132);
                card.AddComponent<Button>().targetGraphic = card.GetComponent<Image>();
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // 20 — SETTINGS
        // ════════════════════════════════════════════════════════════════════
        public static void BuildSettings(Transform parent)
        {
            var s = BuildScreen<SettingsScreen>("SettingsScreen", parent, ScreenIds.Settings);
            var t = s.transform;
            UIComponents.Header("Settings", t);

            (string label, string val, bool toggle)[] rows = {
                ("Sound & Music", "",        true),
                ("Vibration",     "",        true),
                ("Graphics",      "High >",  false),
                ("Controls",      "Touch >", false),
                ("Language",      "English >", false),
                ("Notifications", "",        true)
            };
            for (int i = 0; i < rows.Length; i++)
            {
                var pos = new Vector2(0, 360 - i * 148);
                MakeListCard(t, $"Set_{rows[i].label}", 940, 128, pos,
                    SpriteGen.IconSettings, Theme.Gold, rows[i].label, rows[i].toggle ? "Enabled" : "Tap to change",
                    rows[i].toggle ? "ON" : rows[i].val,
                    rows[i].toggle ? Theme.Gold : Theme.TextSecondary);
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // 21 — ACHIEVEMENTS
        // ════════════════════════════════════════════════════════════════════
        public static void BuildAchievements(Transform parent)
        {
            var s = BuildScreen<AchievementsScreen>("AchievementsScreen", parent, ScreenIds.Achievements);
            var t = s.transform;
            UIComponents.Header("Achievements", t);

            UIComponents.Text("Unlocked", t, "12 / 36 Unlocked", Theme.FontH2,
                Theme.TextPrimary, TextAlignmentOptions.Center, 400, 40, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 340);
            MakeProgressBar("AchProgress", t, 880, 18, 12f / 36f, new Vector2(0, 290));

            (string title, string sub, string status, Color col, Sprite ic)[] items = {
                ("First Win",       "Win your first match",    "Done", Theme.Success,      SpriteGen.IconCheck),
                ("Win Streak",      "Win 5 matches in a row",  "3/5",  Theme.Gold,         SpriteGen.IconTrophy),
                ("Online Champion", "Win 10 online matches",   "Locked", Theme.TextDisabled, SpriteGen.IconLock),
                ("Rank Up",         "Reach Level 20",          "Locked", Theme.TextDisabled, SpriteGen.IconLock)
            };
            for (int i = 0; i < items.Length; i++)
            {
                MakeListCard(t, $"Ach_{i}", 940, 132, new Vector2(0, 160 - i * 155),
                    items[i].ic, items[i].col, items[i].title, items[i].sub, items[i].status, items[i].col);
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // 22 — SCHEDULED PLAY
        // ════════════════════════════════════════════════════════════════════
        public static void BuildScheduledPlay(Transform parent)
        {
            var s = BuildScreen<ScheduledPlayScreen>("ScheduledPlayScreen", parent, ScreenIds.ScheduledPlay);
            var t = s.transform;
            UIComponents.Header("Scheduled Play", t);

            MakeCircleBadge("CalIcon", t, 110, SpriteGen.IconCalendar, 56, Theme.Gold, new Vector2(0, 290));
            UIComponents.Text("SubTitle", t, "Set Match Date & Time", Theme.FontH2,
                Theme.TextPrimary, TextAlignmentOptions.Center, 500, 40, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 200);

            (string day, string num, bool active)[] dates = {
                ("Thu", "24", false),
                ("Fri", "25", true),
                ("Sat", "26", false)
            };
            for (int i = 0; i < 3; i++)
            {
                var card = UIComponents.Card($"Date_{dates[i].num}", t, 220, 140, goldBorder: dates[i].active);
                if (dates[i].active)
                    UIComponents.ApplySprite(card, SpriteGen.PillGold, Color.white, Image.Type.Sliced);
                Place(card, new Vector2((i - 1) * 260, 80));

                Color tc = dates[i].active ? Theme.BgPrimary : Theme.TextPrimary;
                UIComponents.Text("Day", card.transform, dates[i].day, Theme.FontBody, tc,
                    TextAlignmentOptions.Center, 160, 32, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 26);
                UIComponents.Text("Num", card.transform, dates[i].num, 40, tc,
                    TextAlignmentOptions.Center, 160, 48, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -20);
            }

            MakeListCard(t, "TimeRow", 740, 96, new Vector2(0, -70), SpriteGen.IconCalendar, Theme.Gold, "Time", "06:00 PM", "v");
            MakeListCard(t, "ModeRow", 740, 96, new Vector2(0, -185), SpriteGen.IconShield, Theme.Gold, "Mode", "Online Match", "v");

            var btn = UIComponents.PrimaryButton("ScheduleBtn", t, "Schedule Match", 420, 62);
            Place(btn.gameObject, new Vector2(0, -330));
        }

        // ════════════════════════════════════════════════════════════════════
        // 23 — NOTIFICATIONS
        // ════════════════════════════════════════════════════════════════════
        public static void BuildNotifications(Transform parent)
        {
            var s = BuildScreen<NotificationsScreen>("NotificationsScreen", parent, ScreenIds.Notifications);
            var t = s.transform;
            UIComponents.Header("Notifications", t);

            (Sprite icon, Color col, string title, string sub, string time)[] items = {
                (SpriteGen.IconUsers, Theme.Info,    "Match Invite",   "Arjun K. invited you to play.",     "Now"),
                (SpriteGen.IconCoin,  Theme.Gold,    "Reward Claimed", "You received 200 coins.",           "11 min ago"),
                (SpriteGen.IconBell,  Theme.Info,    "Game Update",    "New features are available!",       "1 hr ago"),
                (SpriteGen.IconCheck, Theme.Success, "Support Update", "Your ticket has been resolved.",    "2 hr ago")
            };
            for (int i = 0; i < items.Length; i++)
            {
                MakeListCard(t, $"Notif_{i}", 940, 136, new Vector2(0, 240 - i * 160),
                    items[i].icon, items[i].col, items[i].title, items[i].sub, items[i].time, Theme.TextDisabled);
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // 24 — SUPPORT
        // ════════════════════════════════════════════════════════════════════
        public static void BuildSupport(Transform parent)
        {
            var s = BuildScreen<SupportScreen>("SupportScreen", parent, ScreenIds.Support);
            var t = s.transform;
            UIComponents.Header("Help & Support", t);

            var card = UIComponents.Card("SupportCard", t, 940, 620);
            Place(card, new Vector2(0, -10));

            UIComponents.Text("CatLbl", card.transform, "Issue Category", Theme.FontSm,
                Theme.TextSecondary, TextAlignmentOptions.Left, 840, 30)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 245);
            var cat = UIComponents.InputField("CategoryField", card.transform, "Gameplay Issue", 840, 58);
            Place(cat.gameObject, new Vector2(0, 200));

            UIComponents.Text("SubLbl", card.transform, "Subject", Theme.FontSm,
                Theme.TextSecondary, TextAlignmentOptions.Left, 840, 30)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 135);
            var sub = UIComponents.InputField("SubjectField", card.transform, "Game not starting", 840, 58);
            Place(sub.gameObject, new Vector2(0, 90));

            UIComponents.Text("DescLbl", card.transform, "Description", Theme.FontSm,
                Theme.TextSecondary, TextAlignmentOptions.Left, 840, 30)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 25);
            var desc = UIComponents.InputField("DescField", card.transform,
                "The game is stuck on loading screen...", 840, 140);
            Place(desc.gameObject, new Vector2(0, -65));

            var attach = UIComponents.SecondaryButton("AttachBtn", card.transform,
                "Attach Screenshot (Optional)", 400, 54);
            Place(attach.gameObject, new Vector2(-220, -210));

            var submit = UIComponents.PrimaryButton("SubmitBtn", card.transform, "+  Submit Ticket", 400, 58);
            Place(submit.gameObject, new Vector2(220, -210));
        }

        // ════════════════════════════════════════════════════════════════════
        // 25 — PRIVACY POLICY
        // ════════════════════════════════════════════════════════════════════
        public static void BuildPrivacyPolicy(Transform parent)
        {
            var s = BuildScreen<PrivacyPolicyScreen>("PrivacyPolicyScreen", parent, ScreenIds.PrivacyPolicy);
            var t = s.transform;
            UIComponents.Header("Privacy Policy", t);

            var card = UIComponents.Card("PolicyCard", t, 940, 680);
            Place(card, new Vector2(0, -25));

            string[] sections = {
                "1.  Information We Collect",
                "2.  How We Use Your Data",
                "3.  Data Storage & Security",
                "4.  Data Sharing",
                "5.  Data Retention",
                "6.  Your Rights",
                "7.  Contact Us"
            };
            for (int i = 0; i < sections.Length; i++)
            {
                var row = UIComponents.Text($"Sec_{i}", card.transform, sections[i], Theme.FontH2,
                    Theme.TextPrimary, TextAlignmentOptions.Left, 840, 54, bold: true);
                row.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 240 - i * 80);
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // 26 — DELETE ACCOUNT
        // ════════════════════════════════════════════════════════════════════
        public static void BuildDeleteAccount(Transform parent)
        {
            var s = BuildScreen<DeleteAccountScreen>("DeleteAccountScreen", parent, ScreenIds.DeleteAccount);
            var t = s.transform;
            UIComponents.Header("Delete Account", t);

            var card = UIComponents.Card("DeleteCard", t, 940, 580);
            Place(card, new Vector2(0, -20));

            string[] bullets = {
                "-  Your profile and account information will be deleted.",
                "-  Your game progress, settings, and preferences will be removed.",
                "-  Your online match history and related data will be deleted."
            };
            for (int i = 0; i < bullets.Length; i++)
            {
                UIComponents.Text($"Bullet_{i}", card.transform, bullets[i], Theme.FontH2,
                    Theme.TextPrimary, TextAlignmentOptions.Left, 840, 58)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 175 - i * 78);
            }

            var confirm = UIComponents.Text("ConfirmCheck", card.transform,
                "[ ]  I understand that this action is permanent and cannot be undone.",
                Theme.FontBody, Theme.TextSecondary, TextAlignmentOptions.Left, 840, 54);
            confirm.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -75);

            var del = UIComponents.DangerButton("DeleteBtn", card.transform,
                "Request Account Deletion", 480, 64);
            Place(del.gameObject, new Vector2(0, -185));
        }

        // ════════════════════════════════════════════════════════════════════
        // 27 — CONNECTION ERROR
        // ════════════════════════════════════════════════════════════════════
        public static void BuildConnectionError(Transform parent)
        {
            var s = BuildScreen<ConnectionErrorScreen>("ConnectionErrorScreen", parent, ScreenIds.ConnectionError);
            var t = s.transform;

            MakeCircleBadge("ErrRing", t, 180, SpriteGen.IconWifiErr, 86, Theme.Error, new Vector2(0, 140));
            UIComponents.Text("Title", t, "Connection Error", 48, Theme.TextPrimary,
                TextAlignmentOptions.Center, 700, 60, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -10);
            UIComponents.Text("Desc", t,
                "Unable to connect to the server.\nPlease check your internet connection and try again.",
                Theme.FontH2, Theme.TextSecondary, TextAlignmentOptions.Center, 820, 80)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -95);

            var retry = UIComponents.PrimaryButton("RetryBtn", t, "Retry", 360, 62);
            Place(retry.gameObject, new Vector2(0, -220));
        }

        // ════════════════════════════════════════════════════════════════════
        // 28 — UPDATE PROMPT
        // ════════════════════════════════════════════════════════════════════
        public static void BuildUpdatePrompt(Transform parent)
        {
            var s = BuildScreen<UpdatePromptScreen>("UpdatePromptScreen", parent, ScreenIds.UpdatePrompt);
            var t = s.transform;

            MakeGlow("UpdateGlow", t, 420, new Vector2(0, 140), 0.7f);
            MakeCircleBadge("UpdateIcon", t, 170, SpriteGen.IconDownload, 82, Theme.Gold, new Vector2(0, 140));

            UIComponents.Text("Title", t, "Update Available", 48, Theme.TextPrimary,
                TextAlignmentOptions.Center, 700, 60, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -10);
            UIComponents.Text("Desc", t,
                "A new version of VKing is ready\nwith new features and improvements.",
                Theme.FontH2, Theme.TextSecondary, TextAlignmentOptions.Center, 760, 80)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -95);

            var update = UIComponents.PrimaryButton("UpdateBtn", t, "Update Now", 380, 62);
            Place(update.gameObject, new Vector2(0, -220));
        }

        // ════════════════════════════════════════════════════════════════════
        // 29 — GAMEPLAY HUD
        // ════════════════════════════════════════════════════════════════════
        public static void BuildGameplayHUD(Transform parent)
        {
            var s = BuildScreen<GameplayHUDScreen>("GameplayHUDScreen", parent, ScreenIds.GameplayHUD);
            var t = s.transform;
            s.GetComponent<Image>().color = Theme.Transparent;

            // Opponent card (top-left)
            var oppBar = UIComponents.Card("OpponentBar", t, 480, 86);
            Place(oppBar, new Vector2(-240, 820));
            MakeCircleBadge("OppAvatar", oppBar.transform, 58, SpriteGen.IconKnight, 30, Theme.Gold, new Vector2(-195, 0));
            UIComponents.Text("OppName", oppBar.transform, "Arjun K.  1420", Theme.FontBody,
                Theme.TextPrimary, TextAlignmentOptions.Left, 220, 34, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(-30, 0);
            UIComponents.Text("OppClock", oppBar.transform, "09:58", Theme.FontH2,
                Theme.Gold, TextAlignmentOptions.Right, 110, 34, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(165, 0);

            // Player card (bottom-left)
            var plyBar = UIComponents.Card("PlayerBar", t, 480, 86);
            Place(plyBar, new Vector2(-240, -820));
            MakeCircleBadge("PlyAvatar", plyBar.transform, 58, SpriteGen.IconKing, 30, Theme.Gold, new Vector2(-195, 0));
            UIComponents.Text("PlyName", plyBar.transform, "Vignesh  1450", Theme.FontBody,
                Theme.TextPrimary, TextAlignmentOptions.Left, 220, 34, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(-30, 0);
            UIComponents.Text("PlyClock", plyBar.transform, "09:36", Theme.FontH2,
                Theme.Gold, TextAlignmentOptions.Right, 110, 34, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(165, 0);

            // Pause button (top-right)
            var pause = MakeCircleLabel("PauseBtn", t, 64, "||", 26, Theme.Gold, new Vector2(440, 820));
            pause.AddComponent<Button>().targetGraphic = pause.GetComponent<Image>();
        }

        // ════════════════════════════════════════════════════════════════════
        // 30 — CONFIRM MODAL
        // ════════════════════════════════════════════════════════════════════
        public static void BuildConfirmModal(Transform parent)
        {
            var s = BuildScreen<VKingModal>("ConfirmModal", parent, ScreenIds.ConfirmModal);
            var t = s.transform;
            s.GetComponent<Image>().color = Theme.Transparent;
            UIComponents.StretchRect("Overlay", t, Theme.ModalOverlay);

            var card = UIComponents.Card("ModalCard", t, 700, 360);
            Place(card, Vector2.zero);

            UIComponents.Text("ModalTitle", card.transform, "Confirm Action", Theme.FontTitle,
                Theme.TextPrimary, TextAlignmentOptions.Center, 600, 50, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 95);
            UIComponents.Text("ModalMsg", card.transform, "Are you sure you want to continue?",
                Theme.FontH2, Theme.TextSecondary, TextAlignmentOptions.Center, 600, 60)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 15);

            var confirm = UIComponents.PrimaryButton("ConfirmBtn", card.transform, "Confirm", 260, 58);
            Place(confirm.gameObject, new Vector2(150, -95));
            var cancel = UIComponents.SecondaryButton("CancelBtn", card.transform, "Cancel", 260, 58);
            Place(cancel.gameObject, new Vector2(-150, -95));
        }
    }
}
#endif
