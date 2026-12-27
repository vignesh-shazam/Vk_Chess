#if UNITY_EDITOR
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VKing.UI;
using VKing.UI.Components;
using VKing.UI.Screens;

namespace VKing.Editor.UIBuilder
{
    public static partial class ScreenFactory
    {
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 01 â€” SPLASH SCREEN
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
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

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 02 â€” HOME DASHBOARD
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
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

            // 5. Quick Access 2x2 Grid (Rewards, Leaderboard, Shop, Settings) â€” NO bottom nav bar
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

    }
}
#endif
