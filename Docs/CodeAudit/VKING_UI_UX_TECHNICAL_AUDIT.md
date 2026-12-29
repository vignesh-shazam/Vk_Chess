# VKing Chess — UI/UX Technical Audit (Phase 3)

**Scope:** `Assets/VKing/Scripts/**`, `Assets/Editor/VKChessUIBuilder/**`, `Assets/Editor/Tools/VKChessGameViewSetup.cs`, `Assets/VKing/Art/`, `Assets/_Project/Scenes/*.unity`  
**Audit Mode:** Strictly read-only (no files modified)  
**Totals in this report:** **3 Critical, 9 High, 8 Medium, 3 Low = 23 issues** (21 Confirmed, 2 Potential)

---

## 1. Reference Resolution & Portrait vs Landscape Audit

| File & Line | Actual Setting | Conflict / Impact | Status |
|---|---|---|---|
| `ProjectSettings/ProjectSettings.asset:11,45-46,62-65` | `defaultScreenOrientation: 1` (**PortraitUpsideDown**!), `1080×1920`, Portrait autorotate only | Contradicts prompt's **landscape** requirement AND sets wrong enum value (`0=Portrait`, `1=PortraitUpsideDown`) | Confirmed (`AND-H01`) |
| `Assets/Plugins/Android/AndroidManifest.xml:29` | `android:screenOrientation="portrait"` | Masks `ProjectSettings` mismatch on Android, locks app Portrait | Confirmed |
| `Assets/VKing/Scripts/Core/VKingDesignSystem.cs:100-101` | `RefWidth = 1080f; RefHeight = 1920f;` | Portrait baseline | Confirmed |
| `Assets/Editor/VKChessUIBuilder/VKChessTheme.cs:46-47` | `RefW = 1080f; RefH = 1920f;` | Portrait baseline | Confirmed |
| `Assets/Editor/VKChessUIBuilder/VKChessUIBuilder.cs:236` | `new Vector2(Theme.RefW, Theme.RefH)` → `(1080, 1920)` | Stale comment `// 1920 x 1080` (`:241` logs `1080x1920 Portrait`) | Confirmed |
| `Assets/_Project/Scenes/MainMenu.unity:19173-19193` | `m_UiScaleMode: 1`, `m_ReferenceResolution: {1080, 1920}`, `m_MatchWidthOrHeight: 0.5`, `m_RenderMode: 0` | Portrait baseline | Confirmed |
| `Assets/Editor/Tools/VKChessGameViewSetup.cs:16-17,69-102` | Configures `1080x1920 Portrait` | Stale method name `EnsureLandscapeSizeInGroup` & comment `Ensure Landscape 1920x1080` | Confirmed |
| `Assets/Editor/VKChessUIBuilder/VKChessUIValidator.cs:71-85,136,169-174` | Checks `1080×1920`, `height > width`, rejects `(1920, 1080)` | Stale comment `landscape consistency` (`:136`) | Confirmed |
| `Assets/Editor/VKChessUIBuilder/Screens/SplashAndHomeScreenBuilder.cs:21,33` | `AspectRatioFitter.aspectRatio = 16f / 9f` (`1.7777778` in `MainMenu.unity:39548`) | `Splash_Backdrop.png` is `1920×1080` (2.62 MB) → **68.4% horizontal crop** on portrait! (`Home_ChessHero.png` is `1080×1920`.) | Confirmed (`UI-H03`) |
| `Assets/VKing/Scripts/Screens/SplashScreenAnimator.cs:147-150` | `xRange = 860f; maxY = 540f; wrapY = -520f;` | Particles spawn off-screen (`±860` on `±540` portrait canvas) and leave top/bottom ~420px empty | Confirmed (`UI-H03`) |
| `Assets/_Project/Scenes/Bootstrap.unity` | No Canvas (only `[GameManager]` + empty transform hosts) | Loads `MainMenu` after `0.1s` | Confirmed |
| `GameplayOffline.unity`, `GameplayOnline.unity`, `BoardPreview.unity` | 22-line / ~550 B empty stubs | Zero UI or gameplay objects | Confirmed (`AND-C04`) |

---

## 2. Complete Screen-by-Screen Inventory (All 30 `ScreenIds`)

