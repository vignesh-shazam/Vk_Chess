#if UNITY_EDITOR
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VKing.UI;
using VKing.UI.Screens;

namespace VKing.Editor.UIBuilder
{
    /// <summary>
    /// Builds all 29 VKing screen panels for landscape 1920x1080.
    /// Origin (0,0) = screen centre. Right = +x, Up = +y.
    /// Safe content area: x in [-880, +880], y in [-460, +460].
    /// Header occupies top 72px. Bottom nav occupies bottom 68px where used.
    /// </summary>
    public static class ScreenFactory
    {
        const float W  = Theme.RefW;   // 1920
        const float H  = Theme.RefH;   // 1080
        const float CX = 0f;           // screen centre X
        const float CY = 0f;           // screen centre Y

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

        /// <summary>Place a child at exact anchored position in a fixed-size parent.</summary>
        static void Place(GameObject go, Vector2 pos)
        {
            go.GetComponent<RectTransform>().anchoredPosition = pos;
        }

        /// <summary>Stretch a child to fill its parent.</summary>
        static void Stretch(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>Anchor to top edge, full width, given height.</summary>
        static void AnchorTop(GameObject go, float h)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot     = new Vector2(0.5f, 1);
            rt.sizeDelta = new Vector2(0, h);
            rt.offsetMin = new Vector2(0, rt.offsetMin.y);
            rt.offsetMax = new Vector2(0, rt.offsetMax.y);
        }

        /// <summary>Anchor to bottom edge, full width, given height.</summary>
        static void AnchorBottom(GameObject go, float h)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(1, 0);
            rt.pivot     = new Vector2(0.5f, 0);
            rt.sizeDelta = new Vector2(0, h);
            rt.anchoredPosition = Vector2.zero;
        }

