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
        rewards.AddXp(130); // level 2 starts at 100 and needs 200

        typeof(BingoPrototype).GetMethod("CreateWorldMapHud", Hidden).Invoke(prototype, new object[] { host.transform });

        Assert.AreEqual("2", host.transform.Find("Level number").GetComponent<Text>().text);
        Assert.AreEqual("30 / 200", host.transform.Find("XP progress").GetComponent<Text>().text);
    }

    [Test]
    public void EachLevelNeedsAHundredMoreXpThanTheLast()
    {
        BingoRewardTracker rewards = new BingoRewardTracker(new BingoRoomRules());
        rewards.AddXp(100 + 200 + 300);
        Assert.AreEqual(4, rewards.CurrentLevel);
        Assert.AreEqual(400, rewards.XpForCurrentLevel);
    }

    [Test]
    public void ASaveFromTheOldCurveKeepsItsLevelAndProgress()
    {
        // Old curve: level 20 started at 10,450 XP and needed 1,050; this player is halfway through it.
        DurablePrefs.SetInt("BMM.Rewards.PlayerXp", 10450 + 525);
        BingoRewardTracker rewards = new BingoRewardTracker(new BingoRoomRules());
        rewards.Load();
        Assert.AreEqual(20, rewards.CurrentLevel);
        Assert.AreEqual(2000, rewards.XpForCurrentLevel);
        Assert.AreEqual(1000, rewards.XpIntoCurrentLevel);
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
        rewards.AddXp(19000 + 1363);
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