| # | `ScreenId` | Runtime Script | Builder Method | Scene Wiring (`MainMenu.unity`) | Classification | Key Gaps |
|---|---|---|---|---|---|---|
| 01 | `SplashScreen` | `SplashScreen.cs`, `SplashScreenAnimator.cs` | `BuildSplash` | Partial (`_loadingLabel: null`) | Partially implemented | Skips Onboarding; 16:9 backdrop crops 68.4%; landscape particles; double `GlowPulse`; `_taglineGroup == _logoGroup` |
| 02 | `OnboardingScreen1` | `OnboardingScreen.cs` (shared) | **NONE** | Absent | **Missing** | In `ScreenIds.cs:23`, no builder, not in Validator; unguarded `_dots.Length` |
| 03 | `OnboardingScreen2` | `OnboardingScreen.cs` (shared) | **NONE** | Absent | **Missing** | Same as #02 |
| 04 | `OnboardingScreen3` | `OnboardingScreen.cs` (shared) | **NONE** | Absent | **Missing** | Same as #02 |
| 05 | `HomeScreen` | `HomeScreen.cs` | `BuildHome` | All fields wired (7 buttons) | Partially implemented / Disconnected | Carousel `onClick` lost on save; hardcoded `"Vignesh"`, `12`, `12,540`, unread `1`, `"v1.0.0"` vs `0.3.0`; `PlayerPrefs` only; clips 20:9/21:9 |
| 06 | `PlayModesScreen` | `PlayModesScreen.cs` | `BuildPlayModes` | 0 refs, 0 listeners | Placeholder-only / Disconnected | 4 cards + Back unwired; Room flows are toast stubs |
| 07 | `DifficultyScreen` | `DifficultyScreen.cs` | `BuildDifficulty` | All `{fileID: 0}`, 0 listeners | Placeholder-only / Disconnected | No Start button; `selected_difficulty` pref never read |
| 08 | `MatchmakingScreen` | `MatchmakingScreen.cs` | `BuildMatchmaking` | All `{fileID: 0}`, 0 listeners | Placeholder-only / Disconnected | `Update()` timer only; `CancelBtn` unwired; `EventBus` publish commented out |
| 09 | `GameResultScreen` | `GameResultScreen.cs` | `BuildGameResult` | All `{fileID: 0}`, 0 listeners | Placeholder-only / Disconnected | Misses `GameEndedEvent` while inactive; hardcodes `"You Won!"` for White & `"+10 Coins"` |
| 10 | `PauseMenuScreen` | `PauseMenuScreen.cs` | `BuildPauseMenu` | 0 refs, 0 listeners | Placeholder-only | 6 buttons unwired; `Time.timeScale=0` unpauses when opening Settings/Replay |
| 11 | `ReplayScreen` | `ReplayScreen.cs` | `BuildReplay` | All `{fileID: 0}`, 0 listeners | Placeholder-only / Disconnected | Static thumbnail; `"24 / 42"` vs `_totalMoves = 24` |
| 12 | `GameHistoryScreen` | `GameHistoryScreen.cs` | `BuildGameHistory` | All `{fileID: 0}`, 0 listeners | Placeholder-only (**CRASHES**) | NRE on open (`_listParent == null`); no `ScrollRect`; 4 fake rows |
| 13 | `PlayerProfileScreen` | `PlayerProfileScreen.cs` | `BuildProfile` | All `{fileID: 0}`, 0 listeners | Placeholder-only / Disconnected | Builder `"Vignesh"/12/152W` vs script `"Player"/1/0W`; ignores `ProfileService` |
| 14 | `FriendsScreen` | `FriendsScreen.cs` | `BuildFriends` | All `{fileID: 0}`, 0 listeners | Placeholder-only / Disconnected | No `ScrollRect`, no search `TMP_InputField`; 3 fake friends; ignores `FriendService` |
| 15 | `LeaderboardScreen` | `LeaderboardScreen.cs` | `BuildLeaderboard` | All `{fileID: 0}`, 0 listeners | Placeholder-only (**CRASHES**) | NRE on open (`_listParent == null`); no `ScrollRect`; `Tab` enum omits `"Friends"` |
| 16 | `DailyRewardsScreen` | `DailyRewardsScreen.cs` | `BuildDailyRewards` | All `{fileID: 0}`, `_streakDots: []` | Placeholder-only / Disconnected | Mojibake `"Day 7 â€” Special Reward"` in `MainMenu.unity:29307`; `ClaimFreePressed` doesn't add coins; UI `+100..350` vs script `+25/+100` |
| 17 | `CoinsRewardsScreen` | `CoinsRewardsScreen.cs` | `BuildCoinsRewards` | All `{fileID: 0}`, 0 listeners | Placeholder-only / Disconnected | Hardcodes `"12,540"`, `"Today: +0"`; ignores `RewardCenterController`/`RewardedAdService` |
| 18 | `BoardShopScreen` | `BoardShopScreen.cs` | `BuildBoardShop` | `_balanceText: null`, 0 listeners | Placeholder-only / Disconnected | `"Themes"` tab missing in enum; ignores `InventoryService`/`MarketplaceManager` |
| 19 | `PieceThemeScreen` | `PieceThemeScreen.cs` | `BuildPieceTheme` | 0 refs, 0 listeners | Placeholder-only / Disconnected | 4 cards & 2 tabs unwired; toast stubs |
| 20 | `SettingsScreen` | `SettingsScreen.cs` | `BuildSettings` | All `{fileID: 0}`, 0 listeners | Placeholder-only / Disconnected | Script wants 3 `Toggle` + 2 `TMP_Dropdown`, builder creates static text rows; `_languageDropdown` unused; no Privacy/Support/Delete buttons |
| 21 | `AchievementsScreen` | `AchievementsScreen.cs` | `BuildAchievements` | All `{fileID: 0}`, 0 listeners | Placeholder-only (**CRASHES**) | NRE on open (`_listParent == null`); no `ScrollRect`; `"12 / 36"` vs `"0 / 36"` |
| 22 | `ScheduledPlayScreen` | `ScheduledPlayScreen.cs` | `BuildScheduledPlay` | All `{fileID: 0}`, 0 listeners | Placeholder-only / Disconnected | Hardcoded `"Thu 24 / Fri 25 / Sat 26"`; no pickers; ignores `ScheduleService` |
| 23 | `NotificationsScreen` | `NotificationsScreen.cs` | `BuildNotifications` | All `{fileID: 0}`, 0 listeners | Placeholder-only (**CRASHES**) | NRE on open (`_listParent == null`); no `ScrollRect`; no empty state/clear button |
| 24 | `SupportScreen` | `SupportScreen.cs` | `BuildSupport` | All `{fileID: 0}`, 0 listeners | Placeholder-only / Disconnected | Script wants `TMP_Dropdown`, builder emits `TMP_InputField`; missing `_statusText` |
| 25 | `PrivacyPolicyScreen` | `PrivacyPolicyScreen.cs` | `BuildPrivacyPolicy` | 0 refs, 0 listeners | Placeholder-only | 7 headings only, no body text, no `ScrollRect`, link unwired (`https://vking.com/privacy`) |
| 26 | `DeleteAccountScreen` | `DeleteAccountScreen.cs` | `BuildDeleteAccount` | `_confirmToggle: null`, 0 listeners | Placeholder-only / Disconnected | Plain text `"[ ] I understand..."` instead of `Toggle`; no Cancel; ignores `AuthService` |
| 27 | `ConnectionErrorScreen` | `ConnectionErrorScreen.cs` | `BuildConnectionError` | `_errorText: null`, 0 listeners | Placeholder-only / Disconnected | Direct `Hide()` breaks Back stack; Retry unwired; no Exit |
| 28 | `UpdatePromptScreen` | `UpdatePromptScreen.cs` | `BuildUpdatePrompt` | All `{fileID: 0}`, 0 listeners | Placeholder-only / Disconnected | Direct `Hide()` breaks Back stack; `com.vigmate.chess` vs `VKing` |
| 29 | `GameplayHUDScreen` | `GameplayHUDScreen.cs` | `BuildGameplayHUD` | All `{fileID: 0}`, 0 listeners | Placeholder-only / Disconnected | `09:58`/`09:36` vs `300f`; misses events when inactive; Undo/Resign/Hint unwired |
| 30 | `ConfirmModal` | `VKingModal.cs` | `BuildConfirmModal` | All `{fileID: 0}`, 0 listeners | Placeholder-only / Broken | Builder uses `Button` instead of `VKingButton`; sorting order broken |

