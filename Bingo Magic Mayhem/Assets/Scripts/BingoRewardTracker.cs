using BingoMagicMayhem.Infrastructure;
using UnityEngine;

public sealed class BingoRewardTracker
{
    private const string PlayerXpKey = "BMM.Rewards.PlayerXp";
    private const string RankPointsKey = "BMM.Rewards.RankPoints";
    private const string LevelCurveBaseKey = "BMM.Rewards.LevelCurveBase";
    private const string LevelCurveStepKey = "BMM.Rewards.LevelCurveStep";
    private const string LevelCurveGrowthKey = "BMM.Rewards.LevelCurveGrowth";
    private const string DailyRoundsKey = "BMM.Rewards.DailyRounds";
    private const string DailyRoundsDateKey = "BMM.Rewards.DailyRoundsDate";
    // The curve used before it was saved with the player's XP (up to tester 0.1.20).
    private const int OriginalBaseLevelXp = 100;
    private const int OriginalLevelXpStep = 50;

    private static int BaseLevelXp => EconomyTuning.Current.PlayerLevels.FirstLevelXp;
    private static int LevelXpStep => EconomyTuning.Current.PlayerLevels.XpStepPerLevel;
    private static int LevelXpGrowth => EconomyTuning.Current.PlayerLevels.XpGrowthPerLevelSquared;

    public int PlayerXp { get; private set; }
    public int RoundXp { get; private set; }
    public int RoundStartLevel { get; private set; } = 1;
    public int RankPoints { get; private set; }
    public int RoundStartRankIndex { get; private set; }
    public int CurrentRankIndex => GetRankIndexForPoints(RankPoints);
    public int RoomBingosClaimed { get; private set; }
    public int SimulatedBingosClaimed { get; private set; }
    public int NextSimulatedBingoCall { get; private set; } = 14;

    // Test hook for the daily round count.
    public static System.Func<System.DateTime> DayClock = () => System.DateTime.UtcNow;
    private static string Today => DayClock().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
    private static int DailyFullXpRounds => EconomyTuning.Current.PlayerLevels.DailyFullXpRounds;

    // Rounds started today, and whether the current round is past the daily full-XP rounds.
    public int RoundsToday => DurablePrefs.GetString(DailyRoundsDateKey, "") == Today ? DurablePrefs.GetInt(DailyRoundsKey, 0) : 0;
    public bool RoundHasReducedXp { get; private set; }
    public bool NextRoundHasReducedXp => RoundsToday >= DailyFullXpRounds;
    public float RoundXpShare => RoundHasReducedXp ? EconomyTuning.Current.PlayerLevels.XpPercentAfterDailyRounds / 100f : 1f;

    private readonly BingoRoomRules rules;

    public BingoRewardTracker(BingoRoomRules rules)
    {
        this.rules = rules;
    }

    public void Load()
    {
        PlayerXp = DurablePrefs.GetInt(PlayerXpKey, PlayerXp);
        KeepLevelIfCurveChanged();
        // Never below what the level alone has earned. This also gives points to saves from before rank points.
        RankPoints = Mathf.Max(DurablePrefs.GetInt(RankPointsKey, 0), GetPointsForLevel(CurrentLevel));
        RoundStartLevel = CurrentLevel;
        RoundStartRankIndex = CurrentRankIndex;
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
        DurablePrefs.SetInt(RankPointsKey, RankPoints);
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
        RankPoints = 0;
        RoundStartRankIndex = 0;
        DurablePrefs.DeleteKey(PlayerXpKey);
        DurablePrefs.DeleteKey(RankPointsKey);
        DurablePrefs.DeleteKey(DailyRoundsKey);
        DurablePrefs.DeleteKey(DailyRoundsDateKey);
        RoundHasReducedXp = false;
        DurablePrefs.Save();
    }

    public void ResetRound()
    {
        RoundXp = 0;
        RoundStartLevel = CurrentLevel;
        RoundStartRankIndex = CurrentRankIndex;
        RoomBingosClaimed = 0;
        SimulatedBingosClaimed = 0;
        NextSimulatedBingoCall = 14;
    }

