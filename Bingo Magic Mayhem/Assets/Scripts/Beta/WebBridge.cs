using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

// Web tester build support (Docs/22_BETA_TESTER_READINESS.md, "Web build"). Browser-only behaviour lives in
// Assets/Plugins/WebGL/BmmWebBridge.jslib; on every other platform these calls do nothing or fall back to Unity's own.
public static class WebBridge
{
    private const float FlushIntervalSeconds = 3f;
    private static bool storageDirty;
    private static float lastFlushTime = -999f;

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void BmmFlushStorage();
    [DllImport("__Internal")] private static extern int BmmCopyText(string text);
    [DllImport("__Internal")] private static extern void BmmDownloadText(string fileName, string text);
#endif

    public static bool IsWeb
    {
        get
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return true;
#else
            return false;
#endif
        }
    }

    // Called after save files are written. In a browser, files sit in memory until synced to IndexedDB.
    public static void MarkStorageDirty()
    {
        storageDirty = true;
    }

    // Syncs at most every few seconds while playing, or immediately when forced (tab hidden, app closing).
    public static void FlushIfDirty(bool force = false)
    {
        if (!storageDirty || (!force && Time.unscaledTime - lastFlushTime < FlushIntervalSeconds))
        {
            return;
        }

        storageDirty = false;
        lastFlushTime = Time.unscaledTime;
#if UNITY_WEBGL && !UNITY_EDITOR
        BmmFlushStorage();
#endif
    }

    // Returns false when the text could not be handed to the clipboard.
    public static bool CopyToClipboard(string text)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return BmmCopyText(text ?? string.Empty) == 1;
#else
        GUIUtility.systemCopyBuffer = text ?? string.Empty;
        return true;
#endif
    }

    // Browser only: offers the text as a downloaded file. Returns false elsewhere.
    public static bool DownloadText(string fileName, string text)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        BmmDownloadText(fileName, text ?? string.Empty);
        return true;
#else
        return false;
#endif
    }
}
