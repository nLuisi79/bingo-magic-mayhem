using System;
using System.IO;
using BingoMagicMayhem.Infrastructure;
using NUnit.Framework;

public sealed class PhonePolishTests
{
    private string root;

    [SetUp]
    public void SetUp()
    {
        root = Path.Combine(Path.GetTempPath(), "BingoMagicMayhemTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        DurablePrefs.ResetForTests(root);
    }

    [TearDown]
    public void TearDown()
    {
        DurablePrefs.ResetForTests(Path.Combine(Path.GetTempPath(), "BingoMagicMayhemTests", Guid.NewGuid().ToString("N")));
        if (Directory.Exists(root))
        {
            Directory.Delete(root, true);
        }
    }

    [TestCase(PrototypeScreen.WorldMap, BackAction.ConfirmQuit)]
    [TestCase(PrototypeScreen.RealmMap, BackAction.GoToWorldMap)]
    [TestCase(PrototypeScreen.RoomEntry, BackAction.GoToRealmMap)]
    [TestCase(PrototypeScreen.PlayerDen, BackAction.GoToWorldMap)]
    [TestCase(PrototypeScreen.ManaCauldron, BackAction.GoToDen)]
    [TestCase(PrototypeScreen.JackpotSpin, BackAction.Ignore)]
    [TestCase(PrototypeScreen.Gameplay, BackAction.GoToRoomEntry)]
    public void BackGoesUpOneScreen(PrototypeScreen screen, BackAction expected)
    {
        Assert.AreEqual(expected, PhoneNavigation.Resolve(screen, modalOpen: false, roundActive: false));
    }

    [Test]
    public void BackClosesAPopUpFirst()
    {
        Assert.AreEqual(BackAction.CloseModal, PhoneNavigation.Resolve(PrototypeScreen.WorldMap, modalOpen: true, roundActive: false));
        Assert.AreEqual(BackAction.CloseModal, PhoneNavigation.Resolve(PrototypeScreen.Gameplay, modalOpen: true, roundActive: true));
    }

    [Test]
    public void BackIsIgnoredDuringARound()
    {
        Assert.AreEqual(BackAction.Ignore, PhoneNavigation.Resolve(PrototypeScreen.Gameplay, modalOpen: false, roundActive: true));
    }

    [Test]
    public void BackIsIgnoredWhileRoundRewardsWait()
    {
        // The round is over but Collect hasn't been tapped: leaving would skip the rewards.
        Assert.AreEqual(BackAction.Ignore, PhoneNavigation.Resolve(PrototypeScreen.Gameplay, modalOpen: false, roundActive: false, roundEndOpen: true));
        Assert.AreEqual(BackAction.GoToRoomEntry, PhoneNavigation.Resolve(PrototypeScreen.Gameplay, modalOpen: false, roundActive: false, roundEndOpen: false));
    }

    [TestCase("Close", true)]
    [TestCase("Back to Settings", true)]
    [TestCase("OK", true)]
    [TestCase("Got it", true)]
    [TestCase("Quit", false)]
    [TestCase("Collect", false)]
    [TestCase("Fresh New Player", false)]
    [TestCase("Closet", false)]
    public void DismissButtonsAreRecognised(string label, bool dismisses)
    {
        Assert.AreEqual(dismisses, PhoneNavigation.DismissRank(label) >= 0);
    }

    [Test]
    public void CloseIsPreferredOverContinue()
    {
        Assert.Less(PhoneNavigation.DismissRank("Close"), PhoneNavigation.DismissRank("Continue"));
    }

    [Test]
    public void FrameStatsSummariseARound()
    {
        FrameStats stats = new FrameStats();
        for (int index = 0; index < 90; index++)
        {
            stats.Add(1f / 60f);
        }

        for (int index = 0; index < 10; index++)
        {
            stats.Add(0.1f);
        }

        stats.Add(5f); // app switch: ignored

        Assert.AreEqual(100, stats.Frames);
        Assert.AreEqual(10f, stats.SlowFramePercent, 0.01f);
        StringAssert.Contains("worst 100 ms", stats.Summary("6-card round"));
    }

    [Test]
    public void EachScreenTipShowsUntilDismissed()
    {
        FirstTimeTips.Tip tip = FirstTimeTips.NextFor(PrototypeScreen.RoomEntry);
        Assert.IsNotNull(tip);
        Assert.AreSame(tip, FirstTimeTips.NextFor(PrototypeScreen.RoomEntry), "still shown until dismissed");

        FirstTimeTips.MarkSeen(tip);
        Assert.IsNull(FirstTimeTips.NextFor(PrototypeScreen.RoomEntry));
        Assert.IsNotNull(FirstTimeTips.NextFor(PrototypeScreen.Gameplay));
    }

    [Test]
    public void SkipAllHidesEveryTipUntilReset()
    {
        FirstTimeTips.SkipAll();
        foreach (FirstTimeTips.Tip tip in FirstTimeTips.All)
        {
            Assert.IsNull(FirstTimeTips.NextFor(tip.Screen));
        }

        FirstTimeTips.ResetAll();
        Assert.IsNotNull(FirstTimeTips.NextFor(PrototypeScreen.WorldMap));
    }

    [Test]
    public void TipCopyIsShortEnoughForTheTipCard()
    {
        foreach (FirstTimeTips.Tip tip in FirstTimeTips.All)
        {
            Assert.LessOrEqual(tip.Title.Length, 40, tip.Id);
            Assert.LessOrEqual(tip.Body.Length, 200, tip.Id);
        }
    }
}