    // QA: jumps straight to the start of a level.
    public void SetLevelForTesting(int level)
    {
        RankPoints += level == CurrentLevel + 1
            ? EconomyTuning.Current.PlayerRanks[CurrentRankIndex].PointsPerLevel // the same as a real level-up
            : Mathf.Max(0, GetPointsForLevel(level) - GetPointsForLevel(CurrentLevel));
        PlayerXp = GetTotalXpForLevel(level);
        ResetRound();
        Save();
    }

    // Called once when a paid round starts. A round keeps its XP share to the end, even past midnight.
    public void BeginRound()
    {
        ResetRound();
        SetRoundsToday(RoundsToday + 1);
        RoundHasReducedXp = RoundsToday > DailyFullXpRounds;
    }

    public void SetRoundsToday(int rounds)
    {
        DurablePrefs.SetString(DailyRoundsDateKey, Today);
        DurablePrefs.SetInt(DailyRoundsKey, Mathf.Max(0, rounds));
        DurablePrefs.Save();
    }

    public string GetReducedXpNoteText()
    {
        int hours = Mathf.Max(1, Mathf.CeilToInt((float)(DayClock().Date.AddDays(1) - DayClock()).TotalHours));
        return $"Today's {DailyFullXpRounds} full-XP rounds are used. Rounds now earn {EconomyTuning.Current.PlayerLevels.XpPercentAfterDailyRounds}% XP. Full XP is back in {hours}h.";
    }

    public string GetDailyXpText()
    {
        return NextRoundHasReducedXp ? GetReducedXpNoteText() : $"Full-XP rounds today: {RoundsToday}/{DailyFullXpRounds}";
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

        int levelsGained = GetLevelForXp(newXp) - CurrentLevel;
        RoundXp += newXp - PlayerXp;
        PlayerXp = newXp;
        for (int index = 0; index < levelsGained; index++)
        {
            RankPoints += EconomyTuning.Current.PlayerRanks[CurrentRankIndex].PointsPerLevel;
        }

        Save();
    }

    // Points from anything but a level-up, such as a daily streak. Higher ranks earn more. Returns what was added.
    public int AddRankPoints(int basePoints)
    {
        int points = ScaleRankPoints(basePoints);
        if (points > 0)
        {
            RankPoints += points;
            Save();
        }

        return points;
    }

    public int ScaleRankPoints(int basePoints)
    {
        return (int)(Mathf.Max(0, basePoints) * (long)EconomyTuning.Current.PlayerRanks[CurrentRankIndex].PointsPerLevel / 100);
    }

    // The points level-ups alone have earned by this level.
    public static int GetPointsForLevel(int level)
    {
        EconomyTuning.PlayerRankEntry[] ranks = EconomyTuning.Current.PlayerRanks;
        int points = 0;
        for (int index = 0; index < ranks.Length && level > ranks[index].StartLevel; index++)
        {
            int end = index + 1 < ranks.Length ? Mathf.Min(level, ranks[index + 1].StartLevel) : level;
            points += (end - ranks[index].StartLevel) * ranks[index].PointsPerLevel;
        }

        return points;
    }

    public static int GetPointsForRank(int rankIndex)
    {
        return GetPointsForLevel(EconomyTuning.Current.PlayerRanks[rankIndex].StartLevel);
    }

    private static int GetRankIndexForPoints(int points)
    {
        int index = 0;
        while (index + 1 < EconomyTuning.Current.PlayerRanks.Length && points >= GetPointsForRank(index + 1))
        {
            index++;
        }

        return index;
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
        return EconomyTuning.Current.PlayerRanks[CurrentRankIndex].Title;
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
        int next = CurrentRankIndex + 1;
        return next < ranks.Length ? $"{GetPointsForRank(next) - RankPoints:N0} more rank points to {ranks[next].Title}" : "Top rank reached";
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
