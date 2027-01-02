using System;
using System.Collections.Generic;

// A round's prizes as written to the save while it is played, so closing the app cannot lose them.
[Serializable]
public sealed class UnclaimedRound
{
    public string RoomId = "";
    public int Mana;
    public int JackpotSpins;
    public int BlackoutReservePercent = -1; // -1 outside a blackout room
    public List<string> IngredientNames = new List<string>();
    public List<int> IngredientCounts = new List<int>();
    public List<string> CellRewardNames = new List<string>();

    public static UnclaimedRound From(RewardPreview preview)
    {
        UnclaimedRound round = new UnclaimedRound
        {
            RoomId = RealmContentCatalog.ActivePrototypeRoom.Id,
            Mana = preview.ManaReward,
            JackpotSpins = preview.JackpotSpinsEarned,
            BlackoutReservePercent = preview.BlackoutReserve != null ? preview.BlackoutReserve.EndPercent : -1
        };
        foreach (IngredientDrop drop in preview.IngredientDrops)
        {
            round.IngredientNames.Add(drop.Name);
            round.IngredientCounts.Add(drop.Quantity);
        }

        foreach (CellReward reward in preview.CollectedCellRewards)
        {
            round.CellRewardNames.Add(reward.Name);
        }

        return round;
    }

    public List<CellReward> GetCellRewards()
    {
        List<CellReward> rewards = new List<CellReward>();
        foreach (string name in CellRewardNames)
        {
            CellReward reward = CellReward.Find(name);
            if (reward != null)
            {
                rewards.Add(reward);
            }
        }

        return rewards;
    }

    public static string Describe(UnclaimedRound round, int wheelMana)
    {
        List<string> lines = new List<string>();
        int mana = wheelMana + (round != null ? round.Mana : 0);
        if (mana > 0)
        {
            lines.Add($"+{mana:N0} Mana");
        }

        if (round != null)
        {
            int ingredients = 0;
            foreach (int count in round.IngredientCounts)
            {
                ingredients += count;
            }

            AddLine(lines, ingredients, "Ingredient");
            AddLine(lines, round.CellRewardNames.Count, "Prize Square");
            AddLine(lines, round.JackpotSpins, "Jackpot Spin");
        }

        return string.Join("\n", lines);
    }

    private static void AddLine(List<string> lines, int count, string name)
    {
        if (count > 0)
        {
            lines.Add($"+{count} {name}{(count == 1 ? "" : "s")}");
        }
    }
}