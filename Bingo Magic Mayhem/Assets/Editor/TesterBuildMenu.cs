using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// One-click Android tester build (Docs/22_BETA_TESTER_READINESS.md). Produces an APK testers install directly
// (sideload), signed with this computer's Android debug key so each new APK installs over the last one and keeps saves.
//
// Each build bumps the Android version code and sets the visible version to 0.1.<code>, compiles with BMM_TESTER_BUILD
// (unfinished features show "Coming soon", version label shown), and writes Builds/Android/BingoMagicMayhem-tester-<version>.apk.
// Headless: Unity.exe -batchmode -quit -projectPath <project> -executeMethod TesterBuildMenu.BuildFromCommandLine
public static class TesterBuildMenu
{
    public const string TesterDefine = "BMM_TESTER_BUILD";
    public const string VersionPrefix = "0.1.";
    public const string OutputDirectory = "Builds/Android";

    // TODO(product): final store package name. The tester APK uses its own id so it can sit beside a future store build.
    // Changing it later means testers uninstall and lose their local saves, so keep it stable through the beta.
    public const string TesterPackageName = "com.bingomagicmayhem.tester";

    [MenuItem("Tools/Bingo Magic Mayhem/Build Android Tester APK")]
    public static void BuildFromMenu()
    {
        int nextCode = PlayerSettings.Android.bundleVersionCode + 1;
        if (!EditorUtility.DisplayDialog(
                "Build Android tester APK",
                $"Build version {VersionPrefix}{nextCode} for testers?\n\nThis switches the editor to Android if needed (the first switch can take several minutes).",
                "Build",
                "Cancel"))
        {
            return;
        }

        string path = Build(out string error);
        if (path == null)
        {
            EditorUtility.DisplayDialog("Tester build failed", error, "OK");
            return;
        }

        EditorUtility.RevealInFinder(path);
        EditorUtility.DisplayDialog("Tester build ready", $"{Path.GetFileName(path)}\n\nSend this file to testers. On their phone: open it, allow installs from this source if asked, then Install.", "OK");
    }

    public static void BuildFromCommandLine()
    {
        string path = Build(out string error);
        if (path == null)
        {
            Debug.LogError("Tester build failed: " + error);
            EditorApplication.Exit(1);
            return;
        }

        Debug.Log("Tester build written to " + path);
        EditorApplication.Exit(0);
    }

    public static string Build(out string error)
    {
        error = null;
        string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        if (scenes.Length == 0)
        {
            error = "No scenes are enabled in File > Build Profiles.";
            return null;
        }

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android
            && !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
        {
            error = "Could not switch to Android. Check that Android Build Support (with SDK, NDK and OpenJDK) is installed in Unity Hub.";
            return null;
        }

        NamedBuildTarget android = NamedBuildTarget.Android;
        string originalDefines = PlayerSettings.GetScriptingDefineSymbols(android);
        string originalPackage = PlayerSettings.GetApplicationIdentifier(android);
        int originalCode = PlayerSettings.Android.bundleVersionCode;
        string originalVersion = PlayerSettings.bundleVersion;
        bool originalAppBundle = EditorUserBuildSettings.buildAppBundle;

        int code = originalCode + 1;
        string version = VersionPrefix + code;
        string outputPath = Path.GetFullPath(Path.Combine(OutputDirectory, $"BingoMagicMayhem-tester-{version}.apk"));
        bool succeeded = false;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            PlayerSettings.SetScriptingDefineSymbols(android, AddDefine(originalDefines, TesterDefine));
            PlayerSettings.SetApplicationIdentifier(android, TesterPackageName);
            PlayerSettings.Android.bundleVersionCode = code;
            PlayerSettings.bundleVersion = version;
            EditorUserBuildSettings.buildAppBundle = false;

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                locationPathName = outputPath,
                options = BuildOptions.None
            });

            succeeded = report.summary.result == BuildResult.Succeeded;
            if (!succeeded)
            {
                error = $"Build {report.summary.result} with {report.summary.totalErrors} error(s). See the Console for details.";
            }
        }
        catch (Exception exception)
        {
            error = exception.Message;
        }
        finally
        {
            PlayerSettings.SetScriptingDefineSymbols(android, originalDefines);
            PlayerSettings.SetApplicationIdentifier(android, originalPackage);
            EditorUserBuildSettings.buildAppBundle = originalAppBundle;
            if (!succeeded)
            {
                // Only a successful build uses up a version code.
                PlayerSettings.Android.bundleVersionCode = originalCode;
                PlayerSettings.bundleVersion = originalVersion;
            }

            AssetDatabase.SaveAssets();
        }

        return succeeded ? outputPath : null;
    }

    public static string AddDefine(string defines, string define)
    {
        string[] parts = (defines ?? string.Empty).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Select(part => part.Trim()).ToArray();
        return parts.Contains(define) ? string.Join(";", parts) : string.Join(";", parts.Concat(new[] { define }));
    }
}
