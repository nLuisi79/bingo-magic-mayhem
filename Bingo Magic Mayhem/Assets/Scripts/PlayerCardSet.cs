using System.Collections.Generic;
using UnityEngine;

public sealed class PlayerCardSet
{
    public readonly List<int[,]> Numbers = new List<int[,]>();
    public readonly List<bool[,]> Marks = new List<bool[,]>();
    public readonly List<int> BingoCounts = new List<int>();
    public readonly List<int> PotionMultipliers = new List<int>();
    public readonly List<HashSet<string>> WinningCells = new List<HashSet<string>>();

    public int Count => Numbers.Count;

    // potionMultiplier comes from the mana bet (IngredientMultiplier.ForBet); every card in a round shares it.
    public void Generate(int count, int potionMultiplier = 1)
    {
        Numbers.Clear();
        Marks.Clear();
        BingoCounts.Clear();
        PotionMultipliers.Clear();
        WinningCells.Clear();

        for (int index = 0; index < count; index++)
        {
            int[,] generatedNumbers = new int[BingoRoomRules.BoardSize, BingoRoomRules.BoardSize];
            bool[,] generatedMarks = new bool[BingoRoomRules.BoardSize, BingoRoomRules.BoardSize];
            FillCard(generatedNumbers, generatedMarks);
            Numbers.Add(generatedNumbers);
            Marks.Add(generatedMarks);
            BingoCounts.Add(0);
            PotionMultipliers.Add(Mathf.Max(1, potionMultiplier));
            WinningCells.Add(new HashSet<string>());
        }
    }

    public bool HasAnyCards => Numbers.Count > 0 && Marks.Count > 0;

    public int GetNumber(int cardIndex, int row, int column)
    {
        return Numbers[cardIndex][row, column];
    }

    public bool IsMarked(int cardIndex, int row, int column)
    {
        return Marks[cardIndex][row, column];
    }

    public void Mark(int cardIndex, int row, int column)
    {
        Marks[cardIndex][row, column] = true;
    }

    public int GetBingoCount(int cardIndex)
    {
        return BingoCounts.Count > cardIndex ? BingoCounts[cardIndex] : 0;
    }

    public int GetPotionMultiplier(int cardIndex)
    {
        return PotionMultipliers.Count > cardIndex ? PotionMultipliers[cardIndex] : 1;
    }

    public bool IsWinningCell(int cardIndex, int row, int column)
    {
        return cardIndex >= 0
            && cardIndex < WinningCells.Count
            && WinningCells[cardIndex].Contains(GetCellKey(row, column));
    }

