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
        rewards.AddXp(130); // level 2 starts at 100 and needs 150

        typeof(BingoPrototype).GetMethod("CreateWorldMapHud", Hidden).Invoke(prototype, new object[] { host.transform });

        Assert.AreEqual("2", host.transform.Find("Level number").GetComponent<Text>().text);
        Assert.AreEqual("30 / 150", host.transform.Find("XP progress").GetComponent<Text>().text);
    }
}