#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// VKing -- Android build automation with automatic semantic versioning.
///
/// Version scheme:
///   Debug APK  builds: bump MINOR → 0.1.0, 0.2.0, 0.3.0 … 0.99.0
///   Release AAB builds: bump MAJOR → 1.0.0, 2.0.0, 3.0.0 … 99.0.0
///
/// bundleVersionCode increments on every build (never resets).
///
/// Menu:   Build VKing → ▶ Android Debug APK
///         Build VKing → ▶ Android Release APK
///         Build VKing → ▶ Android AAB (Play Store)
///         Build VKing → 🔢 Show Current Version
///
/// Output folder: Builds/Android/  (gitignored)
/// </summary>
public static class BuildScript
{
    private const string AppId     = "com.vigmate.chess";
    private const string AppName   = "VKing";
    private const string OutputDir = "Builds/Android";

    private static readonly string[] Scenes =
    {
        "Assets/_Project/Scenes/Bootstrap.unity",
        "Assets/_Project/Scenes/MainMenu.unity",
        "Assets/_Project/Scenes/GameplayOffline.unity",
        "Assets/_Project/Scenes/GameplayOnline.unity",
        "Assets/_Project/Scenes/BoardPreview.unity"
    };

    // ------------------------------------------------------------------ //
    //  Menu items
    // ------------------------------------------------------------------ //

    [MenuItem("Build VKing/\u25b6  Android Debug APK  (sideload + USB debug)")]
    public static void BuildDebugAPK() => Build(debug: true, aab: false);

    [MenuItem("Build VKing/\u25b6  Android Release APK  (sideload, signed)")]
    public static void BuildReleaseAPK() => Build(debug: false, aab: false);

    [MenuItem("Build VKing/\u25b6  Android AAB  (Play Store upload)")]
    public static void BuildReleaseAAB() => Build(debug: false, aab: true);

    [MenuItem("Build VKing/\U0001f522  Show Current Version")]
    public static void ShowVersion()
    {
        string current = PlayerSettings.bundleVersion;
        int    code    = PlayerSettings.Android.bundleVersionCode;
        string next    = BumpMinor(current);
        string nextProd= BumpMajor(current);
        EditorUtility.DisplayDialog(
            "VKing Version Info",
            $"Current version : {current}  (build code {code})\n\n" +
            $"Next debug build : {next}\n" +
            $"Next Play Store  : {nextProd}",
            "OK");
    }

    // ------------------------------------------------------------------ //
    //  Core build
    // ------------------------------------------------------------------ //

    public static void Build(bool debug, bool aab)
    {
        if (!debug && (!PlayerSettings.Android.useCustomKeystore || string.IsNullOrEmpty(PlayerSettings.Android.keystoreName)))
        {
            Debug.LogError("[Build] Aborted: Custom release keystore is required for Release APK / Play Store AAB builds.");
            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog("Release Build Blocked",
                    "Configure a Custom Keystore in Project Settings > Player > Publishing Settings before building a release.", "OK");
            }
            return;
        }

        string projectRoot = Path.Combine(Application.dataPath, "..");
        string outDir      = Path.Combine(projectRoot, OutputDir);
        Directory.CreateDirectory(outDir);

        // ---- Auto-version -----------------------------------------------
        // Release AAB → bump MAJOR (N.0.0).  Debug/Release APK → bump MINOR (0.N.0).
        string currentVersion = PlayerSettings.bundleVersion;
        string newVersion     = aab ? BumpMajor(currentVersion) : BumpMinor(currentVersion);
        int    newVersionCode = PlayerSettings.Android.bundleVersionCode + 1;

        PlayerSettings.bundleVersion                  = newVersion;
        PlayerSettings.Android.bundleVersionCode      = newVersionCode;

