using System;
using System.Collections.Generic;
using System.IO;
using BingoMagicMayhem.Infrastructure;
using NUnit.Framework;

public sealed class AlbumCardHookupTests
{
    private string root;

    [SetUp]
    public void SetUp()
    {
        root = Path.Combine(Path.GetTempPath(), "BingoMagicMayhemTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        DurablePrefs.ResetForTests(root);
        RealmContentCatalog.SetActivePrototypeRoom(0, 0);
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

    private static PlayerInventoryState LoadInventory()
    {
        var inventory = new PlayerInventoryState();
        inventory.Load();
        return inventory;
    }

    // Rolled from the real reward-square list, so a renamed reward would fail here.
    private static CellReward FindReward(string name)
    {
        for (int attempt = 0; attempt < 100000; attempt++)
        {
            CellReward reward = CellReward.Roll(6, 1000, 40, 1f);
            if (reward.Name == name)
            {
                return reward;
            }
        }

        throw new InvalidOperationException($"No reward square gives {name}.");
    }

    // Every copy counts, because random draws can repeat a card.
    public static int TotalCopies(PlayerInventoryState inventory)
    {
        return GrimoireCopies(inventory) + ShadowsCopies(inventory);
    }

    private static int GrimoireCopies(PlayerInventoryState inventory)
    {
        int copies = 0;
        foreach (AlbumCardDefinition card in CardAlbumCatalog.AllCards)
        {
            copies += inventory.GetGrimoireCardCopies(card.Id);
        }

        return copies;
    }

    private static int ShadowsCopies(PlayerInventoryState inventory)
    {
        int copies = 0;
        foreach (BookOfShadowsCardDefinition card in CardAlbumCatalog.AllBookOfShadowsCards)
        {
            copies += inventory.GetBookOfShadowsCardCopies(card.Id);
        }

        return copies;
    }

    private static void PlayRound(PlayerInventoryState inventory, params CellReward[] rewards)
    {
        var round = new RewardPreview();
        round.CollectedCellRewards.AddRange(rewards);
        inventory.Redeem(round);
    }

    [Test]
    public void EveryCardWonOverManyRoundsIsInTheBooksAfterReopeningTheGame()
    {
        CellReward regular = FindReward("Regular Card");
        CellReward gilded = FindReward("Gilded Card"); // rare, but 100,000 tries always find one
        CellReward ancient = CellReward.Find("Ancient Card"); // no longer rolled; a round saved by an older version can hold one
        for (int round = 1; round <= 20; round++)
        {
            PlayerInventoryState inventory = LoadInventory();
            PlayRound(inventory, regular, gilded, ancient);
            Assert.AreEqual(3, inventory.LastAwardedAlbumCards.Count);
            PlayerInventoryState reopened = LoadInventory();
            Assert.AreEqual(round * 3, TotalCopies(reopened));
        }
    }

    [TestCase(1)]
    [TestCase(0)]
    public void RegularCardsFillBothBooksFromOnePotWhetherOrNotTheBookIsPurchased(int purchased)
    {
        DurablePrefs.SetInt("BMM.Inventory.BookOfShadowsPurchased", purchased);
        CellReward regular = FindReward("Regular Card");
        PlayerInventoryState inventory = LoadInventory();
        Assert.AreEqual(purchased == 1, inventory.BookOfShadowsPurchased);
        int grimoire = CardAlbumCatalog.CountByTier(AlbumCardTier.Regular);
        int set = CardAlbumCatalog.CountBookOfShadowsInSet(CardAlbumCatalog.BookOfShadowsSets[inventory.GetActiveBookOfShadowsSetNumber() - 1]);
        var rewards = new List<CellReward>();
        for (int index = 0; index < grimoire + set; index++)
        {
            rewards.Add(regular);
        }

        // Ten cards drawn per card in the pot: a book that gets its fair share is far inside these limits.
        for (int round = 0; round < 10; round++)
        {
            PlayRound(inventory, rewards.ToArray());
        }

        int draws = (grimoire + set) * 10;
        Assert.AreEqual(draws, TotalCopies(inventory));
        Assert.AreEqual(set * 10, ShadowsCopies(inventory), draws * 0.05f, "every card in the pot has the same chance");
    }

    [Test]
    public void DrawsAreTrulyRandomSoDuplicatesTurnUpBeforeTheBooksAreFull()
    {
        CellReward regular = FindReward("Regular Card");
        PlayerInventoryState inventory = LoadInventory();
        for (int draw = 0; draw < 200; draw++)
        {
            PlayRound(inventory, regular);
        }

        int owned = inventory.GetOwnedGrimoireCardCount() + inventory.GetOwnedBookOfShadowsCardCount();
        Assert.AreEqual(200, TotalCopies(inventory));
        Assert.Less(owned, 190, "about 50 of 200 draws repeat a card");
    }
}
