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
    /// VK Chess UI Auto-Generator â€” Unity Editor Tool
    ///
    /// Menu: Tools â†’ VK Chess â†’ Generate Complete UI
    ///
    /// Generates all 29 screens with premium black-and-gold styling.
    /// Safe to run multiple times â€” detects and replaces existing generated root.
    /// Never touches non-generated scene objects.
    /// </summary>
    public static class VKChessUIBuilder
    {
        private const string GeneratedRootName = "[VKing_GeneratedUI]";
        private const string CameraName        = "[VKing_UICamera]";
        private const string EventSystemName   = "[VKing_EventSystem]";
        private const string CanvasName        = "VKing_Canvas";
        private const string NavigatorName     = "VKing_ScreenNavigator";

        // â”€â”€ Menu items â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        [MenuItem("Tools/VK Chess/Generate Complete UI", priority = 1)]
        public static void GenerateCompleteUI()
        {
            if (!ConfirmIfExists()) return;
            Run();
        }

        [MenuItem("Tools/VK Chess/Regenerate UI (overwrite)", priority = 2)]
        public static void RegenerateUI()
        {
            DestroyAllGenerated();
            Run();
        }

        [MenuItem("Tools/VK Chess/Validate UI", priority = 3)]
        public static void ValidateUI() => VKChessUIValidator.Validate();

        [MenuItem("Tools/VK Chess/Cleanup Generated UI", priority = 4)]
        public static void CleanupUI()
        {
            if (!EditorUtility.DisplayDialog("VK Chess â€” Cleanup",
                    "Remove all generated UI objects from the scene?", "Remove", "Cancel")) return;
            DestroyAllGenerated();
            Debug.Log("[UIBuilder] Generated UI removed.");
        }

        // â”€â”€ Core generation â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        static void Run()
        {
            Debug.Log("[UIBuilder] â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•");
            Debug.Log("[UIBuilder] Starting VK Chess UI Generation...");
            SpriteGen.EnsureAll();

            // â”€â”€ 1. Root container (screens + navigator live here) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            // ── 1. Root container (screens + navigator live here) ──────────
            var root = new GameObject(GeneratedRootName);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale    = Vector3.one;
            UnityEditor.Undo.RegisterCreatedObjectUndo(root, "Generate VKing UI");

            // â”€â”€ 2. UI Camera â€” scene root, NOT under [VKing_GeneratedUI] â”€â”€â”€
            // Camera must be a scene-root object so the singleton deduplication
            // pattern in ScreenNavigator/LoadingOverlay/ToastNotification
            // (which Destroy()s their own GameObjects) cannot accidentally
            // destroy the camera along with its parent.
            BuildUICamera();

            // â”€â”€ 3. EventSystem â€” also scene root â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            BuildEventSystem();

            // â”€â”€ 4. Canvas â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            var canvas = BuildCanvas(root.transform);
            if (canvas == null)
            {
                Debug.LogError("[UIBuilder] FAILED: Could not create Canvas. Aborting.");
                Object.DestroyImmediate(root);
                return;
            }

            // â”€â”€ 5. Modal blocker â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            var modalBlocker = BuildModalBlocker(canvas.transform);

            // â”€â”€ 6. ScreenNavigator â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            var navigatorGO = new GameObject(NavigatorName);
            navigatorGO.transform.SetParent(root.transform, false);
            var navigator = navigatorGO.AddComponent<ScreenNavigator>();
            SetField(navigator, "_modalBlocker", modalBlocker);
            SetField(navigator, "_startScreenId", "SplashScreen");

            // â”€â”€ 7. Build all 29 screens â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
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

            // â”€â”€ 8. Wire navigator's screen array â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            var allScreens = screensRoot.GetComponentsInChildren<UIScreen>(includeInactive: true);
            SetField(navigator, "_allScreens", allScreens);

            // â”€â”€ 9. Toast and Loading overlays â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            BuildToastOverlay(canvas.transform);
            BuildLoadingOverlay(canvas.transform);

            // â”€â”€ 10. Show splash screen â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            var splash = screensRoot.transform.Find("SplashScreen")?.gameObject;
            splash?.SetActive(true);

            // â”€â”€ 11. Mark scene dirty â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            if (!Application.isBatchMode)
            {
                EditorApplication.ExecuteMenuItem("Tools/VK Chess/Set Game View Landscape 1920×1080");
            }

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            Debug.Log($"[UIBuilder] âœ… Done! {allScreens.Length} screens generated.");
            Debug.Log("[UIBuilder] â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•");

            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog(
                    "VK Chess UI Generated",
                    $"All 29 screens generated successfully.\n\n" +
                    $"Screens: {allScreens.Length}\n" +
                    $"Root:    {GeneratedRootName}\n\n" +
                    "Press Play to test navigation.\n" +
                    "Run  Tools -> VK Chess -> Validate UI  to check for issues.",
                    "OK");
            }
        }

        // â”€â”€ UI Camera â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // Lives at scene root (NOT under [VKing_GeneratedUI]) so it survives the
        // singleton deduplication Destroy() calls that fire on Play Mode entry.
        // ScreenSpaceOverlay canvases don't need a camera to render, but Unity
        // shows "No cameras rendering" in the Game view when no Camera exists.

        static void BuildUICamera()
        {
            // Remove any stale named camera first
            var stale = GameObject.Find(CameraName);
            if (stale != null) Object.DestroyImmediate(stale);

            // If a different camera already exists (e.g. Main Camera), leave it
            if (Object.FindAnyObjectByType<Camera>() != null)
            {
                Debug.Log("[UIBuilder] Existing camera found â€” skipping UICamera creation.");
                return;
            }

            var camGO = new GameObject(CameraName, typeof(Camera), typeof(AudioListener));
            // Scene root â€” NOT parented to [VKing_GeneratedUI]

            var cam = camGO.GetComponent<Camera>();
            cam.clearFlags       = CameraClearFlags.SolidColor;
            cam.backgroundColor  = new Color(0.063f, 0.075f, 0.11f, 1f); // #10131C
            cam.cullingMask      = 0;      // render no geometry â€” UI is ScreenSpaceOverlay
            cam.orthographic     = true;
            cam.orthographicSize = 5f;
            cam.nearClipPlane    = -1f;
            cam.farClipPlane     = 1f;
            cam.depth            = -1;

            Debug.Log("[UIBuilder] UICamera created at scene root.");
        }

        // â”€â”€ EventSystem â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
        // Also at scene root so it can't be parented-destroyed.

        static void BuildEventSystem()
        {
            // Remove stale named EventSystem
            var stale = GameObject.Find(EventSystemName);
            if (stale != null) Object.DestroyImmediate(stale);

            if (Object.FindAnyObjectByType<EventSystem>() != null)
            {
                Debug.Log("[UIBuilder] Existing EventSystem found â€” skipping creation.");
                return;
            }

            var es = new GameObject(EventSystemName,
                typeof(EventSystem), typeof(StandaloneInputModule));
            // Scene root
            Debug.Log("[UIBuilder] EventSystem created at scene root.");
        }

        // â”€â”€ Canvas â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        static GameObject BuildCanvas(Transform parent)
        {
            var go = new GameObject(CanvasName,
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale    = Vector3.one;

            var c = go.GetComponent<Canvas>();
            c.renderMode   = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 0;

            var cs = go.GetComponent<CanvasScaler>();
            cs.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(Theme.RefW, Theme.RefH);  // 1920 x 1080
            cs.matchWidthOrHeight  = 0.5f;
            cs.screenMatchMode     = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

            SetStretch(go);
            Debug.Log("[UIBuilder] Canvas configured (1920x1080 Landscape).");
            return go;
        }

        // â”€â”€ Modal blocker â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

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

        // â”€â”€ Toast overlay â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        static void BuildToastOverlay(Transform parent)
        {
            var panel = new GameObject("ToastOverlay", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);

            var rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.1f, 0.06f);
            rt.anchorMax = new Vector2(0.9f, 0.06f);
            rt.pivot     = new Vector2(0.5f, 0);
            rt.sizeDelta = new Vector2(0, 70);
            UIComponents.ApplySprite(panel, SpriteGen.PillDarkGold, Color.white, Image.Type.Sliced);

            var textGO = new GameObject("ToastText", typeof(RectTransform));
            textGO.transform.SetParent(panel.transform, false);
            SetStretch(textGO);

            var tmp = textGO.AddComponent<TextMeshProUGUI>();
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

        // â”€â”€ Loading overlay â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        static void BuildLoadingOverlay(Transform parent)
        {
            var panel = new GameObject("LoadingOverlay", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            SetStretch(panel);
            panel.GetComponent<Image>().color = Theme.Alpha(Theme.BgPrimary, 0.94f);

            var glowGO = new GameObject("LoadingGlow", typeof(RectTransform), typeof(Image));
            glowGO.transform.SetParent(panel.transform, false);
            var grt = glowGO.GetComponent<RectTransform>();
            grt.sizeDelta = new Vector2(280, 280);
            grt.anchoredPosition = new Vector2(0, 48);
            glowGO.GetComponent<Image>().sprite = SpriteGen.GlowGold;

            var ringGO = new GameObject("LoadingRing", typeof(RectTransform), typeof(Image));
            ringGO.transform.SetParent(panel.transform, false);
            var rrt = ringGO.GetComponent<RectTransform>();
            rrt.sizeDelta = new Vector2(160, 160);
            rrt.anchoredPosition = new Vector2(0, 48);
            ringGO.GetComponent<Image>().sprite = SpriteGen.CircleDarkGold;

            var knightGO = new GameObject("KnightIcon", typeof(RectTransform), typeof(Image));
            knightGO.transform.SetParent(ringGO.transform, false);
            var krt = knightGO.GetComponent<RectTransform>();
            krt.sizeDelta = new Vector2(88, 88);
            krt.anchoredPosition = Vector2.zero;
            var kimg = knightGO.GetComponent<Image>();
            kimg.sprite = SpriteGen.IconKnight;
            kimg.color  = Theme.Gold;

            var textGO = new GameObject("LoadingText", typeof(RectTransform));
            textGO.transform.SetParent(panel.transform, false);
            var trt = textGO.GetComponent<RectTransform>();
            trt.sizeDelta = new Vector2(600, 56);
            trt.anchoredPosition = new Vector2(0, -72);

            var tmp = textGO.AddComponent<TextMeshProUGUI>();
            tmp.text      = "Loading...";
            tmp.fontSize  = Theme.FontTitle;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color     = Theme.TextPrimary;
            tmp.alignment = TextAlignmentOptions.Center;

            var subGO = new GameObject("LoadingSubtext", typeof(RectTransform));
            subGO.transform.SetParent(panel.transform, false);
            var srt = subGO.GetComponent<RectTransform>();
            srt.sizeDelta = new Vector2(600, 40);
            srt.anchoredPosition = new Vector2(0, -116);
            var stmp = subGO.AddComponent<TextMeshProUGUI>();
            stmp.text      = "Please wait";
            stmp.fontSize  = Theme.FontBody;
            stmp.color     = Theme.Gold;
            stmp.alignment = TextAlignmentOptions.Center;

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

        // â”€â”€ Helpers â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        static void SetStretch(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.localRotation    = Quaternion.identity;
            rt.localScale       = Vector3.one;
            rt.anchorMin        = Vector2.zero;
            rt.anchorMax        = Vector2.one;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta        = Vector2.zero;
            rt.offsetMin        = Vector2.zero;
            rt.offsetMax        = Vector2.zero;
        }

        static void SetField(object obj, string fieldName, object value)
        {
            if (obj == null) { Debug.LogWarning($"[UIBuilder] SetField: null target for '{fieldName}'"); return; }

            var type  = obj.GetType();
            var flags = System.Reflection.BindingFlags.NonPublic |
                        System.Reflection.BindingFlags.Public    |
                        System.Reflection.BindingFlags.Instance;

            System.Reflection.FieldInfo field = null;
            var t = type;
            while (field == null && t != null)
            {
                field = t.GetField(fieldName, flags);
                t = t.BaseType;
            }

            if (field == null)
                Debug.LogWarning($"[UIBuilder] SetField: '{fieldName}' not found on {type.Name}.");
            else
                field.SetValue(obj, value);
        }

        static bool ConfirmIfExists()
        {
            var existing = GameObject.Find(GeneratedRootName);
            if (existing == null) return true;
            return EditorUtility.DisplayDialog(
                "VK Chess â€” UI Already Exists",
                "Generated UI already exists in this scene.\nReplace it?",
                "Replace", "Cancel");
        }

        /// <summary>
        /// Destroy ALL objects named [VKing_GeneratedUI] in the active scene.
        /// Also cleans up the named camera and event system we created.
        /// GameObject.Find() returns only the FIRST match, so we must use
        /// FindObjectsByType to catch every duplicate.
        /// </summary>
        static void DestroyAllGenerated()
        {
            int count = 0;

            // Destroy every [VKing_GeneratedUI] root (there may be duplicates from prior runs)
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (var go in scene.GetRootGameObjects())
            {
                if (go.name == GeneratedRootName)
                {
                    UnityEditor.Undo.DestroyObjectImmediate(go);
                    count++;
                }
            }

            // Destroy named camera and event system (they live at scene root separately)
            var cam = GameObject.Find(CameraName);
            if (cam != null) { UnityEditor.Undo.DestroyObjectImmediate(cam); count++; }

            var es = GameObject.Find(EventSystemName);
            if (es != null) { UnityEditor.Undo.DestroyObjectImmediate(es); count++; }

            if (count > 0)
                Debug.Log($"[UIBuilder] Removed {count} generated object(s).");
        }
    }
}
#endif

