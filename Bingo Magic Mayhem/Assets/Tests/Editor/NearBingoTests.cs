using NUnit.Framework;

public class NearBingoTests
{
    private static PlayerCardSet NewCard()
    {
        PlayerCardSet cards = new PlayerCardSet();
        cards.Generate(1);
        return cards;
    }

    private static int CountHighlights(PlayerCardSet cards, bool blackout)
    {
        int count = 0;
        for (int row = 0; row < 5; row++)
        {
            for (int column = 0; column < 5; column++)
            {
                count += cards.IsLastSquareBeforeBingo(0, row, column, blackout) ? 1 : 0;
            }
        }

        return count;
    }

    [Test]
    public void OnlyTheLastOpenSquareOfARowIsHighlighted()
    {
        PlayerCardSet cards = NewCard();
        cards.Mark(0, 0, 0);
        cards.Mark(0, 0, 1);
        cards.Mark(0, 0, 2);
        Assert.AreEqual(0, CountHighlights(cards, false), "two squares are still open");

        cards.Mark(0, 0, 3);
        Assert.IsTrue(cards.IsLastSquareBeforeBingo(0, 0, 4, false));
        Assert.AreEqual(1, CountHighlights(cards, false));

        cards.Mark(0, 0, 4);
        cards.RefreshBingoProgress(0);
        Assert.AreEqual(0, CountHighlights(cards, false), "the line is finished");
    }

    [Test]
    public void ColumnsAndDiagonalsThroughTheFreeSquareCount()
    {
        PlayerCardSet cards = NewCard();
        cards.Mark(0, 0, 2);
        cards.Mark(0, 1, 2);
        cards.Mark(0, 3, 2);
        Assert.IsTrue(cards.IsLastSquareBeforeBingo(0, 4, 2, false), "column");

        cards.Mark(0, 0, 0);
        cards.Mark(0, 1, 1);
        cards.Mark(0, 3, 3);
        Assert.IsTrue(cards.IsLastSquareBeforeBingo(0, 4, 4, false), "one diagonal");

        cards.Mark(0, 1, 3);
        cards.Mark(0, 3, 1);
        cards.Mark(0, 4, 0);
        Assert.IsTrue(cards.IsLastSquareBeforeBingo(0, 0, 4, false), "the other diagonal");
    }

    [Test]
    public void ABlackoutRoomHighlightsOnlyTheLastSquareOfTheCard()
    {
        PlayerCardSet cards = NewCard();
        for (int square = 0; square < 23; square++)
        {
            cards.Mark(0, square / 5, square % 5);
        }

        Assert.AreEqual(0, CountHighlights(cards, true), "two squares are still open");
        cards.Mark(0, 4, 3);
        Assert.IsTrue(cards.IsLastSquareBeforeBingo(0, 4, 4, true));
        Assert.AreEqual(1, CountHighlights(cards, true));
    }

    [Test]
    public void ACardWithItsJackpotHasNoHighlights()
    {
        PlayerCardSet cards = NewCard();
        for (int square = 0; square < 24; square++)
        {
            cards.Mark(0, square / 5, square % 5);
        }

        cards.RefreshBingoProgress(0);
        Assert.AreEqual(0, CountHighlights(cards, false));
    }
}