using System;
using System.IO;
using BingoMagicMayhem.Infrastructure;
using NUnit.Framework;

// Mana rewards and bets rise together as potions are restored (product owner, 2027-01-02).
public sealed class PotionGrowthTests
{
    private string root;
    private PlayerInventoryState inventory;

    [SetUp]
    public void SetUp()
    {
        root = Path.Combine(Path.GetTempPath(), "BingoMagicMayhemTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        DurablePrefs.ResetForTests(root);
        EconomyTuning.OverrideForTests(null);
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

    private static PlayerInventoryState NewInventory()
    {
        PlayerInventoryState state = new PlayerInventoryState();
        state.Load();
        return state;
    }

    private void RestoreRealm(RealmDefinition realm)
    {
        foreach (RoomDefinition room in realm.Rooms)
        {
            inventory.SetRoomStateForTesting(room, RoomProgressState.Complete);
        }
    }

    [Test]
    public void EveryPotionRaisesEveryManaReward()
    {
        int bonus = inventory.GetDailyBonusRewardForDay(1).Mana;
        int spin = inventory.GetDailySpinPrototypeRewards()[0].Mana;
        int capacity = inventory.ManaCauldronCapacity;
        int refill = inventory.GetManaCauldronHourlyRefillAmount();
        foreach (RealmDefinition realm in RealmContentCatalog.AllRealms)
        {
            foreach (RoomDefinition room in realm.Rooms)
            {
                inventory.SetRoomStateForTesting(room, RoomProgressState.Complete);
                int newBonus = inventory.GetDailyBonusRewardForDay(1).Mana;
                int newSpin = inventory.GetDailySpinPrototypeRewards()[0].Mana;
                int newRefill = inventory.GetManaCauldronHourlyRefillAmount();
                Assert.Greater(newBonus, bonus, room.Name);
                Assert.GreaterOrEqual(newSpin, spin, room.Name); // steps of 5
                Assert.Greater(inventory.ManaCauldronCapacity, capacity, room.Name);
                Assert.Greater(newRefill, refill, room.Name);
                bonus = newBonus;
                spin = newSpin;
                capacity = inventory.ManaCauldronCapacity;
                refill = newRefill;
            }
        }

        Assert.AreEqual(5800, bonus);
        Assert.AreEqual(4520, capacity);
        Assert.AreEqual(485, spin);
    }

    [Test]
    public void RewardsKeepPaceWithWhatRoomsCostToPlay()
    {
        float firstBonus = 0f;
        foreach (RealmDefinition realm in RealmContentCatalog.AllRealms)
        {
            RoomProgressionProfile room = realm.Rooms[0].Progression;
            float bonusGames = (float)inventory.GetDailyBonusRewardForDay(1).Mana / room.MinManaBet;
            firstBonus = firstBonus == 0f ? bonusGames : firstBonus;
            Assert.That(bonusGames / firstBonus, Is.InRange(0.6f, 2f), $"{realm.Name} daily bonus");
            Assert.AreEqual(40, room.RestoreManaReward / room.MinManaBet, $"{realm.Name} restore reward");
            RestoreRealm(realm);
        }
    }

    [Test]
    public void AFullCauldronStartsFillingAgainWhenAPotionMakesItBigger()
    {
        DurablePrefs.SetInt("BMM.Inventory.ManaCauldronAmount", 120);
        DurablePrefs.SetString("BMM.Inventory.ManaCauldronNextFillAtTicks", "0");
        inventory = NewInventory();
        Assert.AreEqual("Full - ready to collect", inventory.GetManaCauldronCountdownText());
        inventory.SetRoomStateForTesting(RealmContentCatalog.AllRealms[0].Rooms[0], RoomProgressState.Complete);
        Assert.AreEqual(140, inventory.ManaCauldronCapacity);
        Assert.Greater(inventory.ManaCauldronNextFillAtTicks, 0L);
        Assert.AreEqual(140, NewInventory().ManaCauldronCapacity, "still bigger after a restart");
    }
}