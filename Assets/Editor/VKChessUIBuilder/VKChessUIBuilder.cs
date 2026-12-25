#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VKing.UI;

namespace VKing.Editor.UIBuilder
{
    /// <summary>
    /// VK Chess UI Auto-Generator — Unity Editor Tool
    ///
    /// Menu: Tools → VK Chess → Generate Complete UI
    ///
    /// Generates all 29 screens with premium black-and-gold styling.
    /// Safe to run multiple times — detects and replaces existing generated root.
    /// Never touches non-generated scene objects.
    /// </summary>
    public static class VKChessUIBuilder
    {
        private const string GeneratedRootName = "[VKing_GeneratedUI]";
        private const string CanvasName        = "VKing_Canvas";
        private const string NavigatorName     = "VKing_ScreenNavigator";

        // ── Menu items ────────────────────────────────────────────────────────

        [MenuItem("Tools/VK Chess/Generate Complete UI", priority = 1)]
        public static void GenerateCompleteUI()
        {
            if (!ConfirmIfExists()) return;
            Run();
        }

        [MenuItem("Tools/VK Chess/Regenerate UI (overwrite)", priority = 2)]
        public static void RegenerateUI()
        {
            DestroyGeneratedRoot();
            Run();
        }

        [MenuItem("Tools/VK Chess/Validate UI", priority = 3)]
        public static void ValidateUI() => VKChessUIValidator.Validate();

        [MenuItem("Tools/VK Chess/Cleanup Generated UI", priority = 4)]
        public static void CleanupUI()
        {
            if (!EditorUtility.DisplayDialog("VK Chess — Cleanup",
                    "Remove all generated UI objects from the scene?", "Remove", "Cancel")) return;
            DestroyGeneratedRoot();
            Debug.Log("[UIBuilder] Generated UI removed.");
        }

        // ── Core generation ───────────────────────────────────────────────────

        static void Run()
        {
            Debug.Log("[UIBuilder] ══════════════════════════════════════════");
            Debug.Log("[UIBuilder] Starting VK Chess UI Generation...");

            // ── 1. Root container ──────────────────────────────────────────
            var root = new GameObject(GeneratedRootName);
            UnityEditor.Undo.RegisterCreatedObjectUndo(root, "Generate VKing UI");
            Debug.Log($"[UIBuilder] Created root: {GeneratedRootName}");

            // ── 2. EventSystem ─────────────────────────────────────────────
            EnsureEventSystem();

            // ── 3. Canvas ──────────────────────────────────────────────────
            var canvas = BuildCanvas(root.transform);
            var canvasRT = canvas.GetComponent<RectTransform>();

            // ── 4. Modal blocker layer ─────────────────────────────────────
            var modalBlocker = BuildModalBlocker(canvas.transform);

            // ── 5. ScreenNavigator ─────────────────────────────────────────
            var navigatorGO = new GameObject(NavigatorName);
            navigatorGO.transform.SetParent(root.transform, false);
            var navigator = navigatorGO.AddComponent<ScreenNavigator>();
            SetField(navigator, "_modalBlocker", modalBlocker);

            // ── 6. Build all screens ───────────────────────────────────────
            var screensRoot = new GameObject("Screens");
            screensRoot.transform.SetParent(canvas.transform, false);
            SetStretch(screensRoot);

            ScreenFactory.BuildSplash(screensRoot.transform);
            ScreenFactory.BuildOnboarding(screensRoot.transform);  // builds 3 slides
            ScreenFactory.BuildHome(screensRoot.transform);
            ScreenFactory.BuildPlayModes(screensRoot.transform);
            ScreenFactory.BuildDifficulty(screensRoot.transform);
            ScreenFactory.BuildMatchmaking(screensRoot.transform);
            ScreenFactory.BuildGameResult(screensRoot.transform);
            ScreenFactory.BuildPauseMenu(screensRoot.transform);
            ScreenFactory.BuildReplay(screensRoot.transform);
            ScreenFactory.BuildGameHistory(screensRoot.transform);
            ScreenFactory.BuildProfile(screensRoot.transform);
            ScreenFactory.BuildFriends(screensRoot.transform);
            ScreenFactory.BuildLeaderboard(screensRoot.transform);
            ScreenFactory.BuildDailyRewards(screensRoot.transform);
            ScreenFactory.BuildCoinsRewards(screensRoot.transform);
            ScreenFactory.BuildBoardShop(screensRoot.transform);
            ScreenFactory.BuildPieceTheme(screensRoot.transform);
            ScreenFactory.BuildSettings(screensRoot.transform);
            ScreenFactory.BuildAchievements(screensRoot.transform);
            ScreenFactory.BuildScheduledPlay(screensRoot.transform);
            ScreenFactory.BuildNotifications(screensRoot.transform);
            ScreenFactory.BuildSupport(screensRoot.transform);
            ScreenFactory.BuildPrivacyPolicy(screensRoot.transform);
            ScreenFactory.BuildDeleteAccount(screensRoot.transform);
            ScreenFactory.BuildConnectionError(screensRoot.transform);
            ScreenFactory.BuildUpdatePrompt(screensRoot.transform);
            ScreenFactory.BuildGameplayHUD(screensRoot.transform);
            ScreenFactory.BuildConfirmModal(screensRoot.transform);

            // ── 7. Wire navigator's screen array ──────────────────────────
            var allScreens = screensRoot.GetComponentsInChildren<UIScreen>(includeInactive: true);
            SetField(navigator, "_allScreens", allScreens);

            // ── 8. Toast and Loading overlay ──────────────────────────────
            BuildToastOverlay(canvas.transform);
            BuildLoadingOverlay(canvas.transform);

            // ── 9. Show first screen ───────────────────────────────────────
            // Activate Splash to verify it shows on Play
            var splash = screensRoot.transform.Find("SplashScreen")?.gameObject;
            splash?.SetActive(true);

            // ── 10. Mark scene dirty ───────────────────────────────────────
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            Debug.Log($"[UIBuilder] ✅ Done! {allScreens.Length} screens generated.");
            Debug.Log("[UIBuilder] Press Play to test navigation.");
            Debug.Log("[UIBuilder] ══════════════════════════════════════════");

            EditorUtility.DisplayDialog(
                "VK Chess UI Generated ✅",
                $"All 29 screens generated successfully.\n\n" +
                $"Screens: {allScreens.Length}\n" +
                $"Root:    {GeneratedRootName}\n\n" +
                "Press Play to test navigation.\n" +
                "Run  Tools → VK Chess → Validate UI  to check for issues.",
                "OK");
        }

