using BingoMagicMayhem.Infrastructure;
using UnityEngine;

public sealed class BingoRewardTracker
{
    private const string PlayerXpKey = "BMM.Rewards.PlayerXp";
    private const string LevelCurveBaseKey = "BMM.Rewards.LevelCurveBase";
    private const string LevelCurveStepKey = "BMM.Rewards.LevelCurveStep";
    private const string LevelCurveGrowthKey = "BMM.Rewards.LevelCurveGrowth";
    // The curve used before it was saved with the player's XP (up to tester 0.1.20).
    private const int OriginalBaseLevelXp = 100;
    private const int OriginalLevelXpStep = 50;

    private static int BaseLevelXp => EconomyTuning.Current.PlayerLevels.FirstLevelXp;
    private static int LevelXpStep => EconomyTuning.Current.PlayerLevels.XpStepPerLevel;
    private static int LevelXpGrowth => EconomyTuning.Current.PlayerLevels.XpGrowthPerLevelSquared;

    public int PlayerXp { get; private set; }
    public int RoundXp { get; private set; }
    public int RoundStartLevel { get; private set; } = 1;
    public int RoomBingosClaimed { get; private set; }
    public int SimulatedBingosClaimed { get; private set; }
    public int NextSimulatedBingoCall { get; private set; } = 14;

    private readonly BingoRoomRules rules;

    public BingoRewardTracker(BingoRoomRules rules)
    {
        this.rules = rules;
    }

    public void Load()
    {
        PlayerXp = DurablePrefs.GetInt(PlayerXpKey, PlayerXp);
        KeepLevelIfCurveChanged();
        RoundStartLevel = CurrentLevel;
    }

    // Level is worked out from total XP, so a new curve would move players to another level. Convert the saved XP
    // instead: same level, same share of the way to the next one.
    private void KeepLevelIfCurveChanged()
    {
        int savedBase = DurablePrefs.GetInt(LevelCurveBaseKey, OriginalBaseLevelXp);
        int savedStep = DurablePrefs.GetInt(LevelCurveStepKey, OriginalLevelXpStep);
        int savedGrowth = DurablePrefs.GetInt(LevelCurveGrowthKey, 0);
        if (PlayerXp <= 0 || (savedBase == BaseLevelXp && savedStep == LevelXpStep && savedGrowth == LevelXpGrowth))
        {
            return;
        }

        int level = GetLevelForXp(PlayerXp, savedBase, savedStep, savedGrowth);
        long intoLevel = PlayerXp - GetTotalXpForLevel(level, savedBase, savedStep, savedGrowth);
        long savedNeeded = GetXpToFinishLevel(level, savedBase, savedStep, savedGrowth);
        long newNeeded = GetXpToFinishLevel(level, BaseLevelXp, LevelXpStep, LevelXpGrowth);
        PlayerXp = ClampXp(GetTotalXpForLevel(level, BaseLevelXp, LevelXpStep, LevelXpGrowth) + intoLevel * newNeeded / savedNeeded);
        Save();
    }

    public void Save()
    {
        DurablePrefs.SetInt(PlayerXpKey, PlayerXp);
        DurablePrefs.SetInt(LevelCurveBaseKey, BaseLevelXp);
        DurablePrefs.SetInt(LevelCurveStepKey, LevelXpStep);
        DurablePrefs.SetInt(LevelCurveGrowthKey, LevelXpGrowth);
        DurablePrefs.Save();
    }

    public void ResetSavedXp()
    {
        PlayerXp = 0;
        RoundXp = 0;
        RoundStartLevel = 1;
        DurablePrefs.DeleteKey(PlayerXpKey);
        DurablePrefs.Save();
    }

    public void ResetRound()
    {
        RoundXp = 0;
        RoundStartLevel = CurrentLevel;
        RoomBingosClaimed = 0;
        SimulatedBingosClaimed = 0;
        NextSimulatedBingoCall = 14;
    }

    public void AddXp(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        // One round can raise the player by one level at most (LOCKED). XP past that stops just short of the next level.
        long roundLimit = GetTotalXpForLevel(RoundStartLevel + 2, BaseLevelXp, LevelXpStep, LevelXpGrowth) - 1;
        int newXp = ClampXp(System.Math.Min(roundLimit, (long)PlayerXp + amount));
        if (newXp <= PlayerXp)
        {
            return;
        }

        RoundXp += newXp - PlayerXp;
        PlayerXp = newXp;
        Save();
    }

