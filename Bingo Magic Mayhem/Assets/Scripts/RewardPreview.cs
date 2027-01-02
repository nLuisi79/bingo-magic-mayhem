using System.Collections.Generic;
using UnityEngine;

public sealed class RewardPreview
{
    public readonly List<IngredientDrop> IngredientDrops = new List<IngredientDrop>();
    public readonly List<CellReward> CollectedCellRewards = new List<CellReward>();

    public string EndReason { get; private set; }
    public int EntryMana { get; private set; }
    public int ManaReward { get; private set; }
    public int BingoManaReward { get; private set; }
    public int PlayerXp { get; private set; }
    public int PlayerBingos { get; private set; }
    public int SimulatedBingos { get; private set; }
    public int RoomBingos { get; private set; }
    public int BestCardBingos { get; private set; }
    public int JackpotCards { get; private set; }
    public int JackpotSpinsEarned { get; private set; }
    public bool JackpotBingo { get; private set; } // one of the bingos won a spin of its own
    public int JackpotDryStreak { get; private set; } = -1; // -1 in a blackout room
    public BlackoutReserve BlackoutReserve { get; private set; } // null outside a blackout room
    public int StartLevel { get; private set; }
    public int EndLevel { get; private set; }
    public string LevelProgressText { get; private set; }
    public string CellRewardSummary { get; private set; }
    public string CardBingoSummary { get; private set; }
    public string PotionIngredientSummary { get; private set; }

    public static RewardPreview Build(
        PlayerCardSet cards,
        BingoRewardTracker rewards,
        CellRewardTracker cellRewards,
        int selectedCardCount,
        int manaBetPerCard,
        string endReason,
        bool fortuneDoublePrizeActive = false,
        int bonusBingos = 0,
        int blackoutReservePercent = 0,
        bool jackpotBingo = false,
        int jackpotDryStreak = 0)
    {
        RewardPreview preview = new RewardPreview
        {
            EndReason = endReason,
            EntryMana = selectedCardCount * manaBetPerCard,
            PlayerXp = rewards.RoundXp,
            PlayerBingos = IsBlackoutRoom() ? 0 : cards.GetTotalBingos() + bonusBingos,
            SimulatedBingos = rewards.SimulatedBingosClaimed,
            RoomBingos = rewards.RoomBingosClaimed,
            StartLevel = rewards.RoundStartLevel,
            EndLevel = rewards.CurrentLevel,
            LevelProgressText = rewards.GetLevelProgressText(),
            CellRewardSummary = cellRewards.GetCollectedSummary(),
            CardBingoSummary = BuildCardBingoSummary(cards)
        };

        for (int index = 0; index < cellRewards.CollectedRewards.Count; index++)
        {
            preview.CollectedCellRewards.Add(cellRewards.CollectedRewards[index]);
        }

        for (int index = 0; index < cards.Count; index++)
        {
            int cardBingos = cards.GetBingoCount(index);
            preview.BestCardBingos = Mathf.Max(preview.BestCardBingos, cardBingos);
            if (cardBingos >= BingoRoomRules.JackpotBingosPerCard)
            {
                preview.JackpotCards++;
            }
        }

        preview.BuildIngredientDrops(cards);
        preview.PotionIngredientSummary = preview.BuildPotionIngredientSummary(cards);
        preview.JackpotSpinsEarned = preview.JackpotCards;
        if (IsBlackoutRoom())
        {
            preview.PlayerBingos = preview.JackpotCards;
            preview.BlackoutReserve = BlackoutReserve.Resolve(blackoutReservePercent, cards.Count, preview.JackpotCards);
            preview.JackpotSpinsEarned = preview.BlackoutReserve.Spins;
        }
        else
        {
            preview.JackpotBingo = jackpotBingo;
            preview.JackpotSpinsEarned += jackpotBingo ? 1 : 0;
            preview.JackpotDryStreak = global::JackpotBingo.NextDryStreak(jackpotDryStreak, cards.Count, preview.JackpotSpinsEarned > 0);
        }

        preview.CalculateManaRewards(manaBetPerCard, fortuneDoublePrizeActive);
        return preview;
    }

