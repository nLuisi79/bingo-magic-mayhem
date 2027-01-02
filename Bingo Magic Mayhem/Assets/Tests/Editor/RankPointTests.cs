using System;
using System.IO;
using BingoMagicMayhem.Infrastructure;
using NUnit.Framework;

// Rank comes from rank points. Level-ups alone reach every rank at the level in the product owner's table; streaks (and
// later purchases) only ever get a player there sooner.
public sealed class RankPointTests
{
    private string root;

    [SetUp]
    public void SetUp()
    {
        root = Path.Combine(Path.GetTempPath(), "BingoMagicMayhemTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        DurablePrefs.ResetForTests(root);
        EconomyTuning.OverrideForTests(null);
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

    private static BingoRewardTracker NewRewards()
    {
        BingoRewardTracker rewards = new BingoRewardTracker(new BingoRoomRules());
        rewards.Load();
        return rewards;
    }

    private static PlayerInventoryState NewInventory(BingoRewardTracker rewards)
    {
        PlayerInventoryState inventory = new PlayerInventoryState
        {
            LevelSource = () => rewards.CurrentLevel,
            RankSource = () => rewards.CurrentRankIndex
        };
        inventory.Load();
        return inventory;
    }

    [Test]
    public void LevelUpsAloneReachEveryRankExactlyAtItsLevel()
    {
        EconomyTuning.PlayerRankEntry[] ranks = EconomyTuning.Current.PlayerRanks;
        BingoRewardTracker rewards = NewRewards();
        for (int level = 2; level <= 1000; level++)
        {
            rewards.SetLevelForTesting(level);
            Assert.AreEqual(BingoRewardTracker.GetRankIndexForLevel(level), rewards.CurrentRankIndex, $"level {level}");
        }

        for (int index = 1; index < ranks.Length; index++)
        {
            Assert.Greater(ranks[index].PointsPerLevel, ranks[index - 1].PointsPerLevel, "higher ranks earn more");
        }
    }

    [Test]
    public void ASaveFromBeforeRankPointsKeepsItsRank()
    {
        NewRewards().SetLevelForTesting(92);
        DurablePrefs.DeleteKey("BMM.Rewards.RankPoints");
        BingoRewardTracker rewards = NewRewards();
        Assert.AreEqual("Mage", rewards.GetRankTitle());
        Assert.AreEqual(BingoRewardTracker.GetPointsForLevel(92), rewards.RankPoints);
        Assert.IsFalse(NewInventory(rewards).HasWaitingCelebration, "nothing is celebrated again");
    }

    [Test]
    public void PointsGrowWithRankAndAreSaved()
    {
        BingoRewardTracker rewards = NewRewards();
        Assert.AreEqual(50, rewards.AddRankPoints(50));
        Assert.AreEqual(50, NewRewards().RankPoints);
        rewards.SetLevelForTesting(90); // Mage: x1.5
        Assert.AreEqual(75, rewards.AddRankPoints(50));
        Assert.AreEqual(0, rewards.AddRankPoints(0));
    }

    [Test]
    public void AStreakCanReachARankEarlyAndItsGiftIsPaidOnce()
    {
        BingoRewardTracker rewards = NewRewards();
        rewards.SetLevelForTesting(19); // 1,800 points; Apprentice needs 1,900
        PlayerInventoryState inventory = NewInventory(rewards);
        Assert.IsFalse(inventory.HasWaitingCelebration);
        rewards.AddRankPoints(100);

        LevelPrize prize = inventory.GetWaitingPrize();
        Assert.IsTrue(prize.IsRankUp);
        Assert.IsFalse(prize.IsLevelUp);
        Assert.AreEqual(1, prize.RankIndex);
        Assert.AreEqual(1000, prize.Mana, "the rank gift only");
        Assert.IsTrue(inventory.TryClaimWaitingPrize());
        Assert.IsFalse(inventory.HasWaitingCelebration);

        rewards.SetLevelForTesting(20);
        LevelPrize level = inventory.GetWaitingPrize();
        Assert.IsTrue(level.IsLevelUp);
        Assert.IsFalse(level.IsRankUp, "Apprentice was already celebrated");
        Assert.AreEqual(300, level.Mana);
        Assert.AreEqual(110, level.RankPoints);
    }

    [Test]
    public void ALevelUpInARoundEarnsTheCurrentRanksPoints()
    {
        BingoRewardTracker rewards = NewRewards();
        rewards.SetLevelForTesting(18);
        rewards.AddRankPoints(200); // 1,900: Apprentice two levels early
        rewards.BeginRound();
        rewards.AddXp(rewards.XpForCurrentLevel);
        Assert.AreEqual(19, rewards.CurrentLevel);
        Assert.AreEqual(2010, rewards.RankPoints, "110 as an Apprentice, not 100");
    }

    [Test]
    public void DailyStreakMilestonesPayOnTheirDayAndRepeatYearly()
    {
        EconomyTuning.RankPointSettings points = EconomyTuning.Current.RankPoints;
        Assert.AreEqual(0, points.GetDailyStreakPoints(6));
        Assert.AreEqual(50, points.GetDailyStreakPoints(7));
        Assert.AreEqual(0, points.GetDailyStreakPoints(8));
        Assert.AreEqual(1000, points.GetDailyStreakPoints(365));
        Assert.AreEqual(1000, points.GetDailyStreakPoints(730));
    }

    [Test]
    public void AFreshStartClearsRankPoints()
    {
        BingoRewardTracker rewards = NewRewards();
        rewards.AddRankPoints(5000);
        rewards.ResetSavedXp();
        Assert.AreEqual(0, rewards.RankPoints);
        Assert.AreEqual(0, NewRewards().RankPoints);
    }
}
