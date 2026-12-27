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
            EditorApplication.delayCall += TrySetLandscapeResolution;
        }

        [MenuItem("Tools/VK Chess/Set Game View Landscape 1920×1080", priority = 10)]
        public static void SetLandscapeResolution()
        {
            TrySetLandscapeResolution();
        }

        public static void TrySetLandscapeResolution()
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

            if (sizeGroupClass == null || sizeGroupType == null || sizeType == null) return;

            // Get singleton
            var instance = sizeGroupClass
                .GetProperty("instance", BindingFlags.Public | BindingFlags.Static)
                ?.GetValue(null);
            if (instance == null) return;

            // Resolve the active GameViewSizeGroupType (declared on PlayModeView base class in Unity 6)
            const BindingFlags anyInstance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.FlattenHierarchy;
            object activeGroupType = gameViewType
                .GetProperty("currentSizeGroupType", anyInstance)
                ?.GetValue(gameView);

            int activeGroupIndex = activeGroupType != null
                ? (int)activeGroupType
                : (int)GameViewSizeGroupType.Android;

            // Ensure Landscape 1920x1080 exists in the Android group too
            if (activeGroupIndex != (int)GameViewSizeGroupType.Android)
            {
                EnsureLandscapeSizeInGroup(sizeGroupClass, sizeType, instance, (int)GameViewSizeGroupType.Android);
            }

            int existingIndex = EnsureLandscapeSizeInGroup(sizeGroupClass, sizeType, instance, activeGroupIndex, out object sizeObj);
            if (existingIndex < 0) return;

            // Select this size in the Game view (pass the GameViewSize object + set selectedSizeIndex)
            var selProp = gameViewType.GetProperty("selectedSizeIndex", anyInstance);
            if (selProp != null && selProp.CanWrite)
                selProp.SetValue(gameView, existingIndex);

            gameViewType.GetMethod("SizeSelectionCallback", anyInstance)
                ?.Invoke(gameView, new object[]{ existingIndex, sizeObj });

            gameView.Repaint();
            Debug.Log($"[GameViewSetup] Game view set to {TARGET_W}×{TARGET_H} Landscape (group={activeGroupIndex}, index={existingIndex}).");
        }

        static int EnsureLandscapeSizeInGroup(
            System.Type sizeGroupClass,
            System.Type sizeType,
            object instance,
            int groupTypeInt)
        {
            return EnsureLandscapeSizeInGroup(sizeGroupClass, sizeType, instance, groupTypeInt, out _);
        }

        static int EnsureLandscapeSizeInGroup(
            System.Type sizeGroupClass,
            System.Type sizeType,
            object instance,
            int groupTypeInt,
            out object matchedEntry)
        {
            matchedEntry = null;
            object group = sizeGroupClass
                .GetMethod("GetGroup", BindingFlags.Public | BindingFlags.Instance)
                ?.Invoke(instance, new object[]{ groupTypeInt });
            if (group == null) return -1;

            int total = (int)(group.GetType()
                .GetMethod("GetTotalCount", BindingFlags.Public | BindingFlags.Instance)
                ?.Invoke(group, null) ?? 0);

            for (int i = 0; i < total; i++)
            {
                var sizeEntry = group.GetType()
                    .GetMethod("GetGameViewSize", BindingFlags.Public | BindingFlags.Instance)
                    ?.Invoke(group, new object[]{ i });
                if (sizeEntry == null) continue;

                int w = (int)(sizeEntry.GetType().GetProperty("width")?.GetValue(sizeEntry) ?? 0);
                int h = (int)(sizeEntry.GetType().GetProperty("height")?.GetValue(sizeEntry) ?? 0);
                string baseText = sizeEntry.GetType().GetProperty("baseText")?.GetValue(sizeEntry) as string ?? "";
                if (w == TARGET_W && h == TARGET_H && !baseText.Contains("Portrait"))
                {
                    matchedEntry = sizeEntry;
                    return i;
                }
            }

            // GameViewSize(GameViewSizeType.FixedResolution, w, h, label)
            var newSize = System.Activator.CreateInstance(
                sizeType,
                BindingFlags.Public | BindingFlags.Instance,
                null,
                new object[]{ 1 /*FixedResolution*/, TARGET_W, TARGET_H, LABEL },
                null);

            group.GetType()
                .GetMethod("AddCustomSize", BindingFlags.Public | BindingFlags.Instance)
                ?.Invoke(group, new object[]{ newSize });

            total = (int)(group.GetType()
                .GetMethod("GetTotalCount", BindingFlags.Public | BindingFlags.Instance)
                ?.Invoke(group, null) ?? 0);

            matchedEntry = newSize;
            Debug.Log($"[GameViewSetup] Added Game View size: {LABEL} (group {groupTypeInt})");
            return total - 1;
        }
    }
}
#endif
