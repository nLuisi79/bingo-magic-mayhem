using System;
using System.IO;
using BingoMagicMayhem.Infrastructure;
using NUnit.Framework;

// Web saves use a fixed folder so a new itch.io upload (new page address) keeps progress (SaveLocation.cs).
public sealed class SaveLocationTests
{
    private string idbfs;

    [SetUp]
    public void SetUp()
    {
        idbfs = Path.Combine(Path.GetTempPath(), "BingoMagicMayhemTests", Guid.NewGuid().ToString("N"), "idbfs");
        Directory.CreateDirectory(idbfs);
    }

    [TearDown]
    public void TearDown()
    {
        string parent = Path.GetDirectoryName(idbfs);
        if (Directory.Exists(parent))
        {
            Directory.Delete(parent, true);
        }
    }

    [Test]
    public void PhonesKeepPersistentDataPath()
    {
        Assert.AreEqual("/data/user/0/com.x/files", SaveLocation.ResolveRoot(false, "/data/user/0/com.x/files"));
    }

    [Test]
    public void WebUsesAFixedFolderBesideTheAddressNamedOne()
    {
        Assert.AreEqual("/idbfs/" + SaveLocation.WebFolderName, SaveLocation.ResolveRoot(true, "/idbfs/0b1e2c3d4f"));
        Assert.AreEqual("/idbfs/" + SaveLocation.WebFolderName, SaveLocation.ResolveRoot(true, "/idbfs/9a8b7c6d5e/"));
    }

    [Test]
    public void NewestEarlierSaveIsCopiedInOnce()
    {
        string older = WriteSave("aaaa", "older", DateTime.UtcNow.AddDays(-2));
        string newer = WriteSave("bbbb", "newer", DateTime.UtcNow.AddHours(-1));
        Directory.CreateDirectory(Path.Combine(idbfs, "someOtherGame"));
        File.WriteAllText(Path.Combine(idbfs, "someOtherGame", "unrelated.txt"), "x");
        string fixedRoot = Path.Combine(idbfs, SaveLocation.WebFolderName);

        Assert.AreEqual(newer, SaveLocation.RescueEarlierSave(idbfs, fixedRoot));
        Assert.AreEqual("newer", File.ReadAllText(Path.Combine(fixedRoot, SaveLocation.ProgressFile)));
        Assert.IsTrue(File.Exists(Path.Combine(fixedRoot, "tester_report.txt")), "whole save folder is copied");

        // Once the fixed folder has a save, later builds never overwrite it.
        WriteSave("cccc", "newest", DateTime.UtcNow);
        Assert.IsNull(SaveLocation.RescueEarlierSave(idbfs, fixedRoot));
        Assert.AreEqual("newer", File.ReadAllText(Path.Combine(fixedRoot, SaveLocation.ProgressFile)));
        Assert.IsTrue(Directory.Exists(older), "earlier folders are left in place");
    }

    [Test]
    public void NothingToRescueLeavesTheFixedFolderEmpty()
    {
        string fixedRoot = Path.Combine(idbfs, SaveLocation.WebFolderName);
        Assert.IsNull(SaveLocation.RescueEarlierSave(idbfs, fixedRoot));
        Assert.IsFalse(Directory.Exists(fixedRoot));
    }

    private string WriteSave(string folderName, string content, DateTime writtenUtc)
    {
        string folder = Path.Combine(idbfs, folderName);
        string progress = Path.Combine(folder, SaveLocation.ProgressFile);
        Directory.CreateDirectory(Path.GetDirectoryName(progress));
        File.WriteAllText(progress, content);
        File.SetLastWriteTimeUtc(progress, writtenUtc);
        File.WriteAllText(Path.Combine(folder, "tester_report.txt"), "report");
        return folder;
    }
}
