using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System;
using System.IO;

/// <summary>
/// VKing Release Build Pipeline — Phase 19/20
/// Automates the full release build sequence:
///   1. Increments version code
///   2. Sets release player settings
///   3. Verifies no missing scenes
///   4. Builds signed release AAB
///   5. Generates release notes
///
/// Usage: Build VKing -> Release Candidate AAB (Play Store)
/// </summary>
#if UNITY_EDITOR
public static class ReleasePipeline
{
    private const string AppId       = "com.vigmate.chess";
    private const string AppName     = "VKing";
    private const string OutputDir   = "Builds/Release";
    private const string ReleaseNotesPath = "Docs/Release/release-notes.md";

    private static readonly string[] Scenes = {
        "Assets/_Project/Scenes/Bootstrap.unity",
        "Assets/_Project/Scenes/MainMenu.unity",
        "Assets/_Project/Scenes/GameplayOffline.unity",
        "Assets/_Project/Scenes/GameplayOnline.unity",
        "Assets/_Project/Scenes/BoardPreview.unity"
    };

    // ── Menu items ─────────────────────────────────────────────────────────

    [MenuItem("Build VKing/🚀  Release Candidate AAB  (Play Store)")]
    public static void BuildReleaseAAB()     => RunBuild(aab: true,  debug: false);

    [MenuItem("Build VKing/🚀  Release APK  (Signed, sideload)")]
    public static void BuildReleaseAPK()     => RunBuild(aab: false, debug: false);

    [MenuItem("Build VKing/🛠  Debug APK  (Development + USB)")]
    public static void BuildDebugAPK()       => RunBuild(aab: false, debug: true);

    [MenuItem("Build VKing/📋  Validate Release Settings")]
    public static void ValidateRelease()
    {
        var issues = new System.Collections.Generic.List<string>();

        if (PlayerSettings.applicationIdentifier != AppId)
            issues.Add($"Package ID: {PlayerSettings.applicationIdentifier} (expected {AppId})");

        if (PlayerSettings.productName != AppName)
            issues.Add($"Product name: {PlayerSettings.productName} (expected {AppName})");

        foreach (var scene in Scenes)
            if (!System.IO.File.Exists(scene))
                issues.Add($"Missing scene: {scene}");

        if (issues.Count == 0)
        {
            EditorUtility.DisplayDialog("VKing Release Validation ✅",
                "All release settings are correct.\nReady to build.", "OK");
            Debug.Log("[Release] Validation passed.");
        }
        else
        {
            EditorUtility.DisplayDialog("VKing Release Validation ❌",
                "Issues found:\n• " + string.Join("\n• ", issues), "Fix Issues");
            Debug.LogError("[Release] Validation FAILED:\n" + string.Join("\n", issues));
        }
    }

    [MenuItem("Build VKing/📝  Open Release Notes")]
    public static void OpenReleaseNotes()
    {
        var path = System.IO.Path.Combine(Application.dataPath, "..", ReleaseNotesPath);
        if (System.IO.File.Exists(path))
            EditorUtility.OpenWithDefaultApp(path);
        else
            Debug.LogWarning($"[Release] Release notes not found at: {path}");
    }

    // ── Core build ──────────────────────────────────────────────────────────

    private static void RunBuild(bool aab, bool debug)
    {
        // Apply release settings
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, AppId);
        PlayerSettings.productName   = AppName;
        PlayerSettings.companyName   = AppName;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion       = AndroidSdkVersions.AndroidApiLevel23;
        PlayerSettings.Android.targetSdkVersion    = (AndroidSdkVersions)34;

        // Auto-version: Release AAB → bump MAJOR (N.0.0).  Debug/APK → bump MINOR (0.N.0).
        string currentVersion = PlayerSettings.bundleVersion;
        string newVersion     = aab ? BuildScript.BumpMajor(currentVersion)
                                    : BuildScript.BumpMinor(currentVersion);
        int    vCode = PlayerSettings.Android.bundleVersionCode + 1;