    public string GetStatusLine()
    {
        string resultLabel = IsBlackoutRoom()
            ? $"{PlayerBingos} {(PlayerBingos == 1 ? "blackout" : "blackouts")}"
            : $"{PlayerBingos} {(PlayerBingos == 1 ? "bingo" : "bingos")}";
        return $"{EndReason} Reward preview: +{ManaReward} Mana, {PlayerXp} XP, {resultLabel}. Ingredients: {GetIngredientSummary()}. {CellRewardSummary}.";
    }

    public string GetPanelTitle()
    {
        return JackpotSpinsEarned > 0 ? "ROUND COMPLETE - WHEELSPIN EARNED" : "ROUND COMPLETE";
    }

    public string GetPanelBody()
    {
        string resultName = IsBlackoutRoom() ? "Blackouts" : "Bingos";
        string roomResultLine = IsBlackoutRoom()
            ? $"Blackout cards: {PlayerBingos}"
            : $"Room bingos: {RoomBingos}  (Sim {SimulatedBingos})";
        return $"{EndReason}\n"
            + $"Entry spent: {EntryMana} Mana\n"
            + $"Mana won: +{ManaReward}  ({resultName} +{BingoManaReward})\n"
            + $"XP earned: +{PlayerXp}  |  {GetLevelSummary()}\n"
            + $"Your {resultName.ToLowerInvariant()}: {PlayerBingos}  |  Cards: {CardBingoSummary}\n"
            + $"Jackpot wheelspins: +{JackpotSpinsEarned}  ({GetWheelspinRuleText()})\n"
            + $"{roomResultLine}\n"
            + $"Ingredients: {GetIngredientSummary()}\n"
            + $"Potion cards: {PotionIngredientSummary}\n"
            + $"Cell rewards: {GetCellRewardPanelSummary()}";
    }

    private string GetWheelspinRuleText()
    {
        return IsBlackoutRoom() ? BlackoutReserve.GetResultText() : "any bingo can win one, 5/5 always does";
    }

    private static bool IsBlackoutRoom()
    {
        return RealmContentCatalog.ActivePrototypeRoom.IsSpecial
            && RealmContentCatalog.ActivePrototypeRoom.ModeLabel == "Blackout";
    }

    private string GetLevelSummary()
    {
        return EndLevel > StartLevel
            ? $"LEVEL UP! {StartLevel} -> {EndLevel}"
            : $"Level {EndLevel}  {LevelProgressText}";
    }

    private void CalculateManaRewards(int manaBetPerCard, bool fortuneDoublePrizeActive)
    {
        if (PlayerBingos <= 0)
        {
            BingoManaReward = 0;
            ManaReward = 0;
            return;
        }

        BingoManaReward = PlayerBingos * manaBetPerCard;
        ManaReward = fortuneDoublePrizeActive ? BingoManaReward * 2 : BingoManaReward;
    }

    private void BuildIngredientDrops(PlayerCardSet cards)
    {
        IReadOnlyList<IngredientRequirement> roomIngredients = RealmContentCatalog.ActivePrototypeRoom.Ingredients;
        BuildPotionIngredientDrops(cards, roomIngredients);
    }

    private void BuildPotionIngredientDrops(PlayerCardSet cards, IReadOnlyList<IngredientRequirement> roomIngredients)
    {
        for (int cardIndex = 0; cardIndex < cards.Count; cardIndex++)
        {
            int bingos = cards.GetBingoCount(cardIndex);
            if (bingos <= 0)
            {
                TryAddRareNoBingoIngredient(roomIngredients);
                continue;
            }

            int multiplier = cards.GetPotionMultiplier(cardIndex);
            for (int bingoIndex = 0; bingoIndex < bingos; bingoIndex++)
            {
                IngredientRequirement scarce = RollScarceIngredient(roomIngredients, cards.Count, multiplier);
                if (scarce != null)
                {
                    AddIngredientDrop(scarce.Name, 1);
                    continue;
                }

                AddIngredientDrop(RollCommonIngredient(roomIngredients).Name, multiplier);
            }
        }
    }

