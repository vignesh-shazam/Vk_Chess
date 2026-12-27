#if UNITY_EDITOR
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VKing.UI;
using VKing.UI.Screens;

namespace VKing.Editor.UIBuilder
{
    /// <summary>
    /// Builds all 29 VKing screen panels for landscape 1920x1080,
    /// matching the VKing Chess black-and-gold UI/UX design.
    /// Origin (0,0) = screen centre. Right = +x, Up = +y.
    /// </summary>
    public static class ScreenFactory
    {
        const float W = Theme.RefW;   // 1920
        const float H = Theme.RefH;   // 1080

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
            hpRt.sizeDelta = new Vector2(1100, 440);
            hpRt.anchoredPosition = new Vector2(0, -45);
            var kingCG = heroPieces.GetComponent<CanvasGroup>();

            MakeIcon("QueenFarL",  heroPieces.transform, SpriteGen.SplashQueen,  135, new Color(0.75f, 0.65f, 0.50f, 0.65f), new Vector2(-410, -85));
            MakeIcon("KnightFarR", heroPieces.transform, SpriteGen.SplashKnight, 130, new Color(0.75f, 0.65f, 0.50f, 0.65f), new Vector2(410, -90));
            MakeIcon("QueenL",     heroPieces.transform, SpriteGen.SplashQueen,  205, new Color(0.92f, 0.84f, 0.70f, 0.90f), new Vector2(-245, -55));
            MakeIcon("KnightR",    heroPieces.transform, SpriteGen.SplashKnight, 195, new Color(0.92f, 0.84f, 0.70f, 0.90f), new Vector2(245, -60));
            MakeIcon("KingPiece",  heroPieces.transform, SpriteGen.SplashKing,   360, Color.white, Vector2.zero);

