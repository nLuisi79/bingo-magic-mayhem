using System;
using System.IO;
using UnityEngine;

namespace BingoMagicMayhem.Infrastructure
{
    // Where every local save file lives (Docs/22_BETA_TESTER_READINESS.md, "Web build").
    //
    // Phones and desktop: Application.persistentDataPath, unchanged.
    // Web: Unity names persistentDataPath after the page address (/idbfs/<hash of the URL>). itch.io gives every upload a
    // new address, so each new build would start from an empty save. Web builds therefore use a fixed folder beside it,
    // /idbfs/bingo-magic-mayhem, which survives new uploads on the same host. The first time that folder is empty, the
    // newest save found in an older address-named folder is copied in, so testers keep progress from earlier builds.
    public static class SaveLocation
    {
        public const string WebFolderName = "bingo-magic-mayhem";

        // A folder only counts as one of our saves if it holds this file.
        public static readonly string ProgressFile = Path.Combine("bmm_infrastructure", "state", "game_progress.snapshot.json");

        private static string root;

        public static string Root
        {
            get
            {
                if (root == null)
                {
                    root = ResolveRoot(Application.platform == RuntimePlatform.WebGLPlayer, Application.persistentDataPath);
                }

                return root;
            }
        }

        public static string ResolveRoot(bool isWeb, string persistentDataPath)
        {
            if (!isWeb)
            {
                return persistentDataPath;
            }

            string parent = Path.GetDirectoryName(persistentDataPath.TrimEnd('/', '\\'));
            if (string.IsNullOrEmpty(parent))
            {
                return persistentDataPath;
            }

            string fixedRoot = Path.Combine(parent, WebFolderName).Replace('\\', '/');
            try
            {
                RescueEarlierSave(parent, fixedRoot);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Could not copy an earlier web save: " + exception.Message);
            }

            return fixedRoot;
        }

        // Copies the newest earlier save into the fixed folder, once, if the fixed folder has no save yet.
        // Returns the folder copied from, or null.
        public static string RescueEarlierSave(string savesParent, string fixedRoot)
        {
            if (File.Exists(Path.Combine(fixedRoot, ProgressFile)) || !Directory.Exists(savesParent))
            {
                return null;
            }

            string newest = null;
            DateTime newestTime = DateTime.MinValue;
            string fixedFull = Path.GetFullPath(fixedRoot).TrimEnd('/', '\\');
            foreach (string folder in Directory.GetDirectories(savesParent))
            {
                if (string.Equals(Path.GetFullPath(folder).TrimEnd('/', '\\'), fixedFull, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string progress = Path.Combine(folder, ProgressFile);
                if (File.Exists(progress) && File.GetLastWriteTimeUtc(progress) > newestTime)
                {
                    newest = folder;
                    newestTime = File.GetLastWriteTimeUtc(progress);
                }
            }

            if (newest == null)
            {
                return null;
            }

            CopyFolder(newest, fixedRoot);
            WebBridge.MarkStorageDirty();
            return newest;
        }

        private static void CopyFolder(string source, string destination)
        {
            Directory.CreateDirectory(destination);
            foreach (string file in Directory.GetFiles(source))
            {
                File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
            }

            foreach (string folder in Directory.GetDirectories(source))
            {
                CopyFolder(folder, Path.Combine(destination, Path.GetFileName(folder)));
            }
        }
    }
}
