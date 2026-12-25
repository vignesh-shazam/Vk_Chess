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
    /// Each method creates the visual hierarchy and attaches the matching UIScreen script.
    /// </summary>
    public static class ScreenFactory
    {
        const float W = Theme.RefW;
        const float H = Theme.RefH;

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
        // 01 — SPLASH SCREEN
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildSplash(Transform parent)
        {
            var s = BuildScreen<SplashScreen>("SplashScreen", parent, ScreenIds.Splash);
            var t = s.transform;

            UIComponents.CenteredText("Title", t, "♛ VKing", 72, Theme.Gold, bold: true);
            UIComponents.CenteredText("Tagline", t, "Rule Every Move.", Theme.FontBody, Theme.TextSecondary);

            var bar = UIComponents.Rect("LoadingBarBg", t, 480, 6, Theme.BgElevated);
            bar.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -300);
            var fill = UIComponents.Rect("Fill", bar.transform, 240, 6, Theme.Gold);
            fill.GetComponent<RectTransform>().anchorMin = new Vector2(0, 0);
            fill.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 1);
            fill.GetComponent<RectTransform>().offsetMin = fill.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            // Wire _loadingBar via reflection
            var slider = bar.AddComponent<Slider>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.value = 0.3f;

            UIComponents.CenteredText("Version", t, "v0.1.0", Theme.FontXs, Theme.TextDisabled);

            Debug.Log("[UIBuilder] Built: SplashScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 02-04 — ONBOARDING SCREENS
        // ══════════════════════════════════════════════════════════════════════
        static void BuildOnboardingSlide(Transform parent, string screenId,
            string title, string body, string icon, bool isFinal)
        {
            var s = BuildScreen<OnboardingScreen>(screenId, parent, screenId);
            var t = s.transform;

            UIComponents.CenteredText("Icon", t, icon, 96, Theme.Gold);
            UIComponents.CenteredText("Title", t, title, Theme.FontTitle, Theme.TextPrimary, bold: true);
            UIComponents.CenteredText("Body", t, body, Theme.FontBody, Theme.TextSecondary);

            // Dots
            var dots = new GameObject("Dots", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            dots.transform.SetParent(t, false);
            var drt = dots.GetComponent<RectTransform>();
            drt.anchoredPosition = new Vector2(0, -300);
            drt.sizeDelta = new Vector2(80, 12);
            dots.GetComponent<HorizontalLayoutGroup>().spacing = 8;
            dots.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            for (int d = 0; d < 3; d++)
                UIComponents.Rect($"Dot{d}", dots.transform, 10, 10,
                    d == (System.Array.IndexOf(new[]{ ScreenIds.Onboarding1, ScreenIds.Onboarding2, ScreenIds.Onboarding3 }, screenId))
                    ? Theme.Gold : Theme.Alpha(Theme.Gold, 0.3f));

            // Next / Get Started button
            var nextBtn = UIComponents.PrimaryButton(
                isFinal ? "GetStartedBtn" : "NextBtn", t,
                isFinal ? "Get Started →" : "Next →", 280, 56);
            nextBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -380);

            // Skip button
            if (!isFinal)
            {
                var skipBtn = UIComponents.SecondaryButton("SkipBtn", t, "Skip", 160, 44);
                skipBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -440);
            }

            Debug.Log($"[UIBuilder] Built: {screenId}");
        }

        public static void BuildOnboarding(Transform parent)
        {
            BuildOnboardingSlide(parent, ScreenIds.Onboarding1,
                "Play Chess Your Way",
                "Offline, Online, or with Friends anytime.",
                "♟", false);
            BuildOnboardingSlide(parent, ScreenIds.Onboarding2,
                "Compete & Rank Up",
                "Climb the leaderboards and prove your skills.",
                "🏆", false);
            BuildOnboardingSlide(parent, ScreenIds.Onboarding3,
                "Earn Rewards",
                "Climb the leaderboards and earn exclusive items.",
                "🎁", true);
        }

        // ══════════════════════════════════════════════════════════════════════
        // 05 — HOME DASHBOARD
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildHome(Transform parent)
        {
            var s = BuildScreen<HomeScreen>("HomeScreen", parent, ScreenIds.Home);
            var t = s.transform;

            // Top bar
            var topBar = UIComponents.Rect("TopBar", t, W, 80, Theme.BgElevated);
            topBar.GetComponent<RectTransform>().anchorMin = new Vector2(0,1);
            topBar.GetComponent<RectTransform>().anchorMax = new Vector2(1,1);
            topBar.GetComponent<RectTransform>().pivot     = new Vector2(0.5f,1);
            topBar.GetComponent<RectTransform>().sizeDelta = new Vector2(0,80);
            topBar.GetComponent<RectTransform>().offsetMin = new Vector2(0, topBar.GetComponent<RectTransform>().offsetMin.y);
            topBar.GetComponent<RectTransform>().offsetMax = new Vector2(0, topBar.GetComponent<RectTransform>().offsetMax.y);
            UIComponents.Text("AppTitle","TopBar".Length>0?topBar.transform:t, "♛ VKing", Theme.FontH2, Theme.Gold,
                TextAlignmentOptions.Left, 300, 80, bold: true);
            UIComponents.CoinBadge(topBar.transform, "🪙 1,250");

            // Daily reward banner
            var banner = UIComponents.Rect("DailyRewardBanner", t, 800, 72, Theme.Alpha(Theme.Gold, 0.12f));
            banner.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 320);
            UIComponents.CenteredText("BannerText", banner.transform,
                "🎁  Daily reward available! Tap to claim.", Theme.FontSm, Theme.Gold);
            banner.AddComponent<Button>();

            // Main play button
            var playBtn = UIComponents.PrimaryButton("PlayChessBtn", t, "▶  Play Chess", 360, 72);
            playBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 180);

            // Mode cards row
            string[] modes = { "Offline", "Online", "Scheduled" };
            for (int i = 0; i < modes.Length; i++)
            {
                var c = UIComponents.Card($"Card_{modes[i]}", t, 280, 140);
                c.GetComponent<RectTransform>().anchoredPosition =
                    new Vector2(-320 + i * 320, 0);
                UIComponents.CenteredText("ModeLabel", c.transform, modes[i], Theme.FontBody, Theme.TextPrimary);
                c.AddComponent<Button>();
            }

            // Bottom nav
            UIComponents.BottomNavBar(t,
                new[]{ "🏠 Home", "👥 Friends", "🎁 Rewards", "🛒 Shop", "👤 Profile" },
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
            string[] ids    = { ScreenIds.Matchmaking, ScreenIds.Difficulty, ScreenIds.PlayModes,
                                ScreenIds.PlayModes, ScreenIds.ScheduledPlay };
            for (int i = 0; i < labels.Length; i++)
            {
                var btn = UIComponents.PrimaryButton($"ModeBtn{i}", t, labels[i], 480, 64);
                btn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 240 - i * 88);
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

            var diff = new[]{("🟢 Easy","Beginner"),("🟡 Medium","Casual"),
                              ("🟠 Advanced","Advanced"),("🔴 Hard","Expert"),("⚫ Master","Master")};
            for (int i = 0; i < diff.Length; i++)
            {
                var c = UIComponents.Card($"Diff_{diff[i].Item2}", t, 700, 80);
                c.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 240 - i * 100);
                UIComponents.Text("DiffLabel", c.transform, $"{diff[i].Item1}  {diff[i].Item2}",
                    Theme.FontBody, Theme.TextPrimary, TextAlignmentOptions.Left, 500, 80);
                c.AddComponent<Button>();
            }

            var startBtn = UIComponents.PrimaryButton("StartBtn", t, "▶  Start Game", 400, 60);
            startBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -330);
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
            UIComponents.SecondaryButton("CancelBtn", t, "Cancel", 240, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -300);
            Debug.Log("[UIBuilder] Built: MatchmakingScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 09 — GAME RESULT
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildGameResult(Transform parent)
        {
            var s = BuildScreen<GameResultScreen>("GameResultScreen", parent, ScreenIds.GameResult);
            var t = s.transform;

            UIComponents.CenteredText("ResultIcon", t, "🏆", 96, Theme.Gold);
            UIComponents.CenteredText("ResultHeading", t, "You Won!", Theme.FontTitle, Theme.Gold, bold: true);
            UIComponents.CenteredText("ResultSub", t, "Checkmate in 24 moves", Theme.FontBody, Theme.TextSecondary);

            var coinCard = UIComponents.Card("CoinCard", t, 500, 90);
            coinCard.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 80);
            UIComponents.CenteredText("CoinText", coinCard.transform,
                "🪙 +10 Coins Earned", Theme.FontBody, Theme.Gold);

            var adCard = UIComponents.Card("AdCard", t, 500, 90);
            adCard.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -30);
            UIComponents.CenteredText("AdText", adCard.transform,
                "▶  Watch Ad  →  +40 🪙  (Optional)", Theme.FontSm, Theme.TextSecondary);
            adCard.AddComponent<Button>();

            UIComponents.PrimaryButton("RematchBtn", t, "🔁 Rematch", 220, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(-130, -180);
            UIComponents.SecondaryButton("HomeBtn", t, "🏠 Menu", 220, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(130, -180);
            Debug.Log("[UIBuilder] Built: GameResultScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 10 — PAUSE MENU
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildPauseMenu(Transform parent)
        {
            var s = BuildScreen<PauseMenuScreen>("PauseMenuScreen", parent, ScreenIds.PauseMenu);
            var t = s.transform;

            var card = UIComponents.Card("PauseCard", t, 480, 520);
            UIComponents.CenteredText("Title", card.transform, "Game Paused", Theme.FontH2, Theme.TextPrimary, bold: true);

            var btns = new[]{ ("▶  Resume","Resume"), ("↺  Restart","Restart"),
                               ("⚙  Game Settings","Settings"), ("↩  Replay","Replay"),
                               ("🏳  Surrender","Surrender"), ("🏠  Exit to Home","Exit") };
            for (int i = 0; i < btns.Length; i++)
            {
                var b = UIComponents.SecondaryButton($"Btn_{btns[i].Item2}", card.transform, btns[i].Item1, 400, 52);
                b.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 160 - i * 68);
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

            var boardPlaceholder = UIComponents.Rect("BoardPlaceholder", t, 600, 600, Theme.BgCard);
            boardPlaceholder.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 60);
            UIComponents.CenteredText("BoardLabel", boardPlaceholder.transform,
                "♛ Chess Board\n(Gameplay View)", Theme.FontBody, Theme.TextDisabled);

            UIComponents.CenteredText("MoveCounter", t, "Move 1 / 24", Theme.FontSm, Theme.TextSecondary);

            var ctrlRow = new GameObject("Controls", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            ctrlRow.transform.SetParent(t, false);
            ctrlRow.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -350);
            ctrlRow.GetComponent<RectTransform>().sizeDelta = new Vector2(600, 60);
            ctrlRow.GetComponent<HorizontalLayoutGroup>().spacing = 16;
            ctrlRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;

            foreach (var lbl in new[]{ "|◀", "◀", "▶", "▶|" })
                UIComponents.SecondaryButton($"Ctrl_{lbl}", ctrlRow.transform, lbl, 100, 52);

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

            var (_, content) = UIComponents.ScrollList("HistoryList", t, 0, 0, 80, 0);
            for (int i = 0; i < 3; i++)
            {
                var row = UIComponents.Card($"HistoryRow{i}", content, W - 32, 100);
                UIComponents.Text($"RowText{i}", row.transform,
                    $"Win vs Opponent  |  24 moves  |  2h ago", Theme.FontSm,
                    i == 0 ? Theme.Success : Theme.Error, TextAlignmentOptions.Left, 600, 100);
                UIComponents.SecondaryButton($"ReplayBtn{i}", row.transform, "Replay", 140, 44)
                    .GetComponent<RectTransform>().anchorMin = new Vector2(1,0.5f);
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

            var card = UIComponents.Card("ProfileCard", t, 700, 240);
            card.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 240);
            UIComponents.Rect("AvatarCircle", card.transform, 100, 100, Theme.Gold);
            UIComponents.CenteredText("Username", card.transform, "Player", Theme.FontH2, Theme.TextPrimary, bold: true);
            UIComponents.CenteredText("Level", card.transform, "Level 1  •  Rating: 1200", Theme.FontSm, Theme.TextSecondary);

            var stats = new[]{ ("Wins","0"), ("Losses","0"), ("Draws","0") };
            for (int i = 0; i < stats.Length; i++)
            {
                var sc = UIComponents.Card($"Stat{i}", t, 220, 100);
                sc.GetComponent<RectTransform>().anchoredPosition = new Vector2(-240+i*240, 60);
                UIComponents.CenteredText($"StatVal{i}", sc.transform, stats[i].Item2, 36, Theme.Gold, bold: true);
                UIComponents.CenteredText($"StatLbl{i}", sc.transform, stats[i].Item1, Theme.FontXs, Theme.TextSecondary);
            }

            UIComponents.PrimaryButton("EditBtn", t, "Edit Profile", 280, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(-160, -100);
            UIComponents.SecondaryButton("AchievementsBtn", t, "Achievements", 280, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(160, -100);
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
            UIComponents.TabBar("FriendsTabs", t, new[]{ "My Friends (12)", "Requests (2)" }, 700, 48);
            UIComponents.InputField("SearchField", t, "Search by username...", 700, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 320);
            UIComponents.PrimaryButton("AddFriendBtn", t, "Add Friend", 240, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 240);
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
            UIComponents.TabBar("LeaderboardTabs", t, new[]{ "Global", "Regional" }, 500, 48);

            var (_, content) = UIComponents.ScrollList("PlayerList", t, 0, 0, 140, 0);
            for (int i = 0; i < 5; i++)
            {
                var row = UIComponents.Card($"PlayerRow{i}", content, W - 32, 80);
                UIComponents.Text($"Rank{i}", row.transform,
                    $"#{i+1}  Rahul M.  •  1980 ELO", Theme.FontSm,
                    i == 0 ? Theme.Gold : Theme.TextPrimary, TextAlignmentOptions.Left, 700, 80);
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

            UIComponents.CenteredText("StreakTitle", t, "Day 3 Streak 🔥🔥🔥", Theme.FontH2, Theme.Gold, bold: true);

            var freeCard = UIComponents.Card("FreeCard", t, 700, 120);
            freeCard.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 180);
            UIComponents.CenteredText("FreeTitle", freeCard.transform, "🪙 Free: +25 Coins", Theme.FontBody, Theme.Success, bold: true);
            UIComponents.PrimaryButton("ClaimFreeBtn", freeCard.transform, "Claim Now", 300, 48);

            var adCard = UIComponents.Card("AdCard", t, 700, 120);
            adCard.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 30);
            UIComponents.CenteredText("AdTitle", adCard.transform, "▶  Watch Ad: +100 Coins", Theme.FontBody, Theme.Gold, bold: true);
            UIComponents.SecondaryButton("WatchAdBtn", adCard.transform, "Watch Ad", 300, 48);

            // Streak dots
            var dotsRow = new GameObject("StreakDots", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            dotsRow.transform.SetParent(t, false);
            dotsRow.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -120);
            dotsRow.GetComponent<RectTransform>().sizeDelta = new Vector2(500, 50);
            dotsRow.GetComponent<HorizontalLayoutGroup>().spacing = 8;
            dotsRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            for (int d = 0; d < 7; d++)
                UIComponents.Rect($"Dot{d}", dotsRow.transform, 50, 50, d < 3 ? Theme.Gold : Theme.Alpha(Theme.Gold, 0.25f));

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

            var balCard = UIComponents.Card("BalanceCard", t, 500, 120);
            balCard.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 320);
            UIComponents.CenteredText("Balance", balCard.transform, "🪙 12,540", 48, Theme.Gold, bold: true);
            UIComponents.CenteredText("BalSub", balCard.transform, "Your Coins", Theme.FontSm, Theme.TextSecondary);

            var actions = new[]{ ("Watch Ad: +50 🪙", true), ("Daily Reward", false), ("Invite Friends: +1000 🪙", false) };
            for (int i = 0; i < actions.Length; i++)
            {
                var c = UIComponents.Card($"Action{i}", t, 700, 80);
                c.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 140 - i * 100);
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
            UIComponents.TabBar("ShopTabs", t, new[]{ "Boards", "Pieces" }, 500, 48);
            UIComponents.CoinBadge(t, "🪙 1,250")
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(700, 440);

            var themes = new[]{ ("Classic Wood","Owned","#4CAF78"), ("Royal Gold","▶ Ad Trial","#E5B85C"),
                                 ("Crystal Ice","▶ Ad Trial","#4A90D9"), ("Dark Fantasy","▶ Ad Trial","#A855F7") };
            for (int i = 0; i < themes.Length; i++)
            {
                int row = i / 2, col = i % 2;
                var c = UIComponents.Card($"Theme_{themes[i].Item1}", t, 380, 200);
                c.GetComponent<RectTransform>().anchoredPosition =
                    new Vector2(-210 + col * 420, 180 - row * 230);
                UIComponents.CenteredText($"ThemeName{i}", c.transform, themes[i].Item1, Theme.FontSm, Theme.TextPrimary, bold: true);
                UIComponents.CenteredText($"ThemeStatus{i}", c.transform, themes[i].Item2, Theme.FontXs,
                    Theme.Hex(themes[i].Item3));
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
            UIComponents.TabBar("PieceTabs", t, new[]{ "Boards", "Pieces" }, 500, 48);

            var pieces = new[]{ "Classic", "Marble", "Royal", "Steel" };
            for (int i = 0; i < pieces.Length; i++)
            {
                int row = i / 2, col = i % 2;
                var c = UIComponents.Card($"Piece_{pieces[i]}", t, 380, 200);
                c.GetComponent<RectTransform>().anchoredPosition =
                    new Vector2(-210 + col * 420, 180 - row * 230);
                UIComponents.CenteredText($"♛", t, "♛", 48, Theme.Gold);
                UIComponents.CenteredText($"PieceName{i}", c.transform, pieces[i], Theme.FontSm, Theme.TextPrimary, bold: true);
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

            var (_, content) = UIComponents.ScrollList("SettingsList", t, 0, 0, 80, 0);
            UIComponents.SettingsRow("Sound & Music", content, withToggle: true);
            UIComponents.SettingsRow("Vibration", content, withToggle: true);
            UIComponents.SettingsRow("Graphics Quality", content, withChevron: true);
            UIComponents.SettingsRow("Controls & Touch", content, withChevron: true);
            UIComponents.SettingsRow("Language", content, withChevron: true);
            UIComponents.SettingsRow("Notifications", content, withToggle: true);
            UIComponents.Divider(content);
            UIComponents.SettingsRow("Privacy Policy", content);
            UIComponents.SettingsRow("Help & Support", content);
            UIComponents.SettingsRow("Delete Account", content);

            UIComponents.PrimaryButton("SaveBtn", t, "Save Settings", 320, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -440);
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
            UIComponents.CenteredText("UnlockedCount", t, "0 / 36 Unlocked", Theme.FontBody, Theme.TextSecondary);

            var (_, content) = UIComponents.ScrollList("AchievementsList", t, 0, 0, 160, 0);
            string[] names = { "First Win", "Win Streak", "Online Champion", "Rank Up" };
            for (int i = 0; i < names.Length; i++)
            {
                var row = UIComponents.Card($"Ach{i}", content, W - 32, 100);
                UIComponents.Text($"AchLabel{i}", row.transform, $"🏆  {names[i]}  —  Win your first match",
                    Theme.FontSm, Theme.TextPrimary, TextAlignmentOptions.Left, 800, 100);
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

            UIComponents.Card("DateCard", t, 320, 100)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(-180, 180);
            UIComponents.CenteredText("DateLabel", t, "Fri, Dec 26", Theme.FontH2, Theme.TextPrimary, bold: true);

            UIComponents.Card("TimeCard", t, 320, 100)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(180, 180);
            UIComponents.CenteredText("TimeLabel", t, "08:00 PM", Theme.FontH2, Theme.TextPrimary, bold: true);

            UIComponents.PrimaryButton("ScheduleBtn", t, "📅  Schedule Match", 400, 60)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -100);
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
                ("Match Invite", "Arjun K. invited you to play"),
                ("Reward Earned", "You received 200 coins"),
                ("Game Update", "New features are available"),
                ("Support Update", "Your ticket has been resolved")
            };
            var (_, content) = UIComponents.ScrollList("NotifList", t, 0, 0, 80, 0);
            foreach (var n in notifs)
            {
                var row = UIComponents.Card($"Notif_{n.Item1}", content, W - 32, 100);
                UIComponents.Text($"NotifTitle", row.transform,
                    $"🔔  {n.Item1}\n{n.Item2}", Theme.FontSm, Theme.TextPrimary,
                    TextAlignmentOptions.Left, 900, 100);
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

            UIComponents.CenteredText("CatLabel", t, "Issue Category", Theme.FontSm, Theme.TextSecondary);
            UIComponents.InputField("DescField", t, "Describe your issue...", 800, 160)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 80);
            UIComponents.PrimaryButton("SubmitBtn", t, "Submit Ticket", 320, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -100);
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

            var (_, content) = UIComponents.ScrollList("PolicyList", t, 0, 0, 80, 0);
            var sects = new[]{ "1. Information We Collect", "2. How We Use Your Data",
                                "3. Data Storage & Security", "4. Data Retention",
                                "5. Your Rights", "6. Contact Us" };
            foreach (var sec in sects)
                UIComponents.Text($"Sec_{sec}", content, sec, Theme.FontSm,
                    Theme.TextSecondary, TextAlignmentOptions.Left, W - 64, 60);

            UIComponents.SecondaryButton("OpenWebBtn", t, "Open in Browser", 320, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -440);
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

            UIComponents.CenteredText("WarningIcon", t, "⚠️", 72, Theme.Error);
            UIComponents.CenteredText("WarningText", t,
                "Your profile and all game data will be permanently deleted.\nThis action cannot be undone.",
                Theme.FontBody, Theme.TextSecondary);

            var toggle = new GameObject("ConfirmToggle", typeof(RectTransform), typeof(Toggle));
            toggle.transform.SetParent(t, false);
            toggle.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -120);

            UIComponents.DangerButton("DeleteBtn", t, "Request Account Deletion", 400, 56)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -220);
            UIComponents.SecondaryButton("CancelBtn", t, "Cancel", 240, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -300);
            Debug.Log("[UIBuilder] Built: DeleteAccountScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 27 — CONNECTION ERROR
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildConnectionError(Transform parent)
        {
            var s = BuildScreen<ConnectionErrorScreen>("ConnectionErrorScreen", parent, ScreenIds.ConnectionError);
            var t = s.transform;

            UIComponents.CenteredText("Icon", t, "📡", 96, Theme.TextDisabled);
            UIComponents.CenteredText("Title", t, "Connection Error", Theme.FontH2, Theme.TextPrimary, bold: true);
            UIComponents.CenteredText("Body", t,
                "Unable to connect to the server.\nPlease check your internet connection and try again.",
                Theme.FontBody, Theme.TextSecondary);

            UIComponents.PrimaryButton("RetryBtn", t, "Retry", 240, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -180);
            UIComponents.SecondaryButton("ExitBtn", t, "Exit to Home", 240, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -260);
            Debug.Log("[UIBuilder] Built: ConnectionErrorScreen");
        }

        // ══════════════════════════════════════════════════════════════════════
        // 28 — UPDATE PROMPT
        // ══════════════════════════════════════════════════════════════════════
        public static void BuildUpdatePrompt(Transform parent)
        {
            var s = BuildScreen<UpdatePromptScreen>("UpdatePromptScreen", parent, ScreenIds.UpdatePrompt);
            var t = s.transform;

            var card = UIComponents.Card("UpdateCard", t, 600, 400);
            UIComponents.CenteredText("Title", card.transform,
                "Update Available ⬇️", Theme.FontH2, Theme.TextPrimary, bold: true);
            UIComponents.CenteredText("VersionText", card.transform,
                "A new version of VKing is ready.", Theme.FontBody, Theme.TextSecondary);
            UIComponents.PrimaryButton("UpdateBtn", card.transform, "Update Now", 320, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -80);
            UIComponents.SecondaryButton("LaterBtn", card.transform, "Later", 240, 44)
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

            // Opponent info bar (top)
            var oppBar = UIComponents.Rect("OpponentBar", t, W, 70, Theme.BgElevated);
            oppBar.GetComponent<RectTransform>().anchorMin = new Vector2(0,1);
            oppBar.GetComponent<RectTransform>().anchorMax = new Vector2(1,1);
            oppBar.GetComponent<RectTransform>().pivot = new Vector2(0.5f,1);
            oppBar.GetComponent<RectTransform>().sizeDelta = new Vector2(0,70);
            UIComponents.Text("OppName", oppBar.transform, "Opponent", Theme.FontBody, Theme.TextPrimary, TextAlignmentOptions.Left, 400, 70);
            UIComponents.Text("OppClock", oppBar.transform, "09:58", Theme.FontH2, Theme.Error, TextAlignmentOptions.Right, 200, 70, bold: true);

            // Board placeholder (center)
            var board = UIComponents.Rect("BoardArea", t, 800, 800, Theme.BgCard);
            UIComponents.CenteredText("BoardPlaceholder", board.transform,
                "♛  Chess Board\n(3D Gameplay Renders Here)", Theme.FontBody, Theme.TextDisabled);

            // Player info bar (bottom)
            var playerBar = UIComponents.Rect("PlayerBar", t, W, 70, Theme.BgElevated);
            playerBar.GetComponent<RectTransform>().anchorMin = Vector2.zero;
            playerBar.GetComponent<RectTransform>().anchorMax = new Vector2(1,0);
            playerBar.GetComponent<RectTransform>().pivot = new Vector2(0.5f,0);
            playerBar.GetComponent<RectTransform>().sizeDelta = new Vector2(0,70);
            UIComponents.Text("PlayerName", playerBar.transform, "You (White)", Theme.FontBody, Theme.TextPrimary, TextAlignmentOptions.Left, 400, 70);
            UIComponents.Text("PlayerClock", playerBar.transform, "05:00", Theme.FontH2, Theme.Success, TextAlignmentOptions.Right, 200, 70, bold: true);

            // HUD buttons
            var btns = new[]{ "↩", "🏳", "⚙", "💡" };
            for (int i = 0; i < btns.Length; i++)
            {
                var b = UIComponents.SecondaryButton($"HUDBtn{i}", t, btns[i], 80, 60);
                b.GetComponent<RectTransform>().anchorMin = new Vector2(1,0);
                b.GetComponent<RectTransform>().anchorMax = new Vector2(1,0);
                b.GetComponent<RectTransform>().pivot = new Vector2(1,0);
                b.GetComponent<RectTransform>().anchoredPosition = new Vector2(-16, 80 + i * 72);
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

            var card = UIComponents.Card("ModalCard", t, 640, 360);
            UIComponents.CenteredText("ModalTitle", card.transform, "Are you sure?", Theme.FontH2, Theme.TextPrimary, bold: true);
            UIComponents.CenteredText("ModalBody", card.transform, "This action cannot be undone.", Theme.FontBody, Theme.TextSecondary);
            UIComponents.PrimaryButton("ConfirmBtn", card.transform, "Confirm", 260, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(-140, -100);
            UIComponents.SecondaryButton("CancelBtn", card.transform, "Cancel", 260, 52)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(140, -100);
            Debug.Log("[UIBuilder] Built: ConfirmModal");
        }
    }
}
#endif
