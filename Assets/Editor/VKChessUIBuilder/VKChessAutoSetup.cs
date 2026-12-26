#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VKing.Editor.UIBuilder
{
    /// <summary>
    /// Runs once automatically after Unity recompiles scripts.
    /// Opens MainMenu scene, removes stale generated UI, regenerates portrait UI,
    /// adds UICamera, and saves the scene — then deletes itself.
    ///
    /// This is a one-shot setup script. It self-deletes after running so it
    /// never fires again after the initial setup.
    /// </summary>
    [InitializeOnLoad]
    public static class VKChessAutoSetup
    {
        private const string DoneKey    = "VKChess_AutoSetup_Done";
        private const string ScenePath  = "Assets/_Project/Scenes/MainMenu.unity";
        private const string ScriptPath = "Assets/Editor/VKChessUIBuilder/VKChessAutoSetup.cs";

        static VKChessAutoSetup()
        {
            // Only run once — EditorPrefs flag prevents re-running after scene save
            if (SessionState.GetBool(DoneKey, false)) return;

            // Delay until Editor is fully ready (not mid-compile)
            EditorApplication.delayCall += RunSetup;
        }

        static void RunSetup()
        {
            if (SessionState.GetBool(DoneKey, false)) return;
            SessionState.SetBool(DoneKey, true);

            Debug.Log("[AutoSetup] Starting VKing MainMenu portrait setup...");

            // ── 1. Save current scene if dirty ────────────────────────────
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.Log("[AutoSetup] User cancelled scene save. Setup aborted.");
                return;
            }

            // ── 2. Open MainMenu scene ────────────────────────────────────
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[AutoSetup] Could not open scene at {ScenePath}");
                return;
            }
            Debug.Log("[AutoSetup] Opened MainMenu scene.");

            // ── 3. Destroy ALL stale [VKing_GeneratedUI] root objects ─────
            int removed = 0;
            var roots = scene.GetRootGameObjects();
            foreach (var go in roots)
            {
                if (go.name == "[VKing_GeneratedUI]")
                {
                    Object.DestroyImmediate(go);
                    removed++;
                }
            }
            Debug.Log($"[AutoSetup] Removed {removed} stale [VKing_GeneratedUI] object(s).");

            // ── 4. Remove any stale EventSystem / UICamera duplicates ──────
            foreach (var go in scene.GetRootGameObjects())
            {
                if (go.name == "EventSystem" || go.name == "UICamera")
                {
                    Object.DestroyImmediate(go);
                    Debug.Log($"[AutoSetup] Removed stale '{go.name}'.");
                }
            }

            // ── 5. Regenerate portrait UI ─────────────────────────────────
            VKChessUIBuilder.RegenerateUI();
            Debug.Log("[AutoSetup] RegenerateUI() complete.");

            // ── 6. Save MainMenu scene ────────────────────────────────────
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[AutoSetup] MainMenu scene saved.");

            // ── 7. Self-delete — this script is no longer needed ──────────
            // Comment this out if you want to keep the script for reuse.
            if (System.IO.File.Exists(ScriptPath))
            {
                AssetDatabase.DeleteAsset(ScriptPath);
                Debug.Log("[AutoSetup] Self-deleted VKChessAutoSetup.cs (one-shot complete).");
            }

            Debug.Log("[AutoSetup] ✅ Setup complete. Portrait UI is ready.");
        }
    }
}
#endif
