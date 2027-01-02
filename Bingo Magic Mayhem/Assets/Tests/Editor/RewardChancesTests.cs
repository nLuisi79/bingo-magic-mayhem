using NUnit.Framework;

// Bets and card counts must raise the chance of every win, and rooms must take weeks rather than minutes.
public sealed class RewardChancesTests
{
    private static readonly int[] CardCounts = { 1, 2, 4, 6 };

    [Test]
    public void OneCardAtTheLowestBetKeepsTheRoomsBaseChances()
    {
        RoomProgressionProfile room = RoomProgressionProfile.Create(1, 1, 0);
        Assert.AreEqual(room.CellRewardChance, RewardChances.GetRewardSquareChance(1, room.MinManaBet, room), 0.0001f);
        Assert.AreEqual(1f, RewardChances.GetRareFindMultiplier(1, room.MinManaBet, room), 0.0001f);
    }

    [Test]
    public void EveryExtraCardAndHigherBetImprovesPrizeChances()
    {
        foreach (RealmDefinition realm in RealmContentCatalog.AllRealms)
        {
            foreach (RoomDefinition definition in realm.Rooms)
            {
                RoomProgressionProfile room = definition.Progression;
                float lastSquare = 0f;
                float lastRare = 0f;
                foreach (int cards in CardCounts)
                {
                    float square = RewardChances.GetRewardSquareChance(cards, room.MinManaBet, room);
                    float rare = RewardChances.GetRareFindMultiplier(cards, room.MinManaBet, room);
                    Assert.Greater(square, lastSquare, $"{definition.Name}, {cards} cards");
                    Assert.Greater(rare, lastRare, $"{definition.Name}, {cards} cards");
                    Assert.Greater(RewardChances.GetRewardSquareChance(cards, room.MaxManaBet, room), square, $"{definition.Name}, {cards} cards, max bet");
                    Assert.Greater(RewardChances.GetRareFindMultiplier(cards, room.MaxManaBet, room), rare, $"{definition.Name}, {cards} cards, max bet");
                    Assert.Less(RewardChances.GetRewardSquareChance(cards, room.MaxManaBet, room), 1f);
                    lastSquare = square;
                    lastRare = rare;
                }
            }
        }
    }

    [Test]
    public void HigherBetsRaiseScarceIngredientChancesByThePotionMultiplier()
    {
        RoomDefinition room = RealmContentCatalog.AllRealms[1].Rooms[0];
        foreach (IngredientRequirement ingredient in room.Ingredients)
        {
            if (!RewardChances.IsScarce(ingredient))
            {
                continue;
            }

            float low = RewardChances.GetScarceIngredientChance(ingredient, room.Progression, 4, 1);
            Assert.Greater(low, 0f, ingredient.Name);
            Assert.AreEqual(low * 4f, RewardChances.GetScarceIngredientChance(ingredient, room.Progression, 4, 4), 0.0001f, ingredient.Name);
            float last = 0f;
            foreach (int cards in CardCounts)
            {
                float chance = RewardChances.GetScarceIngredientChance(ingredient, room.Progression, cards, 1);
                Assert.Greater(chance, last, $"{ingredient.Name}, each Bingo with {cards} cards");
                last = chance;
            }
        }
    }

    [Test]
    public void RoomEntryShowsExtraCardsAreWorthMoreThanTheirCost()
    {
        foreach (int cards in new[] { 2, 4, 6 })
        {
            Assert.Greater(RewardChances.GetRoundIngredientMultiplier(cards, 1), cards);
        }

        Assert.AreEqual(1f, RewardChances.GetRoundIngredientMultiplier(1, 1), 0.0001f);
    }

    [Test]
    public void LaterRoomsTakeLongerUpToTheCap()
    {
        for (int room = 2; room <= 40; room++)
        {
            Assert.GreaterOrEqual(RewardChances.GetTargetGames(room), RewardChances.GetTargetGames(room - 1), $"room {room}");
        }

        Assert.AreEqual(10, RewardChances.GetTargetGames(1));
        Assert.AreEqual(100, RewardChances.GetTargetGames(5));
        Assert.AreEqual(2500, RewardChances.GetTargetGames(40));
    }

    [Test]
    public void CommonIngredientsKeepDroppingInEveryRoomAtTheBestChances()
    {
        foreach (RealmDefinition realm in RealmContentCatalog.AllRealms)
        {
            foreach (RoomDefinition room in realm.Rooms)
            {
                Assert.IsNull(RewardChances.PickScarceIngredient(room.Ingredients, room.Progression, 6, 4, 0.61f), room.Name);
                Assert.IsNotNull(RewardChances.PickScarceIngredient(room.Ingredients, room.Progression, 6, 4, 0f), room.Name);
            }
        }
    }

    [Test]
    public void EveryRoomHasACommonIngredientAndAScarceOne()
    {
        foreach (RealmDefinition realm in RealmContentCatalog.AllRealms)
        {
            foreach (RoomDefinition room in realm.Rooms)
            {
                int scarce = 0;
                foreach (IngredientRequirement ingredient in room.Ingredients)
                {
                    scarce += RewardChances.IsScarce(ingredient) ? 1 : 0;
                }

                Assert.Greater(scarce, 0, $"{room.Name} would finish in minutes.");
                Assert.Less(scarce, room.Ingredients.Count, $"{room.Name} needs a common ingredient for every other Bingo.");
            }
        }
    }
}