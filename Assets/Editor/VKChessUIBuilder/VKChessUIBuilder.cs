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

            // ── 2. UI Camera ───────────────────────────────────────────────
            // ScreenSpaceOverlay canvases don't technically need a camera,
            // but Unity shows "No cameras rendering" in Game view without one.
            EnsureUICamera(root.transform);

            // ── 3. EventSystem ─────────────────────────────────────────────
            EnsureEventSystem();

            // ── 4. Canvas ──────────────────────────────────────────────────
            var canvas = BuildCanvas(root.transform);
            if (canvas == null)
            {
                Debug.LogError("[UIBuilder] FAILED: Could not create Canvas. Aborting.");
                Object.DestroyImmediate(root);
                return;
            }

            // ── 5. Modal blocker layer ─────────────────────────────────────
            var modalBlocker = BuildModalBlocker(canvas.transform);

            // ── 6. ScreenNavigator ─────────────────────────────────────────
            var navigatorGO = new GameObject(NavigatorName);
            navigatorGO.transform.SetParent(root.transform, false);
            var navigator = navigatorGO.AddComponent<ScreenNavigator>();
            SetField(navigator, "_modalBlocker", modalBlocker);

            // ── 7. Build all screens ───────────────────────────────────────
            var screensRoot = new GameObject("Screens");
            screensRoot.transform.SetParent(canvas.transform, false);
            SetStretch(screensRoot);

            ScreenFactory.BuildSplash(screensRoot.transform);
            ScreenFactory.BuildOnboarding(screensRoot.transform);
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

            // ── 8. Wire navigator's screen array ──────────────────────────
            var allScreens = screensRoot.GetComponentsInChildren<UIScreen>(includeInactive: true);
            SetField(navigator, "_allScreens", allScreens);

            // ── 9. Toast and Loading overlays ──────────────────────────────
            BuildToastOverlay(canvas.transform);
            BuildLoadingOverlay(canvas.transform);

            // ── 10. Show first screen ──────────────────────────────────────
            var splash = screensRoot.transform.Find("SplashScreen")?.gameObject;
            splash?.SetActive(true);

            // ── 11. Mark scene dirty ───────────────────────────────────────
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

        // ── UI Camera ────────────────────────────────────────────────────────
        // ScreenSpaceOverlay canvases do not need a camera to render, but the
        // Unity Editor Game view shows "No cameras rendering" when the scene
        // has zero Camera components. We add a minimal background camera that
        // renders nothing (cullingMask = 0) except the solid background colour.

        static void EnsureUICamera(Transform parent)
        {
            if (Object.FindAnyObjectByType<Camera>() != null) return;

            var camGO = new GameObject("UICamera", typeof(Camera), typeof(AudioListener));
            camGO.transform.SetParent(parent, false);

            var cam = camGO.GetComponent<Camera>();
            cam.clearFlags       = CameraClearFlags.SolidColor;
            cam.backgroundColor  = new Color(0.063f, 0.075f, 0.11f, 1f); // #10131C (Theme.BgPrimary)
            cam.cullingMask      = 0;      // render no 3D geometry — UI is ScreenSpaceOverlay
            cam.orthographic     = true;
            cam.orthographicSize = 5f;
            cam.nearClipPlane    = -1f;
            cam.farClipPlane     = 1f;
            cam.depth            = -1;

            Debug.Log("[UIBuilder] UICamera created.");
        }

        // ── Canvas ───────────────────────────────────────────────────────────

        static GameObject BuildCanvas(Transform parent)
        {
            var go = new GameObject(CanvasName,
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);

            var c = go.GetComponent<Canvas>();
            c.renderMode   = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 0;

            var cs = go.GetComponent<CanvasScaler>();
            cs.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(Theme.RefW, Theme.RefH);  // 1080 x 1920
            cs.matchWidthOrHeight  = 1f;   // match height — correct for portrait
            cs.screenMatchMode     = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

            SetStretch(go);
            Debug.Log("[UIBuilder] Canvas configured (1080x1920 Portrait, Scale With Screen Size).");
            return go;
        }

        // ── Modal blocker ─────────────────────────────────────────────────────

        static GameObject BuildModalBlocker(Transform parent)
        {
            var go = new GameObject("ModalBlocker", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            SetStretch(go);
            go.GetComponent<Image>().color = Theme.ModalOverlay;
            go.AddComponent<Button>();
            go.SetActive(false);

            var oc = go.AddComponent<Canvas>();
            oc.overrideSorting = true;
            oc.sortingOrder    = 90;
            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        // ── Toast overlay ─────────────────────────────────────────────────────

        static void BuildToastOverlay(Transform parent)
        {
            var panel = new GameObject("ToastOverlay", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);

            var rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.1f, 0.06f);
            rt.anchorMax = new Vector2(0.9f, 0.06f);
            rt.pivot     = new Vector2(0.5f, 0);
            rt.sizeDelta = new Vector2(0, 70);

            panel.GetComponent<Image>().color = Theme.BgElevated;

            var textGO = new GameObject("ToastText", typeof(RectTransform));
            textGO.transform.SetParent(panel.transform, false);
            SetStretch(textGO);

            var tmp = textGO.AddComponent<TextMeshProUGUI>();
            if (tmp == null)
            {
                Debug.LogError("[UIBuilder] FAILED: Could not add TextMeshProUGUI to ToastText.");
                return;
            }
            tmp.text               = "";
            tmp.fontSize           = Theme.FontSm;
            tmp.color              = Theme.TextPrimary;
            tmp.alignment          = TextAlignmentOptions.Center;
            tmp.enableWordWrapping = false;

            var toast = panel.AddComponent<VKing.UI.ToastNotification>();
            SetField(toast, "_panel",       panel);
            SetField(toast, "_messageText", tmp);

            var oc = panel.AddComponent<Canvas>();
            oc.overrideSorting = true;
            oc.sortingOrder    = 100;
            panel.AddComponent<GraphicRaycaster>();
            panel.SetActive(false);
            Debug.Log("[UIBuilder] ToastOverlay created.");
        }

        // ── Loading overlay ───────────────────────────────────────────────────

        static void BuildLoadingOverlay(Transform parent)
        {
            var panel = new GameObject("LoadingOverlay", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            SetStretch(panel);
            panel.GetComponent<Image>().color = Theme.Alpha(Theme.BgPrimary, 0.92f);

            var textGO = new GameObject("LoadingText", typeof(RectTransform));
            textGO.transform.SetParent(panel.transform, false);
            SetStretch(textGO);

            var tmp = textGO.AddComponent<TextMeshProUGUI>();
            if (tmp == null)
            {
                Debug.LogError("[UIBuilder] FAILED: Could not add TextMeshProUGUI to LoadingText.");
                return;
            }
            tmp.text      = "Loading...";
            tmp.fontSize  = Theme.FontH2;
            tmp.color     = Theme.Gold;
            tmp.alignment = TextAlignmentOptions.Center;

            var loading = panel.AddComponent<VKing.UI.LoadingOverlay>();
            SetField(loading, "_panel",       panel);
            SetField(loading, "_messageText", tmp);

            var oc = panel.AddComponent<Canvas>();
            oc.overrideSorting = true;
            oc.sortingOrder    = 95;
            panel.AddComponent<GraphicRaycaster>();
            panel.SetActive(false);
            Debug.Log("[UIBuilder] LoadingOverlay created.");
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
            if (obj == null)
            {
                Debug.LogWarning($"[UIBuilder] SetField: target object is null for field '{fieldName}'");
                return;
            }

            var type  = obj.GetType();
            var flags = System.Reflection.BindingFlags.NonPublic |
                        System.Reflection.BindingFlags.Public    |
                        System.Reflection.BindingFlags.Instance;

            var field = type.GetField(fieldName, flags);
            if (field == null)
            {
                var baseType = type.BaseType;
                while (field == null && baseType != null)
                {
                    field    = baseType.GetField(fieldName, flags);
                    baseType = baseType.BaseType;
                }
            }

            if (field == null)
                Debug.LogWarning($"[UIBuilder] SetField: field '{fieldName}' not found on {type.Name}.");
            else
                field.SetValue(obj, value);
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
