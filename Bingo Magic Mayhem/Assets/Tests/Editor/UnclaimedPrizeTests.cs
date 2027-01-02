using System;
using System.IO;
using BingoMagicMayhem.Infrastructure;
using NUnit.Framework;

// A prize that was won must survive the app closing before Collect, and must never be paid twice.
public sealed class UnclaimedPrizeTests
{
    private string root;

    [SetUp]
    public void SetUp()
    {
        root = Path.Combine(Path.GetTempPath(), "BingoMagicMayhemTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        DurablePrefs.ResetForTests(root);
        RealmContentCatalog.SetActivePrototypeRoom(0, 0);
    }

    [TearDown]
    public void TearDown()
    {
        RealmContentCatalog.SetActivePrototypeRoom(0, 0);
        DurablePrefs.ResetForTests(Path.Combine(Path.GetTempPath(), "BingoMagicMayhemTests", Guid.NewGuid().ToString("N")));
        if (Directory.Exists(root))
        {
            Directory.Delete(root, true);
        }
    }

    // Reads the save file again, as the next launch would.
    private PlayerInventoryState Reopen()
    {
        DurablePrefs.ResetForTests(root);
        var inventory = new PlayerInventoryState();
        inventory.Load();
        return inventory;
    }

    private static int CardCount(PlayerInventoryState inventory)
    {
        return AlbumCardHookupTests.TotalCopies(inventory);
    }

    private static int IngredientCount(PlayerInventoryState inventory, RoomDefinition room)
    {
        int total = 0;
        foreach (IngredientRequirement requirement in room.Ingredients)
        {
            total += DurablePrefs.GetInt("BMM.Inventory.Ingredient." + requirement.Name, 0);
        }

        return total;
    }

    private static RewardPreview BuildRound()
    {
        var cards = new PlayerCardSet();
        cards.Generate(1);
        cards.BingoCounts[0] = 5;
        RewardPreview round = RewardPreview.Build(cards, new BingoRewardTracker(new BingoRoomRules()), new CellRewardTracker(), 1, 50, "test");
        round.CollectedCellRewards.Add(CellReward.Find("Regular Card"));
        round.CollectedCellRewards.Add(CellReward.Find("Gilded Card"));
        round.CollectedCellRewards.Add(CellReward.Find("Clairvoyance 15m"));
        round.CollectedCellRewards.Add(CellReward.Find("Crystals"));
        return round;
    }

    [TestCase(0, 0)]
    [TestCase(1, 2)] // the next launch starts in the first room, not the one that was played
    public void ARoundLeftBeforeCollectIsPaidOnceByTheNextLaunch(int realm, int roomIndex)
    {
        RealmContentCatalog.SetActivePrototypeRoom(realm, roomIndex);
        RoomDefinition room = RealmContentCatalog.ActivePrototypeRoom;
        PlayerInventoryState before = Reopen();
        before.Save();
        int mana = before.Mana, crystals = before.Crystals, minutes = before.ClairvoyanceMinutes, spins = before.PendingJackpotSpins;
        RewardPreview round = BuildRound();
        int dropped = 0;
        foreach (IngredientDrop drop in round.IngredientDrops)
        {
            dropped += drop.Quantity;
        }

        Assert.Greater(dropped, 0);
        before.HoldRound(round);
        RealmContentCatalog.SetActivePrototypeRoom(0, 0);

        for (int launch = 0; launch < 2; launch++)
        {
            PlayerInventoryState after = Reopen();
            Assert.AreEqual(mana + 250, after.Mana);
            Assert.AreEqual(crystals + 3, after.Crystals);
            Assert.AreEqual(minutes + 15, after.ClairvoyanceMinutes);
            Assert.AreEqual(spins + 1, after.PendingJackpotSpins);
            Assert.AreEqual(2, CardCount(after));
            Assert.AreEqual(dropped, IngredientCount(after, room));
            Assert.AreEqual(launch == 0, after.RecoveredPrizesText.Length > 0);
        }
    }

    [Test]
    public void ACollectedRoundIsNotPaidAgain()
    {
        PlayerInventoryState inventory = Reopen();
        RewardPreview round = BuildRound();
        inventory.HoldRound(round);
        inventory.Redeem(round);
        int mana = inventory.Mana;

        PlayerInventoryState after = Reopen();
        Assert.AreEqual(mana, after.Mana);
        Assert.AreEqual(2, CardCount(after));
        Assert.AreEqual("", after.RecoveredPrizesText);
    }

    [Test]
    public void AWonJackpotBingoSurvivesClosingAndSaysWhereItCameFrom()
    {
        PlayerInventoryState inventory = Reopen();
        inventory.SetJackpotDryStreak(600);
        int spins = inventory.PendingJackpotSpins;
        inventory.HoldRound(BuildBingos(2, true, 600));

        PlayerInventoryState after = Reopen();
        Assert.AreEqual(spins + 1, after.PendingJackpotSpins);
        Assert.AreEqual(0, after.GetJackpotDryStreak(), "a win starts the count again");
        StringAssert.Contains("You landed 2 bingos before the game closed", after.RecoveredPrizesText);
        StringAssert.Contains("+1 Jackpot Spin, won by your bingos", after.RecoveredPrizesText);
    }

    [Test]
    public void ALeftRoundWithoutABingoNeverHoldsASpin()
    {
        PlayerInventoryState inventory = Reopen();
        int spins = inventory.PendingJackpotSpins;
        inventory.HoldRound(BuildBingos(0, false, JackpotBingo.DryStreakFull));

        PlayerInventoryState after = Reopen();
        Assert.AreEqual(spins, after.PendingJackpotSpins);
        Assert.AreEqual(JackpotBingo.DryStreakFull, after.GetJackpotDryStreak(), "the sure win still waits for a real bingo");
        StringAssert.DoesNotContain("landed", after.RecoveredPrizesText);
    }

    private static RewardPreview BuildBingos(int bingos, bool jackpotBingo, int dryStreak)
    {
        var cards = new PlayerCardSet();
        cards.Generate(1);
        cards.BingoCounts[0] = bingos;
        return RewardPreview.Build(cards, new BingoRewardTracker(new BingoRoomRules()), new CellRewardTracker(), 1, 50, "test", jackpotBingo: jackpotBingo, jackpotDryStreak: dryStreak);
    }

    [Test]
    public void WheelPrizesAreSavedWithTheSpinTheyUsed()
    {
        PlayerInventoryState inventory = Reopen();
        inventory.AddPrototypeJackpotSpin();
        inventory.AddPrototypeJackpotSpin();
        int mana = inventory.Mana, spins = inventory.PendingJackpotSpins;
        Assert.IsTrue(inventory.TryConsumeJackpotSpin(400));
        Assert.IsTrue(inventory.TryConsumeJackpotSpin(600, true));

        PlayerInventoryState after = Reopen();
        Assert.AreEqual(mana + 1000, after.Mana);
        Assert.AreEqual(spins - 2, after.PendingJackpotSpins);
        Assert.AreEqual(mana + 1000, Reopen().Mana, "paid once");

        after = Reopen();
        after.AddPrototypeJackpotSpin();
        Assert.IsTrue(after.TryConsumeJackpotSpin(400));
        after.GrantJackpotMana(400);
        Assert.AreEqual(mana + 1400, Reopen().Mana, "a collected prize is not paid again");
    }

    [Test]
    public void AFreshStartDropsUnclaimedPrizes()
    {
        PlayerInventoryState inventory = Reopen();
        inventory.HoldRound(BuildRound());
        inventory.ResetToDefaults();
        int mana = inventory.Mana;
        Assert.AreEqual(mana, Reopen().Mana);
    }
}