---

## 3. Itemized Issues (`UI-*`)

### Critical Issues

#### `UI-C01` — Zero persistent button listeners & 24/27 screens completely unwired in `MainMenu.unity`
- **Severity:** Critical | **Status:** Confirmed | **Module:** UI Wiring / Scene Serialization
- **File path:** `Assets/_Project/Scenes/MainMenu.unity`; `Assets/Editor/VKChessUIBuilder/Screens/*.cs`
- **Relevant class/method:** All `Build*` builders & `UIScreen` subclasses
- **Description:** `m_MethodName` appears **0 times** across **112 `UnityEngine.UI.Button` components** in `MainMenu.unity`. All screens except `HomeScreen` (partially `SplashScreen`) have `[SerializeField]` references set to `{fileID: 0}` / `[]`.
- **Actual evidence:** Direct scene scan of `MainMenu.unity` (80,348 lines).
- **Impact:** Virtually every button outside `HomeScreen`'s 7 runtime-bound buttons is dead in Play Mode and APK builds.
- **Reproduction/validation:** Open any screen other than Home and tap any button.
- **Recommended fix:** Assign all `[SerializeField]` references via `SerializedObject` / `ScreenFactory` and wire persistent listeners (`UnityEventTools.AddPersistentListener`) or runtime `BindListeners()` on every `UIScreen`.
- **Dependencies/risks:** Coordinate with `UI-M03` control type mismatches and real service wiring.
- **Runtime validation required:** Yes (PlayMode + Android).