        // ---- Player settings --------------------------------------------
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AppId);
        PlayerSettings.productName                    = AppName;
        PlayerSettings.Android.targetArchitectures    = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion          = AndroidSdkVersions.AndroidApiLevel23;
        PlayerSettings.Android.targetSdkVersion       = (AndroidSdkVersions)35;

        // Save immediately so Unity persists the new version even if build fails
        AssetDatabase.SaveAssets();

        // ---- Output path ------------------------------------------------
        // APK naming convention:
        //   Testing (debug APK)  : VKing_v0.x.0_testing.apk
        //   Release (Play Store) : VKing_vx.0.0.apk (no suffix for production)
        string ext = aab ? ".aab" : ".apk";
        string fileName;
        if (aab)
            fileName = $"{AppName}_v{newVersion}{ext}";           // VKing_v1.0.0.aab
        else if (debug)
            fileName = $"{AppName}_v{newVersion}_testing{ext}";   // VKing_v0.2.0_testing.apk
        else
            fileName = $"{AppName}_v{newVersion}_release{ext}";   // VKing_v0.2.0_release.apk
        string outPath  = Path.Combine(outDir, fileName);

        // ---- NDK / JDK --------------------------------------------------
        string editorContents = EditorApplication.applicationContentsPath;
        string ndkPath = Path.Combine(editorContents, "PlaybackEngines", "AndroidPlayer", "NDK");
        string sdkPath = Path.Combine(editorContents, "PlaybackEngines", "AndroidPlayer", "SDK");
        string jdkPath = Path.Combine(editorContents, "PlaybackEngines", "AndroidPlayer", "Tools", "OpenJDK");
        if (!Directory.Exists(jdkPath))
            jdkPath = Path.Combine(editorContents, "Tools", "OpenJDK");
        if (Directory.Exists(ndkPath)) EditorPrefs.SetString("AndroidNdkRootR23b", ndkPath);
        if (Directory.Exists(sdkPath)) EditorPrefs.SetString("AndroidSdkRoot",      sdkPath);
        if (Directory.Exists(jdkPath)) EditorPrefs.SetString("JdkPath",             jdkPath);

        // ---- Build options ----------------------------------------------
        EditorUserBuildSettings.buildAppBundle = aab;
        BuildOptions opts = debug
            ? BuildOptions.Development | BuildOptions.AllowDebugging | BuildOptions.ConnectWithProfiler
            : BuildOptions.None;

        Debug.Log($"[Build] Starting VKing {newVersion} (code {newVersionCode}) → {outPath}");

        var report  = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes           = Scenes,
            locationPathName = outPath,
            target           = BuildTarget.Android,
            targetGroup      = BuildTargetGroup.Android,
            options          = opts
        });

        var summary = report.summary;
        if (summary.result == BuildResult.Succeeded)
        {
            long   mb   = (long)summary.totalSize / 1024 / 1024;
            double secs = summary.totalTime.TotalSeconds;
            string kind = aab ? "AAB (Play Store)" : (debug ? "Debug APK" : "Release APK");
            Debug.Log($"[Build] SUCCESS  {fileName}  ({mb} MB, {secs:F0}s)");
            EditorUtility.RevealInFinder(outPath);
            EditorUtility.DisplayDialog(
                "VKing Build Succeeded",
                $"{kind}\n\nVersion : {newVersion}  (code {newVersionCode})\n" +
                $"File    : {fileName}\nSize    : {mb} MB\nTime    : {secs:F0}s\n\n" +
                "Install on device:\n" +
                $"  adb install -r \"{outPath}\"",
                "OK");
        }
        else
        {
            Debug.LogError($"[Build] FAILED -- {summary.totalErrors} error(s). Check Console.");
            // Roll back version on failure so it doesn't waste a version number
            PlayerSettings.bundleVersion             = currentVersion;
            PlayerSettings.Android.bundleVersionCode = newVersionCode - 1;
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog(
                "VKing Build Failed",
                $"Build failed with {summary.totalErrors} error(s).\n" +
                "Version rolled back to " + currentVersion + ".\nCheck the Unity Console.",
                "OK");
        }
    }

    // ------------------------------------------------------------------ //
    //  CI / command-line entry point
    //  Unity.exe -batchmode -executeMethod BuildScript.BuildCI -aab -release
    // ------------------------------------------------------------------ //

    public static void BuildCI()
    {
        string[] args = Environment.GetCommandLineArgs();
        bool aab   = Array.Exists(args, a => a == "-aab");
        bool debug = !Array.Exists(args, a => a == "-release");
        Build(debug, aab);
    }

    // ------------------------------------------------------------------ //
    //  Versioning helpers
    // ------------------------------------------------------------------ //

    /// <summary>
    /// Bump MINOR component: 0.1.0 → 0.2.0, 0.99.0 → 0.100.0, 1.0.0 → 1.1.0
    /// </summary>
    public static string BumpMinor(string version)
    {
        if (!TryParse(version, out int major, out int minor, out int patch))
            return "0.1.0";
        return $"{major}.{minor + 1}.{patch}";
    }

    /// <summary>
    /// Bump MAJOR component and reset minor to 0: 0.5.0 → 1.0.0, 2.0.0 → 3.0.0
    /// </summary>
    public static string BumpMajor(string version)
    {
        if (!TryParse(version, out int major, out int _, out int patch))
            return "1.0.0";
        return $"{major + 1}.0.{patch}";
    }

    private static bool TryParse(string version, out int major, out int minor, out int patch)
    {
        major = 0; minor = 0; patch = 0;
        if (string.IsNullOrEmpty(version)) return false;
        var parts = version.Split('.');
        if (parts.Length < 2) return false;
        bool ok = int.TryParse(parts[0], out major)
               && int.TryParse(parts[1], out minor);
        if (parts.Length >= 3) int.TryParse(parts[2], out patch);
        return ok;
    }
}
#endif
