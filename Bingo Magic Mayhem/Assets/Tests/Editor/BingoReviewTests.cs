using NUnit.Framework;
using UnityEngine;

public sealed class BingoReviewTests
{
    [Test]
    public void ReviewLinesMatchTheBingosOnTheCard()
    {
        PlayerCardSet cards = new PlayerCardSet();
        cards.Generate(2);
        for (int step = 0; step < BingoRoomRules.BoardSize; step++)
        {
            cards.Mark(0, 1, step);    // second row
            cards.Mark(0, step, step); // diagonal
        }

        cards.RefreshBingoProgress(0);
        cards.RefreshBingoProgress(1);

        var lines = cards.GetCompletedLines(0);
        Assert.AreEqual(2, lines.Count);
        Assert.AreEqual(2, cards.GetBingoCount(0));
        CollectionAssert.Contains(lines[0], new Vector2Int(1, 4));
        CollectionAssert.Contains(lines[1], new Vector2Int(4, 4));
        Assert.IsTrue(cards.IsWinningCell(0, 1, 4));
        Assert.IsFalse(cards.IsWinningCell(0, 3, 4));
        Assert.IsEmpty(cards.GetCompletedLines(1), "the free square alone is not a bingo");
    }

    [Test]
    public void AFullCardHasEveryLineButCountsAsFiveBingos()
    {
        PlayerCardSet cards = new PlayerCardSet();
        cards.Generate(1);
        for (int index = 0; index < 25; index++)
        {
            cards.Mark(0, index / 5, index % 5);
        }

        Assert.AreEqual(BingoRoomRules.JackpotBingosPerCard, cards.RefreshBingoProgress(0));
        Assert.AreEqual(12, cards.GetCompletedLines(0).Count);
    }

    [Test]
    public void ReviewWordsFitTheResult()
    {
        Assert.AreEqual("1 BINGO", BingoPrototype.GetBingoReviewBanner(1, false));
        Assert.AreEqual("3 BINGOS", BingoPrototype.GetBingoReviewBanner(3, false));
        Assert.AreEqual("JACKPOT! 5 BINGOS", BingoPrototype.GetBingoReviewBanner(5, false));
        Assert.AreEqual("BLACKOUT!", BingoPrototype.GetBingoReviewBanner(5, true));
        Assert.AreEqual("JACKPOT BINGO!", BingoPrototype.GetBingoReviewBanner(1, false, true));
        Assert.AreEqual("JACKPOT! 3 BINGOS", BingoPrototype.GetBingoReviewBanner(3, false, true));
        Assert.AreEqual("Bingos: 1", BingoPrototype.GetCardBingoText(1, false));
        Assert.AreEqual("SPIN WON!", BingoPrototype.GetCardBingoText(1, true));
        Assert.AreEqual("SPIN WON!", BingoPrototype.GetCardBingoText(5, false));
        Assert.AreEqual("1 BINGO ON 1 CARD", BingoPrototype.GetBingoReviewTitle(1, 1, 0, false));
        Assert.AreEqual("4 BINGOS ON 2 CARDS  (+1 FROM SIGILS)", BingoPrototype.GetBingoReviewTitle(4, 2, 1, false));
        Assert.AreEqual("BLACKOUT ON 1 CARD", BingoPrototype.GetBingoReviewTitle(5, 1, 0, true));
    }
}