#### `UI-C02` — `HomeModeCarousel` card buttons lost on scene save/reload
- **Severity:** Critical | **Status:** Confirmed | **Module:** Home UI / Carousel
- **File path:** `Assets/Editor/VKChessUIBuilder/Screens/SplashAndHomeScreenBuilder.cs:402`
- **Relevant class/method:** `SplashAndHomeScreenBuilder.BuildHome`
- **Description:** Calls `btn.onClick.AddListener(() => carousel.OnCardTapped(capturedIdx));` in Editor code. Runtime `AddListener` delegates are **never serialized** into `.unity` scenes.
- **Actual evidence:** Line 402; confirmed `m_MethodName` count = 0 in `MainMenu.unity`.
- **Impact:** Tapping any of the 5 mode cards (Online, Offline, Friends, AI Bot, 3D Chess) does nothing after reload/build.
- **Reproduction/validation:** Launch `MainMenu.unity` and click any carousel card.
- **Recommended fix:** Bind card buttons at runtime in `HomeModeCarousel.Awake()` (or serialize via `UnityEventTools`).
- **Dependencies/risks:** Low.
- **Runtime validation required:** Yes (PlayMode).

#### `UI-C03` — 4 guaranteed runtime `NullReferenceException` crashes on screen open
- **Severity:** Critical | **Status:** Confirmed | **Module:** UI Screens
- **File path:** `Assets/VKing/Scripts/Screens/GameHistoryScreen.cs`, `LeaderboardScreen.cs`, `AchievementsScreen.cs`, `NotificationsScreen.cs`
- **Relevant class/method:** `Populate()` / `RefreshList()` (`foreach (Transform child in _listParent)`)
- **Description:** All 4 iterate `foreach (Transform child in _listParent)` without null-checking `_listParent`, which is `{fileID: 0}` in `MainMenu.unity`.
- **Actual evidence:** Unguarded `foreach` + confirmed `{fileID: 0}` scene refs.
- **Impact:** Instant crash (`NullReferenceException`) when navigating to History, Leaderboard, Achievements, or Notifications.
- **Reproduction/validation:** Call `ScreenNavigator.Instance.Show(...)` for each screen.
- **Recommended fix:** Wire `_listParent` in builder AND guard `if (_listParent == null) return;` in all list screens (plus guard `_dots`/`_streakDots` in `OnboardingScreen`/`DailyRewardsScreen`).
- **Dependencies/risks:** Low.
- **Runtime validation required:** Yes (PlayMode).

### High Issues

