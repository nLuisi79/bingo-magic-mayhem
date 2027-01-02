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
    public void RoundsNeverHoldAnAncientCardAndRarelyAGildedOne()
    {
        const int rounds = 4000;
        RoomProgressionProfile room = RealmContentCatalog.AllRealms[9].Rooms[2].Progression;
        var cards = new PlayerCardSet();
        cards.Generate(6);
        int roundsWithGilded = 0;
        for (int round = 0; round < rounds; round++)
        {
            var tracker = new CellRewardTracker();
            tracker.GenerateForCards(cards, 6, room.MaxManaBet, room);
            int gilded = 0;
            for (int cell = 0; cell < 6 * 25; cell++)
            {
                if (tracker.TryGetReward($"{cell / 25}:{cell / 5 % 5}:{cell % 5}", out CellReward reward))
                {
                    Assert.AreNotEqual("Ancient Card", reward.Name);
                    gilded += reward.Name == "Gilded Card" ? 1 : 0;
                }
            }

            Assert.LessOrEqual(gilded, 1, "one round");
            roundsWithGilded += gilded;
        }

        Assert.Greater(roundsWithGilded, 0);
        Assert.Less(roundsWithGilded, rounds * 3 / 10, "the best odds in the game, before the square has to be daubed");
    }

    [TestCase(4, 0.07f, 0.28f)]
    [TestCase(6, 0.005f, 0.14f)]
    public void SomeRoundsEndWithoutABingo(int cardCount, float least, float most)
    {
        const int rounds = 1500;
        int calls = new BingoRoomRules().GetMaxBallCalls(cardCount, 25);
        int without = 0;
        for (int round = 0; round < rounds; round++)
        {
            var cards = new PlayerCardSet();
            cards.Generate(cardCount);
            var called = new bool[76];
            for (int call = 0; call < calls;)
            {
                int number = UnityEngine.Random.Range(1, 76);
                if (!called[number])
                {
                    called[number] = true;
                    call++;
                }
            }

            for (int cell = 0; cell < cardCount * 25; cell++)
            {
                if (cell % 25 != 12 && called[cards.GetNumber(cell / 25, cell / 5 % 5, cell % 5)])
                {
                    cards.Mark(cell / 25, cell / 5 % 5, cell % 5);
                }
            }

            for (int card = 0; card < cardCount; card++)
            {
                cards.RefreshBingoProgress(card);
            }

            without += cards.GetTotalBingos() == 0 ? 1 : 0;
        }

        Assert.That((float)without / rounds, Is.InRange(least, most));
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