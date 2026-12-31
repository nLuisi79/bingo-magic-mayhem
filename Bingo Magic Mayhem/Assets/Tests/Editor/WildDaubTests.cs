using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BingoMagicMayhem.Infrastructure;
using BingoMagicMayhem.Rounds;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

// The timed wild pick and its paid all-boards upgrade. Rules: Docs/OPEN_DECISIONS.md, Wild Daubs.
public sealed class WildDaubTests
{
    private string root;
    private GameObject host;
    private BingoPrototype prototype;
    private PlayerCardSet cards;
    private PlayerInventoryState inventory;
    private BingoRoundFlowController round;

    [SetUp]
    public void SetUp()
    {
        root = Path.Combine(Path.GetTempPath(), "BingoMagicMayhemTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        DurablePrefs.ResetForTests(root);

        host = new GameObject("WildDaubTest", typeof(RectTransform), typeof(Canvas));
        prototype = host.AddComponent<BingoPrototype>();
        Call("Awake");
        cards = Field<PlayerCardSet>("playerCards");
        inventory = Field<PlayerInventoryState>("inventory");
        round = Field<BingoRoundFlowController>("roundFlow");

        // Known first columns: B-1 is on cards 1 and 2 only, B-2 on card 3 only, B-3 on card 4 only.
        cards.Generate(4);
        for (int card = 0; card < 4; card++)
        {
            for (int row = 0; row < 5; row++)
            {
                cards.Numbers[card][row, 0] = 11 + row;
            }
        }

        cards.Numbers[0][0, 0] = 1;
        cards.Numbers[1][3, 0] = 1;
        cards.Numbers[2][0, 0] = 2;
        cards.Numbers[3][0, 0] = 3;

        round.BeginRound();
        Call("BuildUi");
        Set("tipCheckPending", false);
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
    public void ARegularWildDaubsOneBoardForFree()
    {
        int crystals = inventory.Crystals;
        Call("BeginWildPick");
        Assert.IsTrue(Field<GameObject>("wildPickBar").activeSelf);

        Call("DaubVisibleCardCell", 0, 0, 0);

        Assert.IsTrue(cards.IsMarked(0, 0, 0));
        Assert.IsFalse(cards.IsMarked(1, 3, 0));
        Assert.AreEqual(crystals, inventory.Crystals);
        Assert.IsFalse(Field<bool>("wildPickActive"));
        Assert.IsFalse(Field<GameObject>("wildPickBar").activeSelf);
    }

    [Test]
    public void TheUpgradeDaubsEveryBoardWithThatNumberAndChargesOnce()
    {
        int crystals = inventory.Crystals;
        Call("BeginWildPick");
        Call("ToggleWildAllBoards");
        Assert.AreEqual(crystals, inventory.Crystals, "turning it on costs nothing yet");

        Call("DaubVisibleCardCell", 0, 0, 0);

        Assert.IsTrue(cards.IsMarked(0, 0, 0));
        Assert.IsTrue(cards.IsMarked(1, 3, 0));
        Assert.AreEqual(crystals - EconomyTuning.Current.PowerUps.WildDaubAllBoardsCrystalCost, inventory.Crystals);
    }

    [Test]
    public void TheUpgradeIsFreeWhenTheNumberIsOnOneBoard()
    {
        int crystals = inventory.Crystals;
        Call("BeginWildPick");
        Call("ToggleWildAllBoards");
        Call("DaubVisibleCardCell", 2, 0, 0);

        Assert.IsTrue(cards.IsMarked(2, 0, 0));
        Assert.AreEqual(crystals, inventory.Crystals);
    }

    [Test]
    public void TheUpgradeNeedsEnoughCrystals()
    {
        Assert.IsTrue(inventory.TrySpendCrystals(inventory.Crystals));
        Call("BeginWildPick");
        Call("ToggleWildAllBoards");
        Assert.IsFalse(Field<bool>("wildPickAllBoards"));
    }

    [Test]
    public void ACalledNumberIsANormalDaubAndKeepsTheWild()
    {
        Assert.IsTrue(round.RegisterAuthoritativeCall(1, 0f));
        Call("BeginWildPick");
        Call("DaubVisibleCardCell", 0, 0, 0);

        Assert.IsTrue(cards.IsMarked(0, 0, 0));
        Assert.IsTrue(Field<bool>("wildPickActive"));
    }

    [Test]
    public void RunningOutOfTimeDaubsOneUncalledNumberWithoutCharging()
    {
        Assert.IsTrue(round.RegisterAuthoritativeCall(1, 0f));
        int crystals = inventory.Crystals;
        int marked = CountMarked();
        Call("BeginWildPick");
        Call("ToggleWildAllBoards");
        Call("TickWildPick", 1f);
        Assert.AreEqual(marked, CountMarked(), "there is still time");

        Call("TickWildPick", 60f);

        Assert.AreEqual(marked + 1, CountMarked());
        Assert.IsFalse(cards.IsMarked(0, 0, 0), "a called number is left for the player");
        Assert.IsFalse(cards.IsMarked(1, 3, 0));
        Assert.AreEqual(crystals, inventory.Crystals);
        Assert.IsFalse(Field<bool>("wildPickActive"));
    }

    [Test]
    public void AChosenSquareStillTriggersItsSigil()
    {
        Field<Dictionary<string, string>>("placedPowerUpSigils")["0:0:0"] = "Fortune Sigil";
        Call("BeginWildPick");
        Call("DaubVisibleCardCell", 0, 0, 0);

        Assert.IsTrue(Field<bool>("fortuneDoublePrizeActive"));
        Assert.AreEqual(0, Field<Dictionary<string, string>>("placedPowerUpSigils").Count);
    }

    [Test]
    public void OnlyNumbersThePlayerMayChooseGlow()
    {
        Assert.IsTrue(round.RegisterAuthoritativeCall(1, 0f));
        Call("BeginWildPick");
        Dictionary<string, Button> cells = Field<Dictionary<string, Button>>("visibleCardCells");
        Assert.IsNull(cells["0:0:0"].transform.Find("WildPickHighlight"), "called");
        Assert.IsNull(cells["0:2:2"].transform.Find("WildPickHighlight"), "free space");
        Assert.IsTrue(cells["2:0:0"].transform.Find("WildPickHighlight").gameObject.activeSelf);

        Call("EndWildPick");
        Assert.IsFalse(cells["2:0:0"].transform.Find("WildPickHighlight").gameObject.activeSelf);
    }

    [Test]
    public void TheWildSigilDropsAndIsUsedByTappingAnyOpenSquare()
    {
        Dictionary<string, string> dropped = Field<Dictionary<string, string>>("placedPowerUpSigils");
        Call("ApplyPowerUpEffect", "Wild Sigil");
        Assert.AreEqual(4, dropped.Count, "one on each card");
        Assert.IsFalse(Field<bool>("wildPickActive"), "no timed pick");

        // The drops land on random squares. Clear their badges here: the game removes them with Destroy, which edit mode
        // does not allow, so a drop on a square tapped below used to fail this test now and then.
        foreach (Transform badge in host.GetComponentsInChildren<Transform>(true))
        {
            if (badge != null && badge.name.StartsWith("PowerUpDrop_"))
            {
                UnityEngine.Object.DestroyImmediate(badge.gameObject);
            }
        }

        dropped.Clear();
        dropped["0:0:0"] = "Wild Sigil";
        dropped["1:3:0"] = "Wild Sigil";
        Assert.IsTrue(round.RegisterAuthoritativeCall(1, 0f));
        Call("DaubVisibleCardCell", 0, 0, 0);
        Call("DaubVisibleCardCell", 1, 3, 0);

        Call("DaubVisibleCardCell", 2, 0, 0);
        Call("DaubVisibleCardCell", 3, 0, 0);
        Assert.IsTrue(cards.IsMarked(2, 0, 0));
        Assert.IsTrue(cards.IsMarked(3, 0, 0), "triggering a second wild must not waste the first");

        Call("DaubVisibleCardCell", 3, 1, 0);
        Assert.IsFalse(cards.IsMarked(3, 1, 0), "both wilds are spent");
    }

    [Test]
    public void ThePickIsUsedBeforeAWaitingWildSigil()
    {
        Set("wildSigilTapsReady", 1);
        Call("BeginWildPick");
        Call("DaubVisibleCardCell", 2, 0, 0);
        Assert.IsFalse(Field<bool>("wildPickActive"));
        Assert.AreEqual(1, Field<int>("wildSigilTapsReady"));
    }

    [Test]
    public void TheWildSigilIsStandardAndTheWildDaubIsNot()
    {
        List<string> standard = inventory.GetEligibleGameplayPowerUps(4, 10, 1);
        CollectionAssert.Contains(standard, "Wild Sigil");
        CollectionAssert.DoesNotContain(standard, PlayerInventoryState.TelekineticSigilName);

        foreach (var powerUp in PlayerInventoryState.GameplayPowerUps)
        {
            Assert.IsFalse(powerUp.Name == PlayerInventoryState.TelekineticSigilName && powerUp.CanDropFromPandora);
        }
    }

    private int CountMarked()
    {
        int total = 0;
        for (int card = 0; card < cards.Count; card++)
        {
            total += cards.CountMarkedPlayable(card);
        }

        return total;
    }

    private T Field<T>(string name)
    {
        return (T)typeof(BingoPrototype).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(prototype);
    }

    private void Set(string name, object value)
    {
        typeof(BingoPrototype).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(prototype, value);
    }

    private void Call(string method, params object[] arguments)
    {
        typeof(BingoPrototype).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(prototype, arguments);
    }
}
