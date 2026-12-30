using BingoMagicMayhem.Infrastructure;
using UnityEngine;

public sealed class BingoRewardTracker
{
    private const string PlayerXpKey = "BMM.Rewards.PlayerXp";
    private const string LevelCurveBaseKey = "BMM.Rewards.LevelCurveBase";
    private const string LevelCurveStepKey = "BMM.Rewards.LevelCurveStep";
    // The curve used before it was saved with the player's XP (up to tester 0.1.20).
    private const int OriginalBaseLevelXp = 100;
    private const int OriginalLevelXpStep = 50;

    private static int BaseLevelXp => EconomyTuning.Current.PlayerLevels.FirstLevelXp;
    private static int LevelXpStep => EconomyTuning.Current.PlayerLevels.XpStepPerLevel;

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
        if (PlayerXp <= 0 || (savedBase == BaseLevelXp && savedStep == LevelXpStep))
        {
            return;
        }

        int level = GetLevelForXp(PlayerXp, savedBase, savedStep);
        int intoLevel = PlayerXp - GetTotalXpForLevel(level, savedBase, savedStep);
        long savedNeeded = savedBase + ((level - 1) * savedStep);
        long newNeeded = BaseLevelXp + ((level - 1) * LevelXpStep);
        PlayerXp = GetTotalXpForLevel(level) + (int)(intoLevel * newNeeded / savedNeeded);
        Save();
    }

    public void Save()
    {
        DurablePrefs.SetInt(PlayerXpKey, PlayerXp);
        DurablePrefs.SetInt(LevelCurveBaseKey, BaseLevelXp);
        DurablePrefs.SetInt(LevelCurveStepKey, LevelXpStep);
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

        PlayerXp += amount;
        RoundXp += amount;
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
        return $"{XpIntoCurrentLevel}/{XpForCurrentLevel} XP";
    }

    public string GetNextRankHintText()
    {
        int nextThreshold = GetNextRankThreshold(CurrentLevel);
        return nextThreshold > CurrentLevel ? $"Next rank at Level {nextThreshold}" : "Top rank reached";
    }

    private static int GetLevelForXp(int xp)
    {
        return GetLevelForXp(xp, BaseLevelXp, LevelXpStep);
    }

    private static int GetLevelForXp(int xp, int baseXp, int step)
    {
        int level = 1;
        int required = baseXp;
        int remaining = Mathf.Max(0, xp);

        while (remaining >= required)
        {
            remaining -= required;
            level++;
            required += step;
        }

        return level;
    }

    private static int GetTotalXpForLevel(int level)
    {
        return GetTotalXpForLevel(level, BaseLevelXp, LevelXpStep);
    }

    private static int GetTotalXpForLevel(int level, int baseXp, int step)
    {
        int total = 0;
        int required = baseXp;
        for (int currentLevel = 1; currentLevel < level; currentLevel++)
        {
            total += required;
            required += step;
        }

        return total;
    }

    private static string GetRankTitleForLevel(int level)
    {
        if (level >= 1000) return "Sorcerer Supreme";
        if (level >= 950) return "Ascendant";
        if (level >= 775) return "Paragon";
        if (level >= 625) return "Grand Archmage";
        if (level >= 500) return "Archmage";
        if (level >= 425) return "Spellmaster";
        if (level >= 350) return "Wizard";
        if (level >= 275) return "Enchanter";
        if (level >= 200) return "Mystic";
        if (level >= 140) return "Thaumaturge";
        if (level >= 90) return "Mage";
        if (level >= 50) return "Spellbinder";
        if (level >= 20) return "Apprentice";
        return "Novice";
    }

    private static int GetNextRankThreshold(int level)
    {
        if (level < 20) return 20;
        if (level < 50) return 50;
        if (level < 90) return 90;
        if (level < 140) return 140;
        if (level < 200) return 200;
        if (level < 275) return 275;
        if (level < 350) return 350;
        if (level < 425) return 425;
        if (level < 500) return 500;
        if (level < 625) return 625;
        if (level < 775) return 775;
        if (level < 950) return 950;
        if (level < 1000) return 1000;
        return level;
    }
}
