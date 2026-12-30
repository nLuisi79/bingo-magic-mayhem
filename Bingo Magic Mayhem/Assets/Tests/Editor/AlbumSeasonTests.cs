using System;
using System.IO;
using BingoMagicMayhem.Infrastructure;
using NUnit.Framework;

public sealed class AlbumSeasonTests
{
    private static readonly DateTime Start = new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc);
    private string root;

    [SetUp]
    public void SetUp()
    {
        root = Path.Combine(Path.GetTempPath(), "BingoMagicMayhemTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        DurablePrefs.ResetForTests(root);
        RealmContentCatalog.SetActivePrototypeRoom(0, 0);
        SetDay(0);
    }

    [TearDown]
    public void TearDown()
    {
        PlayerInventoryState.AlbumClock = () => DateTime.UtcNow;
        DurablePrefs.ResetForTests(Path.Combine(Path.GetTempPath(), "BingoMagicMayhemTests", Guid.NewGuid().ToString("N")));
        if (Directory.Exists(root))
        {
            Directory.Delete(root, true);
        }
    }

    private static void SetDay(double daysSinceStart)
    {
        PlayerInventoryState.AlbumClock = () => Start.AddDays(daysSinceStart);
    }

    private static PlayerInventoryState LoadInventory()
    {
        var inventory = new PlayerInventoryState();
        inventory.Load();
        return inventory;
    }

    [TestCase(0, 1, 90, 1, 30)]
    [TestCase(89.5, 90, 1, 3, 1)]
    [TestCase(90, 1, 90, 1, 30)]
    [TestCase(182.5, 3, 88, 1, 28)]
    [TestCase(215, 36, 55, 2, 25)]
    public void TheTimerRestartsEveryNinetyDays(double day, int seasonDay, int daysLeft, int shadowSet, int setDaysLeft)
    {
        SetDay(day);
        PlayerInventoryState inventory = LoadInventory();
        Assert.AreEqual(seasonDay, inventory.GetAlbumSeasonDay());
        Assert.AreEqual(daysLeft, inventory.GetAlbumSeasonDaysRemaining());
        Assert.AreEqual(shadowSet, inventory.GetActiveBookOfShadowsSetNumber());
        Assert.AreEqual(setDaysLeft, inventory.GetBookOfShadowsSetDaysRemaining());
    }

    [Test]
    public void ANewSeasonEmptiesTheBooksOnceAndTurnsExtrasIntoWilds()
    {
        PlayerInventoryState inventory = LoadInventory();
        string cardId = CardAlbumCatalog.GrimoireOneEntries[0].Cards[0].Id;
        inventory.AddSpecificGrimoireCardForPrototype(cardId);
        inventory.AddSpecificGrimoireCardForPrototype(cardId);
        inventory.AddSpecificGrimoireCardForPrototype(cardId);
        inventory.AwardBookOfShadowsCardForPrototype(2);

        SetDay(89.9);
        Assert.IsFalse(inventory.StartNewAlbumSeasonIfDue());
        SetDay(90);
        inventory.TickPowerUps(0f);

        Assert.AreEqual(0, inventory.GetOwnedGrimoireCardCount());
        Assert.AreEqual(0, inventory.GetOwnedBookOfShadowsCardCount());
        Assert.AreEqual(2, inventory.JokerWildCards);
        Assert.IsFalse(inventory.IsGrimoireCardUnseen(cardId));
        StringAssert.Contains("new season", inventory.AlbumSeasonNotice);

        inventory.AddSpecificGrimoireCardForPrototype(cardId);
        PlayerInventoryState reloaded = LoadInventory();
        Assert.AreEqual(1, reloaded.GetOwnedGrimoireCardCount(), "the season only resets once");
        Assert.AreEqual(2, reloaded.JokerWildCards);
        StringAssert.Contains("new season", reloaded.AlbumSeasonNotice, "kept until the player opens the books");
    }

    [Test]
    public void AnUnclaimedPotionRewardIsPaidAndCanBeEarnedAgain()
    {
        PlayerInventoryState inventory = LoadInventory();
        GrimoireEntryDefinition entry = CardAlbumCatalog.GrimoireOneEntries[0];
        foreach (AlbumCardDefinition card in entry.Cards)
        {
            inventory.AddSpecificGrimoireCardForPrototype(card.Id);
        }

        int mana = inventory.Mana;
        SetDay(90);
        Assert.IsTrue(inventory.StartNewAlbumSeasonIfDue());
        Assert.Greater(inventory.Mana, mana);
        Assert.IsFalse(inventory.IsGrimoireEntryRewardClaimed(entry));
    }

    [Test]
    public void ASaveFromBeforeSeasonsRestartedStartsTheCurrentSeason()
    {
        LoadInventory().AddSpecificGrimoireCardForPrototype(CardAlbumCatalog.GrimoireOneEntries[0].Cards[0].Id);
        DurablePrefs.DeleteKey("BMM.Inventory.AlbumSeasonIndex");
        SetDay(182.5);
        PlayerInventoryState inventory = LoadInventory();
        Assert.AreEqual(0, inventory.GetOwnedGrimoireCardCount());
        Assert.AreEqual(3, inventory.GetAlbumSeasonDay());
    }

    [Test]
    public void ANewPlayerSeesNoSeasonNotice()
    {
        SetDay(182.5);
        Assert.AreEqual("", LoadInventory().AlbumSeasonNotice);
    }

    [Test]
    public void SettingTheClockBackKeepsTheCards()
    {
        SetDay(182.5);
        PlayerInventoryState inventory = LoadInventory();
        inventory.AddSpecificGrimoireCardForPrototype(CardAlbumCatalog.GrimoireOneEntries[0].Cards[0].Id);
        SetDay(10);
        Assert.AreEqual(1, LoadInventory().GetOwnedGrimoireCardCount());
        SetDay(183);
        Assert.AreEqual(1, LoadInventory().GetOwnedGrimoireCardCount());
    }
}
