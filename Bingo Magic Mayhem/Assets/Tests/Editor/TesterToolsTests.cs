using System;
using System.IO;
using BingoMagicMayhem.Infrastructure;
using NUnit.Framework;

public sealed class TesterToolsTests
{
    private string root;

    [SetUp]
    public void SetUp()
    {
        root = Path.Combine(Path.GetTempPath(), "BingoMagicMayhemTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        DurablePrefs.ResetForTests(root);
        TesterReportLog.ResetForTests(root, () => new DateTime(2026, 11, 28, 9, 30, 0));
    }

    [TearDown]
    public void TearDown()
    {
        TesterReportLog.ResetForTests(null);
        DurablePrefs.ResetForTests(Path.Combine(Path.GetTempPath(), "BingoMagicMayhemTests", Guid.NewGuid().ToString("N")));
        if (Directory.Exists(root))
        {
            Directory.Delete(root, true);
        }
    }

    [Test]
    public void ComingSoonOnlyAppliesInTesterBuilds()
    {
        TesterBuild.SetPreview(false);
        Assert.IsFalse(TesterBuild.IsComingSoon(TesterFeature.MayhemMarket), "dev builds keep every screen");

        TesterBuild.SetPreview(true);
        Assert.IsTrue(TesterBuild.IsActive);
        Assert.IsTrue(TesterBuild.IsComingSoon(TesterFeature.MayhemMarket));
        StringAssert.Contains("tester preview", TesterBuild.VersionLabel());
    }

    [Test]
    public void EveryTesterFeatureHasADisplayName()
    {
        foreach (TesterFeature feature in Enum.GetValues(typeof(TesterFeature)))
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(TesterBuild.DisplayName(feature)));
        }
    }

    [Test]
    public void ReportHasNotesErrorsAndEvents()
    {
        TesterReportLog.RecordError("NullReferenceException: boom", "BingoPrototype.Update ()\nUnityEngine.Something");
        TesterReportLog.RecordEvent("round_started");
        Assert.IsTrue(TesterReportLog.AddNote("Bet button felt tiny", "Sunpetal / Room 1 (menus)"));

        string report = TesterReportLog.BuildReport("Test Phone");

        StringAssert.Contains("Bet button felt tiny", report);
        StringAssert.Contains("NullReferenceException: boom", report);
        StringAssert.Contains("at BingoPrototype.Update ()", report);
        StringAssert.DoesNotContain("UnityEngine.Something", report, "only the first stack line is kept");
        StringAssert.Contains("round_started", report);
        StringAssert.Contains("Test Phone", report);
    }

    [Test]
    public void RepeatedErrorIsRecordedOnce()
    {
        for (int index = 0; index < 50; index++)
        {
            TesterReportLog.RecordError("Same error", "");
        }

        Assert.AreEqual(1, TesterReportLog.ErrorCount);
    }

    [Test]
    public void ListsAreCapped()
    {
        for (int index = 0; index < TesterReportLog.MaxErrors + 5; index++)
        {
            TesterReportLog.RecordError("error " + index, "");
        }

        Assert.AreEqual(TesterReportLog.MaxErrors, TesterReportLog.ErrorCount);
        StringAssert.DoesNotContain("error 0\n", TesterReportLog.BuildReport(""));
    }

    [Test]
    public void EmptyNoteIsRejected()
    {
        Assert.IsFalse(TesterReportLog.AddNote("   ", "x"));
        Assert.AreEqual(0, TesterReportLog.NoteCount);
    }

    [Test]
    public void NotesSurviveARestart()
    {
        TesterReportLog.AddNote("Loved the jackpot wheel", "menus");

        TesterReportLog.ResetForTests(root);
        TesterReportLog.Install(root);

        Assert.AreEqual(1, TesterReportLog.NoteCount);
        StringAssert.Contains("Loved the jackpot wheel", TesterReportLog.BuildReport(""));
    }

    [Test]
    public void TesterDefineIsAddedOnce()
    {
        Assert.AreEqual("BMM_TESTER_BUILD", TesterBuildMenu.AddDefine("", "BMM_TESTER_BUILD"));
        Assert.AreEqual("A;BMM_TESTER_BUILD", TesterBuildMenu.AddDefine("A", "BMM_TESTER_BUILD"));
        Assert.AreEqual("A;BMM_TESTER_BUILD", TesterBuildMenu.AddDefine("A;BMM_TESTER_BUILD", "BMM_TESTER_BUILD"));
    }
}
