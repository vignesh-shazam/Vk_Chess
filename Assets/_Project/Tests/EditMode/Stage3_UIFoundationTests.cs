using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using ChessRealms.Chess;
using ChessRealms.Chess.Engine;
using VKing.UI;
using VKing.UI.Components;
using VKing.UI.Screens;

namespace ChessRealms.Tests
{
    /// <summary>
    /// Stage 3 — UI Foundation, Navigation, Lifecycle, Components, Safe Area & Integration Tests.
    /// Does not rely on arbitrary scene hierarchies or physical Android devices.
    /// </summary>
    public class Stage3_UIFoundationTests
    {
        private readonly List<GameObject> _created = new();

        [TearDown]
        public void TearDown()
        {
            for (int i = _created.Count - 1; i >= 0; i--)
                if (_created[i] != null)
                    Object.DestroyImmediate(_created[i]);
            _created.Clear();
        }

        private GameObject Track(GameObject go)
        {
            _created.Add(go);
            return go;
        }

        private T CreateScreen<T>(string id) where T : UIScreen
        {
            var go = Track(new GameObject(id, typeof(RectTransform)));
            var s = go.AddComponent<T>();
            s.SetScreenIdForTesting(id);
            return s;
        }

        private ScreenNavigator CreateNavigator(params UIScreen[] screens)
        {
            var go = Track(new GameObject("Nav", typeof(RectTransform)));
            var nav = go.AddComponent<ScreenNavigator>();
            typeof(ScreenNavigator)
                .GetField("_allScreens", BindingFlags.NonPublic | BindingFlags.Instance)
                ?.SetValue(nav, screens);
            typeof(ScreenNavigator)
                .GetField("_startScreenId", BindingFlags.NonPublic | BindingFlags.Instance)
                ?.SetValue(nav, string.Empty);
            nav.InitializeNavigator(showStartScreen: false);
            return nav;
        }

        // ── 1–3. Screen Registry ─────────────────────────────────────────────

        [Test]
        public void Registry_AcceptsValidScreenAndFindsIt()
        {
            var reg = new ScreenRegistry();
            var screen = CreateScreen<UIScreen>("TestValid");
            Assert.IsTrue(reg.TryRegister(screen, out string err), err);
            Assert.IsTrue(reg.Contains("TestValid"));
            Assert.IsTrue(reg.TryGet("TestValid", out var found));
            Assert.AreSame(screen, found);
        }

        [Test]
        public void Registry_RejectsDuplicateIdsAndEmptyIds()
        {
            var reg = new ScreenRegistry();
            var a = CreateScreen<UIScreen>("DupId");
            var b = CreateScreen<UIScreen>("DupId");
            var empty = CreateScreen<UIScreen>("");

            Assert.IsTrue(reg.TryRegister(a, out _));
            Assert.IsFalse(reg.TryRegister(b, out string dupErr));
            StringAssert.Contains("Duplicate", dupErr);
            Assert.IsFalse(reg.TryRegister(empty, out _));
            Assert.IsFalse(reg.TryRegister(null, out _));
            Assert.AreEqual(1, reg.Count);
        }

        [Test]
        public void Registry_ValidateFlagsMissingExpectedIds()
        {
            var reg = new ScreenRegistry();
            reg.TryRegister(CreateScreen<UIScreen>(ScreenIds.Home), out _);
            var issues = reg.Validate(new[] { ScreenIds.Home, ScreenIds.Settings });
            Assert.AreEqual(1, issues.Count);
            StringAssert.Contains(ScreenIds.Settings, issues[0]);
        }

        // ── 4–7. Navigation & History ────────────────────────────────────────

        [Test]
        public void Navigator_UnknownScreenId_FailsGracefully()
        {
            var home = CreateScreen<UIScreen>(ScreenIds.Home);
            var nav = CreateNavigator(home);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("Unknown ScreenId"));
            Assert.IsFalse(nav.Show("DoesNotExist"));
            Assert.AreEqual(string.Empty, nav.CurrentScreenId);
        }

        [Test]
        public void Navigator_OpenHistoryBackAndReturnToHome()
        {
            var home = CreateScreen<UIScreen>(ScreenIds.Home);
            var settings = CreateScreen<UIScreen>(ScreenIds.Settings);
            var support = CreateScreen<UIScreen>(ScreenIds.Support);
            var nav = CreateNavigator(home, settings, support);

            Assert.IsTrue(nav.Show(ScreenIds.Home));
            Assert.IsTrue(nav.Show(ScreenIds.Settings));
            Assert.IsTrue(nav.Show(ScreenIds.Support));
            Assert.AreEqual(2, nav.HistoryCount);
            Assert.AreEqual(ScreenIds.Support, nav.CurrentScreenId);

            Assert.IsTrue(nav.Back());
            Assert.AreEqual(ScreenIds.Settings, nav.CurrentScreenId);
            Assert.IsTrue(settings.IsVisible);
            Assert.IsFalse(support.IsVisible);

            Assert.IsTrue(nav.ReturnToHome());
            Assert.AreEqual(ScreenIds.Home, nav.CurrentScreenId);
            Assert.AreEqual(0, nav.HistoryCount);
        }

