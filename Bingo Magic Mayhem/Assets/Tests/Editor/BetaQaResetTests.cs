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

        Assert.AreEqual(1, inventory.LastAwardedAlbumCards.Count);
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
        Assert.AreEqual("+250 Mana", inventory.GetRestoreRewardText());
        int mana = inventory.Mana;
        int cards = inventory.GetInventoryRewardCount("Regular Card");
        Assert.IsTrue(inventory.TryBrewActiveRoomAgain());

        Assert.AreEqual(mana + 250, inventory.Mana);
        Assert.AreEqual(cards, inventory.GetInventoryRewardCount("Regular Card"), "no card pack");
        Assert.IsTrue(inventory.IsRoomRestored(RealmContentCatalog.ActivePrototypeRoom));
        Assert.IsFalse(inventory.CanBrewActiveRoomAgain(), "one set makes one potion");

        PlayerInventoryState reloaded = new PlayerInventoryState();
        reloaded.Load();
        Assert.AreEqual(mana + 250, reloaded.Mana);
        Assert.IsFalse(reloaded.CanBrewActiveRoomAgain());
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