#### `UI-H01` — Zero `Screen.safeArea` handling while `androidRenderOutsideSafeArea: 1`
- **Severity:** High | **Status:** Confirmed | **Module:** Responsive Layout
- **File path:** `ProjectSettings/ProjectSettings.asset:74,211`; `SplashAndHomeScreenBuilder.cs:239,451`; `VKChessUIComponents.cs:156-160`
- **Relevant class/method:** Missing `SafeAreaFitter` component
- **Description:** 0 `.cs` files anywhere under `Assets/` reference `Screen.safeArea`. TopBar (`y=-24`), Header (`y=0`), and Footer (`y=42`) sit directly inside camera cutouts, rounded corners, and gesture bars.
- **Actual evidence:** Global grep across `Assets/` returned 0 matches for `Screen.safeArea`.
- **Impact:** Unreachable/occluded HUD buttons on modern notched Android devices.
- **Reproduction/validation:** Test in Unity Device Simulator (Pixel 7 / Galaxy S23 / notched cutouts).
- **Recommended fix:** Add `SafeAreaFitter` inside `VKing_Canvas` keeping full-bleed backgrounds outside the fitted rect.
- **Dependencies/risks:** Must account for final Portrait vs Landscape decision.
- **Runtime validation required:** Yes (Device Simulator + physical Android).

#### `UI-H02` — Horizontal clipping on 20:9 and 21:9 devices (`matchWidthOrHeight: 0.5`)
- **Severity:** High | **Status:** Confirmed | **Module:** Responsive Layout
- **File path:** `VKChessUIBuilder.cs:237`; `SplashAndHomeScreenBuilder.cs:242,310-311,428-430`; `EconomyShopScreenBuilder.cs:96-97,132-133`; `GameplayScreenBuilder.cs:215-236`
- **Relevant class/method:** `CanvasScaler` + center-anchored fixed pixel layouts
- **Description:** At 20:9 (`1080×2400`) virtual width drops to `966px` (`±483`); at 21:9 (`1080×2520`) it drops to `943px` (`±471`). Fixed elements reach `±488` (`AvatarBtn`), `±492.5` (`BgRook`), `±478` (`Quick_*`), `±475` (shop cards), `±480` (`GameplayHUD` bars), `±472` (`PauseBtn`).
- **Actual evidence:** Verified exact math from builder coordinates.
- **Impact:** Clipped buttons and cards on common modern Android aspect ratios.
- **Reproduction/validation:** Set Game View to `1080×2400` or `1080×2520`.
- **Recommended fix:** Switch `matchWidthOrHeight = 0f` (for portrait) or convert corner bars to edge-anchored layouts and shrink fixed `940px` cards.
- **Dependencies/risks:** Coordinate with final orientation decision.
- **Runtime validation required:** Yes.

#### `UI-H03` — Splash screen landscape leftovers (`1920×1080` backdrop crop, off-screen particles, double glow, double logo fade)
- **Severity:** High | **Status:** Confirmed | **Module:** Splash UI
- **File path:** `SplashAndHomeScreenBuilder.cs:21,33,183`; `SplashScreenAnimator.cs:98,109,113,147-150`; `SplashScreen.cs:57`; `Assets/VKing/Art/Splash/Splash_Backdrop.png`
- **Relevant class/method:** `BuildSplash`, `SplashScreenAnimator.IntroSequence`, `ParticleDrift`
- **Description:** 4 stacked defects: (1) `Splash_Backdrop.png` is `1920×1080` (2.62 MB) with `arf.aspectRatio = 16f/9f` → crops **68.4%** horizontally on portrait; (2) `ParticleDrift` uses `xRange=860, maxY=540, wrapY=-520`; (3) `SplashScreen.cs:57` & `IntroSequence:113` start two competing `GlowPulse()` coroutines; (4) `_taglineGroup = logoCG` snaps the logo back to `0` alpha and fades it twice.
- **Actual evidence:** Confirmed lines + PNG dimensions.
- **Impact:** Severe visual cropping, off-screen particles, flickering glow, double-blinking logo.
- **Reproduction/validation:** Play `MainMenu.unity` from start.
- **Recommended fix:** Match backdrop aspect ratio to target orientation; update particle bounds; cancel prior glow coroutine; create separate `CanvasGroup` for tagline.
- **Dependencies/risks:** Depends on Portrait vs Landscape choice.
- **Runtime validation required:** Yes (PlayMode).

