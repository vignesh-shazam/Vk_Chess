#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using VKing.UI;

namespace VKing.Editor.UIBuilder
{
    /// <summary>
    /// Validates the generated VK Chess UI.
    /// Run via  Tools → VK Chess → Validate UI
    /// </summary>
    public static class VKChessUIValidator
    {
        static readonly string[] ExpectedScreenIds = {
            ScreenIds.Splash,
            ScreenIds.Home, ScreenIds.PlayModes, ScreenIds.Difficulty, ScreenIds.Matchmaking,
            ScreenIds.GameResult, ScreenIds.PauseMenu, ScreenIds.Replay, ScreenIds.GameHistory,
            ScreenIds.Profile, ScreenIds.Friends, ScreenIds.Leaderboard,
            ScreenIds.DailyRewards, ScreenIds.CoinsRewards, ScreenIds.BoardShop, ScreenIds.PieceTheme,
            ScreenIds.Settings, ScreenIds.Achievements, ScreenIds.ScheduledPlay,
            ScreenIds.Notifications, ScreenIds.Support, ScreenIds.PrivacyPolicy,
            ScreenIds.DeleteAccount, ScreenIds.ConnectionError, ScreenIds.UpdatePrompt,
            ScreenIds.GameplayHUD, ScreenIds.ConfirmModal
        };

