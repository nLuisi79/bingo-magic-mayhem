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

    // ---- Web tester package ----
    // A folder of files (index.html + Build/ + TemplateData/) for a browser. It must be served by a web server
    // (a private itch.io page, GitHub Pages, or any static host); opening index.html straight from disk does not work.
    // Gzip with decompression fallback runs on any host, even one that cannot send the gzip headers.
    public const string WebOutputDirectory = "Builds/Web";
    public const string WebTemplate = "PROJECT:BMMTester";

    [MenuItem("Tools/Bingo Magic Mayhem/Build Web Tester Package")]
    public static void BuildWebFromMenu()
    {
        string path = BuildWeb(PlayerSettings.bundleVersion, out string error);
        if (path == null)
        {
            EditorUtility.DisplayDialog("Web tester build failed", error, "OK");
            return;
        }

        EditorUtility.RevealInFinder(path);
        EditorUtility.DisplayDialog("Web tester build ready", $"{Path.GetFileName(path)}\n\nUpload the whole folder to a web host (for example a private itch.io page). It will not run by double-clicking index.html.", "OK");
    }

    [MenuItem("Tools/Bingo Magic Mayhem/Build Android + Web Tester Packages")]
    public static void BuildAllFromMenu()
    {
        string apk = Build(out string error);
        string web = apk == null ? null : BuildWeb(PlayerSettings.bundleVersion, out error);
        if (web == null)
        {
            EditorUtility.DisplayDialog("Tester build failed", error, "OK");
            return;
        }

        EditorUtility.RevealInFinder(web);
        EditorUtility.DisplayDialog("Tester builds ready", $"{Path.GetFileName(apk)}\n{Path.GetFileName(web)}", "OK");
    }

    // Headless: -executeMethod TesterBuildMenu.BuildAllFromCommandLine (Android APK, then the web package with the same version).
    public static void BuildAllFromCommandLine()
    {
        string apk = Build(out string error);
        string web = apk == null ? null : BuildWeb(PlayerSettings.bundleVersion, out error);
        if (web == null)
        {
            Debug.LogError("Tester build failed: " + error);
            EditorApplication.Exit(1);
            return;
        }

        Debug.Log("Tester build written to " + apk);
        Debug.Log("Web tester build written to " + web);
        EditorApplication.Exit(0);
    }

    // Headless: -executeMethod TesterBuildMenu.BuildWebFromCommandLine (web only, same version as the last APK).
    public static void BuildWebFromCommandLine()
    {
        string web = BuildWeb(PlayerSettings.bundleVersion, out string error);
        if (web == null)
        {
            Debug.LogError("Web tester build failed: " + error);
            EditorApplication.Exit(1);
            return;
        }

        Debug.Log("Web tester build written to " + web);
        EditorApplication.Exit(0);
    }

    public static string BuildWeb(string version, out string error)
    {
        error = null;
        string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        if (scenes.Length == 0)
        {
            error = "No scenes are enabled in File > Build Profiles.";
            return null;
        }

        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
        {
            error = "Web Build Support is not installed. Add it to this Unity version in Unity Hub (Installs > Add modules > Web Build Support).";
            return null;
        }

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL
            && !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL))
        {
            error = "Could not switch to Web.";
            return null;
        }

        NamedBuildTarget webTarget = NamedBuildTarget.WebGL;
        string originalDefines = PlayerSettings.GetScriptingDefineSymbols(webTarget);
        WebGLCompressionFormat originalCompression = PlayerSettings.WebGL.compressionFormat;
        bool originalFallback = PlayerSettings.WebGL.decompressionFallback;
        string originalTemplate = PlayerSettings.WebGL.template;
        string originalVersion = PlayerSettings.bundleVersion;

        string outputPath = Path.GetFullPath(Path.Combine(WebOutputDirectory, $"BingoMagicMayhem-tester-{version}-web"));
        bool succeeded = false;
        try
        {
            if (Directory.Exists(outputPath))
            {
                Directory.Delete(outputPath, true); // only ever our own earlier build of this same version
            }

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            PlayerSettings.SetScriptingDefineSymbols(webTarget, AddDefine(originalDefines, TesterDefine));
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.template = WebTemplate; // full-window page: Assets/WebGLTemplates/BMMTester
            PlayerSettings.bundleVersion = version;

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                locationPathName = outputPath,
                options = BuildOptions.None
            });

            succeeded = report.summary.result == BuildResult.Succeeded;
            if (!succeeded)
            {
                error = $"Web build {report.summary.result} with {report.summary.totalErrors} error(s). See the Console for details.";
            }
            else
            {
                WriteUploadZip(outputPath, outputPath + ".zip");
            }
        }
        catch (Exception exception)
        {
            error = exception.Message;
        }
        finally
        {
            PlayerSettings.SetScriptingDefineSymbols(webTarget, originalDefines);
            PlayerSettings.WebGL.compressionFormat = originalCompression;
            PlayerSettings.WebGL.decompressionFallback = originalFallback;
            PlayerSettings.WebGL.template = originalTemplate;
            PlayerSettings.bundleVersion = originalVersion;
            AssetDatabase.SaveAssets();
        }

        return succeeded ? outputPath : null;
    }

    // The zip to upload to itch.io (or any host). Entry names must use '/': Windows PowerShell's Compress-Archive writes
    // '\', which Linux hosts treat as part of the file name, so Build/ is never found and the page sits at 0%.
    public static void WriteUploadZip(string folder, string zipPath)
    {
        if (File.Exists(zipPath))
        {
            File.Delete(zipPath);
        }

        using (FileStream stream = new FileStream(zipPath, FileMode.CreateNew))
        using (System.IO.Compression.ZipArchive archive = new System.IO.Compression.ZipArchive(stream, System.IO.Compression.ZipArchiveMode.Create))
        {
            foreach (string file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
            {
                System.IO.Compression.ZipArchiveEntry entry = archive.CreateEntry(ZipEntryName(folder, file), System.IO.Compression.CompressionLevel.Optimal);
                using (Stream entryStream = entry.Open())
                using (FileStream source = File.OpenRead(file))
                {
                    source.CopyTo(entryStream);
                }
            }
        }
    }

    public static string ZipEntryName(string folder, string file)
    {
        string relative = file.Substring(folder.TrimEnd('\\', '/').Length).TrimStart('\\', '/');
        return relative.Replace('\\', '/');
    }

    public static string AddDefine(string defines, string define)
    {
        string[] parts = (defines ?? string.Empty).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Select(part => part.Trim()).ToArray();
        return parts.Contains(define) ? string.Join(";", parts) : string.Join(";", parts.Concat(new[] { define }));
    }
}