#### `UI-H04` — Unwired Header `BackButton` & `VKingButton` pointer bugs
- **Severity:** High | **Status:** Confirmed | **Module:** UI Components / Navigation
- **File path:** `VKChessUIComponents.cs:168-171`; `Assets/VKing/Scripts/Components/VKingButton.cs:61-73`
- **Relevant class/method:** `Header`, `VKingButton.OnPointerUp`
- **Description:** Every screen's Header `BackButton` has no listener wired to `NavigateBack()`. `VKingButton` fires `OnClick` on `OnPointerUp` even when dragged off the button, and lacks `OnPointerExit` to reset `localScale` from `0.96f`.
- **Actual evidence:** Lines cited.
- **Impact:** Users cannot navigate back via top-left Back button; `VKingButton` triggers unintended taps and gets stuck scaled down.
- **Reproduction/validation:** Press Back button on any sub-screen; drag off a `VKingButton` and release.
- **Recommended fix:** Wire `Header.BackButton` to owning `UIScreen.NavigateBack()`; switch `VKingButton` to `IPointerClickHandler` and reset scale in `OnPointerExit`.
- **Dependencies/risks:** Low.
- **Runtime validation required:** Yes (PlayMode).

#### `UI-H05` — Zero `ScrollRect`s across all list and legal screens
- **Severity:** High | **Status:** Confirmed | **Module:** UI Layout
- **File path:** `Assets/_Project/Scenes/MainMenu.unity`; `VKChessUIComponents.cs:316-356`
- **Relevant class/method:** `UIComponents.ScrollList` (never called)
- **Description:** `MainMenu.unity` contains **0 `ScrollRect` components**. `GameHistory`, `Friends`, `Leaderboard`, `Achievements`, `Notifications`, `PrivacyPolicy`, `Settings`, `BoardShop`, `PieceTheme` cannot scroll.
- **Actual evidence:** Scene scan + builder grep.
- **Impact:** Content overflows or clips off-screen once real data loads.
- **Reproduction/validation:** Populate >5 rows on any list screen.
- **Recommended fix:** Wrap dynamic lists and policy content using `UIComponents.ScrollList`.
- **Dependencies/risks:** Low.
- **Runtime validation required:** Yes (PlayMode).

#### `UI-H06` — `ModalBlocker` `overrideSorting: 0` bug & `ConfirmModal` sorting/type mismatch
- **Severity:** High | **Status:** Confirmed | **Module:** Modal System
- **File path:** `VKChessUIBuilder.cs:260-265`; `SystemScreenBuilder.cs:192`; `MainMenu.unity:28518`
- **Relevant class/method:** `BuildModalBlocker`, `BuildConfirmModal`, `VKingModal`
- **Description:** `go.SetActive(false)` is called *before* adding `Canvas` (`overrideSorting = true`, `sortingOrder = 90`), so `MainMenu.unity:28518` serialized **`m_OverrideSorting: 0`**. Meanwhile `ConfirmModal` has no `Canvas` override (`sortingOrder: 0`) — fixing `ModalBlocker` alone would cover and block `ConfirmModal`! Also builder uses `Button` instead of `VKingButton`, and `ModalBlocker`'s button has no dismiss listener.
- **Actual evidence:** `MainMenu.unity:28518` (`m_OverrideSorting: 0`), `VKChessUIBuilder.cs:260-265`.
- **Impact:** Broken confirmation dialogs and unclickable modals.
- **Reproduction/validation:** Call `ScreenNavigator.Instance.ShowModal(...)`.
- **Recommended fix:** Set `overrideSorting = true` *before* `SetActive(false)`; add `Canvas(sortingOrder = 91)` on `ConfirmModal`; use `VKingButton` and wire `ModalBlocker` dismiss.
- **Dependencies/risks:** Low.
- **Runtime validation required:** Yes (PlayMode).

#### `UI-H07` — `GameResultScreen` misses `GameEndedEvent` while inactive & hardcodes White win / coins
- **Severity:** High | **Status:** Confirmed | **Module:** Gameplay UI
- **File path:** `Assets/VKing/Scripts/Screens/GameResultScreen.cs:24-32,47-65`
- **Relevant class/method:** `OnEnable`, `OnDisable`, `Populate`
- **Description:** Subscribes to `GameEndedEvent` in `OnEnable()`, so while hidden (`SetActive(false)`), it **never receives** match completion. `Populate()` hardcodes `WhiteWins => "You Won!"`, `BlackWins => "Defeat"` regardless of local color, and `"+10 Coins Earned"`.
- **Actual evidence:** Lines 24–32, 47–65.
- **Impact:** Blank/stale result screen; Black players see `"Defeat"` when winning.
- **Reproduction/validation:** Win a match as Black and open `GameResultScreen`.
- **Recommended fix:** Pass result/localColor/coins via navigator payload or persistent result holder; compute Win/Loss from `winner == localColor`.
- **Dependencies/risks:** Coordinate with `GAME-H06`.
- **Runtime validation required:** Yes (PlayMode).