            // 4. Floating golden bokeh particles (soft glow sprites, CanvasGroup attached)
            var particles = new RectTransform[16];
            for (int i = 0; i < 16; i++)
            {
                var p = new GameObject($"Particle_{i}", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                p.transform.SetParent(t, false);
                var prt = p.GetComponent<RectTransform>();
                float sz = Random.Range(10f, 24f);
                prt.sizeDelta = new Vector2(sz, sz);
                prt.anchoredPosition = new Vector2(Random.Range(-840f, 840f), Random.Range(-420f, 380f));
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
            lpRt.anchoredPosition = new Vector2(0, -48);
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
            lgRt.sizeDelta = new Vector2(960, 96);
            lgRt.anchoredPosition = new Vector2(0, 64);
            var loadCG = loadGroup.GetComponent<CanvasGroup>();

            var loadLbl = UIComponents.Text("LoadingLabel", loadGroup.transform, "Loading...",
                Theme.FontBody, Theme.TextSecondary, TextAlignmentOptions.Left, 300, 34);
            loadLbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(-315, 24);

            var sliderGO = new GameObject("LoadingBar", typeof(RectTransform), typeof(Slider));
            sliderGO.transform.SetParent(loadGroup.transform, false);
            var sRt = sliderGO.GetComponent<RectTransform>();
            sRt.sizeDelta = new Vector2(920, 18); sRt.anchoredPosition = new Vector2(0, -10);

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
            pctTmp.GetComponent<RectTransform>().anchoredPosition = new Vector2(390, 24);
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
        // 02–04 — ONBOARDING SCREENS
        // ════════════════════════════════════════════════════════════════════
        public static void BuildOnboarding(Transform parent)
        {
            BuildOnboardingOne(parent, ScreenIds.Onboarding1, 0,
                SpriteGen.IconKing, "Play Chess Your Way",
                "Offline, Online, or with Friends anytime.", "Next  >");
            BuildOnboardingOne(parent, ScreenIds.Onboarding2, 1,
                SpriteGen.IconTrophy, "Compete & Rank Up",
                "Climb the leaderboards and prove your skills.", "Next  >");
            BuildOnboardingOne(parent, ScreenIds.Onboarding3, 2,
                SpriteGen.IconGift, "Earn Rewards",
                "Win matches, complete tasks and collect exclusive items.", "Get Started  >");
        }

        static void BuildOnboardingOne(Transform parent, string screenId, int activeIdx,
            Sprite iconSprite, string title, string desc, string btnLabel)
        {
            var s = BuildScreen<OnboardingScreen>(screenId, parent, screenId);
            var t = s.transform;

            // Left hero panel with radial gold glow
            MakeGlow("HeroGlow", t, 560, new Vector2(-340, 20), 0.7f);
            var heroCard = UIComponents.Card("HeroCard", t, 540, 540);
            Place(heroCard, new Vector2(-340, 20));
            MakeIcon("HeroIcon", heroCard.transform, iconSprite, 240, Theme.Gold, Vector2.zero);

            // Right content column
            var titleTxt = UIComponents.Text("Title", t, title, 52, Theme.TextPrimary,
                TextAlignmentOptions.Left, 680, 120, bold: true);
            titleTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(360, 130);

            var descTxt = UIComponents.Text("Desc", t, desc, 24, Theme.TextSecondary,
                TextAlignmentOptions.Left, 640, 90);
            descTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(340, 15);

            // 3 indicator dots
            var dots = new GameObject("Dots", typeof(RectTransform));
            dots.transform.SetParent(t, false);
            dots.GetComponent<RectTransform>().anchoredPosition = new Vector2(100, -70);
            for (int i = 0; i < 3; i++)
            {
                bool active = i == activeIdx;
                var d = UIComponents.Rect($"Dot_{i}", dots.transform, active ? 28 : 12, 12,
                    active ? Theme.Gold : Theme.TextDisabled);
                UIComponents.ApplySprite(d, active ? SpriteGen.PillGold : SpriteGen.CircleDarkGold,
                    active ? Color.white : Theme.TextDisabled, active ? Image.Type.Sliced : Image.Type.Simple);
                Place(d, new Vector2((i - 1) * 32, 0));
            }

            var nextBtn = UIComponents.PrimaryButton("NextBtn", t, btnLabel, 340, 62);
            Place(nextBtn.gameObject, new Vector2(190, -170));

            var skipBtn = UIComponents.SecondaryButton("SkipBtn", t, "Skip", 160, 48);
            Place(skipBtn.gameObject, new Vector2(780, 460));
        }

        // ════════════════════════════════════════════════════════════════════
        // 05 — HOME DASHBOARD
        // ════════════════════════════════════════════════════════════════════
        public static void BuildHome(Transform parent)
        {
            var s = BuildScreen<HomeScreen>("HomeScreen", parent, ScreenIds.Home);
            var t = s.transform;

            // Top bar
            var topBar = UIComponents.Rect("TopBar", t, W, 88, Theme.Alpha(Theme.BgSurface, 0.9f));
            var tbrt = topBar.GetComponent<RectTransform>();
            tbrt.anchorMin = new Vector2(0, 1); tbrt.anchorMax = new Vector2(1, 1);
            tbrt.pivot = new Vector2(0.5f, 1);
            tbrt.sizeDelta = new Vector2(0, 88);
            tbrt.anchoredPosition = Vector2.zero;

            MakeCircleBadge("Avatar", topBar.transform, 56, SpriteGen.IconKing, 30, Theme.Gold, new Vector2(-860, 0));
            var nameTxt = UIComponents.Text("PlayerName", topBar.transform, "Vignesh", Theme.FontH2,
                Theme.TextPrimary, TextAlignmentOptions.Left, 240, 34, bold: true);
            nameTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(-700, 12);
            var lvlTxt = UIComponents.Text("PlayerLevel", topBar.transform, "Level 12", Theme.FontSm,
                Theme.Gold, TextAlignmentOptions.Left, 200, 26);
            lvlTxt.GetComponent<RectTransform>().anchoredPosition = new Vector2(-720, -14);

            var coins = UIComponents.CoinBadge(topBar.transform, "12,540");
            Place(coins, new Vector2(720, 0));

            var bell = MakeCircleBadge("NotifBtn", topBar.transform, 50, SpriteGen.IconBell, 24, Theme.Gold, new Vector2(860, 0));
            bell.AddComponent<Button>().targetGraphic = bell.GetComponent<Image>();

            // Left column: Hero + Primary Play Chess CTA
            MakeGlow("HomeGlow", t, 560, new Vector2(-430, 40), 0.65f);
            MakeIcon("Crown", t, SpriteGen.IconCrown, 78, Theme.Gold, new Vector2(-430, 230));
            var brand = UIComponents.Text("BrandTitle", t, "VKing", 74, Theme.Gold,
                TextAlignmentOptions.Center, 520, 90, bold: true);
            brand.GetComponent<RectTransform>().anchoredPosition = new Vector2(-430, 145);
            var sub = UIComponents.Text("BrandSub", t, "C H E S S", 22, Theme.TextPrimary,
                TextAlignmentOptions.Center, 400, 36, bold: true);
            sub.GetComponent<RectTransform>().anchoredPosition = new Vector2(-430, 90);
            MakeIcon("HeroKing", t, SpriteGen.IconKing, 150, Theme.GoldLight, new Vector2(-430, -30));

            var playBtn = UIComponents.PrimaryButton("PlayChessBtn", t, "Play Chess", 460, 72);
            Place(playBtn.gameObject, new Vector2(-430, -215));

            // Right column: 3x2 quick action cards (Offline, Online, Scheduled, Friends, Rewards, Shop)
            string[] labels = { "Offline", "Online", "Scheduled", "Friends", "Rewards", "Shop" };
            Sprite[] icons  = {
                SpriteGen.IconKing, SpriteGen.IconShield, SpriteGen.IconCalendar,
                SpriteGen.IconUsers, SpriteGen.IconGift, SpriteGen.IconCoin
            };
            for (int i = 0; i < 6; i++)
            {
                int col = i % 3;
                int row = i / 3;
                float cx = 190 + (col - 1) * 265;
                float cy = 95 - row * 225;
                var card = UIComponents.Card($"Quick_{labels[i]}", t, 240, 195);
                Place(card, new Vector2(cx, cy));
                MakeCircleBadge("IconBg", card.transform, 82, icons[i], 42, Theme.Gold, new Vector2(0, 26));
                var lbl = UIComponents.Text("Label", card.transform, labels[i], Theme.FontH2,
                    Theme.TextPrimary, TextAlignmentOptions.Center, 210, 40, bold: true);
                lbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -56);
                card.AddComponent<Button>().targetGraphic = card.GetComponent<Image>();
            }

            // Bottom NavBar
            UIComponents.BottomNavBar(t,
                new[] { "Home", "History", "Play", "Social", "Profile" },
                new[] { ScreenIds.Home, ScreenIds.GameHistory, ScreenIds.PlayModes, ScreenIds.Friends, ScreenIds.Profile });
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
                int col = i % 2, row = i / 2;
                var pos = new Vector2(col == 0 ? -380 : 380, row == 0 ? 110 : -150);
                MakeListCard(t, $"Mode_{modes[i].title}", 700, 180, pos,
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
                int col = i % 2, row = i / 2;
                var pos = new Vector2(col == 0 ? -380 : 380, row == 0 ? 110 : -150);
                MakeListCard(t, $"Diff_{i}", 700, 180, pos,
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
                MakeListCard(t, $"Hist_{i}", 1180, 128, new Vector2(0, 220 - i * 150),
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

            var leftCard = UIComponents.Card("ProfileCard", t, 580, 580);
            Place(leftCard, new Vector2(-420, -20));
            MakeCircleBadge("Avatar", leftCard.transform, 170, SpriteGen.IconKing, 86, Theme.Gold, new Vector2(0, 140));
            UIComponents.Text("Name", leftCard.transform, "Vignesh", 40, Theme.TextPrimary,
                TextAlignmentOptions.Center, 400, 52, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 10);
            UIComponents.Text("Level", leftCard.transform, "Level 12", Theme.FontH2, Theme.Gold,
                TextAlignmentOptions.Center, 300, 38, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -38);
            MakeProgressBar("XPBar", leftCard.transform, 440, 22, 0.735f, new Vector2(0, -105));
            UIComponents.Text("XPText", leftCard.transform, "7,350 / 10,000 XP", Theme.FontSm,
                Theme.TextSecondary, TextAlignmentOptions.Center, 300, 30)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -145);

            var statsCard = UIComponents.Card("StatsCard", t, 760, 260);
            Place(statsCard, new Vector2(320, 140));
            (string val, string lbl, Color col)[] stats = {
                ("152", "Wins",   Theme.Success),
                ("48",  "Losses", Theme.Error),
                ("12",  "Draws",  Theme.TextSecondary)
            };
            for (int i = 0; i < 3; i++)
            {
                float sx = (i - 1) * 230;
                UIComponents.Text($"StatV_{i}", statsCard.transform, stats[i].val, 52, stats[i].col,
                    TextAlignmentOptions.Center, 180, 66, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(sx, 26);
                UIComponents.Text($"StatL_{i}", statsCard.transform, stats[i].lbl, Theme.FontH2,
                    Theme.TextSecondary, TextAlignmentOptions.Center, 180, 36)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(sx, -40);
            }

            var editBtn = UIComponents.PrimaryButton("EditProfileBtn", t, "Edit Profile", 350, 62);
            Place(editBtn.gameObject, new Vector2(130, -120));
            var achBtn = UIComponents.SecondaryButton("AchievementsBtn", t, "Achievements", 350, 62);
            Place(achBtn.gameObject, new Vector2(510, -120));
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
                MakeListCard(t, $"Friend_{i}", 1180, 128, new Vector2(0, 175 - i * 150),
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
                var card = UIComponents.Card($"LB_{i}", t, 1180, 108, rows[i].highlight || i < 3);
                Place(card, new Vector2(0, 210 - i * 124));
                MakeCircleLabel("Rank", card.transform, 78, rows[i].rank, 32,
                    rows[i].highlight ? Theme.Gold : Theme.TextPrimary, new Vector2(-530, 0));
                UIComponents.Text("Title", card.transform, rows[i].name, Theme.FontH2,
                    Theme.TextPrimary, TextAlignmentOptions.Left, 500, 36, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(-210, 12);
                UIComponents.Text("Sub", card.transform, rows[i].highlight ? "You" : "Ranked Player", Theme.FontSm,
                    Theme.TextSecondary, TextAlignmentOptions.Left, 400, 28)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(-260, -16);
                UIComponents.Text("Elo", card.transform, rows[i].elo, Theme.FontH2,
                    Theme.Gold, TextAlignmentOptions.Right, 140, 40, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(500, 0);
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
                var card = UIComponents.Card($"Day_{i + 1}", t, 310, 180, goldBorder: !claimed);
                Place(card, new Vector2((col - 1) * 350, row == 0 ? 190 : -20));

                UIComponents.Text("DayLbl", card.transform, $"Day {i + 1}", Theme.FontH2,
                    Theme.TextPrimary, TextAlignmentOptions.Center, 260, 36, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 50);
                MakeIcon("StatusIcon", card.transform, claimed ? SpriteGen.IconCheck : SpriteGen.IconCoin,
                    44, claimed ? Theme.Success : Theme.Gold, Vector2.zero);
                UIComponents.Text("Amt", card.transform, $"+{coins[i]}", Theme.FontH2,
                    Theme.Gold, TextAlignmentOptions.Center, 220, 36, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -50);
            }

            var day7 = UIComponents.Card("Day_7", t, 1010, 130);
            Place(day7, new Vector2(0, -210));
            MakeIcon("D7Gift", day7.transform, SpriteGen.IconGift, 64, Theme.Gold, new Vector2(-340, 0));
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

            MakeListCard(t, "WatchAdCard", 1100, 140, new Vector2(0, 60),
                SpriteGen.IconPlay, Theme.Gold, "Watch Ad & Get", "+500 Coins");
            MakeListCard(t, "DailyBonusCard", 1100, 140, new Vector2(0, -105),
                SpriteGen.IconTrophy, Theme.Gold, "Daily Bonus", "Claim Now!");
            MakeListCard(t, "InviteCard", 1100, 140, new Vector2(0, -270),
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
                var card = UIComponents.Card($"Board_{items[i].name}", t, 560, 280);
                Place(card, new Vector2(col == 0 ? -310 : 310, row == 0 ? 110 : -200));

                var thumb = UIComponents.Rect("Preview", card.transform, 210, 210, Color.white);
                UIComponents.ApplySprite(thumb, items[i].sprite, Color.white, Image.Type.Simple);
                Place(thumb, new Vector2(-140, 0));

                UIComponents.Text("Title", card.transform, items[i].name, Theme.FontTitle,
                    Theme.TextPrimary, TextAlignmentOptions.Left, 240, 48, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(120, 30);
                UIComponents.Text("Price", card.transform, items[i].price, Theme.FontH2,
                    items[i].pCol, TextAlignmentOptions.Left, 240, 40, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(120, -24);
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
                var card = UIComponents.Card($"Piece_{items[i].name}", t, 560, 280);
                Place(card, new Vector2(col == 0 ? -310 : 310, row == 0 ? 110 : -200));

                MakeIcon("PieceKing", card.transform, SpriteGen.IconKing, 120, items[i].tint, new Vector2(-160, 0));
                MakeIcon("PieceKnight", card.transform, SpriteGen.IconKnight, 96, items[i].tint, new Vector2(-75, -10));
                UIComponents.Text("Title", card.transform, items[i].name, Theme.FontTitle,
                    Theme.TextPrimary, TextAlignmentOptions.Left, 240, 48, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(120, 30);
                UIComponents.Text("Price", card.transform, items[i].price, Theme.FontH2,
                    items[i].pCol, TextAlignmentOptions.Left, 240, 40, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(120, -24);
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
                int col = i % 2, row = i / 2;
                var pos = new Vector2(col == 0 ? -380 : 380, 175 - row * 155);
                MakeListCard(t, $"Set_{rows[i].label}", 700, 128, pos,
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
                MakeListCard(t, $"Ach_{i}", 1180, 124, new Vector2(0, 150 - i * 145),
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
                MakeListCard(t, $"Notif_{i}", 1180, 128, new Vector2(0, 220 - i * 150),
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

            var card = UIComponents.Card("SupportCard", t, 1100, 560);
            Place(card, new Vector2(0, -10));

            UIComponents.Text("CatLbl", card.transform, "Issue Category", Theme.FontSm,
                Theme.TextSecondary, TextAlignmentOptions.Left, 980, 30)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 225);
            var cat = UIComponents.InputField("CategoryField", card.transform, "Gameplay Issue", 980, 56);
            Place(cat.gameObject, new Vector2(0, 180));

            UIComponents.Text("SubLbl", card.transform, "Subject", Theme.FontSm,
                Theme.TextSecondary, TextAlignmentOptions.Left, 980, 30)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 120);
            var sub = UIComponents.InputField("SubjectField", card.transform, "Game not starting", 980, 56);
            Place(sub.gameObject, new Vector2(0, 75));

            UIComponents.Text("DescLbl", card.transform, "Description", Theme.FontSm,
                Theme.TextSecondary, TextAlignmentOptions.Left, 980, 30)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 15);
            var desc = UIComponents.InputField("DescField", card.transform,
                "The game is stuck on loading screen...", 980, 130);
            Place(desc.gameObject, new Vector2(0, -70));

            var attach = UIComponents.SecondaryButton("AttachBtn", card.transform,
                "Attach Screenshot (Optional)", 440, 52);
            Place(attach.gameObject, new Vector2(-270, -195));

            var submit = UIComponents.PrimaryButton("SubmitBtn", card.transform, "+  Submit Ticket", 440, 58);
            Place(submit.gameObject, new Vector2(270, -195));
        }

        // ════════════════════════════════════════════════════════════════════
        // 25 — PRIVACY POLICY
        // ════════════════════════════════════════════════════════════════════
        public static void BuildPrivacyPolicy(Transform parent)
        {
            var s = BuildScreen<PrivacyPolicyScreen>("PrivacyPolicyScreen", parent, ScreenIds.PrivacyPolicy);
            var t = s.transform;
            UIComponents.Header("Privacy Policy", t);

            var card = UIComponents.Card("PolicyCard", t, 1180, 660);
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
                    Theme.TextPrimary, TextAlignmentOptions.Left, 1060, 54, bold: true);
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

            var card = UIComponents.Card("DeleteCard", t, 1060, 560);
            Place(card, new Vector2(0, -20));

            string[] bullets = {
                "-  Your profile and account information will be deleted.",
                "-  Your game progress, settings, and preferences will be removed.",
                "-  Your online match history and related data will be deleted."
            };
            for (int i = 0; i < bullets.Length; i++)
            {
                UIComponents.Text($"Bullet_{i}", card.transform, bullets[i], Theme.FontH2,
                    Theme.TextPrimary, TextAlignmentOptions.Left, 940, 52)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 175 - i * 75);
            }

            var confirm = UIComponents.Text("ConfirmCheck", card.transform,
                "[ ]  I understand that this action is permanent and cannot be undone.",
                Theme.FontBody, Theme.TextSecondary, TextAlignmentOptions.Left, 940, 54);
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
            var oppBar = UIComponents.Card("OpponentBar", t, 460, 86);
            Place(oppBar, new Vector2(-690, 465));
            MakeCircleBadge("OppAvatar", oppBar.transform, 58, SpriteGen.IconKnight, 30, Theme.Gold, new Vector2(-185, 0));
            UIComponents.Text("OppName", oppBar.transform, "Arjun K.  1420", Theme.FontBody,
                Theme.TextPrimary, TextAlignmentOptions.Left, 220, 34, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(-20, 0);
            UIComponents.Text("OppClock", oppBar.transform, "09:58", Theme.FontH2,
                Theme.Gold, TextAlignmentOptions.Right, 110, 34, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(155, 0);

            // Player card (bottom-left)
            var plyBar = UIComponents.Card("PlayerBar", t, 460, 86);
            Place(plyBar, new Vector2(-690, -465));
            MakeCircleBadge("PlyAvatar", plyBar.transform, 58, SpriteGen.IconKing, 30, Theme.Gold, new Vector2(-185, 0));
            UIComponents.Text("PlyName", plyBar.transform, "Vignesh  1450", Theme.FontBody,
                Theme.TextPrimary, TextAlignmentOptions.Left, 220, 34, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(-20, 0);
            UIComponents.Text("PlyClock", plyBar.transform, "09:36", Theme.FontH2,
                Theme.Gold, TextAlignmentOptions.Right, 110, 34, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(155, 0);

            // Pause button (top-right)
            var pause = MakeCircleLabel("PauseBtn", t, 64, "||", 26, Theme.Gold, new Vector2(880, 465));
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