        [Test]
        public void Navigator_DuplicateOpenDoesNotPushDuplicateHistory()
        {
            var home = CreateScreen<UIScreen>(ScreenIds.Home);
            var settings = CreateScreen<UIScreen>(ScreenIds.Settings);
            var nav = CreateNavigator(home, settings);

            Assert.IsTrue(nav.Show(ScreenIds.Home));
            Assert.IsTrue(nav.Show(ScreenIds.Settings));
            Assert.IsTrue(nav.Show(ScreenIds.Settings));
            Assert.AreEqual(1, nav.HistoryCount);
            Assert.AreEqual(ScreenIds.Settings, nav.CurrentScreenId);
        }

        // ── 8–9. Modals & Listener Cleanup ───────────────────────────────────

        [Test]
        public void Modal_OpensDeduplicatesClosesAndClearsCallbacks()
        {
            var modal = CreateScreen<VKingModal>(ScreenIds.ConfirmModal);
            var nav = CreateNavigator(modal);

            int confirmCount = 0;
            Assert.IsTrue(nav.ShowConfirmModal("Title", "Msg", () => confirmCount++));
            Assert.IsTrue(nav.IsModalOpen);
            Assert.IsTrue(modal.IsOpen);
            Assert.AreEqual(ScreenIds.ConfirmModal, nav.CurrentModalId);

            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning,
                new System.Text.RegularExpressions.Regex("already open"));
            Assert.IsFalse(nav.ShowModal(ScreenIds.ConfirmModal));
            Assert.AreEqual(ScreenIds.ConfirmModal, nav.CurrentModalId);

            modal.InvokeConfirmForTesting();
            Assert.AreEqual(1, confirmCount);
            Assert.IsFalse(nav.IsModalOpen);
            Assert.IsFalse(modal.IsOpen);
            Assert.AreEqual(string.Empty, nav.CurrentModalId);

            // Re-invoking must not re-fire stale callback
            modal.InvokeConfirmForTesting();
            Assert.AreEqual(1, confirmCount);