        public static void Validate()
        {
            Debug.Log("[Validator] ══ VK Chess UI Validation ══════════════");

            int pass = 0, fail = 0;
            var issues = new List<string>();

            // ── 1. Root exists & transform ─────────────────────────────────
            var root = GameObject.Find("[VKing_GeneratedUI]");
            if (root == null)
            {
                Debug.LogError("[Validator] ✗ Generated UI root not found. Run Generate Complete UI first.");
                return;
            }
            Log(ref pass, "Generated UI root exists.");

            if (root.transform.localRotation != Quaternion.identity || root.transform.localScale != Vector3.one)
                Fail(ref fail, issues, $"Root '{root.name}' has non-identity rotation ({root.transform.localRotation.eulerAngles}) or scale ({root.transform.localScale}).");
            else
                Log(ref pass, "Generated UI root transform is unrotated and unit-scaled.");

            // ── 2. Canvas & Scaler ─────────────────────────────────────────
            var canvas = root.GetComponentInChildren<Canvas>();
            RectTransform canvasRt = null;
            if (canvas == null) { Fail(ref fail, issues, "Canvas not found inside root."); }
            else
            {
                Log(ref pass, $"Canvas found: {canvas.name}");
                canvasRt = canvas.GetComponent<RectTransform>();

                if (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                    Fail(ref fail, issues, $"Canvas renderMode is {canvas.renderMode}, expected ScreenSpaceOverlay.");
                else
                    Log(ref pass, "Canvas renderMode: ScreenSpaceOverlay ✓");

                if (canvas.transform.localRotation != Quaternion.identity)
                    Fail(ref fail, issues, $"Canvas has non-identity rotation: {canvas.transform.localRotation.eulerAngles}");
                else
                    Log(ref pass, "Canvas rotation is identity ✓");

                var cs = canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
                if (cs == null || cs.uiScaleMode != UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize)
                    Fail(ref fail, issues, "CanvasScaler not set to ScaleWithScreenSize.");
                else if (!Mathf.Approximately(cs.referenceResolution.x, Theme.RefW) ||
                         !Mathf.Approximately(cs.referenceResolution.y, Theme.RefH))
                    Fail(ref fail, issues, $"CanvasScaler referenceResolution is {cs.referenceResolution}, expected ({Theme.RefW}, {Theme.RefH}).");
                else if (cs.screenMatchMode != CanvasScaler.ScreenMatchMode.MatchWidthOrHeight ||
                         !Mathf.Approximately(cs.matchWidthOrHeight, 0.5f))
                    Fail(ref fail, issues, $"CanvasScaler match mode ({cs.screenMatchMode}, {cs.matchWidthOrHeight}) expected MatchWidthOrHeight at 0.5.");
                else
                    Log(ref pass, $"Canvas Scaler: ScaleWithScreenSize ({Theme.RefW}x{Theme.RefH}) ✓");

                if (canvasRt != null && canvasRt.rect.width > 0 && canvasRt.rect.height > 0)
                {
                    if (canvasRt.rect.width <= canvasRt.rect.height)
                        Fail(ref fail, issues, $"Canvas rect is portrait/square ({canvasRt.rect.width}x{canvasRt.rect.height}); expected landscape (width > height).");
                    else
                        Log(ref pass, $"Canvas rect is landscape ({canvasRt.rect.width:F0}x{canvasRt.rect.height:F0}) ✓");
                }
            }

            // ── 2b. SafeArea & Screens container ───────────────────────────
            var safeArea = root.GetComponentInChildren<VKing.UI.Components.SafeAreaFitter>(true);
            if (safeArea == null)
                Fail(ref fail, issues, "SafeAreaFitter missing inside generated UI.");
            else
                Log(ref pass, "SafeAreaFitter present.");

            Transform screensTransform = canvas != null ? FindChildRecursive(canvas.transform, "Screens") : null;
            if (screensTransform == null)
            {
                Fail(ref fail, issues, "'Screens' container not found under Canvas.");
            }
            else
            {
                var srt = screensTransform.GetComponent<RectTransform>();
                if (!IsStretchedToParent(srt))
                    Fail(ref fail, issues, $"'Screens' RectTransform is not stretched to Canvas bounds (anchorMin={srt.anchorMin}, anchorMax={srt.anchorMax}, offsetMin={srt.offsetMin}, offsetMax={srt.offsetMax}).");
                else if (srt.localRotation != Quaternion.identity || srt.localScale != Vector3.one)
                    Fail(ref fail, issues, $"'Screens' has non-identity rotation ({srt.localRotation.eulerAngles}) or scale ({srt.localScale}).");
                else
                    Log(ref pass, "'Screens' container stretches to Canvas bounds ✓");
            }

            // ── 3. EventSystem (exactly 1) ─────────────────────────────────
            var allEventSystems = Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (allEventSystems.Length == 0) Fail(ref fail, issues, "EventSystem missing from scene.");
            else if (allEventSystems.Length > 1) Fail(ref fail, issues, $"Duplicate EventSystems found ({allEventSystems.Length}); expected 1.");
            else Log(ref pass, "Single EventSystem present.");

            // ── 3b. Modal sorting sanity ───────────────────────────────────
            var modalBlocker = canvas != null ? canvas.transform.Find("ModalBlocker") : null;
            var blockerCanvas = modalBlocker != null ? modalBlocker.GetComponent<Canvas>() : null;
            if (modalBlocker != null && (blockerCanvas == null || !blockerCanvas.overrideSorting))
                Fail(ref fail, issues, "ModalBlocker Canvas must have overrideSorting=true.");
            else if (blockerCanvas != null)
                Log(ref pass, $"ModalBlocker overrideSorting=true (order {blockerCanvas.sortingOrder}).");

            var confirmModal = FindChildRecursive(root.transform, "ConfirmModal");
            var confirmCanvas = confirmModal != null ? confirmModal.GetComponent<Canvas>() : null;
            if (confirmModal != null && blockerCanvas != null &&
                (confirmCanvas == null || !confirmCanvas.overrideSorting || confirmCanvas.sortingOrder <= blockerCanvas.sortingOrder))
                Fail(ref fail, issues, "ConfirmModal Canvas must overrideSorting above ModalBlocker.");
            else if (confirmCanvas != null)
                Log(ref pass, $"ConfirmModal overrideSorting=true (order {confirmCanvas.sortingOrder}).");

            // ── 4. ScreenNavigator ─────────────────────────────────────────
            var navigator = root.GetComponentInChildren<ScreenNavigator>(true);
            if (navigator == null) Fail(ref fail, issues, "ScreenNavigator not found.");
            else Log(ref pass, "ScreenNavigator found.");

            // ── 5. All 29 screens present ──────────────────────────────────
            var allScreens = root.GetComponentsInChildren<UIScreen>(includeInactive: true);
            var foundIds = new HashSet<string>();
            foreach (var s in allScreens)
            {
                if (string.IsNullOrEmpty(s.ScreenId))
                    Fail(ref fail, issues, $"UIScreen '{s.name}' has empty ScreenId.");
                else if (!foundIds.Add(s.ScreenId))
                    Fail(ref fail, issues, $"Duplicate ScreenId: '{s.ScreenId}'");
            }

            foreach (var id in ExpectedScreenIds)
            {
                if (foundIds.Contains(id))
                    Log(ref pass, $"Screen present: {id}");
                else
                    Fail(ref fail, issues, $"Missing screen: {id}");
            }

            // ── 5b. Screen geometry & landscape consistency ────────────────
            foreach (var s in allScreens)
            {
                var srt = s.GetComponent<RectTransform>();
                if (srt == null)
                {
                    Fail(ref fail, issues, $"Screen '{s.name}' has no RectTransform.");
                    continue;
                }

                if (!IsStretchedToParent(srt))
                {
                    Fail(ref fail, issues, $"Screen '{s.name}' anchors/offsets do not stretch to Canvas bounds (anchorMin={srt.anchorMin}, anchorMax={srt.anchorMax}, offsetMin={srt.offsetMin}, offsetMax={srt.offsetMax}).");
                }
                else if (srt.localRotation != Quaternion.identity || srt.localScale != Vector3.one)
                {
                    Fail(ref fail, issues, $"Screen '{s.name}' has non-identity rotation ({srt.localRotation.eulerAngles}) or scale ({srt.localScale}).");
                }
                else if (srt.rect.width > 0 && srt.rect.height > 0 && srt.rect.width <= srt.rect.height)
                {
                    Fail(ref fail, issues, $"Screen '{s.name}' has portrait/square dimensions ({srt.rect.width:F0}x{srt.rect.height:F0}) inconsistent with landscape Canvas.");
                }
                else if (canvasRt != null && canvasRt.rect.width > 0 && canvasRt.rect.height > 0 &&
                         (!Mathf.Approximately(srt.rect.width, canvasRt.rect.width) ||
                          !Mathf.Approximately(srt.rect.height, canvasRt.rect.height)))
                {
                    Fail(ref fail, issues, $"Screen '{s.name}' size ({srt.rect.width:F0}x{srt.rect.height:F0}) does not match Canvas ({canvasRt.rect.width:F0}x{canvasRt.rect.height:F0}).");
                }
                else
                {
                    Log(ref pass, $"Screen geometry valid (stretched landscape): {s.name}");
                }
            }

            // Check for hardcoded portrait (1080x1920) panels or out-of-bounds landscape positions
            foreach (var rt in root.GetComponentsInChildren<RectTransform>(includeInactive: true))
            {
                if (Mathf.Approximately(rt.sizeDelta.x, 1080f) && Mathf.Approximately(rt.sizeDelta.y, 1920f))
                    Fail(ref fail, issues, $"Object '{rt.name}' has hardcoded portrait sizeDelta (1080x1920).");
                if (Mathf.Abs(rt.anchoredPosition.y) > Theme.RefH * 0.55f)
                    Fail(ref fail, issues, $"Object '{rt.name}' anchoredPosition.y={rt.anchoredPosition.y:F0} exceeds landscape vertical bounds (+/-{Theme.RefH * 0.5f:F0}).");
            }

            // ── 6. TMP text elements ───────────────────────────────────────
            var legacyTexts = root.GetComponentsInChildren<Text>(includeInactive: true);
            if (legacyTexts.Length > 0)
                Fail(ref fail, issues, $"{legacyTexts.Length} legacy Text components found — replace with TextMeshPro.");
            else
                Log(ref pass, "All text elements use TextMeshPro.");

            // ── 7. Missing scripts ─────────────────────────────────────────
            // Unity reports missing scripts as null components in GetComponents
            foreach (var go in root.GetComponentsInChildren<Transform>(includeInactive: true))
            {
                var comps = go.GetComponents<Component>();
                foreach (var c in comps)
                    if (c == null)
                        Fail(ref fail, issues, $"Missing script on: {go.name}");
            }

            // ── Summary ────────────────────────────────────────────────────
            Debug.Log($"[Validator] ══ Results: {pass} passed, {fail} failed ══");
            if (issues.Count > 0)
            {
                Debug.LogWarning("[Validator] Issues found:");
                foreach (var issue in issues)
                    Debug.LogWarning($"  • {issue}");
            }
            else
            {
                Debug.Log("[Validator] ✅ All checks passed — UI is valid.");
            }
            Debug.Log("[Validator] ════════════════════════════════════════");

            if (!Application.isBatchMode)
            {
                UnityEditor.EditorUtility.DisplayDialog(
                    fail == 0 ? "✅ Validation Passed" : $"⚠️ Validation: {fail} issue(s)",
                    fail == 0
                        ? $"All {pass} checks passed.\nUI is correctly generated."
                        : $"{pass} passed, {fail} failed.\n\nSee Console for details.",
                    "OK");
            }
        }

        static Transform FindChildRecursive(Transform root, string name)
        {
            if (root == null) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                var c = root.GetChild(i);
                if (c.name == name) return c;
                var found = FindChildRecursive(c, name);
                if (found != null) return found;
            }
            return null;
        }

        static bool IsStretchedToParent(RectTransform rt)
        {
            if (rt == null) return false;
            return Approximately(rt.anchorMin, Vector2.zero) &&
                   Approximately(rt.anchorMax, Vector2.one) &&
                   Approximately(rt.offsetMin, Vector2.zero) &&
                   Approximately(rt.offsetMax, Vector2.zero);
        }

        static bool Approximately(Vector2 a, Vector2 b) =>
            Mathf.Approximately(a.x, b.x) && Mathf.Approximately(a.y, b.y);

        static void Log(ref int pass, string msg)
        {
            pass++;
            Debug.Log($"[Validator] ✓ {msg}");
        }

        static void Fail(ref int fail, List<string> issues, string msg)
        {
            fail++;
            issues.Add(msg);
            Debug.LogWarning($"[Validator] ✗ {msg}");
        }
    }
}
#endif
