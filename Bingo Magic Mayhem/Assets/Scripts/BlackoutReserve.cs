using UnityEngine;

// How blackouts in a realm's 4th room earn jackpot wheelspins (product owner, 2027-01-02). Each room keeps its own meter,
// filled only by the player's own blackouts: a full meter is a spin, and so is landing enough blackouts in one round.
// Amounts are drafts in EconomyTuning.BlackoutReserve.
public sealed class BlackoutReserve
{
    public const string MeterName = "Magic Reserve";
    public const string BonusName = "Power of Four";
    public const string DoubleBonusName = "Total Eclipse";
    public const int FullPercent = 100;

    private BlackoutReserve(int startPercent, int gainedPercent, int bonusSpins)
    {
        StartPercent = startPercent;
        GainedPercent = gainedPercent;
        BonusSpins = bonusSpins;
    }

    public int StartPercent { get; }
    public int GainedPercent { get; }
    public int BonusSpins { get; }
    public int EndPercent => (StartPercent + GainedPercent) % FullPercent; // what is left over starts the next fill
    public int TimesFilled => (StartPercent + GainedPercent) / FullPercent;
    public int Spins => TimesFilled + BonusSpins;

    public static BlackoutReserve Resolve(int startPercent, int cardCount, int blackouts)
    {
        EconomyTuning.BlackoutReserveSettings tuning = EconomyTuning.Current.BlackoutReserve;
        int count = Mathf.Max(0, blackouts);
        return new BlackoutReserve(
            Mathf.Clamp(startPercent, 0, FullPercent - 1),
            count * GetPercentPerBlackout(cardCount),
            count >= tuning.DoubleBonusBlackouts ? 2 : count >= tuning.BonusSpinBlackouts ? 1 : 0);
    }

    public static int GetPercentPerBlackout(int cardCount)
    {
        EconomyTuning.BlackoutReserveSettings tuning = EconomyTuning.Current.BlackoutReserve;
        int percent = cardCount >= 6 ? tuning.PercentWith6Cards
            : cardCount >= 4 ? tuning.PercentWith4Cards
            : cardCount >= 2 ? tuning.PercentWith2Cards
            : tuning.PercentWith1Card;
        return Mathf.Max(0, percent);
    }

    public string GetResultText()
    {
        if (Spins == 0)
        {
            return $"{MeterName.ToUpperInvariant()} {EndPercent}%";
        }

        string bonus = (BonusSpins > 1 ? DoubleBonusName : BonusName).ToUpperInvariant();
        string reason = BonusSpins == 0 ? "RESERVE FULL!"
            : TimesFilled > 0 ? $"{bonus} + RESERVE FULL!"
            : $"{bonus}!";
        return $"{reason} {Spins} {(Spins == 1 ? "SPIN" : "SPINS")} WON";
    }
}