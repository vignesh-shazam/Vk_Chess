#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Chess Realms 3D — Android build automation.
///
/// Usage inside Unity:
///   Build Chess Realms  →  Android Debug APK      (development build, USB sideload)
///   Build Chess Realms  →  Android Release APK    (signed release, sideload)
///   Build Chess Realms  →  Android AAB (Play Store)
///
/// Output folder: Builds/Android/  (gitignored)
/// </summary>
public static class BuildScript
{
    private const string AppId     = "com.chessrealms.game";
    private const string AppName   = "ChessRealms3D";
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
    //  Menu items  (appear under  Build Chess Realms  in the menu bar)
    // ------------------------------------------------------------------ //

    [MenuItem("Build Chess Realms/\u25b6  Android Debug APK  (sideload + USB debug)")]
    public static void BuildDebugAPK() => Build(debug: true, aab: false);

    [MenuItem("Build Chess Realms/\u25b6  Android Release APK  (sideload, signed)")]
    public static void BuildReleaseAPK() => Build(debug: false, aab: false);

    [MenuItem("Build Chess Realms/\u25b6  Android AAB  (Play Store upload)")]
    public static void BuildReleaseAAB() => Build(debug: false, aab: true);

    // ------------------------------------------------------------------ //
    //  Core build
    // ------------------------------------------------------------------ //

    public static void Build(bool debug, bool aab)
    {
        // ---- Output path ----
        string projectRoot = Path.Combine(Application.dataPath, "..");
        string outDir      = Path.Combine(projectRoot, OutputDir);
        Directory.CreateDirectory(outDir);

        string version  = PlayerSettings.bundleVersion;
        string ext      = aab ? ".aab" : ".apk";
        string suffix   = debug ? "_debug" : "_release";
        string fileName = $"{AppName}_v{version}{suffix}{ext}";
        string outPath  = Path.Combine(outDir, fileName);

        // ---- Player settings ----
        PlayerSettings.SetApplicationIdentifier(
            BuildTargetGroup.Android, AppId);
        PlayerSettings.productName      = "Chess Realms 3D";
        PlayerSettings.bundleVersion    = version;
        PlayerSettings.Android.bundleVersionCode =
            PlayerSettings.Android.bundleVersionCode + 1;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion       = AndroidSdkVersions.AndroidApiLevel23;
        PlayerSettings.Android.targetSdkVersion    = (AndroidSdkVersions)34;

        // ---- Use Unity's bundled NDK / JDK ----
        string editorContents = EditorApplication.applicationContentsPath;
        string ndkPath = Path.Combine(editorContents, "PlaybackEngines", "AndroidPlayer", "NDK");
        string sdkPath = Path.Combine(editorContents, "PlaybackEngines", "AndroidPlayer", "SDK");
        string jdkPath = Path.Combine(editorContents, "PlaybackEngines", "AndroidPlayer", "Tools", "OpenJDK");

        if (!Directory.Exists(jdkPath))
            jdkPath = Path.Combine(editorContents, "Tools", "OpenJDK");

        if (Directory.Exists(ndkPath)) EditorPrefs.SetString("AndroidNdkRootR23b",    ndkPath);
        if (Directory.Exists(sdkPath)) EditorPrefs.SetString("AndroidSdkRoot",         sdkPath);
        if (Directory.Exists(jdkPath)) EditorPrefs.SetString("JdkPath",                jdkPath);

        // ---- Build options ----
        EditorUserBuildSettings.buildAppBundle = aab;

        BuildOptions opts = BuildOptions.None;
        if (debug)
            opts = BuildOptions.Development | BuildOptions.AllowDebugging |
                   BuildOptions.ConnectWithProfiler;

        var buildOptions = new BuildPlayerOptions
        {
            scenes           = Scenes,
            locationPathName = outPath,
            target           = BuildTarget.Android,
            targetGroup      = BuildTargetGroup.Android,
            options          = opts
        };

        // ---- Build ----
        Debug.Log($"[Build] Starting → {outPath}");
        var report  = BuildPipeline.BuildPlayer(buildOptions);
        var summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            long   mb   = (long)summary.totalSize / 1024 / 1024;
            double secs = summary.totalTime.TotalSeconds;
            Debug.Log($"[Build] ✅ SUCCESS  {fileName}  ({mb} MB, {secs:F0}s)");

            // Open the output folder in Explorer
            EditorUtility.RevealInFinder(outPath);

            EditorUtility.DisplayDialog(
                "Build Succeeded",
                $"APK ready:\n{outPath}\n\n" +
                "To install on your phone:\n" +
                "  adb install -r \"" + outPath + "\"",
                "OK");
        }
        else
        {
            Debug.LogError($"[Build] ❌ FAILED — {summary.totalErrors} error(s). Check Console.");
            EditorUtility.DisplayDialog(
                "Build Failed",
                $"Build failed with {summary.totalErrors} error(s).\n" +
                "Check the Unity Console for details.",
                "OK");
        }
    }

    // ------------------------------------------------------------------ //
    //  CI / command-line entry point
    //  Example: Unity.exe -batchmode -executeMethod BuildScript.BuildCI
    // ------------------------------------------------------------------ //

    public static void BuildCI()
    {
        string[] args = Environment.GetCommandLineArgs();
        bool aab   = Array.Exists(args, a => a == "-aab");
        bool debug = Array.Exists(args, a => a == "-debug");
        Build(debug, aab);
    }
}
#endif