#### `UI-H08` — Direct `Hide()` breaks Back stack; `PauseMenuScreen` silently unpauses
- **Severity:** High | **Status:** Confirmed | **Module:** Navigation
- **File path:** `ConnectionErrorScreen.cs:18`; `UpdatePromptScreen.cs:23`; `PauseMenuScreen.cs:33-34`; `ScreenNavigator.cs:81`
- **Relevant class/method:** `OnRetryPressed`, `OnLaterPressed`, `OnShow`/`OnHide`, `ScreenNavigator.Back`
- **Description:** `ConnectionErrorScreen` and `UpdatePromptScreen` call `Hide()` directly, leaving `_currentScreen` stale. `PauseMenuScreen` sets `Time.timeScale = 1f` on hide, silently unpausing gameplay when opening Settings or Replay. `ScreenNavigator.Back()` logs `"No history."` with no Android exit prompt.
- **Actual evidence:** Lines cited.
- **Impact:** Broken Back navigation, blank screens, live clock/AI running behind Settings.
- **Reproduction/validation:** Open Pause → Settings (game resumes in background).
- **Recommended fix:** Route dismissal through `ScreenNavigator`; track pause state via `OfflineGameController`/`GameManager` instead of `OnHide` `timeScale = 1f`; add exit-confirmation modal on empty back stack.
- **Dependencies/risks:** Low.
- **Runtime validation required:** Yes (PlayMode).

#### `UI-H09` — UTF-8 mojibake baked into `MainMenu.unity` & builder sources
- **Severity:** High | **Status:** Confirmed | **Module:** UI Localization / Encoding
- **File path:** `EconomyShopScreenBuilder.cs:44`; `MainMenu.unity:29307`; `CoinBalanceDisplay.cs:16`
- **Relevant class/method:** `BuildDailyRewards`, `CoinBalanceDisplay._format`
- **Description:** `"Day 7 â€” Special Reward"` is serialized verbatim in `MainMenu.unity:29307` (`\xE2\u20AC\u201D`). `CoinBalanceDisplay._format` contains `"ðŸª™ {0:N0}"`. Builder files contain garbled box-drawing/dashes.
- **Actual evidence:** Verified directly in `MainMenu.unity:29307` and C# source.
- **Impact:** Visible garbled characters in production UI.
- **Reproduction/validation:** Inspect Daily Rewards Day 7 banner or `CoinBalanceDisplay`.
- **Recommended fix:** Re-save files as UTF-8, replace mojibake with clean ASCII/Unicode or TMP `<sprite>` icons, regenerate `MainMenu.unity`.
- **Dependencies/risks:** Regenerate scene cleanly.
- **Runtime validation required:** Yes (PlayMode).

### Medium Issues (`UI-M01` – `UI-M08`)

