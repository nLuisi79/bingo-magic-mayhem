using System;
using System.IO;
using BingoMagicMayhem.Infrastructure;
using NUnit.Framework;

public sealed class BlackoutReserveTests
{
    private string root;

    [SetUp]
    public void SetUp()
    {
        root = Path.Combine(Path.GetTempPath(), "BingoMagicMayhemTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        DurablePrefs.ResetForTests(root);
        RealmContentCatalog.SetActivePrototypeRoom(0, 3);
    }

    [TearDown]
    public void TearDown()
    {
        RealmContentCatalog.SetActivePrototypeRoom(0, 0);
        DurablePrefs.ResetForTests(Path.Combine(Path.GetTempPath(), "BingoMagicMayhemTests", Guid.NewGuid().ToString("N")));
        Directory.Delete(root, true);
    }

    [TestCase(0, 6, 0, 0, 0)]
    [TestCase(0, 1, 1, 2, 0)]
    [TestCase(0, 2, 2, 4, 0)]
    [TestCase(0, 4, 3, 9, 0)]
    [TestCase(0, 6, 3, 15, 0)]
    [TestCase(98, 1, 1, 0, 1)]   // filled
    [TestCase(95, 6, 3, 10, 1)]  // what is left over carries on
    [TestCase(0, 4, 4, 12, 1)]   // Power of Four
    [TestCase(0, 6, 5, 25, 1)]
    [TestCase(0, 6, 6, 30, 2)]   // Total Eclipse
    [TestCase(80, 6, 6, 10, 3)]  // and the reserve fills
    public void BlackoutsFillTheReserve(int start, int cards, int blackouts, int expectedPercent, int expectedSpins)
    {
        BlackoutReserve reserve = BlackoutReserve.Resolve(start, cards, blackouts);
        Assert.AreEqual(expectedPercent, reserve.EndPercent);
        Assert.AreEqual(expectedSpins, reserve.Spins);
    }

    [Test]
    public void TheReserveIsSavedForItsOwnRoomWhenRewardsAreCollected()
    {
        PlayerInventoryState inventory = new PlayerInventoryState();
        inventory.Load();
        Assert.AreEqual(0, inventory.GetBlackoutReservePercent(), "the player arrives drained");

        int spins = inventory.PendingJackpotSpins;
        inventory.Redeem(BuildRound(2, 1, inventory.GetBlackoutReservePercent()));
        Assert.AreEqual(2, inventory.GetBlackoutReservePercent());
        Assert.AreEqual(spins, inventory.PendingJackpotSpins, "one blackout is not a spin by itself");

        inventory.Redeem(BuildRound(4, 4, inventory.GetBlackoutReservePercent()));
        PlayerInventoryState reloaded = new PlayerInventoryState();
        reloaded.Load();
        Assert.AreEqual(14, reloaded.GetBlackoutReservePercent());
        Assert.AreEqual(spins + 1, reloaded.PendingJackpotSpins);

        RealmContentCatalog.SetActivePrototypeRoom(1, 3);
        Assert.AreEqual(0, reloaded.GetBlackoutReservePercent(), "each realm's 4th room has its own");
        RealmContentCatalog.SetActivePrototypeRoom(0, 3);
        reloaded.ResetRoomProgressKeepingInventory();
        Assert.AreEqual(0, reloaded.GetBlackoutReservePercent());
    }

    [Test]
    public void FiveBingosOnACardStillEarnASpinInARegularRoom()
    {
        RealmContentCatalog.SetActivePrototypeRoom(0, 0);
        RewardPreview preview = BuildRound(2, 2, 50);
        Assert.IsNull(preview.BlackoutReserve);
        Assert.AreEqual(2, preview.JackpotSpinsEarned);
    }

    [Test]
    public void BlackoutRoomsNeverCallEveryBall()
    {
        Assert.AreEqual(72, new BingoRoomRules().GetBlackoutMaxBallCalls());
    }

    private static RewardPreview BuildRound(int cardCount, int fullCards, int reservePercent)
    {
        PlayerCardSet cards = new PlayerCardSet();
        cards.Generate(cardCount);
        for (int card = 0; card < fullCards; card++)
        {
            for (int index = 0; index < 25; index++)
            {
                cards.Mark(card, index / 5, index % 5);
            }

            cards.RefreshBlackoutProgress(card);
        }

        return RewardPreview.Build(cards, new BingoRewardTracker(new BingoRoomRules()), new CellRewardTracker(), cardCount, 25, "test", blackoutReservePercent: reservePercent);
    }
}