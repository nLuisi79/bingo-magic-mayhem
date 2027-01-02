using System;
using System.IO;
using BingoMagicMayhem.Infrastructure;
using NUnit.Framework;

// What each rank gives: a bonus on approved reward sources, daily mana and a one-time gift.
public sealed class RankPerksTests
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
        level = 1;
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
    public void TheBonusRaisesDailyBonusSpinAndAlbumRewards()
    {
        int novice = inventory.GetDailyBonusRewardForDay(1).Mana;
        level = 1000;
        Assert.AreEqual(novice * 3 / 2 + 500, inventory.GetDailyBonusRewardForDay(1).Mana, "+50% and 500 daily mana");
        Assert.AreEqual(20, inventory.GetDailyBonusRewardForDay(2).Crystals, "crystals are not boosted here");
        Assert.AreEqual(38, inventory.GetDailySpinPrototypeRewards()[0].Mana, "25 mana + 50%, rounded up");
        AlbumRewardDefinition album = inventory.WithRankBonus(new AlbumRewardDefinition(400, 25, 50, 6));
        Assert.AreEqual(600, album.Mana);
        Assert.AreEqual(38, album.Crystals);
        Assert.AreEqual(50, album.PowerUps);
        Assert.AreEqual(6, album.ClairvoyanceHours);
    }

    [Test]
    public void ANoviceGetsTheOriginalAmounts()
    {
        Assert.AreEqual(300, inventory.GetDailyBonusRewardForDay(1).Mana);
        Assert.AreEqual(25, inventory.GetDailySpinPrototypeRewards()[0].Mana);
        Assert.AreEqual(-1, inventory.GetWaitingRankGift());
    }

    [Test]
    public void EachRankGiftIsCollectedOnceAndNeverEarly()
    {
        level = 50; // Spellbinder: the Apprentice and Spellbinder gifts are both waiting
        int mana = inventory.Mana;
        int crystals = inventory.Crystals;
        Assert.AreEqual(1, inventory.GetWaitingRankGift());
        Assert.IsTrue(inventory.TryClaimRankGift(2));
        Assert.IsTrue(inventory.TryClaimRankGift(1));
        Assert.IsFalse(inventory.TryClaimRankGift(1));
        Assert.IsFalse(inventory.TryClaimRankGift(3), "Mage is not reached yet");
        Assert.AreEqual(mana + 3000, inventory.Mana);
        Assert.AreEqual(crystals + 125, inventory.Crystals);

        PlayerInventoryState reloaded = NewInventory();
        Assert.AreEqual(-1, reloaded.GetWaitingRankGift(), "still collected after a restart");
        Assert.AreEqual(mana + 3000, reloaded.Mana);
    }

    [Test]
    public void PerksNeverShrinkAsRanksRise()
    {
        EconomyTuning.PlayerRankEntry[] ranks = EconomyTuning.Current.PlayerRanks;
        for (int index = 1; index < ranks.Length; index++)
        {
            Assert.Greater(ranks[index].DailyMana, ranks[index - 1].DailyMana, ranks[index].Title);
            Assert.Greater(ranks[index].FriendManaPerDay, ranks[index - 1].FriendManaPerDay, ranks[index].Title);
            Assert.GreaterOrEqual(ranks[index].CardGiftsPerDay, ranks[index - 1].CardGiftsPerDay, ranks[index].Title);
            Assert.Greater(ranks[index].GiftMana, ranks[index - 1].GiftMana, ranks[index].Title);
        }
    }

    [Test]
    public void AFreshStartMakesTheGiftsAvailableAgain()
    {
        level = 20;
        Assert.IsTrue(inventory.TryClaimRankGift(1));
        inventory.ResetToDefaults();
        Assert.IsTrue(inventory.CanClaimRankGift(1));
    }
}