    private void TryAddRareNoBingoIngredient(IReadOnlyList<IngredientRequirement> roomIngredients)
    {
        float chance = RealmContentCatalog.ActivePrototypeRoom.Progression.NoBingoIngredientDropChance;
        if (Random.value > chance)
        {
            return;
        }

        AddIngredientDrop(RollCommonIngredient(roomIngredients).Name, 1);
    }

    private static IngredientRequirement RollScarceIngredient(IReadOnlyList<IngredientRequirement> ingredients, int cardCount, int potionMultiplier)
    {
        return RewardChances.PickScarceIngredient(ingredients, RealmContentCatalog.ActivePrototypeRoom.Progression, cardCount, potionMultiplier, Random.value);
    }

    private static IngredientRequirement RollCommonIngredient(IReadOnlyList<IngredientRequirement> ingredients)
    {
        List<IngredientRequirement> common = new List<IngredientRequirement>();
        for (int index = 0; index < ingredients.Count; index++)
        {
            if (!RewardChances.IsScarce(ingredients[index]))
            {
                common.Add(ingredients[index]);
            }
        }

        // Every room in the sheet has a common ingredient (RewardChancesTests).
        return common.Count == 0 ? ingredients[0] : common[Random.Range(0, common.Count)];
    }

    private void AddIngredientDrop(string name, int quantity)
    {
        if (quantity <= 0)
        {
            return;
        }

        for (int index = 0; index < IngredientDrops.Count; index++)
        {
            if (IngredientDrops[index].Name == name)
            {
                IngredientDrops[index] = new IngredientDrop(name, IngredientDrops[index].Quantity + quantity);
                return;
            }
        }

        IngredientDrops.Add(new IngredientDrop(name, quantity));
    }

    private string GetIngredientSummary()
    {
        if (IngredientDrops.Count == 0)
        {
            return "none this round";
        }

        List<string> parts = new List<string>();
        for (int index = 0; index < IngredientDrops.Count; index++)
        {
            IngredientDrop drop = IngredientDrops[index];
            parts.Add($"{drop.Name} +{drop.Quantity}");
        }

        return string.Join(", ", parts);
    }

    private string GetCellRewardPanelSummary()
    {
        return CellRewardSummary == "Cell rewards: none" ? "none" : CellRewardSummary;
    }

    private string BuildPotionIngredientSummary(PlayerCardSet cards)
    {
        List<string> parts = new List<string>();
        for (int index = 0; index < cards.Count; index++)
        {
            if (IsBlackoutRoom())
            {
                int marked = cards.CountMarkedPlayable(index);
                if (marked <= 0)
                {
                    continue;
                }

                parts.Add($"C{index + 1} x{cards.GetPotionMultiplier(index)} -> {marked}/24");
                continue;
            }

            int bingos = cards.GetBingoCount(index);
            if (bingos <= 0)
            {
                continue;
            }

            parts.Add($"C{index + 1} x{cards.GetPotionMultiplier(index)} -> {bingos}/5");
        }

        return parts.Count == 0 ? "no bingo cards" : string.Join(", ", parts);
    }

    private static string BuildCardBingoSummary(PlayerCardSet cards)
    {
        if (cards.Count == 0)
        {
            return "none";
        }

        List<string> parts = new List<string>();
        for (int index = 0; index < cards.Count; index++)
        {
            if (IsBlackoutRoom())
            {
                int marked = cards.CountMarkedPlayable(index);
                string blackoutValue = marked >= BingoRoomRules.BlackoutPlayableSquares ? "BLACKOUT" : $"{marked}/24";
                parts.Add($"C{index + 1} {blackoutValue}");
                continue;
            }

            int count = cards.GetBingoCount(index);
            string value = count >= BingoRoomRules.JackpotBingosPerCard ? "JACKPOT" : $"{count}/5";
            parts.Add($"C{index + 1} {value}");
        }

        return string.Join(", ", parts);
    }
}

public sealed class IngredientDrop
{
    public IngredientDrop(string name, int quantity)
    {
        Name = name;
        Quantity = quantity;
    }

    public string Name { get; private set; }
    public int Quantity { get; private set; }
}
