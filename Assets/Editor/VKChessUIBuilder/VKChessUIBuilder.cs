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
    /// Menu: Tools -> VK Chess -> Generate Complete UI
    ///
    /// Generates all 27 active screens + overlays with black-and-gold styling
    /// on a Landscape 1920x1080 canvas with SafeAreaFitter.
    /// Safe to run multiple times — replaces existing generated root cleanly.
    /// </summary>
    public static class VKChessUIBuilder
    {
        private const string GeneratedRootName = "[VKing_GeneratedUI]";
        private const string CameraName        = "[VKing_UICamera]";
        private const string EventSystemName   = "[VKing_EventSystem]";
        private const string CanvasName        = "VKing_Canvas";
        private const string NavigatorName     = "VKing_ScreenNavigator";

        // ── Menu items ───────────────────────────────────────────────────────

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
            if (!EditorUtility.DisplayDialog("VK Chess — Cleanup",
                    "Remove all generated UI objects from the scene?", "Remove", "Cancel")) return;
            DestroyAllGenerated();
            Debug.Log("[UIBuilder] Generated UI removed.");
        }

        // ── Core generation ──────────────────────────────────────────────────

        static void Run()
        {
            Debug.Log("[UIBuilder] Starting VK Chess UI Generation (Landscape 1920x1080)...");
            SpriteGen.EnsureAll();

            // 1. Root container (screens + navigator live here)
            var root = new GameObject(GeneratedRootName);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale    = Vector3.one;
            UnityEditor.Undo.RegisterCreatedObjectUndo(root, "Generate VKing UI");

            // 2. UI Camera — scene root, NOT under [VKing_GeneratedUI]
            BuildUICamera();

            // 3. EventSystem — scene root
            BuildEventSystem();

            // 4. Canvas
            var canvas = BuildCanvas(root.transform);
            if (canvas == null)
            {
                Debug.LogError("[UIBuilder] FAILED: Could not create Canvas. Aborting.");
                Object.DestroyImmediate(root);
                return;
            }

            // 5. Modal blocker
            var modalBlocker = BuildModalBlocker(canvas.transform);

            // 6. ScreenNavigator
            var navigatorGO = new GameObject(NavigatorName);
            navigatorGO.transform.SetParent(root.transform, false);
            var navigator = navigatorGO.AddComponent<ScreenNavigator>();
            SetField(navigator, "_modalBlocker", modalBlocker);
            SetField(navigator, "_startScreenId", ScreenIds.Splash);

            // 7. SafeArea container + all 27 active screens
            var safeAreaGO = new GameObject("SafeAreaRoot",
                typeof(RectTransform), typeof(VKing.UI.Components.SafeAreaFitter));
            safeAreaGO.transform.SetParent(canvas.transform, false);
            SetStretch(safeAreaGO);

            var screensRoot = new GameObject("Screens");
            screensRoot.transform.SetParent(safeAreaGO.transform, false);
            SetStretch(screensRoot);

            ScreenFactory.BuildSplash(screensRoot.transform);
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

            // 8. Wire navigator's screen array
            var allScreens = screensRoot.GetComponentsInChildren<UIScreen>(includeInactive: true);
            SetField(navigator, "_allScreens", allScreens);

            // 9. Toast, Loading, Error, and Promotion overlays
            BuildToastOverlay(canvas.transform);
            BuildLoadingOverlay(canvas.transform);
            BuildErrorDialog(canvas.transform);
            BuildPromotionPicker(canvas.transform);

            // 10. Show splash screen
            var splash = screensRoot.transform.Find("SplashScreen")?.gameObject;
            splash?.SetActive(true);

            // 11. Align Game View and mark scene dirty
            if (!Application.isBatchMode)
            {
                EditorApplication.ExecuteMenuItem("Tools/VK Chess/Set Game View Landscape 1920×1080");
            }

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            Debug.Log($"[UIBuilder] Done! {allScreens.Length} screens generated.");

            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog(
                    "VK Chess UI Generated",
                    $"Generated {allScreens.Length} screens + overlays.\n\n" +
                    $"Root: {GeneratedRootName}\n\n" +
                    "Run Tools -> VK Chess -> Validate UI to inspect.",
                    "OK");
            }
        }

        // ── UI Camera ────────────────────────────────────────────────────────

        static void BuildUICamera()
        {
            var stale = GameObject.Find(CameraName);
            if (stale != null) Object.DestroyImmediate(stale);

            if (Object.FindAnyObjectByType<Camera>() != null)
            {
                Debug.Log("[UIBuilder] Existing camera found — skipping UICamera creation.");
                return;
            }

            var camGO = new GameObject(CameraName, typeof(Camera), typeof(AudioListener));
            var cam = camGO.GetComponent<Camera>();
            cam.clearFlags       = CameraClearFlags.SolidColor;
            cam.backgroundColor  = new Color(0.063f, 0.075f, 0.11f, 1f);
            cam.cullingMask      = 0;
            cam.orthographic     = true;
            cam.orthographicSize = 5f;
            cam.nearClipPlane    = -1f;
            cam.farClipPlane     = 1f;
            cam.depth            = -1;

            Debug.Log("[UIBuilder] UICamera created at scene root.");
        }

        // ── EventSystem ──────────────────────────────────────────────────────

        static void BuildEventSystem()
        {
            var stale = GameObject.Find(EventSystemName);
            if (stale != null) Object.DestroyImmediate(stale);

            if (Object.FindAnyObjectByType<EventSystem>() != null)
            {
                Debug.Log("[UIBuilder] Existing EventSystem found — skipping creation.");
                return;
            }

            new GameObject(EventSystemName, typeof(EventSystem), typeof(StandaloneInputModule));
            Debug.Log("[UIBuilder] EventSystem created at scene root.");
        }

        // ── Canvas ───────────────────────────────────────────────────────────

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
            cs.referenceResolution = new Vector2(Theme.RefW, Theme.RefH);
            cs.matchWidthOrHeight  = 0.5f;
            cs.screenMatchMode     = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

            SetStretch(go);
            Debug.Log("[UIBuilder] Canvas configured (1920x1080 Landscape, Match 0.5).");
            return go;
        }

        // ── Modal blocker ────────────────────────────────────────────────────

        static GameObject BuildModalBlocker(Transform parent)
        {
            var go = new GameObject("ModalBlocker", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            SetStretch(go);
            go.GetComponent<Image>().color = Theme.ModalOverlay;
            go.AddComponent<Button>();

            // Configure overrideSorting BEFORE SetActive(false) so Unity serializes m_OverrideSorting: 1.
            var oc = go.AddComponent<Canvas>();
            oc.overrideSorting = true;
            oc.sortingOrder    = 90;
            go.AddComponent<GraphicRaycaster>();
            go.SetActive(false);
            return go;
        }

        // ── Toast overlay ────────────────────────────────────────────────────

        static void BuildToastOverlay(Transform parent)
        {
            var panel = new GameObject("ToastOverlay", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);

            var rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.15f, 0.06f);
            rt.anchorMax = new Vector2(0.85f, 0.06f);
            rt.pivot     = new Vector2(0.5f, 0);
            rt.sizeDelta = new Vector2(0, 70);
            UIComponents.ApplySprite(panel, SpriteGen.PillDarkGold, Color.white, Image.Type.Sliced);
            panel.GetComponent<Image>().raycastTarget = false;

            var textGO = new GameObject("ToastText", typeof(RectTransform));
            textGO.transform.SetParent(panel.transform, false);
            SetStretch(textGO);

            var tmp = textGO.AddComponent<TextMeshProUGUI>();
            tmp.text             = "";
            tmp.fontSize         = Theme.FontSm;
            tmp.color            = Theme.TextPrimary;
            tmp.alignment        = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget    = false;

            var toast = panel.AddComponent<VKing.UI.ToastNotification>();
            SetField(toast, "_panel",       panel);
            SetField(toast, "_messageText", tmp);

            var oc = panel.AddComponent<Canvas>();
            oc.overrideSorting = true;
            oc.sortingOrder    = 100;
            panel.SetActive(false);
            Debug.Log("[UIBuilder] ToastOverlay created.");
        }

        // ── Loading overlay ──────────────────────────────────────────────────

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
            SetField(loading, "_spinner",     ringGO);

            var oc = panel.AddComponent<Canvas>();
            oc.overrideSorting = true;
            oc.sortingOrder    = 95;
            panel.AddComponent<GraphicRaycaster>();
            panel.SetActive(false);
            Debug.Log("[UIBuilder] LoadingOverlay created.");
        }

        // ── Error dialog ─────────────────────────────────────────────────────

        static void BuildErrorDialog(Transform parent)
        {
            var overlay = new GameObject("ErrorDialog", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(parent, false);
            SetStretch(overlay);
            overlay.GetComponent<Image>().color = Theme.ModalOverlay;

            var card = UIComponents.Card("ErrorCard", overlay.transform, 720, 340);
            card.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;

            var title = UIComponents.Text("Title", card.transform, "Error", Theme.FontTitle,
                Theme.Error, TextAlignmentOptions.Center, 640, 48, bold: true);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 95);

            var msg = UIComponents.Text("Message", card.transform, "", Theme.FontBody,
                Theme.TextSecondary, TextAlignmentOptions.Center, 640, 100);
            msg.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 10);

            var retry = UIComponents.PrimaryButton("RetryBtn", card.transform, "Retry", 240, 56);
            retry.GetComponent<RectTransform>().anchoredPosition = new Vector2(140, -95);
            var dismiss = UIComponents.SecondaryButton("DismissBtn", card.transform, "Dismiss", 240, 56);
            dismiss.GetComponent<RectTransform>().anchoredPosition = new Vector2(-140, -95);

            var dlg = overlay.AddComponent<VKing.UI.ErrorDialog>();
            SetField(dlg, "_panel", overlay);
            SetField(dlg, "_titleText", title);
            SetField(dlg, "_messageText", msg);
            SetField(dlg, "_retryButton", retry);
            SetField(dlg, "_dismissButton", dismiss);

            var oc = overlay.AddComponent<Canvas>();
            oc.overrideSorting = true;
            oc.sortingOrder    = 98;
            overlay.AddComponent<GraphicRaycaster>();
            overlay.SetActive(false);
        }

        // ── Promotion picker ─────────────────────────────────────────────────

        static void BuildPromotionPicker(Transform parent)
        {
            var overlay = new GameObject("PromotionPicker", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(parent, false);
            SetStretch(overlay);
            overlay.GetComponent<Image>().color = Theme.ModalOverlay;

            var card = UIComponents.Card("PromotionCard", overlay.transform, 760, 260);
            card.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;

            var title = UIComponents.Text("Title", card.transform, "Choose Promotion", Theme.FontH2,
                Theme.Gold, TextAlignmentOptions.Center, 680, 42, bold: true);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 82);

            var q = UIComponents.PrimaryButton("QueenBtn",  card.transform, "Queen",  150, 56);
            var r = UIComponents.PrimaryButton("RookBtn",   card.transform, "Rook",   150, 56);
            var b = UIComponents.PrimaryButton("BishopBtn", card.transform, "Bishop", 150, 56);
            var n = UIComponents.PrimaryButton("KnightBtn", card.transform, "Knight", 150, 56);
            q.GetComponent<RectTransform>().anchoredPosition = new Vector2(-255, -10);
            r.GetComponent<RectTransform>().anchoredPosition = new Vector2(-85, -10);
            b.GetComponent<RectTransform>().anchoredPosition = new Vector2(85, -10);
            n.GetComponent<RectTransform>().anchoredPosition = new Vector2(255, -10);

            var cancel = UIComponents.SecondaryButton("CancelBtn", card.transform, "Cancel", 200, 46);
            cancel.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -86);

            var picker = overlay.AddComponent<VKing.UI.PromotionPickerUI>();
            SetField(picker, "_panel", overlay);
            SetField(picker, "_queenButton", q);
            SetField(picker, "_rookButton", r);
            SetField(picker, "_bishopButton", b);
            SetField(picker, "_knightButton", n);
            SetField(picker, "_cancelButton", cancel);

            var oc = overlay.AddComponent<Canvas>();
            oc.overrideSorting = true;
            oc.sortingOrder    = 94;
            overlay.AddComponent<GraphicRaycaster>();
            overlay.SetActive(false);
        }

        // ── Helpers ──────────────────────────────────────────────────────────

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
                "VK Chess — UI Already Exists",
                "Generated UI already exists in this scene.\nReplace it?",
                "Replace", "Cancel");
        }

        static void DestroyAllGenerated()
        {
            int count = 0;
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (var go in scene.GetRootGameObjects())
            {
                if (go.name == GeneratedRootName)
                {
                    UnityEditor.Undo.DestroyObjectImmediate(go);
                    count++;
                }
            }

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