            // Reopening after close must succeed and invoke only the new callback
            int secondCount = 0;
            Assert.IsTrue(nav.ShowConfirmModal("Second", "Msg2", () => secondCount++));
            Assert.IsTrue(nav.IsModalOpen);
            modal.InvokeConfirmForTesting();
            Assert.AreEqual(1, confirmCount, "First callback must not re-fire on reopen.");
            Assert.AreEqual(1, secondCount, "Second callback must fire exactly once.");
            Assert.IsFalse(nav.IsModalOpen);
        }

        [Test]
        public void VKingButton_ClearListenersAndDisabledStatePreventCallbacks()
        {
            var go = Track(new GameObject("Btn", typeof(RectTransform)));
            var btn = go.AddComponent<VKingButton>();
            int calls = 0;
            btn.OnClick += () => calls++;

            btn.SetInteractable(false);
            btn.Click();
            Assert.AreEqual(0, calls);

            btn.SetInteractable(true);
            btn.Click();
            Assert.AreEqual(1, calls);

            btn.ClearListeners();
            btn.Click();
            Assert.AreEqual(1, calls);
        }

        [Test]
        public void ToggleAndTabButtons_UpdateStateWithoutDuplicateCallbacks()
        {
            var tgo = Track(new GameObject("Toggle", typeof(RectTransform), typeof(Button)));
            var toggle = tgo.AddComponent<VKingToggleButton>();
            int toggles = 0;
            toggle.OnValueChanged += _ => toggles++;
            toggle.Toggle();
            toggle.Toggle();
            Assert.AreEqual(2, toggles);
            Assert.IsFalse(toggle.IsOn);

            var tabGo = Track(new GameObject("Tab", typeof(RectTransform), typeof(Button)));
            var tab = tabGo.AddComponent<VKingTabButton>();
            int picked = -1;
            tab.Configure(2, "Themes", false, idx => picked = idx);
            tab.Select();
            Assert.AreEqual(2, picked);
        }

        // ── 10. Safe Area & Landscape CanvasScaler ───────────────────────────

        [Test]
        public void SafeAreaFitter_ComputesExpectedNormalizedAnchors()
        {
            SafeAreaFitter.ComputeNormalizedAnchors(
                new Rect(96f, 44f, 1728f, 1036f), 1920, 1080,
                out var min, out var max);

            Assert.AreEqual(0.05f, min.x, 0.0001f);
            Assert.AreEqual(44f / 1080f, min.y, 0.0001f);
            Assert.AreEqual(0.95f, max.x, 0.0001f);
            Assert.AreEqual(1f, max.y, 0.0001f);

            // Invalid/zero dimensions fall back safely to full screen
            SafeAreaFitter.ComputeNormalizedAnchors(Rect.zero, 0, 0, out min, out max);
            Assert.AreEqual(Vector2.zero, min);
            Assert.AreEqual(Vector2.one, max);
        }

        [Test]
        public void DesignSystem_ReferenceResolutionIsLandscape1920x1080()
        {
            Assert.AreEqual(1920f, DS.RefWidth);
            Assert.AreEqual(1080f, DS.RefHeight);

            var go = Track(new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)));
            var cs = go.GetComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(DS.RefWidth, DS.RefHeight);
            cs.matchWidthOrHeight = 0.5f;
            Assert.AreEqual(1920f, cs.referenceResolution.x);
            Assert.AreEqual(1080f, cs.referenceResolution.y);
            Assert.Greater(cs.referenceResolution.x, cs.referenceResolution.y);
        }

        // ── 11. Null-safe List Screens & Missing Optional Components ─────────

        [Test]
        public void ListScreens_OpenSafelyWithoutListParentOrPrefabs()
        {
            Assert.DoesNotThrow(() => CreateScreen<GameHistoryScreen>(ScreenIds.GameHistory).Show());
            Assert.DoesNotThrow(() => CreateScreen<LeaderboardScreen>(ScreenIds.Leaderboard).Show());
            Assert.DoesNotThrow(() => CreateScreen<AchievementsScreen>(ScreenIds.Achievements).Show());
            Assert.DoesNotThrow(() => CreateScreen<NotificationsScreen>(ScreenIds.Notifications).Show());
            Assert.DoesNotThrow(() => CreateScreen<FriendsScreen>(ScreenIds.Friends).Show());
            Assert.DoesNotThrow(() => CreateScreen<OnboardingScreen>(ScreenIds.Onboarding1).Show());
            Assert.DoesNotThrow(() => CreateScreen<DailyRewardsScreen>(ScreenIds.DailyRewards).Show());
        }

        // ── 12. Overlays (Loading & Error) ───────────────────────────────────

        [Test]
        public void LoadingOverlayAndErrorDialog_ShowAndDismissSafely()
        {
            var lgo = Track(new GameObject("Loading", typeof(RectTransform)));
            var loading = lgo.AddComponent<LoadingOverlay>();
            loading.ShowInstance("Syncing...");
            Assert.IsTrue(loading.IsVisible);
            loading.HideInstance();
            Assert.IsFalse(loading.IsVisible);

            var ego = Track(new GameObject("Error", typeof(RectTransform)));
            var err = ego.AddComponent<ErrorDialog>();
            err.ShowInstance("Oops", "Failed", null, null);
            Assert.IsTrue(err.IsVisible);
            err.DismissInstance();
            Assert.IsFalse(err.IsVisible);
        }

        // ── 13–14. Chess Engine Isolation & Promotion Picker ─────────────────

        [Test]
        public void Navigation_DoesNotModifyChessEngineState()
        {
            var engine = new ChessEngine();
            string initialFen = engine.CurrentFEN;

            var home = CreateScreen<UIScreen>(ScreenIds.Home);
            var settings = CreateScreen<UIScreen>(ScreenIds.Settings);
            var nav = CreateNavigator(home, settings);

            nav.Show(ScreenIds.Home);
            nav.Show(ScreenIds.Settings);
            nav.Back();

            Assert.AreEqual(initialFen, engine.CurrentFEN);
            Assert.AreEqual(0, engine.MoveHistory.Count);
        }

        [Test]
        public void PromotionPicker_AcceptsAllFourValidPieces_RejectsInvalid()
        {
            var go = Track(new GameObject("Promo", typeof(RectTransform)));
            var picker = go.AddComponent<PromotionPickerUI>();

            var valid = new[]
            {
                ChessPieceType.Queen, ChessPieceType.Rook,
                ChessPieceType.Bishop, ChessPieceType.Knight
            };
            foreach (var p in valid)
            {
                ChessPieceType chosen = ChessPieceType.None;
                picker.Open(piece => chosen = piece);
                Assert.IsTrue(picker.IsOpen);
                picker.ChoosePiece(p);
                Assert.AreEqual(p, chosen);
                Assert.IsFalse(picker.IsOpen);
            }

            bool called = false;
            picker.Open(_ => called = true);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning,
                new System.Text.RegularExpressions.Regex("Invalid promotion piece"));
            picker.ChoosePiece(ChessPieceType.King);
            Assert.IsFalse(called);
            Assert.IsTrue(picker.IsOpen);
            picker.Cancel();
            Assert.IsFalse(picker.IsOpen);
        }

        // ── 15. GameResultScreen Pending Result Flow ─────────────────────────

        [Test]
        public void GameResultScreen_ComputesVictoryRelativeToLocalColor()
        {
            GameResultScreen.SetPendingResult(GameResult.BlackWins, ChessColor.Black, 42);
            var screen = CreateScreen<GameResultScreen>(ScreenIds.GameResult);
            var heading = Track(new GameObject("Heading", typeof(RectTransform))).AddComponent<TMPro.TextMeshProUGUI>();
            typeof(GameResultScreen)
                .GetField("_resultHeading", BindingFlags.NonPublic | BindingFlags.Instance)
                ?.SetValue(screen, heading);

            screen.Show();
            Assert.AreEqual("Victory", heading.text);

            screen.Populate(GameResult.BlackWins, ChessColor.White, 42);
            Assert.AreEqual("Defeat", heading.text);
        }
    }
}
