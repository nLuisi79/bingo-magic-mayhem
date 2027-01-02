using System;
using System.IO;
using BingoMagicMayhem.Infrastructure;
using NUnit.Framework;

public sealed class BetaQaResetTests
{
    private string root;
    private PlayerInventoryState inventory;

    [SetUp]
    public void SetUp()
    {
        root = Path.Combine(Path.GetTempPath(), "BingoMagicMayhemTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        DurablePrefs.ResetForTests(root);
        RealmContentCatalog.SetActivePrototypeRoom(0, 0);
        inventory = new PlayerInventoryState();
        inventory.Load();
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

    [Test]
    public void AdvancingTheDailyBonusDayContinuesTheStreak()
    {
        inventory.ClaimDailyBonus();
        Assert.IsFalse(inventory.CanClaimDailyBonus());
        int streak = inventory.DailyBonusStreak;

        inventory.DevAdvanceDailyBonusDay();
        Assert.IsTrue(inventory.CanClaimDailyBonus());
        inventory.ClaimDailyBonus();

        Assert.AreEqual(streak + 1, inventory.DailyBonusStreak);
    }

    [Test]
    public void ResettingTheStreakStartsAtDayOne()
    {
        inventory.ClaimDailyBonus();
        inventory.DevAdvanceDailyBonusDay();
        inventory.ClaimDailyBonus();

        inventory.DevResetDailyBonusStreak();

        Assert.AreEqual(0, inventory.DailyBonusStreak);
        Assert.IsTrue(inventory.CanClaimDailyBonus());
        Assert.AreEqual(1, inventory.GetDailyBonusDisplayDay());
    }

    [Test]
    public void FillingRoomIngredientsMakesThePotionRestorable()
    {
        Assert.IsFalse(inventory.CanRestoreActiveRoom());

        inventory.DevFillActiveRoomIngredients();

        Assert.IsTrue(inventory.CanRestoreActiveRoom());
    }

    [Test]
    public void RestoringAPotionHandsOverOnlyItsOwnCardPackToReveal()
    {
        inventory.AddInventoryReward("Regular Card", 2); // left over from something earlier
        inventory.DevFillActiveRoomIngredients();

        Assert.IsTrue(inventory.TryRestoreActiveRoom());

        Assert.AreEqual(6, inventory.LastAwardedAlbumCards.Count, "a 5-card pack and a gilded card");
        Assert.AreEqual("Gilded", inventory.LastAwardedAlbumCards[5].RarityLabel);
    }

    [Test]
    public void ARestoredRoomBrewsAgainForASmallerReward()
    {
        inventory.DevFillActiveRoomIngredients();
        Assert.IsFalse(inventory.CanBrewActiveRoomAgain(), "the first potion is a restore");
        Assert.IsTrue(inventory.TryRestoreActiveRoom());
        Assert.IsFalse(inventory.TryBrewActiveRoomAgain(), "the restore spent the ingredients");
        Assert.AreEqual("Potion Restored", inventory.GetRestoreStatusText());

        inventory.DevFillActiveRoomIngredients();
        Assert.AreEqual("Potion Ready", inventory.GetRestoreStatusText());
        Assert.AreEqual("+250 Mana\n+1 Card Pack (5)\n+1 Gilded Card", inventory.GetRestoreRewardText());
        int mana = inventory.Mana;
        Assert.IsTrue(inventory.TryBrewActiveRoomAgain());

        Assert.AreEqual(mana + 250, inventory.Mana);
        Assert.AreEqual(6, inventory.LastAwardedAlbumCards.Count, "a card pack and a gilded card every time");
        Assert.IsTrue(inventory.IsRoomRestored(RealmContentCatalog.ActivePrototypeRoom));
        Assert.IsFalse(inventory.CanBrewActiveRoomAgain(), "one set makes one potion");

        PlayerInventoryState reloaded = new PlayerInventoryState();
        reloaded.Load();
        Assert.AreEqual(mana + 250, reloaded.Mana);
        Assert.IsFalse(reloaded.CanBrewActiveRoomAgain());
    }

    [Test]
    public void FinishingARealmAddsACardPackAndAnAncientCardOnce()
    {
        for (int room = 0; room < 4; room++)
        {
            RealmContentCatalog.SetActivePrototypeRoom(0, room);
            inventory.RefreshActiveRoomState();
            inventory.DevFillActiveRoomIngredients();
            Assert.IsTrue(inventory.TryRestoreActiveRoom());
            Assert.AreEqual(room == 3 ? 12 : 6, inventory.LastAwardedAlbumCards.Count);
        }

        Assert.AreEqual("Ancient", inventory.LastAwardedAlbumCards[11].RarityLabel);
        inventory.DevFillActiveRoomIngredients();
        Assert.IsTrue(inventory.TryBrewActiveRoomAgain());
        Assert.AreEqual(6, inventory.LastAwardedAlbumCards.Count, "a realm is only finished once");
        RealmContentCatalog.SetActivePrototypeRoom(0, 0);
    }

    [Test]
    public void TheDailyBonusCardDayGivesAWholePack()
    {
        for (int day = 1; day <= 5; day++)
        {
            inventory.ClaimDailyBonus();
            Assert.AreEqual(day == 5 ? 5 : 0, inventory.LastAwardedAlbumCards.Count);
            inventory.DevAdvanceDailyBonusDay();
        }
    }

    // Prototype Settings "Unlock Next Realm" used to restore only the last room, which never completed the realm.
    [Test]
    public void UnlockingTheNextRealmForTestingOpensIt()
    {
        var progression = new RealmProgression(inventory, RealmContentCatalog.AllRealms);
        Assert.IsFalse(progression.IsRealmUnlocked(1));

        inventory.UnlockRealmForTesting(1);

        Assert.IsTrue(progression.IsRealmComplete(0));
        Assert.IsTrue(progression.IsRealmUnlocked(1));
        Assert.AreNotEqual(RoomProgressState.Locked, progression.GetRoomState(1, 0));
    }
}
