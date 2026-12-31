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
        rewards.AddXp(130); // level 2 starts at 100 and needs 125

        typeof(BingoPrototype).GetMethod("CreateWorldMapHud", Hidden).Invoke(prototype, new object[] { host.transform });

        Assert.AreEqual("2", host.transform.Find("Level number").GetComponent<Text>().text);
        Assert.AreEqual("30 / 125", host.transform.Find("XP progress").GetComponent<Text>().text);
    }

    [Test]
    public void LevelsStartQuickAndGetMuchSlower()
    {
        Assert.AreEqual(325, XpNeededAt(4, 100 + 125 + 200));
        Assert.AreEqual(9125, XpNeededAt(20, 54625));
        Assert.AreEqual(60125, XpNeededAt(50, 955500));
        Assert.AreEqual(198125, XpNeededAt(90, 5785000));
    }

    private static int XpNeededAt(int level, int totalXp)
    {
        BingoRewardTracker rewards = new BingoRewardTracker(new BingoRoomRules());
        rewards.AddXp(totalXp - 1);
        Assert.AreEqual(level - 1, rewards.CurrentLevel);
        rewards.AddXp(1);
        Assert.AreEqual(level, rewards.CurrentLevel);
        return rewards.XpForCurrentLevel;
    }

    [Test]
    public void AHugeXpTotalDoesNotOverflow()
    {
        BingoRewardTracker rewards = new BingoRewardTracker(new BingoRoomRules());
        rewards.AddXp(int.MaxValue);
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
        Assert.AreEqual(9125 / 2, rewards.XpIntoCurrentLevel);
    }

    [Test]
    public void ASaveFromTheOldCurveKeepsItsLevelAndProgress()
    {
        // Old curve: level 20 started at 10,450 XP and needed 1,050; this player is halfway through it.
        DurablePrefs.SetInt("BMM.Rewards.PlayerXp", 10450 + 525);
        BingoRewardTracker rewards = new BingoRewardTracker(new BingoRoomRules());
        rewards.Load();
        Assert.AreEqual(20, rewards.CurrentLevel);
        Assert.AreEqual(9125, rewards.XpForCurrentLevel);
        Assert.AreEqual(9125 / 2, rewards.XpIntoCurrentLevel);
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
        BingoRewardTracker rewards = new BingoRewardTracker(new BingoRoomRules());
        rewards.AddXp(54625);
        Assert.AreEqual(20, rewards.CurrentLevel);
        PlayerProfileState profile = PlayerProfileState.FromPrototype(new PlayerInventoryState(), rewards);
        Assert.AreEqual("Apprentice", profile.RankTitle);
        Assert.AreEqual("Next rank: Spellbinder at Level 50", profile.NextRankHintText);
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