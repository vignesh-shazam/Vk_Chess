#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// VKing Icon Configurator
///
/// Run once via:  VKing  ->  Apply Branding Icons
///
/// Reads VigMate_APK_Icon.png (filename kept) from the Branding folder and assigns it to
/// all Android icon slots in Unity Player Settings.
///
/// All APIs use the NamedBuildTarget overloads introduced in Unity 2021.2+
/// and carried forward through Unity 6.x, eliminating BuildTargetGroup
/// deprecation warnings.
/// </summary>
public static class VigMateBrandingSetup
{
    private const string IconSourcePath = "Assets/_Project/Art/Branding/VigMate_APK_Icon.png";
    private const string LogoSourcePath = "Assets/_Project/Art/Branding/VigMate_Logo.png";

    // NamedBuildTarget replaces the deprecated BuildTargetGroup overloads.
    private static readonly NamedBuildTarget Android = NamedBuildTarget.Android;

    [MenuItem("VigMate/Apply Branding Icons")]
    public static void ApplyIcons()
    {
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconSourcePath);
        if (icon == null)
        {
            Debug.LogError($"[VigMate] Icon not found at: {IconSourcePath}");
            EditorUtility.DisplayDialog("VigMate Branding",
                $"Icon not found at:\n{IconSourcePath}", "OK");
            return;
        }

        // ── Application metadata ────────────────────────────────────────────
        PlayerSettings.productName = "VigMate";
        PlayerSettings.companyName = "VigMate";

        // SetApplicationIdentifier(NamedBuildTarget, string) — non-deprecated overload.
        PlayerSettings.SetApplicationIdentifier(Android, "com.vigmate.chess");

        // ── Platform icon slots (PlatformIcon API) ──────────────────────────
        // AndroidPlatformIconKind.Legacy  — single-layer, Android 7 and below.
        // AndroidPlatformIconKind.Adaptive — foreground + background, Android 8+.
        // GetPlatformIcons / SetPlatformIcons with NamedBuildTarget — non-deprecated.
        var iconKinds = new PlatformIconKind[]
        {
            AndroidPlatformIconKind.Legacy,
            AndroidPlatformIconKind.Adaptive,
        };

        foreach (var kind in iconKinds)
        {
            var slots = PlayerSettings.GetPlatformIcons(Android, kind);
            for (int i = 0; i < slots.Length; i++)
                slots[i].SetTextures(icon);   // fills all required layers with the same texture
            PlayerSettings.SetPlatformIcons(Android, kind, slots);
        }

        // ── Fallback legacy icon list (PlayerSettings.SetIcons) ─────────────
        // SetIcons(NamedBuildTarget, Texture2D[], IconKind) replaces the
        // deprecated SetIconsForTargetGroup(BuildTargetGroup, Texture2D[]).
        // IconKind.Application targets the main application icon slot.
        int[] sizes = PlayerSettings.GetIconSizes(Android, IconKind.Application);
        var textures = new Texture2D[sizes.Length];
        for (int i = 0; i < textures.Length; i++)
            textures[i] = icon;
        PlayerSettings.SetIcons(Android, textures, IconKind.Application);

        // ── Persist ─────────────────────────────────────────────────────────
        AssetDatabase.SaveAssets();

        Debug.Log("[VigMate] Icons applied successfully. Package: com.vigmate.chess");
        EditorUtility.DisplayDialog(
            "VigMate Branding Applied",
            "VigMate icons configured in PlayerSettings.\n\n" +
            "Package ID: com.vigmate.chess\n" +
            "App Name:   VigMate\n\n" +
            "Build your APK via:\n  Build VigMate -> Android Debug APK",
            "OK");
    }

    [MenuItem("VigMate/Show Branding Info")]
    public static void ShowBrandingInfo()
    {
        // GetApplicationIdentifier(NamedBuildTarget) — non-deprecated overload.
        string info =
            "=== VigMate Branding ===\n\n" +
            $"App Name:    {PlayerSettings.productName}\n" +
            $"Package ID:  {PlayerSettings.GetApplicationIdentifier(Android)}\n" +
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
