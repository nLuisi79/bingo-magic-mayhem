using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BingoMagicMayhem.Infrastructure;
using BingoMagicMayhem.Rounds;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

// The timed picks: Telekinetic Sigil (one board) and Astral Projection Sigil (every board). Rules: Docs/OPEN_DECISIONS.md, Wild Daubs.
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
        Call("BeginWildPick", false);
        Assert.IsTrue(Field<GameObject>("wildPickBar").activeSelf);

        Call("DaubVisibleCardCell", 0, 0, 0);

        Assert.IsTrue(cards.IsMarked(0, 0, 0));
        Assert.IsFalse(cards.IsMarked(1, 3, 0));
        Assert.AreEqual(crystals, inventory.Crystals);
        Assert.IsFalse(Field<bool>("wildPickActive"));
        Assert.IsFalse(Field<GameObject>("wildPickBar").activeSelf);
    }

    [Test]
    public void AstralProjectionDaubsEveryBoardWithThatNumber()
    {
        int crystals = inventory.Crystals;
        Call("ApplyPowerUpEffect", PlayerInventoryState.AstralProjectionSigilName);
        Call("DaubVisibleCardCell", 0, 0, 0);

        Assert.IsTrue(cards.IsMarked(0, 0, 0));
        Assert.IsTrue(cards.IsMarked(1, 3, 0));
        Assert.AreEqual(crystals, inventory.Crystals);
        Assert.IsFalse(Field<bool>("wildPickActive"));
    }

    [Test]
    public void AstralProjectionNeverComesFromPlayOrCrystals()
    {
        string astral = PlayerInventoryState.AstralProjectionSigilName;
        foreach (var powerUp in PlayerInventoryState.GameplayPowerUps)
        {
            Assert.AreNotEqual(astral, powerUp.Name, "this list feeds the bank, Pandora and bundles");
        }

        Assert.IsNull(CellReward.Find(astral), "not a prize square");

        int crystals = inventory.Crystals;
        Set("selectedCardCount", 4);
        Set("bankPowerUpName", astral);
        Set("bankPowerUpCharge", 4);
        Call("UsePowerUpBank");
        Assert.AreEqual(crystals, inventory.Crystals, "no stock, so nothing is bought");
        Assert.IsFalse(Field<bool>("wildPickActive"));
        Assert.AreNotEqual(astral, Field<string>("bankPowerUpName"));
    }

    [Test]
    public void AnOwnedAstralProjectionTakesATurnInTheBankWithTwoOrMoreCards()
    {
        string astral = PlayerInventoryState.AstralProjectionSigilName;
        Set("selectedCardCount", 4);
        Call("RefillBankPowerUpBag");
        CollectionAssert.DoesNotContain(Field<List<string>>("bankPowerUpBag"), astral, "none owned");

        inventory.AddInventoryReward(astral, 1);
        Call("RefillBankPowerUpBag");
        CollectionAssert.Contains(Field<List<string>>("bankPowerUpBag"), astral);

        Set("selectedCardCount", 1);
        Call("RefillBankPowerUpBag");
        CollectionAssert.DoesNotContain(Field<List<string>>("bankPowerUpBag"), astral);
    }

    [Test]
    public void ACalledNumberIsANormalDaubAndKeepsTheWild()
    {
        Assert.IsTrue(round.RegisterAuthoritativeCall(1, 0f));
        Call("BeginWildPick", false);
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
        Call("BeginWildPick", false);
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
        Call("BeginWildPick", false);
        Call("DaubVisibleCardCell", 0, 0, 0);

        Assert.IsTrue(Field<bool>("fortuneDoublePrizeActive"));
        Assert.AreEqual(0, Field<Dictionary<string, string>>("placedPowerUpSigils").Count);
    }

    [Test]
    public void OnlyNumbersThePlayerMayChooseGlow()
    {
        Assert.IsTrue(round.RegisterAuthoritativeCall(1, 0f));
        Call("BeginWildPick", false);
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

    [TestCase("Arcane Spark")]
    [TestCase("Presto Sigil")]
    public void SparkAndPrestoDropOnOneCardOnly(string sigil)
    {
        Call("ApplyPowerUpEffect", sigil);
        Dictionary<string, string> dropped = Field<Dictionary<string, string>>("placedPowerUpSigils");
        Assert.AreEqual(1, dropped.Count);
        CollectionAssert.Contains(dropped.Values, sigil);
    }

    [Test]
    public void TheMissedListOnlyHoldsNumbersThatAreStillOpen()
    {
        Set("allCalledVisible", true);
        Text list = Field<Text>("calledHistoryText");
        Assert.IsTrue(round.RegisterAuthoritativeCall(1, 0f));
        Call("RefreshCalledBallDisplays");
        StringAssert.DoesNotContain("MISSED", list.text, "the ball was only just called");

        Assert.IsTrue(round.RegisterAuthoritativeCall(75, 0f));
        Call("RefreshCalledBallDisplays");
        StringAssert.Contains("B-1 Card 1,2", list.text);

        Call("DaubVisibleCardCell", 0, 0, 0);
        StringAssert.Contains("B-1 Card 2", list.text);
        Call("DaubVisibleCardCell", 1, 3, 0);
        StringAssert.DoesNotContain("MISSED", list.text);
    }

    [Test]
    public void TheSettingsPageAddsEveryPowerUpIncludingTelekineticAndAstral()
    {
        var method = typeof(BingoPrototype).GetMethod("GetPowerUpsForTesting", BindingFlags.NonPublic | BindingFlags.Static);
        var names = (List<string>)method.Invoke(null, null);
        Assert.AreEqual(PlayerInventoryState.GameplayPowerUps.Length + 1, names.Count);
        CollectionAssert.Contains(names, PlayerInventoryState.TelekineticSigilName);
        CollectionAssert.Contains(names, PlayerInventoryState.AstralProjectionSigilName);

        foreach (string name in names)
        {
            int before = inventory.GetInventoryRewardCount(name);
            inventory.AddInventoryReward(name, 5);
            Assert.AreEqual(before + 5, inventory.GetInventoryRewardCount(name), name);

            Call("QueuePowerUpForTesting", name);
            Call("SelectNextBankPowerUp", "Next");
            Assert.AreEqual(name, Field<string>("bankPowerUpName"));
        }
    }

    [Test]
    public void OnlyABingoThePlayerLandsCanWinAJackpotSpin()
    {
        inventory.SetJackpotDryStreak(JackpotBingo.DryStreakFull); // the next bingo is a sure win
        Call("HoldRoundPrizesSoFar");
        Assert.IsFalse(Field<bool>("jackpotBingoWon"), "no bingo, no jackpot");

        cards.Mark(0, 0, 1);
        cards.Mark(0, 0, 2);
        cards.Mark(0, 0, 3);
        cards.Mark(0, 0, 4);
        Assert.IsTrue(round.RegisterAuthoritativeCall(1, 0f));
        Call("DaubVisibleCardCell", 0, 0, 0);
        Assert.IsTrue(Field<bool>("jackpotBingoWon"));
        Assert.AreEqual(cards.GetTotalBingos(), Field<int>("jackpotBingosRolled"), "each bingo is rolled once");
        Assert.AreEqual(0, Field<int>("jackpotBingoCardIndex"), "the screen names the card that won");
        StringAssert.Contains("JACKPOT SPIN: CARD 1", (string)Call("GetBingoBannerText"));
    }

    [Test]
    public void AJackpotWonByAPrestoBingoNamesNoCard()
    {
        inventory.SetJackpotDryStreak(JackpotBingo.DryStreakFull);
        Set("placedSigilBonusBingos", 1);
        Call("HoldRoundPrizesSoFar");
        Assert.IsTrue(Field<bool>("jackpotBingoWon"));
        Assert.AreEqual(-1, Field<int>("jackpotBingoCardIndex"));
        StringAssert.Contains("JACKPOT SPIN: PRESTO", (string)Call("GetBingoBannerText"));
    }

    // Whole rounds through the real game code: every called number daubed and every power-up used as soon as it is ready.
    [Test]
    public void RealFourCardRoundsSometimesMissAndUsuallyLandABingo()
    {
        const int rounds = 60;
        int without = 0, bingos = 0, spins = 0, calls = 0, used = 0;
        UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true; // the game removes badges with Destroy, which edit mode complains about
        inventory.SetAutoDropPowerUps(false);
        foreach (var powerUp in PlayerInventoryState.GameplayPowerUps)
        {
            inventory.AddInventoryReward(powerUp.Name, 2000);
        }

        for (int play = 0; play < rounds; play++)
        {
            foreach (Transform child in host.GetComponentsInChildren<Transform>(true))
            {
                if (child != null && child.name == "Stage")
                {
                    UnityEngine.Object.DestroyImmediate(child.gameObject); // the last round's screen
                }
            }

            inventory.DevGrantMana(1000);
            Set("manaBetPerCard", 25);
            Call("BeginRoundFromLobby", 4);
            Set("tipCheckPending", false);
            var coordinator = Field<BingoRoundEndCoordinator>("roundEndCoordinator");
            for (int ball = 0; ball < 75 && !coordinator.CountdownActive; ball++)
            {
                Call("CallNumber");
                for (bool more = true; more;)
                {
                    more = false;
                    for (int cell = 0; cell < 100; cell++)
                    {
                        int card = cell / 25, row = cell / 5 % 5, column = cell % 5;
                        if (!cards.IsMarked(card, row, column) && round.TryGetCalledAtTime(cards.GetNumber(card, row, column), out _))
                        {
                            Call("DaubVisibleCardCell", card, row, column);
                            more |= cards.IsMarked(card, row, column);
                        }

                        for (int tap = 0; tap < 4 && (Field<int>("wildSigilTapsReady") > 0 || Field<bool>("wildPickActive")); tap++)
                        {
                            Vector3Int best = BestOpenSquare();
                            Call("DaubVisibleCardCell", best.x, best.y, best.z);
                        }

                        if ((bool)Call("IsPowerUpBankReady") && !coordinator.CountdownActive)
                        {
                            Call("UsePowerUpBank");
                            used++;
                        }
                    }
                }
            }

            int landed = (int)Call("GetTotalBingos");
            without += landed == 0 ? 1 : 0;
            bingos += landed;
            calls += round.History.Count;
            inventory.CollectUnclaimedRound();
            spins += Field<bool>("jackpotBingoWon") ? 1 : 0;
        }

        string result = $"no bingo {100f * without / rounds:0}%, bingos {(float)bingos / rounds:0.00}, calls {(float)calls / rounds:0.0}, power-ups {(float)used / rounds:0.0}, one jackpot bingo in {(float)rounds / Mathf.Max(1, spins):0.0} plays";
        TestContext.WriteLine(result);
        Assert.Less((float)without / rounds, 0.2f, result);
        // 300 rounds average 3.9 bingos and a jackpot bingo every 5.7 plays; the limits leave room for luck over 60.
        Assert.That((float)bingos / rounds, Is.InRange(1.8f, 5.2f), result);
        Assert.That(spins, Is.InRange(1, 24), result);
    }

    // The open square that is furthest along a line.
    private Vector3Int BestOpenSquare()
    {
        Vector3Int best = default;
        int bestScore = -1;
        for (int cell = 0; cell < 100; cell++)
        {
            int card = cell / 25, row = cell / 5 % 5, column = cell % 5;
            if (cards.IsMarked(card, row, column))
            {
                continue;
            }

            int inRow = 0, inColumn = 0, down = 0, up = 0;
            for (int index = 0; index < 5; index++)
            {
                inRow += cards.IsMarked(card, row, index) ? 1 : 0;
                inColumn += cards.IsMarked(card, index, column) ? 1 : 0;
                down += row == column && cards.IsMarked(card, index, index) ? 1 : 0;
                up += row + column == 4 && cards.IsMarked(card, index, 4 - index) ? 1 : 0;
            }

            int score = Mathf.Max(Mathf.Max(inRow, inColumn), Mathf.Max(down, up));
            if (score > bestScore)
            {
                bestScore = score;
                best = new Vector3Int(card, row, column);
            }
        }

        return best;
    }

    [Test]
    public void ThePickIsUsedBeforeAWaitingWildSigil()
    {
        Set("wildSigilTapsReady", 1);
        Call("BeginWildPick", false);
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

    private object Call(string method, params object[] arguments)
    {
        return typeof(BingoPrototype).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(prototype, arguments);
    }
}
