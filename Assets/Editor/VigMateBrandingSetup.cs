#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;
using System.IO;

/// <summary>
/// VigMate Icon Configurator
///
/// Run once via:  VigMate  ->  Apply Branding Icons
///
/// This script reads VigMate_APK_Icon.png from the Branding folder and
/// assigns it to all Android icon slots in Unity Player Settings.
///
/// Unity handles the actual per-density resizing during the Android build.
/// </summary>
public static class VigMateBrandingSetup
{
    private const string IconSourcePath = "Assets/_Project/Art/Branding/VigMate_APK_Icon.png";
    private const string LogoSourcePath = "Assets/_Project/Art/Branding/VigMate_Logo.png";

    [MenuItem("VigMate/Apply Branding Icons")]
    public static void ApplyIcons()
    {
        // Load the icon texture
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconSourcePath);
        if (icon == null)
        {
            Debug.LogError($"[VigMate] Icon not found at: {IconSourcePath}");
            EditorUtility.DisplayDialog("VigMate Branding",
                $"Icon not found at:\n{IconSourcePath}", "OK");
            return;
        }

        // Set application name
        PlayerSettings.productName = "VigMate";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.vigmate.chess");
        PlayerSettings.companyName = "VigMate";

        // Assign icon to all Android icon kinds.
        // Unity 6 uses AndroidPlatformIconKind (UnityEditor.Android):
        //   Legacy   — single-layer, Android 7 and below
        //   Adaptive — two-layer foreground/background, Android 8+
        var iconKinds = new PlatformIconKind[]
        {
            AndroidPlatformIconKind.Legacy,
            AndroidPlatformIconKind.Adaptive
        };

        foreach (var kind in iconKinds)
        {
            var icons = PlayerSettings.GetPlatformIcons(BuildTargetGroup.Android, kind);
            for (int i = 0; i < icons.Length; i++)
            {
                icons[i].SetTextures(icon);
            }
            PlayerSettings.SetPlatformIcons(BuildTargetGroup.Android, kind, icons);
        }

        // Also set legacy icon (Unity 6 compatibility)
        var legacyIcons = new Texture2D[] { icon };
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, legacyIcons);

        AssetDatabase.SaveAssets();
        EditorUtility.SetDirty(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);

        Debug.Log("[VigMate] Icons applied successfully. Package: com.vigmate.chess");
        EditorUtility.DisplayDialog(
            "VigMate Branding Applied",
            "VigMate icons configured in PlayerSettings.\n\n" +
            "Package ID: com.vigmate.chess\n" +
            "App Name: VigMate\n\n" +
            "Build your APK via:\n  Build VigMate -> Android Debug APK",
            "OK");
    }

    [MenuItem("VigMate/Show Branding Info")]
    public static void ShowBrandingInfo()
    {
        string info =
            "=== VigMate Branding ===\n\n" +
            $"App Name:    {PlayerSettings.productName}\n" +
            $"Package ID:  {PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android)}\n" +
            $"Version:     {PlayerSettings.bundleVersion}\n" +
            $"Build Num:   {PlayerSettings.Android.bundleVersionCode}\n\n" +
            $"Icon source: {IconSourcePath}\n" +
            $"Logo source: {LogoSourcePath}\n\n" +
            "Run 'VigMate -> Apply Branding Icons' if icons are not set.";

        Debug.Log(info);
        EditorUtility.DisplayDialog("VigMate Branding Info", info, "OK");
    }
}
#endif
