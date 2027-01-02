using UnityEngine;

// Every bingo in a standard room has a chance to win one jackpot wheelspin, rolled when it lands, so daily players see a
// jackpot about every 8 to 11 plays with 4 cards (product owner, 2027-01-02). There is no meter: that is the 4th room's.
// A long run without one makes the next bingo a sure win. More cards win more often because they land more bingos.
// Rank changes nothing here (LOCKED). Amounts are drafts in EconomyTuning.JackpotBingos.
public static class JackpotBingo
{
    public const int DryStreakFull = 100000; // fine enough that rounding never makes the win come a play early

    public static bool Wins(int dryStreak, float roll)
    {
        return dryStreak >= DryStreakFull || roll < EconomyTuning.Current.JackpotBingos.ChancePerBingo;
    }

    // Any jackpot spin starts the count again. A round adds its share of the longest wait for its card count.
    public static int NextDryStreak(int dryStreak, int cardCount, bool wonSpin)
    {
        if (wonSpin)
        {
            return 0;
        }

        EconomyTuning.JackpotBingoSettings tuning = EconomyTuning.Current.JackpotBingos;
        int plays = cardCount >= 6 ? tuning.SureAfterPlaysWith6Cards
            : cardCount >= 4 ? tuning.SureAfterPlaysWith4Cards
            : cardCount >= 2 ? tuning.SureAfterPlaysWith2Cards
            : tuning.SureAfterPlaysWith1Card;
        return Mathf.Min(DryStreakFull, Mathf.Max(0, dryStreak) + Mathf.CeilToInt((float)DryStreakFull / Mathf.Max(1, plays)));
    }
}