| ID | Status | File & Method | Summary | Recommended Fix | Runtime Val |
|---|---|---|---|---|---|
| `UI-M01` | Confirmed | `HomeModeCarousel.cs:54,60,111,121,141,175-185` | Raw screen-pixel drag deltas not divided by `canvas.scaleFactor`; resets `_selectedIndex = 0` on `OnEnable()`; calls `SetAsFirstSibling/LastSibling` every frame during snap; single `if` wrap instead of `while`. | Divide deltas by `canvas.scaleFactor`; preserve selected mode; reorder siblings only when index changes. | Yes |
| `UI-M02` | Confirmed | `HomeScreen.cs:119-136`, `SplashAndHomeScreenBuilder.cs`, `SocialScreenBuilder.cs`, `GameplayScreenBuilder.cs`, `EconomyShopScreenBuilder.cs` | Hardcoded dummy data (`"Vignesh"`, `Level 12`, `12,540`, `Arjun K.`, `152W/48L`, `"Thu 24/Fri 25/Sat 26"`, `"v1.0.0"` vs `0.3.0`, `Day 1..6: +100..350` vs `+25/+100`) — zero connection to `_Project/Scripts/` services. | Bind all screens to real services (`CoinWallet`, `ProfileService`, `DailyRewardService`, etc.) and `Application.version`. | Yes |
| `UI-M03` | Confirmed | `SystemScreenBuilder.cs:16,45,114`; `VKChessUIBuilder.cs:348-350`; `LoadingOverlay.cs:16` | Builder/script type mismatches (`Settings` static rows vs `Toggle`/`TMP_Dropdown`; `Support` `TMP_InputField` vs `TMP_Dropdown`; `DeleteAccount` text vs `Toggle`; `LoadingOverlay._spinner` null & no rotation logic). | Align builder control types to scripts and add spinner rotation coroutine/update. | Yes |
| `UI-M04` | Confirmed | `ScreenIds.cs:23`, `VKChessUIBuilder.cs:16,101,154,159`, `VKChessUIValidator.cs:16-25,117` | `ScreenIds` defines **30 IDs** (29 screens + modal); builder creates **27** (omits `Onboarding1/2/3`); comments/dialogs claim **29**. | Restore `Onboarding1/2/3` builders + flow OR remove from `ScreenIds.cs`, and align comments. | No |
| `UI-M05` | Confirmed | `VKChessUIComponents.cs:166`, `SplashAndHomeScreenBuilder.cs:271`, `GameplayScreenBuilder.cs:236`, `VKingDesignSystem.cs:58` | Small touch targets (`46–64px` ≈ `15–21dp` vs 48dp min) and small fonts (`10–18px` at `1080×1920`). | Increase interactive hit areas (transparent padding / `120–144px`) and raise minimum readable font sizes. | Yes |
| `UI-M06` | Confirmed | `ScreenNavigator.cs:143`, `VKChessUIBuilder.cs:218`, `MainMenu.unity:14870` | Legacy `Input.GetKeyDown(KeyCode.Escape)` & `StandaloneInputModule` (works only while `activeInputHandler: 2`). | Migrate to `InputSystemUIInputModule` and Input System actions. | Yes |
| `UI-M07` | Confirmed | `VKChessUIComponents.cs:208`, `VKChessUIBuilder.cs:286,298`, `VKingModal.cs:22-23,57-67` | `InputField` `TextArea` lacks `RectMask2D`; `ToastOverlay` has `GraphicRaycaster`/`raycastTarget=true` and `enableWordWrapping=false`; `VKingModal` never clears `OnConfirm`/`OnCancel`. | Add `RectMask2D`, remove toast `GraphicRaycaster`, enable wrapping, clear modal events on close. | Yes |
| `UI-M08` | Confirmed | `VKChessUIValidator.cs` | Validator misses: null `[SerializeField]` refs, persistent button listeners, `Screen.safeArea`, 20:9/21:9 overflow, `overrideSorting`, `ScrollRect`s, duplicate `EventSystem`/roots, mojibake, sprite aspect mismatch, `Onboarding1/2/3`, other scenes. | Expand validator checks to fail on unwired refs/listeners, aspect mismatches, and sorting errors. | No |

### Low Issues (`UI-L01` – `UI-L03`)

- **`UI-L01`** (Confirmed) — Stale `1920×1080` landscape comments/method names in `VKChessUIBuilder.cs:236`, `VKChessGameViewSetup.cs:69-102`, `VKChessUIValidator.cs:136`, `SplashAndHomeScreenBuilder.cs:21`.
- **`UI-L02`** (Potential) — `Assets/VKing/{Fonts,Materials,Prefabs,Resources}/` empty (uses default `LiberationSans SDF`); deprecated `enableWordWrapping` TMP API (`UIComponents.cs:58`, `VKChessUIBuilder.cs:286`, `SplashAndHomeScreenBuilder.cs:169`) may warn/break in newer Unity 6 TMP.
- **`UI-L03`** (Potential) — Raw Unicode emojis (`🪙`, `🏆`, `🔥`, `💡`) in `CoinBalanceDisplay.cs:15`, `GameResultScreen.cs:57,64`, `DailyRewardsScreen.cs:31,47`, `CoinsRewardsScreen.cs:17`, `BoardShopScreen.cs:17`, `GameplayHUDScreen.cs:56` may render as missing squares `□` if TMP font fallback lacks emoji mapping (unverified in Play Mode).
