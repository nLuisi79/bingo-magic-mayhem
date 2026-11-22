using NUnit.Framework;

public sealed class RoomBetTests
{
    // Realm 2 standard room: 50-300 mana per card, steps of 25.
    private static RoomProgressionProfile Realm2 => RoomProgressionProfile.Create(2, 1, 0);

    [Test]
    public void StepStaysInsideTheRoomRange()
    {
        RoomProgressionProfile room = Realm2;

        Assert.AreEqual(room.MinManaBet, RoomBet.Step(room.MinManaBet, -room.BetStep, room));
        Assert.AreEqual(room.MaxManaBet, RoomBet.Step(room.MaxManaBet, room.BetStep, room));
        Assert.AreEqual(room.MinManaBet + room.BetStep, RoomBet.Step(room.MinManaBet, room.BetStep, room));
    }

    [Test]
    public void EntryCostIsCardsTimesBet()
    {
        Assert.AreEqual(4 * 75, RoomBet.EntryCost(4, 75));
        Assert.AreEqual(0, RoomBet.EntryCost(-1, 75));
    }

    // Cards and mana stay independent: the card count never changes the multiplier.
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(4)]
    [TestCase(6)]
    public void MultiplierDependsOnlyOnManaPerCard(int cardCount)
    {
        RoomProgressionProfile room = Realm2;
        int max = room.MaxManaBet;

        Assert.AreEqual(1, RoomBet.PotionMultiplier(room.MinManaBet, room));
        Assert.AreEqual(2, RoomBet.PotionMultiplier(max / 2 + room.BetStep, room));
        Assert.AreEqual(3, RoomBet.PotionMultiplier(max - room.BetStep, room));
        Assert.AreEqual(4, RoomBet.PotionMultiplier(max, room));
        Assert.AreEqual(cardCount * max, RoomBet.EntryCost(cardCount, max));
    }

    [Test]
    public void ExactlyHalfTheMaxBetIsStillOneX()
    {
        RoomProgressionProfile room = Realm2;

        Assert.AreEqual(1, RoomBet.PotionMultiplier(room.MaxManaBet / 2, room), "x2 starts past half the max bet, not at it");
    }

    [Test]
    public void SummaryShowsBetAndRange()
    {
        RoomProgressionProfile room = Realm2;

        Assert.AreEqual($"75 Mana / Card\nRange {room.MinManaBet}-{room.MaxManaBet}", RoomBet.Summary(75, room));
    }
}
