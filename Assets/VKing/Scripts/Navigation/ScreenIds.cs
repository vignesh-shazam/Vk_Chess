namespace VKing.UI
{
    /// <summary>
    /// All screen IDs used by ScreenNavigator.
    /// Match these exactly with the ScreenId field on each UIScreen component in the Unity Inspector.
    ///
    /// Screen count: 29
    ///   01 Splash         02 Onboarding1     03 Onboarding2     04 Onboarding3
    ///   05 Home           06 PlayModes       07 Difficulty      08 Matchmaking
    ///   09 GameResult     10 PauseMenu       11 Replay          12 GameHistory
    ///   13 Profile        14 Friends         15 Leaderboard     16 DailyRewards
    ///   17 CoinsRewards   18 BoardShop       19 PieceTheme      20 Settings
    ///   21 Achievements   22 ScheduledPlay   23 Notifications   24 Support
    ///   25 PrivacyPolicy  26 DeleteAccount   27 ConnectionError 28 UpdatePrompt
    ///   29 GameplayHUD
    ///   (+) ConfirmModal (shared modal)
    /// </summary>
    public static class ScreenIds
    {
        // ── Onboarding ──────────────────────────────────────────────────────
        public const string Splash       = "SplashScreen";
        public const string Onboarding1  = "OnboardingScreen1";
        public const string Onboarding2  = "OnboardingScreen2";
        public const string Onboarding3  = "OnboardingScreen3";

        // ── Main Hub ────────────────────────────────────────────────────────
        public const string Home         = "HomeScreen";
        public const string PlayModes    = "PlayModesScreen";
        public const string Difficulty   = "DifficultyScreen";
        public const string Matchmaking  = "MatchmakingScreen";

        // ── Gameplay ─────────────────────────────────────────────────────────
        public const string GameplayHUD  = "GameplayHUDScreen";
        public const string PauseMenu    = "PauseMenuScreen";
        public const string GameResult   = "GameResultScreen";
        public const string Replay       = "ReplayScreen";
        public const string GameHistory  = "GameHistoryScreen";

        // ── Social & Competitive ─────────────────────────────────────────────
        public const string Profile      = "PlayerProfileScreen";
        public const string Friends      = "FriendsScreen";
        public const string Leaderboard  = "LeaderboardScreen";

        // ── Economy ──────────────────────────────────────────────────────────
        public const string DailyRewards  = "DailyRewardsScreen";
        public const string CoinsRewards  = "CoinsRewardsScreen";
        public const string BoardShop     = "BoardShopScreen";
        public const string PieceTheme    = "PieceThemeScreen";

        // ── Settings & Account ────────────────────────────────────────────────
        public const string Settings      = "SettingsScreen";
        public const string Achievements  = "AchievementsScreen";
        public const string ScheduledPlay = "ScheduledPlayScreen";
        public const string Notifications = "NotificationsScreen";
        public const string Support       = "SupportScreen";
        public const string PrivacyPolicy = "PrivacyPolicyScreen";
        public const string DeleteAccount = "DeleteAccountScreen";

        // ── System ───────────────────────────────────────────────────────────
        public const string ConnectionError = "ConnectionErrorScreen";
        public const string UpdatePrompt    = "UpdatePromptScreen";

        // ── Modals ───────────────────────────────────────────────────────────
        public const string ConfirmModal    = "ConfirmModal";
    }
}