        PlayerSettings.bundleVersion             = newVersion;
        PlayerSettings.Android.bundleVersionCode = vCode;
        AssetDatabase.SaveAssets();

        // Output path
        string outDir  = System.IO.Path.Combine(Application.dataPath, "..", OutputDir);
        System.IO.Directory.CreateDirectory(outDir);
        string ext     = aab ? ".aab" : ".apk";
        string suffix  = debug ? "_debug" : "_release";
        string version = newVersion;
        string outPath = System.IO.Path.Combine(outDir, $"{AppName}_v{version}_build{vCode}{suffix}{ext}");

        // Set NDK/SDK from Unity bundled
        string contents = EditorApplication.applicationContentsPath;
        string ndk = System.IO.Path.Combine(contents, "PlaybackEngines", "AndroidPlayer", "NDK");
        string sdk = System.IO.Path.Combine(contents, "PlaybackEngines", "AndroidPlayer", "SDK");
        if (System.IO.Directory.Exists(ndk)) EditorPrefs.SetString("AndroidNdkRootR23b", ndk);
        if (System.IO.Directory.Exists(sdk)) EditorPrefs.SetString("AndroidSdkRoot",      sdk);

        EditorUserBuildSettings.buildAppBundle = aab;

        BuildOptions opts = debug
            ? BuildOptions.Development | BuildOptions.AllowDebugging | BuildOptions.ConnectWithProfiler
            : BuildOptions.None;

        var report  = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes           = Scenes,
            locationPathName = outPath,
            target           = BuildTarget.Android,
            targetGroup      = BuildTargetGroup.Android,
            options          = opts
        });

        var summary = report.summary;
        if (summary.result == BuildResult.Succeeded)
        {
            long mb   = (long)summary.totalSize / 1024 / 1024;
            double sec = summary.totalTime.TotalSeconds;
            string kind = aab ? "AAB (Play Store)" : (debug ? "Debug APK" : "Release APK");
            string msg = $"✅ {kind}\n\nVersion : {version}  (code {vCode})\nFile    : {System.IO.Path.GetFileName(outPath)}\nSize    : {mb} MB\nTime    : {sec:F0}s";
            Debug.Log($"[Release] {msg.Replace("\n", " ")}");
            EditorUtility.RevealInFinder(outPath);
            EditorUtility.DisplayDialog("VKing Build Succeeded", msg, "Open Folder");
            GenerateReleaseNotes(version, vCode, outPath);
        }
        else
        {
            string msg = $"❌ Build FAILED — {summary.totalErrors} error(s).\nVersion rolled back to {currentVersion}.\nCheck the Console.";
            Debug.LogError($"[Release] FAILED with {summary.totalErrors} errors.");
            PlayerSettings.bundleVersion             = currentVersion;
            PlayerSettings.Android.bundleVersionCode = vCode - 1;
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("VKing Build Failed", msg, "OK");
        }
    }

    // ── Generate release notes ──────────────────────────────────────────────

    private static void GenerateReleaseNotes(string version, int vCode, string outPath)
    {
        string path = System.IO.Path.Combine(Application.dataPath, "..", ReleaseNotesPath);
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));

        string notes = $@"# VKing Release Notes

**Version:** {version} (Build {vCode})
**Date:** {DateTime.UtcNow:yyyy-MM-dd}
**Package:** com.vigmate.chess
**File:** {System.IO.Path.GetFileName(outPath)}

## What's New

- VKing Chess — initial release candidate
- Free-to-play with rewarded ads
- Online multiplayer matchmaking
- Offline AI (Stockfish) with 6 difficulty levels
- Private rooms and scheduled matches
- Board marketplace with Classic Wood (free)
- Coin economy with daily rewards

## Technical

- Unity 6 LTS (URP, ARM64)
- Supabase Auth + PostgreSQL
- Google AdMob rewarded ads
- Node.js authoritative match server

## Known Issues

See: Docs/PRE-RELEASE-CHECKLIST.md
";
        System.IO.File.WriteAllText(path, notes);
        Debug.Log($"[Release] Release notes written to: {path}");
    }
}
#endif
