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
            ScreenIds.Onboarding1, ScreenIds.Onboarding2, ScreenIds.Onboarding3,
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

            // ── 1. Root exists ─────────────────────────────────────────────
            var root = GameObject.Find("[VKing_GeneratedUI]");
            if (root == null)
            {
                Debug.LogError("[Validator] ✗ Generated UI root not found. Run Generate Complete UI first.");
                return;
            }
            Log(ref pass, "Generated UI root exists.");

            // ── 2. Canvas ──────────────────────────────────────────────────
            var canvas = root.GetComponentInChildren<Canvas>();
            if (canvas == null) { Fail(ref fail, issues, "Canvas not found inside root."); }
            else
            {
                Log(ref pass, $"Canvas found: {canvas.name}");
                var cs = canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
                if (cs == null || cs.uiScaleMode != UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize)
                    Fail(ref fail, issues, "CanvasScaler not set to ScaleWithScreenSize.");
                else
                    Log(ref pass, "Canvas Scaler: ScaleWithScreenSize ✓");
            }

            // ── 3. EventSystem ─────────────────────────────────────────────
            var es = Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
            if (es == null) Fail(ref fail, issues, "EventSystem missing from scene.");
            else Log(ref pass, "EventSystem present.");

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

            UnityEditor.EditorUtility.DisplayDialog(
                fail == 0 ? "✅ Validation Passed" : $"⚠️ Validation: {fail} issue(s)",
                fail == 0
                    ? $"All {pass} checks passed.\nUI is correctly generated."
                    : $"{pass} passed, {fail} failed.\n\nSee Console for details.",
                "OK");
        }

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
