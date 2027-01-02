using System;
using System.IO;
using BingoMagicMayhem.Infrastructure;
using NUnit.Framework;

// Every level gained pays one prize, once, and a level that starts a new rank also pays the rank gift.
public sealed class LevelPrizeTests
{
    private string root;
    private int level;
    private PlayerInventoryState inventory;

    [SetUp]
    public void SetUp()
    {
        root = Path.Combine(Path.GetTempPath(), "BingoMagicMayhemTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        DurablePrefs.ResetForTests(root);
        EconomyTuning.OverrideForTests(null);
        level = 9;
        inventory = NewInventory();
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

    private PlayerInventoryState NewInventory()
    {
        PlayerInventoryState state = new PlayerInventoryState { LevelSource = () => level };
        state.Load();
        return state;
    }

    [Test]
    public void LevelsReachedBeforePrizesExistedAreNotPaidBack()
    {
        Assert.AreEqual(0, inventory.GetWaitingLevelPrize());
        Assert.IsFalse(inventory.TryClaimWaitingPrize());
    }

    [Test]
    public void ALevelUpPaysManaCrystalsAndAPowerUpOnce()
    {
        level = 10;
        int mana = inventory.Mana;
        int crystals = inventory.Crystals;
        int powerUps = inventory.GetPowerUpInventoryCount();
        int cards = inventory.GetOwnedGrimoireCardCount();
        Assert.IsTrue(inventory.TryClaimWaitingPrize());
        Assert.AreEqual(mana + 200, inventory.Mana);
        Assert.AreEqual(crystals + 5, inventory.Crystals);
        Assert.AreEqual(powerUps + 1, inventory.GetPowerUpInventoryCount());
        Assert.AreEqual(cards, inventory.GetOwnedGrimoireCardCount(), "no card pack");
        Assert.IsFalse(inventory.TryClaimWaitingPrize());
    }

    [Test]
    public void APrizeStillWaitsAfterTheGameIsClosed()
    {
        level = 10;
        Assert.AreEqual(10, NewInventory().GetWaitingLevelPrize());
    }

    [Test]
    public void ARankUpPaysTheRankGiftTooAndOnlyOnce()
    {
        level = 20;
        inventory.SetLevelPrizePaid(19);
        LevelPrize prize = inventory.GetWaitingPrize();
        Assert.IsTrue(prize.IsRankUp);
        Assert.AreEqual(1300, prize.Mana, "300 for the level and 1,000 for Apprentice");
        Assert.AreEqual(55, prize.Crystals);
        Assert.AreEqual(3, prize.PowerUps);
        int mana = inventory.Mana;
        Assert.IsTrue(inventory.TryClaimWaitingPrize());
        Assert.AreEqual(mana + 1300, inventory.Mana);
        Assert.IsFalse(inventory.CanClaimRankGift(1), "not available again in the profile");
    }

    [Test]
    public void ARankGiftAlreadyCollectedIsNotPaidTwice()
    {
        level = 20;
        inventory.SetLevelPrizePaid(19);
        Assert.IsTrue(inventory.TryClaimRankGift(1));
        Assert.AreEqual(300, inventory.GetWaitingPrize().Mana);
    }

    [Test]
    public void AFreshStartPaysFromLevelTwoAgain()
    {
        level = 1;
        inventory.ResetToDefaults();
        Assert.AreEqual(0, inventory.GetWaitingLevelPrize());
        level = 2;
        Assert.AreEqual(2, inventory.GetWaitingLevelPrize());
    }
}
