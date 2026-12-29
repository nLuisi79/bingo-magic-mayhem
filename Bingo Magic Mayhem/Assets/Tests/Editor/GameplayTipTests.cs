using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using BingoMagicMayhem.Infrastructure;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// Regression: a first-time player could not collect round rewards. The card screen's layout group squashed the
// "Daub to win" tip to zero height, so "Got it" was off screen and the tip's text swallowed taps on Collect.
public sealed class GameplayTipTests
{
    private const string TipName = "FirstTimeTipModal";

    private string root;
    private GameObject host;
    private BingoPrototype prototype;

    [SetUp]
    public void SetUp()
    {
        root = Path.Combine(Path.GetTempPath(), "BingoMagicMayhemTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        DurablePrefs.ResetForTests(root);

        host = new GameObject("GameplayTipTest", typeof(RectTransform), typeof(Canvas));
        prototype = host.AddComponent<BingoPrototype>();
        Call("Awake");
        FieldInfo cards = typeof(BingoPrototype).GetField("playerCards", BindingFlags.Instance | BindingFlags.NonPublic);
        ((PlayerCardSet)cards.GetValue(prototype)).Generate(6);
        Call("BuildUi");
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
    public void TheTipKeepsItsSizeOnTheCardScreen()
    {
        Call("ShowFirstTimeTipIfAny");
        Transform stage = host.transform.Find("Stage");
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)stage);

        RectTransform tip = (RectTransform)stage.Find(TipName);
        Assert.IsNotNull(tip, "a new player sees the tip");
        Assert.AreEqual(250f, tip.rect.height, 0.01f);
        Assert.AreEqual(-250f, tip.anchoredPosition.y, 0.01f);
    }

    [Test]
    public void ATipLeftOpenIsClearedWhenTheRoundEnds()
    {
        Call("ShowFirstTimeTipIfAny");
        Transform tip = host.transform.Find("Stage").Find(TipName);
        Assert.IsNotNull(tip);

        LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
        Call("CloseFirstTimeTipForRoundEnd");

        Assert.IsFalse(tip.gameObject.activeSelf, "it must stop taking taps at once");
        Assert.IsNull(FirstTimeTips.NextFor(PrototypeScreen.Gameplay), "it does not come back next round");
    }

    [Test]
    public void NoTipOpensOverTheRoundRewards()
    {
        typeof(BingoPrototype).GetField("rewardPreviewShown", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(prototype, true);
        Call("ShowFirstTimeTipIfAny");
        Assert.IsNull(host.transform.Find("Stage").Find(TipName));
    }

    [Test]
    public void NoNumberIsCalledUntilTheTipIsDismissed()
    {
        BingoMagicMayhem.Rounds.BingoRoundFlowController round = Field<BingoMagicMayhem.Rounds.BingoRoundFlowController>("roundFlow");
        round.BeginRound();

        Call("TickAutoCaller"); // same frame the screen opens, before the tip is up
        Assert.AreEqual(0, round.CalledCount);

        Call("ShowFirstTimeTipIfAny");
        typeof(BingoPrototype).GetField("tipCheckPending", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(prototype, false);
        Call("TickAutoCaller");
        Assert.AreEqual(0, round.CalledCount);
        Assert.AreEqual("Paused", Field<Text>("timerText").text);

        UnityEngine.Object.DestroyImmediate(host.transform.Find("Stage").Find(TipName).gameObject);
        MethodInfo paused = typeof(BingoPrototype).GetMethod("AreCallsPausedForTip", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsFalse((bool)paused.Invoke(prototype, null), "calls start once the tip is gone");
    }

    private T Field<T>(string name)
    {
        return (T)typeof(BingoPrototype).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(prototype);
    }

    private void Call(string method)
    {
        typeof(BingoPrototype).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(prototype, null);
    }
}
