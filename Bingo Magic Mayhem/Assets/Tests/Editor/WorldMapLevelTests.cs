using System;
using System.IO;
using System.Reflection;
using BingoMagicMayhem.Infrastructure;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

// Regression: the world map showed the mock-up's level 26 and 12,495 / 19,800 XP to every player.
public sealed class WorldMapLevelTests
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    private string root;
    private GameObject host;

    [SetUp]
    public void SetUp()
    {
        root = Path.Combine(Path.GetTempPath(), "BingoMagicMayhemTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        DurablePrefs.ResetForTests(root);
        host = new GameObject("WorldMapLevelTest", typeof(RectTransform), typeof(Canvas));
    }

    [TearDown]
    public void TearDown()
    {
        BingoRewardTracker.DayClock = () => DateTime.UtcNow;
        UnityEngine.Object.DestroyImmediate(host);
        DurablePrefs.ResetForTests(Path.Combine(Path.GetTempPath(), "BingoMagicMayhemTests", Guid.NewGuid().ToString("N")));
        if (Directory.Exists(root))
        {
            Directory.Delete(root, true);
        }
    }

    [Test]
    public void TheMapShowsThePlayersOwnLevelAndXp()
    {
        BingoPrototype prototype = host.AddComponent<BingoPrototype>();
        typeof(BingoPrototype).GetMethod("Awake", Hidden).Invoke(prototype, null);
        BingoRewardTracker rewards = (BingoRewardTracker)typeof(BingoPrototype).GetField("rewards", Hidden).GetValue(prototype);
        rewards.AddXp(130); // level 1 needs 2,000

        typeof(BingoPrototype).GetMethod("CreateWorldMapHud", Hidden).Invoke(prototype, new object[] { host.transform });

        Assert.AreEqual("1", host.transform.Find("Level number").GetComponent<Text>().text);
        Assert.AreEqual("130 / 2,000", host.transform.Find("XP progress").GetComponent<Text>().text);
    }

    [Test]
    public void LevelsStartQuickAndGetMuchSlower()
    {
        Assert.AreEqual(2740, XpNeededAt(3, 2000 + 2370));
        Assert.AreEqual(9030, XpNeededAt(20, 101270));
        Assert.AreEqual(20130, XpNeededAt(50, 533120));
        // Benchmark: 6 years of daily play (about 15,000 XP a day) reaches Level 417.
        Assert.AreEqual(155920, XpNeededAt(417, 32770400));
    }

    private static int XpNeededAt(int level, int totalXp)
    {
        Assert.AreEqual(level - 1, TrackerWithXp(totalXp - 1).CurrentLevel);
        BingoRewardTracker rewards = TrackerWithXp(totalXp);
        Assert.AreEqual(level, rewards.CurrentLevel);
        return rewards.XpForCurrentLevel;
    }

    // Loads a save that already has this much XP on the current curve.
    private static BingoRewardTracker TrackerWithXp(int totalXp)
    {
        new BingoRewardTracker(new BingoRoomRules()).Save();
        DurablePrefs.SetInt("BMM.Rewards.PlayerXp", totalXp);
        BingoRewardTracker rewards = new BingoRewardTracker(new BingoRoomRules());
        rewards.Load();
        return rewards;
    }

    [Test]
    public void OneRoundNeverGivesMoreThanOneLevel()
    {
        BingoRewardTracker rewards = TrackerWithXp(1990);
        for (int daub = 0; daub < 500; daub++)
        {
            rewards.AddXp(12);
        }

        Assert.AreEqual(2, rewards.CurrentLevel);
        Assert.AreEqual(4369, rewards.PlayerXp, "held just short of level 3");
        Assert.AreEqual(4369 - 1990, rewards.RoundXp, "the summary shows the XP really earned");

        rewards.ResetRound();
        rewards.AddXp(100000);
        Assert.AreEqual(3, rewards.CurrentLevel, "the next round may give the next level, and only that one");
    }

    [Test]
    public void RoundsAfterTheDailyLimitEarnHalfXpUntilTheNextDay()
    {
        BingoRewardTracker.DayClock = () => new DateTime(2026, 12, 31, 20, 0, 0, DateTimeKind.Utc);
        BingoRewardTracker rewards = new BingoRewardTracker(new BingoRoomRules());
        for (int round = 1; round <= 40; round++)
        {
            rewards.BeginRound();
            Assert.AreEqual(1f, rewards.RoundXpShare, $"round {round}"); Assert.AreEqual(round == 40, rewards.NextRoundHasReducedXp, "the lobby warns before round 41");
        }

        BingoRewardTracker reloaded = new BingoRewardTracker(new BingoRoomRules());
        reloaded.Load();
        reloaded.BeginRound();
        Assert.AreEqual(0.5f, reloaded.RoundXpShare, "the count survives a restart");
        StringAssert.Contains("back in 4h", reloaded.GetReducedXpNoteText());

        BingoRewardTracker.DayClock = () => new DateTime(2027, 1, 1, 0, 5, 0, DateTimeKind.Utc);
        Assert.AreEqual(0.5f, reloaded.RoundXpShare, "a round keeps its share to the end");
        reloaded.BeginRound();
        Assert.AreEqual(1f, reloaded.RoundXpShare);
        Assert.AreEqual(1, reloaded.RoundsToday);
    }

    [Test]
    public void AHugeXpTotalDoesNotOverflow()
    {
        BingoRewardTracker rewards = TrackerWithXp(int.MaxValue);
        rewards.AddXp(1000);
        Assert.AreEqual(int.MaxValue, rewards.PlayerXp);
        Assert.Greater(rewards.CurrentLevel, 500);
        Assert.Greater(rewards.XpForCurrentLevel, 0);
    }
    [Test]
    public void ASaveFromTheHundredStepCurveKeepsItsLevelAndProgress()
    {
        // 0.1.21 to 0.1.23: level 20 started at 19,000 XP and needed 2,000.
        DurablePrefs.SetInt("BMM.Rewards.PlayerXp", 19000 + 1000);
        DurablePrefs.SetInt("BMM.Rewards.LevelCurveBase", 100);
        DurablePrefs.SetInt("BMM.Rewards.LevelCurveStep", 100);
        BingoRewardTracker rewards = new BingoRewardTracker(new BingoRoomRules());
        rewards.Load();
        Assert.AreEqual(20, rewards.CurrentLevel);
        Assert.AreEqual(9030 / 2, rewards.XpIntoCurrentLevel);
    }

    [Test]
    public void ASaveFromTheOldCurveKeepsItsLevelAndProgress()
    {
        // Old curve: level 20 started at 10,450 XP and needed 1,050; this player is halfway through it.
        DurablePrefs.SetInt("BMM.Rewards.PlayerXp", 10450 + 525);
        BingoRewardTracker rewards = new BingoRewardTracker(new BingoRoomRules());
        rewards.Load();
        Assert.AreEqual(20, rewards.CurrentLevel);
        Assert.AreEqual(9030, rewards.XpForCurrentLevel);
        Assert.AreEqual(9030 / 2, rewards.XpIntoCurrentLevel);
        Assert.IsFalse(rewards.LeveledUpThisRound);

        // Loading again must not convert a second time.
        BingoRewardTracker reloaded = new BingoRewardTracker(new BingoRoomRules());
        reloaded.Load();
        Assert.AreEqual(rewards.PlayerXp, reloaded.PlayerXp);
    }

    [TestCase(1, "Novice")]
    [TestCase(19, "Novice")]
    [TestCase(20, "Apprentice")]
    [TestCase(49, "Apprentice")]
    [TestCase(50, "Spellbinder")]
    [TestCase(90, "Mage")]
    [TestCase(140, "Thaumaturge")]
    [TestCase(200, "Mystic")]
    [TestCase(275, "Enchanter")]
    [TestCase(350, "Wizard")]
    [TestCase(425, "Spellmaster")]
    [TestCase(500, "Archmage")]
    [TestCase(625, "Grand Archmage")]
    [TestCase(775, "Paragon")]
    [TestCase(999, "Ascendant")]
    [TestCase(1000, "Sorcerer Supreme")]
    [TestCase(1500, "Sorcerer Supreme")]
    public void RankFollowsTheProductOwnersLevelTable(int level, string rank)
    {
        Assert.AreEqual(rank, BingoRewardTracker.GetRankTitleForLevel(level));
    }

    [Test]
    public void TheProfileShowsTheRankAndTheNextOne()
    {
        BingoRewardTracker rewards = TrackerWithXp(101270);
        Assert.AreEqual(20, rewards.CurrentLevel);
        PlayerProfileState profile = PlayerProfileState.FromPrototype(new PlayerInventoryState(), rewards);
        Assert.AreEqual("Apprentice", profile.RankTitle);
        Assert.AreEqual("3,300 more rank points to Spellbinder", profile.NextRankHintText);
    }

    [Test]
    public void ANewPlayersXpIsNeverConverted()
    {
        BingoRewardTracker rewards = new BingoRewardTracker(new BingoRoomRules());
        rewards.Load();
        rewards.AddXp(350);
        BingoRewardTracker reloaded = new BingoRewardTracker(new BingoRoomRules());
        reloaded.Load();
        Assert.AreEqual(350, reloaded.PlayerXp);
    }
}