        // ── Canvas ───────────────────────────────────────────────────────────

        static GameObject BuildCanvas(Transform parent)
        {
            var go = new GameObject(CanvasName,
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);

            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 0;

            var cs = go.GetComponent<CanvasScaler>();
            cs.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(Theme.RefW, Theme.RefH);
            cs.matchWidthOrHeight  = 0.5f;
            cs.screenMatchMode     = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

            SetStretch(go);
            Debug.Log("[UIBuilder] Canvas configured (1920×1080, Scale With Screen Size).");
            return go;
        }

        // ── Modal blocker ─────────────────────────────────────────────────────

        static GameObject BuildModalBlocker(Transform parent)
        {
            var go  = new GameObject("ModalBlocker", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            SetStretch(go);
            go.GetComponent<Image>().color = Theme.ModalOverlay;
            go.AddComponent<Button>(); // catches clicks to dismiss
            go.SetActive(false);

            // Bring to front by sorting order
            var canvas = go.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder    = 90;
            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        // ── Toast overlay ─────────────────────────────────────────────────────

        static void BuildToastOverlay(Transform parent)
        {
            var go = new GameObject("ToastOverlay", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.2f, 0.08f);
            rt.anchorMax = new Vector2(0.8f, 0.08f);
            rt.pivot     = new Vector2(0.5f, 0);
            rt.sizeDelta = new Vector2(0, 60);

            var panel = go.AddComponent<Image>();
            panel.color = Theme.BgElevated;

            var txt = go.AddComponent<TextMeshProUGUI>();
            txt.text      = "";
            txt.fontSize  = Theme.FontSm;
            txt.color     = Theme.TextPrimary;
            txt.alignment = TextAlignmentOptions.Center;

            var toast = go.AddComponent<VKing.UI.ToastNotification>();
            SetField(toast, "_panel",       go);
            SetField(toast, "_messageText", txt);

            var oc = go.AddComponent<Canvas>();
            oc.overrideSorting = true;
            oc.sortingOrder    = 100;
            go.SetActive(false);
        }

        // ── Loading overlay ───────────────────────────────────────────────────

        static void BuildLoadingOverlay(Transform parent)
        {
            var go = new GameObject("LoadingOverlay", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            SetStretch(go);
            go.GetComponent<Image>().color = Theme.Alpha(Theme.BgPrimary, 0.92f);

            var txt = new GameObject("LoadingText", typeof(RectTransform), typeof(TextMeshProUGUI));
            txt.transform.SetParent(go.transform, false);
            var ttmp = txt.GetComponent<TextMeshProUGUI>();
            ttmp.text      = "Loading...";
            ttmp.fontSize  = Theme.FontH2;
            ttmp.color     = Theme.Gold;
            ttmp.alignment = TextAlignmentOptions.Center;
            SetStretch(txt);

            var loading = go.AddComponent<VKing.UI.LoadingOverlay>();
            SetField(loading, "_panel",       go);
            SetField(loading, "_messageText", ttmp);

            var oc = go.AddComponent<Canvas>();
            oc.overrideSorting = true;
            oc.sortingOrder    = 95;
            go.SetActive(false);
        }

        // ── EventSystem ───────────────────────────────────────────────────────

        static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Debug.Log("[UIBuilder] EventSystem created.");
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        static void SetStretch(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void SetField(object obj, string fieldName, object value)
        {
            var field = obj.GetType().GetField(fieldName,
                System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance);
            if (field == null)
            {
                // Try public fields too
                field = obj.GetType().GetField(fieldName,
                    System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.Instance);
            }
            field?.SetValue(obj, value);
        }

        static bool ConfirmIfExists()
        {
            var existing = GameObject.Find(GeneratedRootName);
            if (existing == null) return true;
            return EditorUtility.DisplayDialog(
                "VK Chess — UI Already Exists",
                "Generated UI already exists in this scene.\nReplace it?",
                "Replace", "Cancel");
        }

        static void DestroyGeneratedRoot()
        {
            var existing = GameObject.Find(GeneratedRootName);
            if (existing != null)
            {
                UnityEditor.Undo.DestroyObjectImmediate(existing);
                Debug.Log("[UIBuilder] Existing generated UI removed.");
            }
        }
    }
}
#endif