    public bool HasNumberOnAnyCard(int calledNumber)
    {
        foreach (int[,] card in Numbers)
        {
            for (int row = 0; row < BingoRoomRules.BoardSize; row++)
            {
                for (int column = 0; column < BingoRoomRules.BoardSize; column++)
                {
                    if (card[row, column] == calledNumber)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    public int RefreshBingoProgress(int cardIndex)
    {
        if (cardIndex < 0 || cardIndex >= Marks.Count)
        {
            return 0;
        }

        HashSet<string> winningCells = new HashSet<string>();
        int completedLines = CountCompletedLines(Marks[cardIndex], winningCells);
        BingoCounts[cardIndex] = Mathf.Min(completedLines, BingoRoomRules.JackpotBingosPerCard);
        WinningCells[cardIndex] = winningCells;
        return BingoCounts[cardIndex];
    }

    public int RefreshBlackoutProgress(int cardIndex)
    {
        if (cardIndex < 0 || cardIndex >= Marks.Count)
        {
            return 0;
        }

        HashSet<string> winningCells = new HashSet<string>();
        bool complete = CountMarkedPlayable(cardIndex) >= BingoRoomRules.BlackoutPlayableSquares;
        if (complete)
        {
            for (int row = 0; row < BingoRoomRules.BoardSize; row++)
            {
                for (int column = 0; column < BingoRoomRules.BoardSize; column++)
                {
                    winningCells.Add(GetCellKey(row, column));
                }
            }
        }

        BingoCounts[cardIndex] = complete ? BingoRoomRules.JackpotBingosPerCard : 0;
        WinningCells[cardIndex] = winningCells;
        return BingoCounts[cardIndex];
    }

    public int CountMarkedPlayable(int cardIndex)
    {
        if (cardIndex < 0 || cardIndex >= Marks.Count)
        {
            return 0;
        }

        int markedCount = 0;
        for (int row = 0; row < BingoRoomRules.BoardSize; row++)
        {
            for (int column = 0; column < BingoRoomRules.BoardSize; column++)
            {
                if (row == 2 && column == 2)
                {
                    continue;
                }

                if (Marks[cardIndex][row, column])
                {
                    markedCount++;
                }
            }
        }

        return markedCount;
    }

    public int GetTotalBingos()
    {
        int total = 0;
        for (int index = 0; index < BingoCounts.Count; index++)
        {
            total += BingoCounts[index];
        }

        return total;
    }

    public bool AllCardsReachedJackpot()
    {
        if (BingoCounts.Count == 0)
        {
            return false;
        }

        for (int index = 0; index < BingoCounts.Count; index++)
        {
            if (BingoCounts[index] < BingoRoomRules.JackpotBingosPerCard)
            {
                return false;
            }
        }

        return true;
    }

    public static string GetCellKey(int row, int column)
    {
        return $"{row}:{column}";
    }

    private static void FillCard(int[,] targetNumbers, bool[,] targetMarks)
    {
        int[] minByColumn = { 1, 16, 31, 46, 61 };

        for (int column = 0; column < BingoRoomRules.BoardSize; column++)
        {
            List<int> available = new List<int>();
            for (int value = minByColumn[column]; value < minByColumn[column] + 15; value++)
            {
                available.Add(value);
            }

            for (int row = 0; row < BingoRoomRules.BoardSize; row++)
            {
                int index = Random.Range(0, available.Count);
                targetNumbers[row, column] = available[index];
                available.RemoveAt(index);
                targetMarks[row, column] = false;
            }
        }

        targetMarks[2, 2] = true;
    }

    // True when daubing this square would finish a line, or the whole card in a Blackout room. Whether its number has been
    // called makes no difference, so it never gives away a call. A card that already has its jackpot has nothing left to win.
    public bool IsLastSquareBeforeBingo(int cardIndex, int row, int column, bool blackout)
    {
        if (cardIndex < 0 || cardIndex >= Marks.Count || IsMarked(cardIndex, row, column)
            || GetBingoCount(cardIndex) >= BingoRoomRules.JackpotBingosPerCard)
        {
            return false;
        }

        if (blackout)
        {
            return CountMarkedPlayable(cardIndex) == BingoRoomRules.BlackoutPlayableSquares - 1;
        }

        const int size = BingoRoomRules.BoardSize;
        bool[,] marks = Marks[cardIndex];
        int rowMarks = 0;
        int columnMarks = 0;
        int downMarks = 0;
        int upMarks = 0;
        for (int step = 0; step < size; step++)
        {
            rowMarks += marks[row, step] ? 1 : 0;
            columnMarks += marks[step, column] ? 1 : 0;
            downMarks += marks[step, step] ? 1 : 0;
            upMarks += marks[step, size - 1 - step] ? 1 : 0;
        }

        return rowMarks == size - 1
            || columnMarks == size - 1
            || (row == column && downMarks == size - 1)
            || (row + column == size - 1 && upMarks == size - 1);
    }

    // Each finished line on the card (x = row, y = column): rows, then columns, then the two diagonals.
    public List<List<Vector2Int>> GetCompletedLines(int cardIndex)
    {
        return cardIndex >= 0 && cardIndex < Marks.Count ? FindCompletedLines(Marks[cardIndex]) : new List<List<Vector2Int>>();
    }

    private static int CountCompletedLines(bool[,] marks, HashSet<string> winningCells)
    {
        List<List<Vector2Int>> lines = FindCompletedLines(marks);
        foreach (List<Vector2Int> line in lines)
        {
            foreach (Vector2Int cell in line)
            {
                winningCells.Add(GetCellKey(cell.x, cell.y));
            }
        }

        return lines.Count;
    }

    private static List<List<Vector2Int>> FindCompletedLines(bool[,] marks)
    {
        const int size = BingoRoomRules.BoardSize;
        List<List<Vector2Int>> lines = new List<List<Vector2Int>>();
        for (int line = 0; line < size * 2 + 2; line++)
        {
            List<Vector2Int> cells = new List<Vector2Int>();
            for (int step = 0; step < size; step++)
            {
                Vector2Int cell = line < size ? new Vector2Int(line, step)
                    : line < size * 2 ? new Vector2Int(step, line - size)
                    : line == size * 2 ? new Vector2Int(step, step)
                    : new Vector2Int(step, size - 1 - step);
                if (marks[cell.x, cell.y])
                {
                    cells.Add(cell);
                }
            }

            if (cells.Count == size)
            {
                lines.Add(cells);
            }
        }

        return lines;
    }
}
