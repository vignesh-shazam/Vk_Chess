#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Reflection;

namespace VKing.Editor
{
    /// <summary>
    /// Ensures the Unity Game view is set to 1920 × 1080 (Landscape) automatically.
    /// Run via: Tools → VK Chess → Set Game View Landscape 1920×1080
    /// Also runs once on domain reload if the resolution isn't already set.
    /// </summary>
    [InitializeOnLoad]
    public static class VKChessGameViewSetup
    {
        const int TARGET_W = 1920;
        const int TARGET_H = 1080;
        const string LABEL  = "Landscape 1920x1080";

        static VKChessGameViewSetup()
        {
            EditorApplication.delayCall += TrySetPortraitResolution;
        }

        [MenuItem("Tools/VK Chess/Set Game View Landscape 1920×1080", priority = 10)]
        public static void SetPortraitResolution()
        {
            TrySetPortraitResolution();
        }

        static void TrySetPortraitResolution()
        {
            // Unity's GameView internal API (stable since Unity 5, still present in Unity 6)
            var gameViewType = typeof(UnityEditor.EditorWindow)
                .Assembly.GetType("UnityEditor.GameView");
            if (gameViewType == null)
            {
                Debug.LogWarning("[GameViewSetup] Could not find GameView type.");
                return;
            }

            var gameView = EditorWindow.GetWindow(gameViewType, false, "Game", false);
            if (gameView == null) return;

            // Get the SizeSelectionCallback method and GameViewSizeType enum
            var sizeGroupType = typeof(UnityEditor.EditorWindow)
                .Assembly.GetType("UnityEditor.GameViewSizeGroupType");
            var sizeType = typeof(UnityEditor.EditorWindow)
                .Assembly.GetType("UnityEditor.GameViewSize");
            var sizeGroupClass = typeof(UnityEditor.EditorWindow)
                .Assembly.GetType("UnityEditor.GameViewSizes");

            if (sizeGroupClass == null || sizeGroupType == null) return;

            // Get singleton
            var instance = sizeGroupClass
                .GetProperty("instance", BindingFlags.Public | BindingFlags.Static)
                ?.GetValue(null);
            if (instance == null) return;

            // Get the Android group
            object androidGroup = sizeGroupClass
                .GetMethod("GetGroup", BindingFlags.Public | BindingFlags.Instance)
                ?.Invoke(instance, new object[]{ (int)GameViewSizeGroupType.Android });
            if (androidGroup == null) return;

            // Check if our custom size already exists
            int count = (int)(androidGroup.GetType()
                .GetMethod("GetBuiltinCount", BindingFlags.Public | BindingFlags.Instance)
                ?.Invoke(androidGroup, null) ?? 0);
            int total = (int)(androidGroup.GetType()
                .GetMethod("GetTotalCount", BindingFlags.Public | BindingFlags.Instance)
                ?.Invoke(androidGroup, null) ?? 0);

            int existingIndex = -1;
            for (int i = 0; i < total; i++)
            {
                var sizeEntry = androidGroup.GetType()
                    .GetMethod("GetGameViewSize", BindingFlags.Public | BindingFlags.Instance)
                    ?.Invoke(androidGroup, new object[]{ i });
                if (sizeEntry == null) continue;

                int w = (int)(sizeEntry.GetType().GetProperty("width")?.GetValue(sizeEntry) ?? 0);
                int h = (int)(sizeEntry.GetType().GetProperty("height")?.GetValue(sizeEntry) ?? 0);
                if (w == TARGET_W && h == TARGET_H) { existingIndex = i; break; }
            }

            // Add if not present
            if (existingIndex < 0)
            {
                // GameViewSize(GameViewSizeType.FixedResolution, w, h, label)
                var sizeTypeEnum = typeof(UnityEditor.EditorWindow)
                    .Assembly.GetType("UnityEditor.GameViewSizeType");
                var newSize = System.Activator.CreateInstance(
                    sizeType,
                    BindingFlags.Public | BindingFlags.Instance,
                    null,
                    new object[]{ (int)1 /*FixedResolution*/, TARGET_W, TARGET_H, LABEL },
                    null);

                androidGroup.GetType()
                    .GetMethod("AddCustomSize", BindingFlags.Public | BindingFlags.Instance)
                    ?.Invoke(androidGroup, new object[]{ newSize });

                // Find it now
                total = (int)(androidGroup.GetType()
                    .GetMethod("GetTotalCount", BindingFlags.Public | BindingFlags.Instance)
                    ?.Invoke(androidGroup, null) ?? 0);
                existingIndex = total - 1;

                Debug.Log($"[GameViewSetup] Added Game View size: {LABEL}");
            }

            // Select this size in the Game view
            var setMethodName = "SizeSelectionCallback";
            gameViewType.GetMethod(setMethodName,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                ?.Invoke(gameView, new object[]{ existingIndex, null });

            gameView.Repaint();
            Debug.Log($"[GameViewSetup] Game view set to {TARGET_W}×{TARGET_H} Landscape.");
        }
    }
}
#endif