    public int ConsumeRoomBingos(int count, bool simulated)
    {
        if (count <= 0 || IsRoomPoolExhausted)
        {
            return 0;
        }

        int accepted = Mathf.Min(count, rules.RoomBingoPool - RoomBingosClaimed);
        RoomBingosClaimed += accepted;
        if (simulated)
        {
            SimulatedBingosClaimed += accepted;
        }

        return accepted;
    }

    public bool ShouldSimulatedPlayerClaim(int calledCount)
    {
        return calledCount >= NextSimulatedBingoCall && !IsRoomPoolExhausted;
    }

    public void ScheduleNextSimulatedClaim()
    {
        NextSimulatedBingoCall += SimulatedBingosClaimed < 6 ? 5 : 7;
    }

    public bool IsRoomPoolExhausted => RoomBingosClaimed >= rules.RoomBingoPool;

    public int CurrentLevel => GetLevelForXp(PlayerXp);

    public int LevelStartXp => GetTotalXpForLevel(CurrentLevel);

    public int NextLevelXp => GetTotalXpForLevel(CurrentLevel + 1);

    public int XpIntoCurrentLevel => PlayerXp - LevelStartXp;

    public int XpForCurrentLevel => NextLevelXp - LevelStartXp;

    public bool LeveledUpThisRound => CurrentLevel > RoundStartLevel;

    public string GetLevelText()
    {
        return $"Level {CurrentLevel}";
    }

    public string GetRankTitle()
    {
        return GetRankTitleForLevel(CurrentLevel);
    }

    public string GetRankSummaryText()
    {
        return $"{GetRankTitle()} | Level {CurrentLevel}";
    }

    public string GetLevelProgressText()
    {
        return $"{XpIntoCurrentLevel:N0}/{XpForCurrentLevel:N0} XP";
    }

    public string GetNextRankHintText()
    {
        EconomyTuning.PlayerRankEntry[] ranks = EconomyTuning.Current.PlayerRanks;
        int next = GetRankIndexForLevel(CurrentLevel) + 1;
        return next < ranks.Length ? $"Next rank: {ranks[next].Title} at Level {ranks[next].StartLevel}" : "Top rank reached";
    }

    private static int GetLevelForXp(int xp)
    {
        return GetLevelForXp(xp, BaseLevelXp, LevelXpStep, LevelXpGrowth);
    }

    private static int GetLevelForXp(int xp, int baseXp, int step, int growth)
    {
        int level = 1;
        long remaining = Mathf.Max(0, xp);
        long required = GetXpToFinishLevel(level, baseXp, step, growth);
        while (remaining >= required)
        {
            remaining -= required;
            level++;
            required = GetXpToFinishLevel(level, baseXp, step, growth);
        }

        return level;
    }

    private static int GetTotalXpForLevel(int level)
    {
        return ClampXp(GetTotalXpForLevel(level, BaseLevelXp, LevelXpStep, LevelXpGrowth));
    }

    private static long GetTotalXpForLevel(int level, int baseXp, int step, int growth)
    {
        long total = 0;
        for (int currentLevel = 1; currentLevel < level; currentLevel++)
        {
            total += GetXpToFinishLevel(currentLevel, baseXp, step, growth);
        }

        return total;
    }

    private static long GetXpToFinishLevel(int level, int baseXp, int step, int growth)
    {
        long finished = level - 1;
        return System.Math.Max(1L, baseXp + finished * step + finished * finished * growth);
    }

    private static int ClampXp(long xp)
    {
        return (int)System.Math.Min(int.MaxValue, xp);
    }
    public static string GetRankTitleForLevel(int level)
    {
        return EconomyTuning.Current.PlayerRanks[GetRankIndexForLevel(level)].Title;
    }

    public static int GetRankIndexForLevel(int level)
    {
        EconomyTuning.PlayerRankEntry[] ranks = EconomyTuning.Current.PlayerRanks;
        int index = 0;
        while (index + 1 < ranks.Length && level >= ranks[index + 1].StartLevel)
        {
            index++;
        }

        return index;
    }
}