        // ════════════════════════════════════════════════════════════════════
        // 01 — SPLASH SCREEN
        // ════════════════════════════════════════════════════════════════════
        public static void BuildSplash(Transform parent)
        {
            var s = BuildScreen<SplashScreen>("SplashScreen", parent, ScreenIds.Splash);
            var t = s.transform;

            // Screen fade overlay (black, starts alpha=1, fades out on play)
            var fadeGO = new GameObject("ScreenFade", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            fadeGO.transform.SetParent(t, false);
            Stretch(fadeGO);
            fadeGO.GetComponent<Image>().color = Color.black;
            var fadeCG = fadeGO.GetComponent<CanvasGroup>();
            fadeCG.alpha = 1f;
            fadeCG.blocksRaycasts = false;

            // Dark gradient background - top half
            var bgTop = new GameObject("BgTop", typeof(RectTransform), typeof(Image));
            bgTop.transform.SetParent(t, false);
            var bgTopRt = bgTop.GetComponent<RectTransform>();
            bgTopRt.anchorMin = new Vector2(0, 0.45f); bgTopRt.anchorMax = Vector2.one;
            bgTopRt.offsetMin = bgTopRt.offsetMax = Vector2.zero;
            bgTop.GetComponent<Image>().color = new Color(0.03f, 0.04f, 0.06f, 1f);

            var bgBot = new GameObject("BgBottom", typeof(RectTransform), typeof(Image));
            bgBot.transform.SetParent(t, false);
            var bgBotRt = bgBot.GetComponent<RectTransform>();
            bgBotRt.anchorMin = Vector2.zero; bgBotRt.anchorMax = new Vector2(1, 0.45f);
            bgBotRt.offsetMin = bgBotRt.offsetMax = Vector2.zero;
            bgBot.GetComponent<Image>().color = new Color(0.04f, 0.03f, 0.02f, 1f);

            // Ambient gold glow circle
            var glow = new GameObject("Glow", typeof(RectTransform), typeof(Image));
            glow.transform.SetParent(t, false);
            var glowRt = glow.GetComponent<RectTransform>();
            glowRt.anchorMin = new Vector2(0.5f, 0.5f); glowRt.anchorMax = new Vector2(0.5f, 0.5f);
            glowRt.sizeDelta = new Vector2(700, 700);
            glowRt.anchoredPosition = new Vector2(0, 20);
            glow.GetComponent<Image>().color = Theme.Alpha(Theme.Gold, 0.04f);

            // King chess piece (centre, large)
            MakeGlyph("KingPiece", t, "♚", 220, Theme.Gold, new Vector2(0, 30));

            // Knight pieces flanking
            MakeGlyph("KnightL", t, "♞", 130, Theme.Alpha(Theme.TextDisabled, 0.5f), new Vector2(-280, -20));
            MakeGlyph("KnightR", t, "♞", 130, Theme.Alpha(Theme.TextDisabled, 0.5f), new Vector2( 280, -20));

            // King glow (animated by SplashScreenAnimator)
            var kingGlow = new GameObject("KingGlow", typeof(RectTransform), typeof(Image));
            kingGlow.transform.SetParent(t, false);
            var kgRt = kingGlow.GetComponent<RectTransform>();
            kgRt.anchorMin = new Vector2(0.5f, 0.5f); kgRt.anchorMax = new Vector2(0.5f, 0.5f);
            kgRt.sizeDelta = new Vector2(400, 400); kgRt.anchoredPosition = new Vector2(0, 30);
            kingGlow.GetComponent<Image>().color = Theme.Alpha(Theme.Gold, 0f);

            // Floating particles
            var particles = new RectTransform[10];
            for (int i = 0; i < particles.Length; i++)
            {
                var p = new GameObject("P" + i, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                p.transform.SetParent(t, false);
                float sz = UnityEngine.Random.Range(3f, 8f);
                var prt = p.GetComponent<RectTransform>();
                prt.anchorMin = new Vector2(0.5f, 0.5f); prt.anchorMax = new Vector2(0.5f, 0.5f);
                prt.sizeDelta = new Vector2(sz, sz);
                prt.anchoredPosition = new Vector2(UnityEngine.Random.Range(-700f, 700f), UnityEngine.Random.Range(-350f, 350f));
                p.GetComponent<Image>().color = Theme.Alpha(Theme.Gold, 0.5f);
                p.GetComponent<CanvasGroup>().alpha = 0.5f;
                particles[i] = prt;
            }

            // Logo area (top centre)
            var logoPanel = new GameObject("LogoPanel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            logoPanel.transform.SetParent(t, false);
            var lpRt = logoPanel.GetComponent<RectTransform>();
            lpRt.anchorMin = new Vector2(0.5f, 0.5f); lpRt.anchorMax = new Vector2(0.5f, 0.5f);
            lpRt.sizeDelta = new Vector2(600, 300); lpRt.anchoredPosition = new Vector2(0, 310);
            logoPanel.GetComponent<Image>().color = new Color(0.06f, 0.05f, 0.02f, 0.85f);
            var logoCG = logoPanel.GetComponent<CanvasGroup>(); logoCG.alpha = 0f;

            // Crown above logo
            MakeGlyph("CrownTop", logoPanel.transform, "♔", 44, Theme.Gold, new Vector2(0, 110));

            // Try real logo sprite
            const string logoPath = "Assets/VKing/Art/Branding/VKing_SplashLogo.png";
            var logoSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(logoPath);
            var logoGO = new GameObject("Logo", typeof(RectTransform), typeof(Image));
            logoGO.transform.SetParent(logoPanel.transform, false);
            var logoRt = logoGO.GetComponent<RectTransform>();
            logoRt.anchorMin = new Vector2(0.5f, 0.5f); logoRt.anchorMax = new Vector2(0.5f, 0.5f);
            logoRt.sizeDelta = new Vector2(480, 100); logoRt.anchoredPosition = new Vector2(0, 20);
            var logoImg = logoGO.GetComponent<Image>();
            if (logoSprite != null)
            {
                logoImg.sprite = logoSprite; logoImg.preserveAspect = true; logoImg.color = Color.white;
            }
            else
            {
                logoImg.color = Color.clear;
                MakeText("LogoText", logoPanel.transform, "VKing", 72, Color.white, FontStyles.Bold,
                    TextAlignmentOptions.Center, new Vector2(540, 100), new Vector2(0, 20));
            }
            // Tagline
            MakeText("Tagline", logoPanel.transform, "— Rule Every Move —", Theme.FontSm,
                Theme.TextSecondary, FontStyles.Normal, TextAlignmentOptions.Center,
                new Vector2(560, 36), new Vector2(0, -60));

            // Loading section (bottom)
            var loadRoot = new GameObject("LoadingSection", typeof(RectTransform), typeof(CanvasGroup));
            loadRoot.transform.SetParent(t, false);
            var lrRt = loadRoot.GetComponent<RectTransform>();
            lrRt.anchorMin = new Vector2(0.5f, 0.5f); lrRt.anchorMax = new Vector2(0.5f, 0.5f);
            lrRt.sizeDelta = new Vector2(800, 120); lrRt.anchoredPosition = new Vector2(0, -370);
            var loadCG = loadRoot.GetComponent<CanvasGroup>(); loadCG.alpha = 0f;

            MakeGlyph("Crown", loadRoot.transform, "♔", 28, Theme.Gold, new Vector2(-320, 46));
            MakeText("LoadLabel", loadRoot.transform, "Loading...", Theme.FontSm,
                Theme.TextSecondary, FontStyles.Normal, TextAlignmentOptions.Center,
                new Vector2(800, 36), new Vector2(0, 46));

            var barBg = new GameObject("BarBg", typeof(RectTransform), typeof(Image));
            barBg.transform.SetParent(loadRoot.transform, false);
            var bbRt = barBg.GetComponent<RectTransform>();
            bbRt.anchorMin = new Vector2(0.5f, 0.5f); bbRt.anchorMax = new Vector2(0.5f, 0.5f);
            bbRt.sizeDelta = new Vector2(760, 12); bbRt.anchoredPosition = new Vector2(0, 0);
            barBg.GetComponent<Image>().color = new Color(0.1f, 0.1f, 0.08f, 1f);

            var fillGO = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGO.transform.SetParent(barBg.transform, false);
            var fillRt = fillGO.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = new Vector2(0f, 1f);
            fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;
            var fillImg = fillGO.GetComponent<Image>(); fillImg.color = Theme.Gold;

            var slider = barBg.AddComponent<Slider>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f; slider.maxValue = 1f; slider.value = 0f;
            slider.interactable = false; slider.fillRect = fillRt;
            SetField(s, "_loadingBar", slider);

            MakeText("PctText", loadRoot.transform, "0%", Theme.FontSm,
                Theme.Gold, FontStyles.Normal, TextAlignmentOptions.Right,
                new Vector2(760, 30), new Vector2(0, -26));
            var pctTmp = loadRoot.transform.Find("PctText").GetComponent<TextMeshProUGUI>();
            pctTmp.enableWordWrapping = false;
            SetField(s, "_percentText", pctTmp);

            MakeText("Version", loadRoot.transform, "v0.1.0", Theme.FontXs,
                Theme.TextDisabled, FontStyles.Normal, TextAlignmentOptions.Center,
                new Vector2(760, 24), new Vector2(0, -52));

            // Attach animator and wire all refs
            var anim = s.gameObject.AddComponent<SplashScreenAnimator>();
            SetField(anim, "_logoGroup",      logoCG);
            SetField(anim, "_logoTransform",  logoPanel.GetComponent<RectTransform>());
            SetField(anim, "_logoGlow",       kingGlow.GetComponent<Image>());
            SetField(anim, "_taglineGroup",   logoCG);
            SetField(anim, "_loadingGroup",   loadCG);
            SetField(anim, "_barFillImage",   fillImg);
            SetField(anim, "_particles",      particles);
            SetField(anim, "_screenFade",     fadeCG);
            SetField(s,    "_animator",       anim);

            Debug.Log("[UIBuilder] Built: SplashScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 02-04 — ONBOARDING
        // ════════════════════════════════════════════════════════════════════
        static void OnboardingSlide(Transform parent, string screenId,
            string title, string body, string icon, bool isFinal, int dotIndex)
        {
            var s = BuildScreen<OnboardingScreen>(screenId, parent, screenId);
            var t = s.transform;

            // Icon - large centred glyph
            MakeGlyph("Icon", t, icon, 120, Theme.Gold, new Vector2(0, 240));

            // Title
            MakeText("Title", t, title, Theme.FontTitle, Theme.TextPrimary,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(900, 60), new Vector2(0, 130));

            // Body text
            MakeText("Body", t, body, Theme.FontBody, Theme.TextSecondary,
                FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(900, 80), new Vector2(0, 50));

            // Progress dots
            var dots = new GameObject("Dots", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            dots.transform.SetParent(t, false);
            var drt = dots.GetComponent<RectTransform>();
            drt.anchorMin = new Vector2(0.5f, 0.5f); drt.anchorMax = new Vector2(0.5f, 0.5f);
            drt.sizeDelta = new Vector2(80, 14); drt.anchoredPosition = new Vector2(0, -60);
            var hlg = dots.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10; hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false; hlg.childControlHeight = false;
            for (int d = 0; d < 3; d++)
                UIComponents.Rect("Dot" + d, dots.transform, 12, 12,
                    d == dotIndex ? Theme.Gold : Theme.Alpha(Theme.Gold, 0.3f));

            // Next / Get Started
            var btn = UIComponents.PrimaryButton(isFinal ? "GetStartedBtn" : "NextBtn", t,
                isFinal ? "Get Started  →" : "Next  →", 300, 56);
            btn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -160);

            if (!isFinal)
            {
                var skip = UIComponents.SecondaryButton("SkipBtn", t, "Skip", 160, 44);
                skip.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -240);
            }

            Debug.Log("[UIBuilder] Built: " + screenId);
        }

        public static void BuildOnboarding(Transform parent)
        {
            OnboardingSlide(parent, ScreenIds.Onboarding1,
                "Master Chess Anywhere",
                "Play offline against AI, challenge friends online,\nor join ranked matches worldwide.",
                "♟", false, 0);
            OnboardingSlide(parent, ScreenIds.Onboarding2,
                "Compete & Rise the Ranks",
                "Climb the global leaderboard, earn ELO rating,\nand prove your chess mastery.",
                "🏆", false, 1);
            OnboardingSlide(parent, ScreenIds.Onboarding3,
                "Earn Rewards Daily",
                "Complete daily challenges, collect coins,\nand unlock premium board themes.",
                "🎁", true, 2);
        }

        // ════════════════════════════════════════════════════════════════════
        // 05 — HOME SCREEN
        // ════════════════════════════════════════════════════════════════════
        public static void BuildHome(Transform parent)
        {
            var s = BuildScreen<HomeScreen>("HomeScreen", parent, ScreenIds.Home);
            var t = s.transform;

            // ── Top bar ──────────────────────────────────────────────────────
            var topBar = new GameObject("TopBar", typeof(RectTransform), typeof(Image));
            topBar.transform.SetParent(t, false);
            AnchorTop(topBar, 72);
            topBar.GetComponent<Image>().color = Theme.BgElevated;

            // Logo / title left
            MakeText("Logo", topBar.transform, "♛  VKing Chess", Theme.FontH2,
                Theme.Gold, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(400, 72), new Vector2(-720, 0));
            // Coin badge right
            var coin = UIComponents.CoinBadge(topBar.transform, "🪙  1,250");
            coin.GetComponent<RectTransform>().anchorMin = new Vector2(1, 0.5f);
            coin.GetComponent<RectTransform>().anchorMax = new Vector2(1, 0.5f);
            coin.GetComponent<RectTransform>().anchoredPosition = new Vector2(-100, 0);
            // Notification bell
            MakeText("Bell", topBar.transform, "🔔", 24, Theme.TextSecondary,
                FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(50, 50), new Vector2(-40, 0));
            // Profile avatar right
            var avatar = UIComponents.Rect("Avatar", topBar.transform, 48, 48, Theme.Gold);
            avatar.GetComponent<RectTransform>().anchorMin = new Vector2(1, 0.5f);
            avatar.GetComponent<RectTransform>().anchorMax = new Vector2(1, 0.5f);
            avatar.GetComponent<RectTransform>().anchoredPosition = new Vector2(-20, 0);
            MakeText("AvatarInitial", avatar.transform, "P", Theme.FontBody, Theme.BgPrimary,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(48, 48), Vector2.zero);

            // ── Daily reward banner ───────────────────────────────────────────
            var banner = UIComponents.Rect("DailyBanner", t, 1600, 60, Theme.Alpha(Theme.Gold, 0.12f));
            banner.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 320);
            MakeText("BannerTxt", banner.transform, "🎁  Daily Reward Available!  Tap to claim your bonus.",
                Theme.FontSm, Theme.Gold, FontStyles.Normal, TextAlignmentOptions.Center,
                new Vector2(1560, 60), Vector2.zero);
            banner.AddComponent<Button>();

            // ── Main PLAY button ──────────────────────────────────────────────
            var playBtn = UIComponents.PrimaryButton("PlayBtn", t, "▶  Play Chess", 480, 72);
            playBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 215);

            // ── Mode cards (3 across) ─────────────────────────────────────────
            string[] modeLabels = { "⚡  Quick Match", "🤖  vs AI", "👥  With Friends" };
            string[] modeIds    = { ScreenIds.Matchmaking, ScreenIds.Difficulty, ScreenIds.PlayModes };
            for (int i = 0; i < 3; i++)
            {
                var c = UIComponents.Card("Card_" + modeLabels[i], t, 480, 100);
                c.GetComponent<RectTransform>().anchoredPosition = new Vector2(-480 + i * 480, 70);
                MakeText("Mode", c.transform, modeLabels[i], Theme.FontBody, Theme.TextPrimary,
                    FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(460, 100), Vector2.zero);
                c.AddComponent<Button>();
            }

            // ── Secondary rows (3 feature cards) ─────────────────────────────
            var featureData = new[]{
                ("📅  Schedule Match", ScreenIds.ScheduledPlay),
                ("🏆  Leaderboard",    ScreenIds.Leaderboard),
                ("🎁  Rewards",        ScreenIds.DailyRewards),
            };
            for (int i = 0; i < featureData.Length; i++)
            {
                var c = UIComponents.Card("FCard_" + i, t, 580, 72);
                c.GetComponent<RectTransform>().anchoredPosition = new Vector2(-580 + i * 580, -55);
                MakeText("FLbl", c.transform, featureData[i].Item1, Theme.FontSm, Theme.TextPrimary,
                    FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(560, 72), Vector2.zero);
                c.AddComponent<Button>();
            }

            // ── Bottom nav ────────────────────────────────────────────────────
            UIComponents.BottomNavBar(t,
                new[]{ "🏠 Home", "👥 Friends", "🎁 Rewards", "🛒 Shop", "👤 Profile" },
                new[]{ ScreenIds.Home, ScreenIds.Friends, ScreenIds.DailyRewards,
                       ScreenIds.BoardShop, ScreenIds.Profile });

            Debug.Log("[UIBuilder] Built: HomeScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 06 — PLAY MODES
        // ════════════════════════════════════════════════════════════════════
        public static void BuildPlayModes(Transform parent)
        {
            var s = BuildScreen<PlayModesScreen>("PlayModesScreen", parent, ScreenIds.PlayModes);
            var t = s.transform;
            UIComponents.Header("Select Game Mode", t);

            var modes = new[]{
                ("⚡ Quick Match",      "Find an opponent instantly",         ScreenIds.Matchmaking),
                ("🤖 vs AI",            "Train against computer",              ScreenIds.Difficulty),
                ("🏠 Create Room",      "Host a private game",                 ScreenIds.PlayModes),
                ("🔑 Join Room",        "Enter a room code",                   ScreenIds.PlayModes),
                ("📅 Scheduled Match",  "Book a match in advance",             ScreenIds.ScheduledPlay),
            };
            for (int i = 0; i < modes.Length; i++)
            {
                var c = UIComponents.Card("Mode_" + i, t, 1600, 100);
                c.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 320 - i * 120);
                MakeText("Title",    c.transform, modes[i].Item1, Theme.FontBody, Theme.Gold,
                    FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(500, 100), new Vector2(-500, 0));
                MakeText("SubTitle", c.transform, modes[i].Item2, Theme.FontSm, Theme.TextSecondary,
                    FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(800, 100), new Vector2(100, 0));
                MakeText("Arrow",    c.transform, "›", Theme.FontTitle, Theme.Gold,
                    FontStyles.Normal, TextAlignmentOptions.Right, new Vector2(100, 100), new Vector2(720, 0));
                c.AddComponent<Button>();
            }
            Debug.Log("[UIBuilder] Built: PlayModesScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 07 — DIFFICULTY
        // ════════════════════════════════════════════════════════════════════
        public static void BuildDifficulty(Transform parent)
        {
            var s = BuildScreen<DifficultyScreen>("DifficultyScreen", parent, ScreenIds.Difficulty);
            var t = s.transform;
            UIComponents.Header("Choose Difficulty", t);

            var diff = new[]{
                ("🟢", "Easy",     "Great for beginners",                Theme.Success),
                ("🟡", "Medium",   "Casual play",                        Theme.Warning),
                ("🟠", "Advanced", "Requires strategy",                  Theme.Warning),
                ("🔴", "Hard",     "Challenging opponent",               Theme.Error),
                ("⚫", "Master",   "Only for expert players",           Theme.TextDisabled),
            };
            for (int i = 0; i < diff.Length; i++)
            {
                var c = UIComponents.Card("Diff_" + diff[i].Item2, t, 1400, 90);
                c.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 310 - i * 110);
                MakeGlyph("Dot", c.transform, diff[i].Item1, 28, diff[i].Item4, new Vector2(-620, 0));
                MakeText("Name", c.transform, diff[i].Item2, Theme.FontBody, Theme.TextPrimary,
                    FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(300, 90), new Vector2(-420, 0));
                MakeText("Desc", c.transform, diff[i].Item3, Theme.FontSm, Theme.TextSecondary,
                    FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(700, 90), new Vector2(60, 0));
                c.AddComponent<Button>();
            }
            var startBtn = UIComponents.PrimaryButton("StartBtn", t, "▶  Start Game", 400, 60);
            startBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -430);
            Debug.Log("[UIBuilder] Built: DifficultyScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 08 — MATCHMAKING
        // ════════════════════════════════════════════════════════════════════
        public static void BuildMatchmaking(Transform parent)
        {
            var s = BuildScreen<MatchmakingScreen>("MatchmakingScreen", parent, ScreenIds.Matchmaking);
            var t = s.transform;
            UIComponents.Header("Finding Opponent", t);

            MakeGlyph("ChessIcon", t, "♟", 80, Theme.Alpha(Theme.Gold, 0.6f), new Vector2(0, 180));
            MakeText("Status", t, "Searching for a suitable opponent...", Theme.FontH2,
                Theme.TextPrimary, FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(900, 60), new Vector2(0, 60));
            MakeText("SubStatus", t, "Average wait: ~15 seconds", Theme.FontSm,
                Theme.TextSecondary, FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(800, 40), new Vector2(0, -10));

            var spinner = UIComponents.Rect("SpinnerRing", t, 120, 120, Theme.Alpha(Theme.Gold, 0.2f));
            spinner.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -100);
            MakeGlyph("SpinnerIcon", spinner.transform, "⟳", 60, Theme.Gold, Vector2.zero);

            MakeText("Timer", t, "00:00", Theme.FontTitle, Theme.Gold,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(300, 60), new Vector2(0, -220));
            UIComponents.SecondaryButton("CancelBtn", t, "Cancel", 300, 56)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -330);
            Debug.Log("[UIBuilder] Built: MatchmakingScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 09 — GAME RESULT
        // ════════════════════════════════════════════════════════════════════
        public static void BuildGameResult(Transform parent)
        {
            var s = BuildScreen<GameResultScreen>("GameResultScreen", parent, ScreenIds.GameResult);
            var t = s.transform;

            MakeGlyph("Trophy", t, "🏆", 90, Theme.Gold, new Vector2(0, 350));
            MakeText("ResultTitle", t, "Victory!", Theme.FontTitle, Theme.Gold,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(700, 70), new Vector2(0, 260));
            MakeText("SubTitle", t, "Checkmate in 24 moves", Theme.FontH2,
                Theme.TextSecondary, FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(700, 50), new Vector2(0, 190));

            // Stats card
            var stats = UIComponents.Card("StatsCard", t, 800, 120);
            stats.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 60);
            MakeText("S1", stats.transform, "Accuracy", Theme.FontXs, Theme.TextSecondary,
                FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(240, 120), new Vector2(-240, 0));
            MakeText("V1", stats.transform, "88%", Theme.FontTitle, Theme.Gold,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(240, 120), new Vector2(-240, -30));
            MakeText("S2", stats.transform, "Duration", Theme.FontXs, Theme.TextSecondary,
                FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(240, 120), new Vector2(0, 0));
            MakeText("V2", stats.transform, "12:34", Theme.FontTitle, Theme.Gold,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(240, 120), new Vector2(0, -30));
            MakeText("S3", stats.transform, "Earned", Theme.FontXs, Theme.TextSecondary,
                FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(240, 120), new Vector2(240, 0));
            MakeText("V3", stats.transform, "+25 🪙", Theme.FontTitle, Theme.Gold,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(240, 120), new Vector2(240, -30));

            // Ad offer card
            var adCard = UIComponents.Card("AdCard", t, 800, 72);
            adCard.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -100);
            MakeText("AdTxt", adCard.transform, "▶  Watch Ad  →  Earn +40 bonus coins",
                Theme.FontSm, Theme.TextSecondary, FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(760, 72), Vector2.zero);
            adCard.AddComponent<Button>();

            UIComponents.PrimaryButton("RematchBtn", t, "🔁  Rematch", 300, 56)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(-200, -230);
            UIComponents.SecondaryButton("HomeBtn", t, "🏠  Home", 300, 56)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(200, -230);
            UIComponents.SecondaryButton("AnalyzeBtn", t, "📊  Analyze", 300, 56)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -330);
            Debug.Log("[UIBuilder] Built: GameResultScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 10 — PAUSE MENU
        // ════════════════════════════════════════════════════════════════════
        public static void BuildPauseMenu(Transform parent)
        {
            var s = BuildScreen<PauseMenuScreen>("PauseMenuScreen", parent, ScreenIds.PauseMenu);
            var t = s.transform;
            // Semi-transparent overlay
            var overlay = UIComponents.StretchRect("Overlay", t, Theme.Alpha(Color.black, 0.6f));

            var card = UIComponents.Card("PauseCard", t, 560, 580);
            card.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
            MakeText("Title", card.transform, "Game Paused", Theme.FontH2, Theme.TextPrimary,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(520, 60), new Vector2(0, 240));

            var btns = new[]{ ("▶  Resume","Resume"), ("↺  Restart","Restart"),
                ("⚙  Settings","Settings"), ("↩  Replay","Replay"),
                ("🏳  Surrender","Surrender"), ("🏠  Exit","Exit") };
            for (int i = 0; i < btns.Length; i++)
            {
                var b = UIComponents.SecondaryButton("Btn_" + btns[i].Item2, card.transform, btns[i].Item1, 480, 56);
                b.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 160 - i * 72);
            }
            Debug.Log("[UIBuilder] Built: PauseMenuScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 11 — REPLAY
        // ════════════════════════════════════════════════════════════════════
        public static void BuildReplay(Transform parent)
        {
            var s = BuildScreen<ReplayScreen>("ReplayScreen", parent, ScreenIds.Replay);
            var t = s.transform;
            UIComponents.Header("Game Replay", t);

            // Board placeholder (left side)
            var board = UIComponents.Rect("Board", t, 800, 800, Theme.BgCard);
            board.GetComponent<RectTransform>().anchoredPosition = new Vector2(-480, -20);
            MakeText("BoardLbl", board.transform, "♛\nChess Board", Theme.FontBody,
                Theme.TextDisabled, FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(760, 100), Vector2.zero);

            // Right panel: moves list + controls
            var panel = UIComponents.Card("InfoPanel", t, 700, 800);
            panel.GetComponent<RectTransform>().anchoredPosition = new Vector2(560, -20);

            MakeText("MoveTtl", panel.transform, "Move History", Theme.FontSm, Theme.TextSecondary,
                FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(660, 40), new Vector2(0, 360));

            MakeText("MoveCount", panel.transform, "Move 1 / 24", Theme.FontH2, Theme.TextPrimary,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(660, 48), new Vector2(0, 280));

            var ctrlRow = new GameObject("Controls", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            ctrlRow.transform.SetParent(panel.transform, false);
            ctrlRow.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -330);
            ctrlRow.GetComponent<RectTransform>().sizeDelta = new Vector2(640, 60);
            ctrlRow.GetComponent<HorizontalLayoutGroup>().spacing = 12;
            ctrlRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            foreach (var lbl in new[]{ "|◀", "◀", "▶", "▶|" })
                UIComponents.SecondaryButton("Ctrl_" + lbl, ctrlRow.transform, lbl, 130, 52);

            Debug.Log("[UIBuilder] Built: ReplayScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 12 — GAME HISTORY
        // ════════════════════════════════════════════════════════════════════
        public static void BuildGameHistory(Transform parent)
        {
            var s = BuildScreen<GameHistoryScreen>("GameHistoryScreen", parent, ScreenIds.GameHistory);
            var t = s.transform;
            UIComponents.Header("Game History", t);

            UIComponents.TabBar("FilterTabs", t, new[]{ "All Games", "Wins", "Losses", "Draws" }, 700, 44)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 400);

            var (_, content) = UIComponents.ScrollList("HistoryList", t, 60, 60, 160, 20);
            var results = new[]{ ("Win", Theme.Success, "vs Magnus K.  |  24 moves  |  Blitz"),
                                  ("Loss", Theme.Error,  "vs Arjun P.    |  31 moves  |  Rapid"),
                                  ("Draw", Theme.Warning,"vs Priya S.    |  50 moves  |  Classical"),
                                  ("Win", Theme.Success, "vs Bot Hard    |  18 moves  |  Bullet"),
                                  ("Win", Theme.Success, "vs Rahul M.    |  27 moves  |  Blitz") };
            foreach (var r in results)
            {
                var row = UIComponents.Card("Row_" + r.Item1, content, W - 120, 90);
                MakeText("Result", row.transform, r.Item1, Theme.FontBody, r.Item2,
                    FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(120, 90), new Vector2(-700, 0));
                MakeText("Detail", row.transform, r.Item3, Theme.FontSm, Theme.TextSecondary,
                    FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(1000, 90), new Vector2(0, 0));
                UIComponents.SecondaryButton("Replay", row.transform, "Replay", 160, 44)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(700, 0);
            }
            Debug.Log("[UIBuilder] Built: GameHistoryScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 13 — PLAYER PROFILE
        // ════════════════════════════════════════════════════════════════════
        public static void BuildProfile(Transform parent)
        {
            var s = BuildScreen<PlayerProfileScreen>("PlayerProfileScreen", parent, ScreenIds.Profile);
            var t = s.transform;
            UIComponents.Header("My Profile", t);

            // Profile card (left)
            var card = UIComponents.Card("ProfileCard", t, 700, 500);
            card.GetComponent<RectTransform>().anchoredPosition = new Vector2(-480, -30);

            // Avatar circle
            var avatar = UIComponents.Rect("AvatarBg", card.transform, 120, 120, Theme.Gold);
            avatar.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 160);
            MakeText("AvatarInitial", avatar.transform, "P", 48, Theme.BgPrimary,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(120, 120), Vector2.zero);

            MakeText("Username", card.transform, "Player", Theme.FontH2, Theme.TextPrimary,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(660, 48), new Vector2(0, 70));
            MakeText("Level", card.transform, "Level 7  •  Rating: 1480 ELO", Theme.FontSm,
                Theme.TextSecondary, FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(660, 36), new Vector2(0, 20));
            MakeText("Status", card.transform, "🟢  Online", Theme.FontXs, Theme.Success,
                FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(660, 30), new Vector2(0, -20));

            UIComponents.PrimaryButton("EditBtn", card.transform, "Edit Profile", 300, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -100);
            UIComponents.SecondaryButton("ShareBtn", card.transform, "Share", 300, 44)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -170);

            // Stats (right)
            var statsPanel = UIComponents.Card("StatsPanel", t, 900, 500);
            statsPanel.GetComponent<RectTransform>().anchoredPosition = new Vector2(460, -30);

            MakeText("StatsTtl", statsPanel.transform, "Statistics", Theme.FontH2, Theme.TextPrimary,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(860, 50), new Vector2(0, 215));

            var stats = new[]{ ("Wins","42"), ("Losses","18"), ("Draws","7"), ("Win Rate","67%") };
            for (int i = 0; i < stats.Length; i++)
            {
                int row = i / 2, col = i % 2;
                var sc = UIComponents.Card("Stat" + i, statsPanel.transform, 390, 100);
                sc.GetComponent<RectTransform>().anchoredPosition = new Vector2(-200 + col * 400, 100 - row * 130);
                MakeText("Val", sc.transform, stats[i].Item2, 36, Theme.Gold,
                    FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(370, 55), new Vector2(0, 15));
                MakeText("Lbl", sc.transform, stats[i].Item1, Theme.FontXs, Theme.TextSecondary,
                    FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(370, 32), new Vector2(0, -25));
            }

            UIComponents.SecondaryButton("AchievementsBtn", statsPanel.transform, "🏆  Achievements", 400, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -200);

            Debug.Log("[UIBuilder] Built: PlayerProfileScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 14 — FRIENDS
        // ════════════════════════════════════════════════════════════════════
        public static void BuildFriends(Transform parent)
        {
            var s = BuildScreen<FriendsScreen>("FriendsScreen", parent, ScreenIds.Friends);
            var t = s.transform;
            UIComponents.Header("Friends & Social", t);

            UIComponents.TabBar("FriendsTabs", t, new[]{ "My Friends (12)", "Requests (3)", "Discover" }, 700, 44)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(-400, 390);

            UIComponents.InputField("Search", t, "🔍  Search by username...", 700, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(400, 390);

            UIComponents.PrimaryButton("AddFriendBtn", t, "Add Friend", 240, 48)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(850, 390);

            var (_, content) = UIComponents.ScrollList("FriendsList", t, 40, 40, 160, 20);
            var friends = new[]{ ("Magnus K.", "1980 ELO", "🟢"), ("Arjun P.", "1650 ELO", "🟡"),
                                  ("Priya S.", "1420 ELO", "🔴"), ("Rahul M.", "1550 ELO", "🟢") };
            foreach (var f in friends)
            {
                var row = UIComponents.Card("FR_" + f.Item1, content, W - 80, 80);
                MakeText("Status", row.transform, f.Item3, 20, Theme.TextSecondary,
                    FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(50, 80), new Vector2(-880, 0));
                MakeText("Name", row.transform, f.Item1, Theme.FontBody, Theme.TextPrimary,
                    FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(400, 80), new Vector2(-660, 0));
                MakeText("ELO", row.transform, f.Item2, Theme.FontSm, Theme.Gold,
                    FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(300, 80), new Vector2(-200, 0));
                UIComponents.PrimaryButton("Challenge", row.transform, "Challenge", 200, 44)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(700, 0);
            }
            Debug.Log("[UIBuilder] Built: FriendsScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 15 — LEADERBOARD
        // ════════════════════════════════════════════════════════════════════
        public static void BuildLeaderboard(Transform parent)
        {
            var s = BuildScreen<LeaderboardScreen>("LeaderboardScreen", parent, ScreenIds.Leaderboard);
            var t = s.transform;
            UIComponents.Header("Leaderboard", t);

            UIComponents.TabBar("LBTabs", t, new[]{ "Global", "Regional", "Friends" }, 500, 44)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 390);

            // Top 3 podium
            var podiumData = new[]{ ("2nd", "Arjun P.", "1820"), ("1st", "Magnus K.", "2140"), ("3rd", "Priya S.", "1760") };
            var podiumX = new float[]{ -350, 0, 350 };
            var podiumH = new float[]{ 160, 220, 130 };
            var podiumC = new Color[]{ Theme.TextSecondary, Theme.Gold, new Color(0.8f, 0.6f, 0.3f, 1f) };
            for (int i = 0; i < 3; i++)
            {
                var pod = UIComponents.Rect("Pod" + i, t, 240, podiumH[i], podiumC[i]);
                pod.GetComponent<RectTransform>().anchoredPosition = new Vector2(podiumX[i], 180 + podiumH[i] * 0.5f - 110);
                MakeText("Rank", pod.transform, podiumData[i].Item1, Theme.FontSm, Theme.BgPrimary,
                    FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(240, 36), new Vector2(0, podiumH[i] * 0.5f + 20));
                MakeText("Name", pod.transform, podiumData[i].Item2, Theme.FontSm, Theme.TextPrimary,
                    FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(240, 30), new Vector2(0, podiumH[i] * 0.5f + 50));
                MakeText("ELO",  pod.transform, podiumData[i].Item3 + " ELO", Theme.FontXs, Theme.Gold,
                    FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(240, 24), new Vector2(0, podiumH[i] * 0.5f + 78));
            }

            var (_, content) = UIComponents.ScrollList("PlayerList", t, 40, 40, 440, 20);
            for (int i = 0; i < 7; i++)
            {
                var row = UIComponents.Card("LBRow" + i, content, W - 80, 72);
                MakeText("Rank", row.transform, "#" + (i + 4), Theme.FontBody,
                    Theme.TextSecondary, FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(100, 72), new Vector2(-880, 0));
                MakeText("Name", row.transform, "Player " + (i + 4), Theme.FontBody,
                    Theme.TextPrimary, FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(500, 72), new Vector2(-600, 0));
                MakeText("ELO", row.transform, (1700 - i * 50) + " ELO", Theme.FontBody,
                    Theme.Gold, FontStyles.Normal, TextAlignmentOptions.Right, new Vector2(300, 72), new Vector2(760, 0));
            }
            Debug.Log("[UIBuilder] Built: LeaderboardScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 16 — DAILY REWARDS
        // ════════════════════════════════════════════════════════════════════
        public static void BuildDailyRewards(Transform parent)
        {
            var s = BuildScreen<DailyRewardsScreen>("DailyRewardsScreen", parent, ScreenIds.DailyRewards);
            var t = s.transform;
            UIComponents.Header("Daily Rewards", t);

            MakeText("StreakTitle", t, "🔥  Day 3 Streak  🔥", Theme.FontTitle, Theme.Gold,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(900, 60), new Vector2(0, 360));
            MakeText("StreakSub", t, "Keep logging in daily to increase your streak bonus!",
                Theme.FontSm, Theme.TextSecondary, FontStyles.Normal, TextAlignmentOptions.Center,
                new Vector2(900, 36), new Vector2(0, 300));

            // 7-day streak dots
            var dotsRow = new GameObject("StreakDots", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            dotsRow.transform.SetParent(t, false);
            dotsRow.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 220);
            dotsRow.GetComponent<RectTransform>().sizeDelta = new Vector2(600, 56);
            var dhlg = dotsRow.GetComponent<HorizontalLayoutGroup>();
            dhlg.spacing = 12; dhlg.childAlignment = TextAnchor.MiddleCenter;
            dhlg.childControlWidth = false; dhlg.childControlHeight = false;
            for (int d = 0; d < 7; d++)
                UIComponents.Rect("Day" + d, dotsRow.transform, 56, 56, d < 3 ? Theme.Gold : Theme.Alpha(Theme.Gold, 0.25f));

            // Free reward card
            var free = UIComponents.Card("FreeCard", t, 740, 130);
            free.GetComponent<RectTransform>().anchoredPosition = new Vector2(-400, 60);
            MakeText("FreeTitle", free.transform, "🪙  Free: +25 Coins", Theme.FontH2, Theme.Success,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(700, 50), new Vector2(0, 25));
            UIComponents.PrimaryButton("ClaimFree", free.transform, "Claim Now", 320, 48)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -30);

            // Ad reward card
            var ad = UIComponents.Card("AdCard", t, 740, 130);
            ad.GetComponent<RectTransform>().anchoredPosition = new Vector2(400, 60);
            MakeText("AdTitle", ad.transform, "▶  Watch Ad: +100 Coins", Theme.FontH2, Theme.Gold,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(700, 50), new Vector2(0, 25));
            UIComponents.SecondaryButton("WatchAd", ad.transform, "Watch Ad", 320, 48)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -30);

            // Coming up row
            MakeText("ComingUp", t, "Tomorrow's Reward: 🪙 +50 Coins", Theme.FontSm,
                Theme.TextSecondary, FontStyles.Normal, TextAlignmentOptions.Center,
                new Vector2(900, 36), new Vector2(0, -130));

            UIComponents.SecondaryButton("HistoryBtn", t, "Reward History", 300, 48)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -300);

            Debug.Log("[UIBuilder] Built: DailyRewardsScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 17 — COINS & REWARDS
        // ════════════════════════════════════════════════════════════════════
        public static void BuildCoinsRewards(Transform parent)
        {
            var s = BuildScreen<CoinsRewardsScreen>("CoinsRewardsScreen", parent, ScreenIds.CoinsRewards);
            var t = s.transform;
            UIComponents.Header("Coins & Rewards", t);

            var balCard = UIComponents.Card("BalCard", t, 600, 140);
            balCard.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 320);
            MakeText("BalTitle", balCard.transform, "🪙  Your Balance", Theme.FontSm, Theme.TextSecondary,
                FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(560, 40), new Vector2(0, 35));
            MakeText("Balance", balCard.transform, "12,540", 52, Theme.Gold,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(560, 60), new Vector2(0, -20));

            var actions = new[]{
                ("▶  Watch Ad", "+50 🪙", true),
                ("🎁  Daily Reward", "+25 🪙", false),
                ("👥  Invite Friends", "+1,000 🪙", false),
                ("🏆  Win a Ranked Match", "+75 🪙", false),
            };
            for (int i = 0; i < actions.Length; i++)
            {
                int row = i / 2, col = i % 2;
                var c = UIComponents.Card("Act" + i, t, 870, 100);
                c.GetComponent<RectTransform>().anchoredPosition = new Vector2(-440 + col * 880, 100 - row * 130);
                MakeText("Act", c.transform, actions[i].Item1, Theme.FontBody, Theme.TextPrimary,
                    FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(500, 100), new Vector2(-200, 0));
                MakeText("Reward", c.transform, actions[i].Item2, Theme.FontBody, Theme.Gold,
                    FontStyles.Bold, TextAlignmentOptions.Right, new Vector2(300, 100), new Vector2(240, 0));
                c.AddComponent<Button>();
            }
            Debug.Log("[UIBuilder] Built: CoinsRewardsScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 18 — BOARD SHOP
        // ════════════════════════════════════════════════════════════════════
        public static void BuildBoardShop(Transform parent)
        {
            var s = BuildScreen<BoardShopScreen>("BoardShopScreen", parent, ScreenIds.BoardShop);
            var t = s.transform;
            UIComponents.Header("Board & Theme Shop", t);

            UIComponents.CoinBadge(t, "🪙  1,250")
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(800, 390);

            UIComponents.TabBar("ShopTabs", t, new[]{ "Boards", "Pieces", "Bundles" }, 500, 44)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(-600, 390);

            var themes = new[]{
                ("Classic Wood", "Owned", "#3DB87A"),
                ("Royal Gold",   "▶ Ad Trial", "#E5B85C"),
                ("Crystal Ice",  "▶ Ad Trial", "#4A8FD9"),
                ("Dark Fantasy", "▶ Ad Trial", "#9B59B6"),
                ("Neon Circuit", "▶ Ad Trial", "#00CFC1"),
                ("Marble Elite", "🪙 500", "#E5B85C"),
            };
            for (int i = 0; i < themes.Length; i++)
            {
                int row = i / 3, col = i % 3;
                var c = UIComponents.Card("Theme_" + i, t, 580, 220);
                c.GetComponent<RectTransform>().anchoredPosition = new Vector2(-580 + col * 580, 130 - row * 260);
                MakeGlyph("Board", c.transform, "♟", 56, Theme.Hex(themes[i].Item3), new Vector2(0, 50));
                MakeText("Name", c.transform, themes[i].Item1, Theme.FontSm, Theme.TextPrimary,
                    FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(540, 36), new Vector2(0, -20));
                MakeText("Status", c.transform, themes[i].Item2, Theme.FontXs, Theme.Hex(themes[i].Item3),
                    FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(540, 28), new Vector2(0, -58));
                c.AddComponent<Button>();
            }
            Debug.Log("[UIBuilder] Built: BoardShopScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 19 — PIECE THEME
        // ════════════════════════════════════════════════════════════════════
        public static void BuildPieceTheme(Transform parent)
        {
            var s = BuildScreen<PieceThemeScreen>("PieceThemeScreen", parent, ScreenIds.PieceTheme);
            var t = s.transform;
            UIComponents.Header("Piece Themes", t);

            var pieces = new[]{
                ("Classic",   "♟", "#F0F2F8"),
                ("Marble",    "♟", "#90CAF9"),
                ("Royal Gold","♟", "#E5B85C"),
                ("Steel",     "♟", "#78909C"),
                ("Shadow",    "♟", "#9C27B0"),
                ("Crystal",   "♟", "#00BCD4"),
            };
            for (int i = 0; i < pieces.Length; i++)
            {
                int row = i / 3, col = i % 3;
                var c = UIComponents.Card("Piece_" + i, t, 580, 200);
                c.GetComponent<RectTransform>().anchoredPosition = new Vector2(-580 + col * 580, 110 - row * 240);
                MakeGlyph("Icon", c.transform, pieces[i].Item2, 60, Theme.Hex(pieces[i].Item3), new Vector2(0, 40));
                MakeText("Name", c.transform, pieces[i].Item1, Theme.FontSm, Theme.TextPrimary,
                    FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(540, 36), new Vector2(0, -30));
                c.AddComponent<Button>();
            }
            Debug.Log("[UIBuilder] Built: PieceThemeScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 20 — SETTINGS
        // ════════════════════════════════════════════════════════════════════
        public static void BuildSettings(Transform parent)
        {
            var s = BuildScreen<SettingsScreen>("SettingsScreen", parent, ScreenIds.Settings);
            var t = s.transform;
            UIComponents.Header("Settings", t);

            // Two columns
            var leftRows = new[]{ ("Sound & Music", true, false), ("Vibration", true, false),
                                   ("Notifications", true, false), ("Auto-rotate Board", true, false) };
            var rightRows = new[]{ ("Graphics Quality", false, true), ("Controls & Touch", false, true),
                                    ("Language", false, true), ("Privacy Policy", false, false) };

            var leftPanel = UIComponents.Card("LeftPanel", t, 880, 600);
            leftPanel.GetComponent<RectTransform>().anchoredPosition = new Vector2(-480, -20);

            var rightPanel = UIComponents.Card("RightPanel", t, 880, 600);
            rightPanel.GetComponent<RectTransform>().anchoredPosition = new Vector2(480, -20);

            for (int i = 0; i < leftRows.Length; i++)
            {
                var row = UIComponents.SettingsRow(leftRows[i].Item1, leftPanel.transform,
                    withToggle: leftRows[i].Item2, withChevron: leftRows[i].Item3);
                row.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 220 - i * 90);
                row.GetComponent<RectTransform>().sizeDelta = new Vector2(840, 68);
            }
            for (int i = 0; i < rightRows.Length; i++)
            {
                var row = UIComponents.SettingsRow(rightRows[i].Item1, rightPanel.transform,
                    withToggle: rightRows[i].Item2, withChevron: rightRows[i].Item3);
                row.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 220 - i * 90);
                row.GetComponent<RectTransform>().sizeDelta = new Vector2(840, 68);
            }

            UIComponents.PrimaryButton("SaveBtn", t, "Save Settings", 400, 56)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -430);
            Debug.Log("[UIBuilder] Built: SettingsScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 21 — ACHIEVEMENTS
        // ════════════════════════════════════════════════════════════════════
        public static void BuildAchievements(Transform parent)
        {
            var s = BuildScreen<AchievementsScreen>("AchievementsScreen", parent, ScreenIds.Achievements);
            var t = s.transform;
            UIComponents.Header("Achievements", t);

            MakeText("CountTxt", t, "8 / 36 Unlocked", Theme.FontH2, Theme.Gold,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(700, 50), new Vector2(0, 390));

            // Progress bar
            var pbg = UIComponents.Rect("AchPBar", t, 800, 10, Theme.BgElevated);
            pbg.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 350);
            var pfill = UIComponents.Rect("AchFill", pbg.transform, 178, 10, Theme.Gold);
            pfill.GetComponent<RectTransform>().anchorMin = new Vector2(0, 0);
            pfill.GetComponent<RectTransform>().anchorMax = new Vector2(0.22f, 1);
            pfill.GetComponent<RectTransform>().offsetMin = pfill.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            var (_, content) = UIComponents.ScrollList("AchList", t, 40, 40, 170, 20);
            var achs = new[]{
                ("🏆", "First Victory",   "Win your first game",        true),
                ("🏆", "Win Streak x5",   "Win 5 games in a row",       true),
                ("🏆", "Scholar's Hunter","Win via Scholar's Mate",      false),
                ("🏆", "Online Champion", "Win 10 online ranked games",  false),
                ("🏆", "Endgame Expert",  "Win a King vs Rook endgame",  false),
                ("🏆", "Speed Demon",     "Win a Bullet game under 60s", false),
            };
            foreach (var a in achs)
            {
                var row = UIComponents.Card("Ach_" + a.Item2, content, W - 80, 90);
                MakeText("Icon", row.transform, a.Item1, 32, a.Item4 ? Theme.Gold : Theme.TextDisabled,
                    FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(60, 90), new Vector2(-890, 0));
                MakeText("Title", row.transform, a.Item2, Theme.FontBody,
                    a.Item4 ? Theme.TextPrimary : Theme.TextDisabled,
                    FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(500, 90), new Vector2(-600, 0));
                MakeText("Desc", row.transform, a.Item3, Theme.FontSm,
                    Theme.TextDisabled, FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(600, 90), new Vector2(0, 0));
                MakeText("Badge", row.transform, a.Item4 ? "✓ Unlocked" : "Locked",
                    Theme.FontXs, a.Item4 ? Theme.Success : Theme.TextDisabled,
                    FontStyles.Normal, TextAlignmentOptions.Right, new Vector2(200, 90), new Vector2(840, 0));
            }
            Debug.Log("[UIBuilder] Built: AchievementsScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 22 — SCHEDULED PLAY
        // ════════════════════════════════════════════════════════════════════
        public static void BuildScheduledPlay(Transform parent)
        {
            var s = BuildScreen<ScheduledPlayScreen>("ScheduledPlayScreen", parent, ScreenIds.ScheduledPlay);
            var t = s.transform;
            UIComponents.Header("Schedule a Match", t);

            var dateCard = UIComponents.Card("DateCard", t, 600, 120);
            dateCard.GetComponent<RectTransform>().anchoredPosition = new Vector2(-400, 240);
            MakeText("DateLbl", dateCard.transform, "Date", Theme.FontXs, Theme.TextSecondary,
                FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(560, 32), new Vector2(0, 35));
            MakeText("DateVal", dateCard.transform, "Friday, Dec 26", Theme.FontH2, Theme.TextPrimary,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(560, 48), new Vector2(0, -10));

            var timeCard = UIComponents.Card("TimeCard", t, 600, 120);
            timeCard.GetComponent<RectTransform>().anchoredPosition = new Vector2(400, 240);
            MakeText("TimeLbl", timeCard.transform, "Time", Theme.FontXs, Theme.TextSecondary,
                FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(560, 32), new Vector2(0, 35));
            MakeText("TimeVal", timeCard.transform, "08:00 PM", Theme.FontH2, Theme.TextPrimary,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(560, 48), new Vector2(0, -10));

            var oppCard = UIComponents.Card("OppCard", t, 1200, 100);
            oppCard.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 80);
            UIComponents.InputField("OppField", oppCard.transform, "Opponent username...", 800, 52);

            var formatCard = UIComponents.Card("FormatCard", t, 1200, 90);
            formatCard.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -60);
            MakeText("FormatLbl", formatCard.transform, "Format:", Theme.FontBody, Theme.TextSecondary,
                FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(200, 90), new Vector2(-440, 0));
            var formats = new[]{ "⚡ Blitz", "🕐 Rapid", "🕰 Classical" };
            for (int i = 0; i < formats.Length; i++)
            {
                var fb = UIComponents.SecondaryButton("Fmt" + i, formatCard.transform, formats[i], 220, 56);
                fb.GetComponent<RectTransform>().anchoredPosition = new Vector2(-200 + i * 220, 0);
            }

            UIComponents.PrimaryButton("ScheduleBtn", t, "📅  Schedule Match", 500, 60)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -260);
            Debug.Log("[UIBuilder] Built: ScheduledPlayScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 23 — NOTIFICATIONS
        // ════════════════════════════════════════════════════════════════════
        public static void BuildNotifications(Transform parent)
        {
            var s = BuildScreen<NotificationsScreen>("NotificationsScreen", parent, ScreenIds.Notifications);
            var t = s.transform;
            UIComponents.Header("Notifications", t);

            UIComponents.SecondaryButton("ClearAll", t, "Clear All", 200, 44)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(830, 390);

            var (_, content) = UIComponents.ScrollList("NotifList", t, 40, 40, 140, 20);
            var notifs = new[]{
                ("🎮", "Match Invite",   "Arjun K. invited you to play a Blitz game", Theme.Info),
                ("🪙", "Reward Earned",  "Daily reward: +25 coins added to your wallet", Theme.Gold),
                ("🔄", "Game Update",    "v0.2.0 is available — new board themes", Theme.TextSecondary),
                ("🏆", "Achievement",    "You unlocked: Win Streak x5", Theme.Success),
                ("🎁", "Limited Offer",  "3 hours left: Double daily reward weekend!", Theme.Warning),
            };
            foreach (var n in notifs)
            {
                var row = UIComponents.Card("N_" + n.Item2, content, W - 80, 90);
                MakeText("Icon", row.transform, n.Item1, 32, n.Item4,
                    FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(60, 90), new Vector2(-890, 0));
                MakeText("Title", row.transform, n.Item2, Theme.FontBody, Theme.TextPrimary,
                    FontStyles.Bold, TextAlignmentOptions.Left, new Vector2(400, 90), new Vector2(-660, 0));
                MakeText("Desc", row.transform, n.Item3, Theme.FontSm, Theme.TextSecondary,
                    FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(1000, 90), new Vector2(100, 0));
            }
            Debug.Log("[UIBuilder] Built: NotificationsScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 24 — SUPPORT
        // ════════════════════════════════════════════════════════════════════
        public static void BuildSupport(Transform parent)
        {
            var s = BuildScreen<SupportScreen>("SupportScreen", parent, ScreenIds.Support);
            var t = s.transform;
            UIComponents.Header("Help & Support", t);

            // FAQ cards (left)
            var faqPanel = UIComponents.Card("FAQPanel", t, 860, 600);
            faqPanel.GetComponent<RectTransform>().anchoredPosition = new Vector2(-480, -30);
            MakeText("FAQTitle", faqPanel.transform, "Frequently Asked", Theme.FontH2, Theme.TextPrimary,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(820, 48), new Vector2(0, 260));

            var faqs = new[]{ "How do I top up coins?", "Why was my game disconnected?",
                               "How do I report a player?", "How do I delete my account?" };
            for (int i = 0; i < faqs.Length; i++)
            {
                var row = UIComponents.Rect("FAQ" + i, faqPanel.transform, 820, 60, Theme.BgSurface);
                row.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 160 - i * 76);
                MakeText("Q", row.transform, faqs[i], Theme.FontSm, Theme.TextPrimary,
                    FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(700, 60), new Vector2(-40, 0));
                MakeText("Arr", row.transform, "›", Theme.FontTitle, Theme.Gold,
                    FontStyles.Normal, TextAlignmentOptions.Right, new Vector2(60, 60), new Vector2(360, 0));
                row.AddComponent<Button>();
            }

            // Contact form (right)
            var formPanel = UIComponents.Card("FormPanel", t, 860, 600);
            formPanel.GetComponent<RectTransform>().anchoredPosition = new Vector2(480, -30);
            MakeText("FormTitle", formPanel.transform, "Submit a Ticket", Theme.FontH2, Theme.TextPrimary,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(820, 48), new Vector2(0, 260));

            UIComponents.InputField("Subject", formPanel.transform, "Subject...", 780, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 160);
            UIComponents.InputField("Desc", formPanel.transform, "Describe your issue...", 780, 160)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 20);
            UIComponents.PrimaryButton("SubmitBtn", formPanel.transform, "Submit Ticket", 400, 56)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -160);
            Debug.Log("[UIBuilder] Built: SupportScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 25 — PRIVACY POLICY
        // ════════════════════════════════════════════════════════════════════
        public static void BuildPrivacyPolicy(Transform parent)
        {
            var s = BuildScreen<PrivacyPolicyScreen>("PrivacyPolicyScreen", parent, ScreenIds.PrivacyPolicy);
            var t = s.transform;
            UIComponents.Header("Privacy Policy", t);

            var (_, content) = UIComponents.ScrollList("PolicyList", t, 100, 100, 100, 100);
            var sects = new[]{
                "1. Information We Collect",
                "We collect your username, email address, gameplay data, device information, and in-app purchase history to provide and improve the VKing Chess service.",
                "2. How We Use Your Data",
                "Your data is used to operate the game, personalise your experience, process transactions, provide customer support, and prevent fraud.",
                "3. Data Retention",
                "We retain your account data as long as your account is active. You may request deletion at any time via Settings > Delete Account.",
                "4. Your Rights",
                "You have the right to access, correct, or delete your personal data. Contact support@vkingchess.com for any requests.",
            };
            foreach (var sec in sects)
            {
                bool isHeader = sec.Length < 40;
                var row = new GameObject("Sec", typeof(RectTransform));
                row.transform.SetParent(content, false);
                var tmp = row.AddComponent<TextMeshProUGUI>();
                tmp.text = sec;
                tmp.fontSize = isHeader ? Theme.FontBody : Theme.FontSm;
                tmp.color = isHeader ? Theme.Gold : Theme.TextSecondary;
                tmp.fontStyle = isHeader ? FontStyles.Bold : FontStyles.Normal;
                tmp.enableWordWrapping = true;
                var rt = row.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(W - 200, isHeader ? 44 : 80);
            }

            UIComponents.SecondaryButton("BrowserBtn", t, "Open in Browser ↗", 360, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -430);
            Debug.Log("[UIBuilder] Built: PrivacyPolicyScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 26 — DELETE ACCOUNT
        // ════════════════════════════════════════════════════════════════════
        public static void BuildDeleteAccount(Transform parent)
        {
            var s = BuildScreen<DeleteAccountScreen>("DeleteAccountScreen", parent, ScreenIds.DeleteAccount);
            var t = s.transform;
            UIComponents.Header("Delete Account", t);

            var card = UIComponents.Card("WarningCard", t, 900, 500);
            card.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -20);

            MakeGlyph("WarnIcon", card.transform, "⚠️", 72, Theme.Error, new Vector2(0, 190));
            MakeText("WarnTitle", card.transform, "Permanently Delete Account", Theme.FontTitle, Theme.Error,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(860, 56), new Vector2(0, 90));
            MakeText("WarnBody", card.transform,
                "All your game data, coins, achievements, and match history will be\npermanently deleted. This action cannot be undone.",
                Theme.FontBody, Theme.TextSecondary, FontStyles.Normal, TextAlignmentOptions.Center,
                new Vector2(820, 80), new Vector2(0, -10));

            var toggle = new GameObject("ConfirmToggle", typeof(RectTransform), typeof(Toggle));
            toggle.transform.SetParent(card.transform, false);
            toggle.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -110);
            toggle.GetComponent<RectTransform>().sizeDelta = new Vector2(400, 40);

            UIComponents.DangerButton("DeleteBtn", card.transform, "Delete My Account", 480, 60)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -190);
            UIComponents.SecondaryButton("CancelBtn", card.transform, "Cancel", 300, 48)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -270);
            Debug.Log("[UIBuilder] Built: DeleteAccountScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 27 — CONNECTION ERROR
        // ════════════════════════════════════════════════════════════════════
        public static void BuildConnectionError(Transform parent)
        {
            var s = BuildScreen<ConnectionErrorScreen>("ConnectionErrorScreen", parent, ScreenIds.ConnectionError);
            var t = s.transform;

            MakeGlyph("Icon", t, "📡", 100, Theme.TextDisabled, new Vector2(0, 240));
            MakeText("Title", t, "Connection Error", Theme.FontTitle, Theme.TextPrimary,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(900, 60), new Vector2(0, 130));
            MakeText("Body", t, "Unable to connect to VKing servers.\nPlease check your internet connection and try again.",
                Theme.FontBody, Theme.TextSecondary, FontStyles.Normal, TextAlignmentOptions.Center,
                new Vector2(900, 80), new Vector2(0, 30));

            MakeText("Code", t, "Error: NET_ERR_UNREACHABLE", Theme.FontXs, Theme.Error,
                FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(700, 36), new Vector2(0, -60));

            UIComponents.PrimaryButton("RetryBtn", t, "🔄  Retry Connection", 400, 60)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -180);
            UIComponents.SecondaryButton("OfflineBtn", t, "Play Offline Instead", 400, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -270);
            UIComponents.SecondaryButton("ExitBtn", t, "Exit to Home", 300, 44)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -360);
            Debug.Log("[UIBuilder] Built: ConnectionErrorScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 28 — UPDATE PROMPT
        // ════════════════════════════════════════════════════════════════════
        public static void BuildUpdatePrompt(Transform parent)
        {
            var s = BuildScreen<UpdatePromptScreen>("UpdatePromptScreen", parent, ScreenIds.UpdatePrompt);
            var t = s.transform;

            var card = UIComponents.Card("UpdateCard", t, 800, 500);
            card.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;

            MakeGlyph("Icon", card.transform, "⬇️", 72, Theme.Gold, new Vector2(0, 190));
            MakeText("Title", card.transform, "Update Available", Theme.FontTitle, Theme.TextPrimary,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(760, 56), new Vector2(0, 90));
            MakeText("Version", card.transform, "v0.2.0  →  v0.3.0", Theme.FontH2, Theme.Gold,
                FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(760, 44), new Vector2(0, 30));
            MakeText("Notes", card.transform,
                "• New board themes: Crystal Ice, Dark Fantasy\n• Improved matchmaking speed\n• Bug fixes and performance improvements",
                Theme.FontSm, Theme.TextSecondary, FontStyles.Normal, TextAlignmentOptions.Left,
                new Vector2(680, 100), new Vector2(-20, -80));

            UIComponents.PrimaryButton("UpdateBtn", card.transform, "⬇️  Update Now", 420, 60)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -190);
            UIComponents.SecondaryButton("LaterBtn", card.transform, "Remind Me Later", 300, 44)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -265);
            Debug.Log("[UIBuilder] Built: UpdatePromptScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // 29 — GAMEPLAY HUD
        // ════════════════════════════════════════════════════════════════════
        public static void BuildGameplayHUD(Transform parent)
        {
            var s = BuildScreen<GameplayHUDScreen>("GameplayHUDScreen", parent, ScreenIds.GameplayHUD);
            var t = s.transform;

            // Top bar: opponent info
            var topBar = new GameObject("OpponentBar", typeof(RectTransform), typeof(Image));
            topBar.transform.SetParent(t, false);
            AnchorTop(topBar, 72);
            topBar.GetComponent<Image>().color = Theme.BgElevated;
            MakeText("OppAvatar", topBar.transform, "O", Theme.FontBody, Theme.BgPrimary,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(48, 48), new Vector2(-880, 0));
            MakeText("OppName",   topBar.transform, "Opponent (Black)", Theme.FontBody, Theme.TextPrimary,
                FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(400, 72), new Vector2(-720, 0));
            MakeText("OppRating", topBar.transform, "1620 ELO", Theme.FontSm, Theme.TextSecondary,
                FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(300, 72), new Vector2(-420, 0));
            MakeText("OppClock",  topBar.transform, "09:58", Theme.FontTitle, Theme.Error,
                FontStyles.Bold, TextAlignmentOptions.Right, new Vector2(240, 72), new Vector2(820, 0));

            // Centre: board area
            var board = UIComponents.Rect("BoardArea", t, 900, 900, Theme.BgCard);
            board.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 0);
            MakeText("BoardLbl", board.transform, "♛\nChess Board\n(3D scene renders here)",
                Theme.FontBody, Theme.TextDisabled, FontStyles.Normal, TextAlignmentOptions.Center,
                new Vector2(860, 150), Vector2.zero);

            // Bottom bar: player info
            var botBar = new GameObject("PlayerBar", typeof(RectTransform), typeof(Image));
            botBar.transform.SetParent(t, false);
            AnchorBottom(botBar, 72);
            botBar.GetComponent<Image>().color = Theme.BgElevated;
            MakeText("PlayerName",   botBar.transform, "You (White)", Theme.FontBody, Theme.TextPrimary,
                FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(400, 72), new Vector2(-720, 0));
            MakeText("PlayerRating", botBar.transform, "1480 ELO", Theme.FontSm, Theme.TextSecondary,
                FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(300, 72), new Vector2(-420, 0));
            MakeText("PlayerClock",  botBar.transform, "10:00", Theme.FontTitle, Theme.Success,
                FontStyles.Bold, TextAlignmentOptions.Right, new Vector2(240, 72), new Vector2(820, 0));

            // Right HUD buttons (vertically stacked)
            var hudBtns = new[]{ ("↩", "Undo"), ("🏳", "Resign"), ("⚙", "Settings"), ("💡", "Hint") };
            for (int i = 0; i < hudBtns.Length; i++)
            {
                var b = UIComponents.SecondaryButton("HUD_" + hudBtns[i].Item2, t, hudBtns[i].Item1, 72, 72);
                b.GetComponent<RectTransform>().anchorMin = new Vector2(1, 0.5f);
                b.GetComponent<RectTransform>().anchorMax = new Vector2(1, 0.5f);
                b.GetComponent<RectTransform>().pivot = new Vector2(1, 0.5f);
                b.GetComponent<RectTransform>().anchoredPosition = new Vector2(-16, 100 - i * 88);
            }

            // Captured pieces strip (left side)
            MakeText("CapturedW", t, "Captured: ♟♟♟", Theme.FontXs, Theme.TextSecondary,
                FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(400, 32), new Vector2(-760, 100));
            MakeText("CapturedB", t, "Captured: ♟♟", Theme.FontXs, Theme.TextSecondary,
                FontStyles.Normal, TextAlignmentOptions.Left, new Vector2(400, 32), new Vector2(-760, -100));

            Debug.Log("[UIBuilder] Built: GameplayHUDScreen");
        }

        // ════════════════════════════════════════════════════════════════════
        // CONFIRM MODAL
        // ════════════════════════════════════════════════════════════════════
        public static void BuildConfirmModal(Transform parent)
        {
            var s = BuildScreen<VKingModal>("ConfirmModal", parent, ScreenIds.ConfirmModal);
            var t = s.transform;

            UIComponents.StretchRect("Overlay", t, Theme.ModalOverlay);

            var card = UIComponents.Card("ModalCard", t, 700, 380);
            card.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;

            MakeText("ModalTitle", card.transform, "Are you sure?", Theme.FontH2, Theme.TextPrimary,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(660, 56), new Vector2(0, 130));
            MakeText("ModalBody", card.transform, "This action cannot be undone.", Theme.FontBody,
                Theme.TextSecondary, FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(660, 48), new Vector2(0, 50));

            UIComponents.PrimaryButton("ConfirmBtn", card.transform, "Confirm", 300, 56)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(-170, -80);
            UIComponents.SecondaryButton("CancelBtn", card.transform, "Cancel", 300, 56)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(170, -80);
            Debug.Log("[UIBuilder] Built: ConfirmModal");
        }

        // ════════════════════════════════════════════════════════════════════
        // Primitive helpers (private to ScreenFactory)
        // ════════════════════════════════════════════════════════════════════

        static void MakeGlyph(string name, Transform parent, string glyph,
            float fontSize, Color color, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = glyph; tmp.fontSize = fontSize; tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(fontSize * 1.5f, fontSize * 1.6f);
            rt.anchoredPosition = pos;
        }

        static TextMeshProUGUI MakeText(string name, Transform parent, string text,
            float fontSize, Color color, FontStyles style, TextAlignmentOptions align,
            Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text; tmp.fontSize = fontSize; tmp.color = color;
            tmp.fontStyle = style; tmp.alignment = align;
            tmp.enableWordWrapping = true;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size; rt.anchoredPosition = pos;
            return tmp;
        }
    }
}
#endif
