using System.Collections.Generic;
using UnityEngine;

// Bets and card counts raise the chance of every win (product owner, 2027-01-02). One card at a room's lowest bet is the
// base; amounts live in EconomyTuning.RewardChances and EconomyTuning.IngredientPace.
// The bet counts as a share of the room's own range, so a higher room is not luckier just for costing more.
public static class RewardChances
{
    // 0 at the room's lowest bet, 1 at its highest.
    public static float GetBetShare(int manaBetPerCard, RoomProgressionProfile progression)
    {
        return Mathf.InverseLerp(progression.MinManaBet, progression.MaxManaBet, manaBetPerCard);
    }

    // Chance that one reward square holds a prize (cards, crystals, power-ups, club orbs).
    public static float GetRewardSquareChance(int cardCount, int manaBetPerCard, RoomProgressionProfile progression)
    {
        EconomyTuning.RewardChanceSettings tuning = EconomyTuning.Current.RewardChances;
        float bonus = (GetBetShare(manaBetPerCard, progression) * tuning.SquareBonusAtMaxBet)
            + ForCards(cardCount, tuning.SquareBonusWith2Cards, tuning.SquareBonusWith4Cards, tuning.SquareBonusWith6Cards);
        return Mathf.Min(tuning.MaxSquareChance, progression.CellRewardChance * (1f + bonus));
    }

    // How many times likelier a prize is to be a rare one (gilded and ancient cards, rare power-ups).
    public static float GetRareFindMultiplier(int cardCount, int manaBetPerCard, RoomProgressionProfile progression)
    {
        EconomyTuning.RewardChanceSettings tuning = EconomyTuning.Current.RewardChances;
        return GetCardBoost(cardCount) + (GetBetShare(manaBetPerCard, progression) * tuning.RareBonusAtMaxBet);
    }

    // Uncommon, rare and key ingredients set how long a room takes. Common ones are what every other Bingo earns.
    public static bool IsScarce(IngredientRequirement ingredient)
    {
        return GetPaceShare(ingredient.Rarity) > 0f;
    }

    // Chance that one Bingo drops this scarce ingredient. The potion multiplier (1x-4x by bet) raises the chance instead
    // of the amount, which earns the same on average but one at a time. Extra cards add Bingos and better every roll.
    public static float GetScarceIngredientChance(IngredientRequirement ingredient, RoomProgressionProfile progression, int cardCount, int potionMultiplier)
    {
        EconomyTuning.IngredientPaceSettings pace = EconomyTuning.Current.IngredientPace;
        bool blackout = progression.Level % 4 == 0;
        float bingosPerGame = blackout ? pace.BlackoutRoomBingosPerGame : pace.StandardRoomBingosPerGame;
        float bingosToFinish = GetTargetGames(progression.Level) * GetPaceShare(ingredient.Rarity) * bingosPerGame;
        return bingosToFinish <= 0f ? 0f : Mathf.Clamp01(ingredient.Required * potionMultiplier * GetCardBoost(cardCount) / (GetCardBoost(4) * bingosToFinish));
    }

    // The scarce ingredient one Bingo drops, or null for a common one. roll is 0 to 1.
    public static IngredientRequirement PickScarceIngredient(IReadOnlyList<IngredientRequirement> ingredients, RoomProgressionProfile progression, int cardCount, int potionMultiplier, float roll)
    {
        float total = 0f;
        for (int index = 0; index < ingredients.Count; index++)
        {
            total += GetScarceIngredientChance(ingredients[index], progression, cardCount, potionMultiplier);
        }

        float maxShare = EconomyTuning.Current.IngredientPace.MaxScarceShare;
        float scale = total > maxShare ? maxShare / total : 1f;
        for (int index = 0; index < ingredients.Count; index++)
        {
            roll -= GetScarceIngredientChance(ingredients[index], progression, cardCount, potionMultiplier) * scale;
            if (roll < 0f)
            {
                return ingredients[index];
            }
        }

        return null;
    }

    // The whole round's chance of scarce ingredients next to 1 card at the lowest bet, for the room-entry screen.
    public static float GetRoundIngredientMultiplier(int cardCount, int potionMultiplier)
    {
        return cardCount * potionMultiplier * GetCardBoost(cardCount);
    }

    // Games to finish a room with 4 cards at the lowest bet. roomLevel counts every room in order (realm 2 room 1 = 5).
    public static int GetTargetGames(int roomLevel)
    {
        EconomyTuning.IngredientPaceSettings pace = EconomyTuning.Current.IngredientPace;
        int firstRealmRooms = pace.FirstRealmGames.Length;
        return roomLevel <= firstRealmRooms
            ? pace.FirstRealmGames[roomLevel - 1]
            : Mathf.Min(pace.MaxGames, pace.SecondRealmFirstRoomGames + ((roomLevel - firstRealmRooms - 1) * pace.ExtraGamesPerRoom));
    }

    // Above 1 for extra cards, so each card in a bigger game is worth more than one played alone.
    private static float GetCardBoost(int cardCount)
    {
        EconomyTuning.RewardChanceSettings tuning = EconomyTuning.Current.RewardChances;
        return 1f + ForCards(cardCount, tuning.RareBonusWith2Cards, tuning.RareBonusWith4Cards, tuning.RareBonusWith6Cards);
    }

    private static float GetPaceShare(string rarity)
    {
        EconomyTuning.IngredientPaceSettings pace = EconomyTuning.Current.IngredientPace;
        switch (rarity)
        {
            case "Uncommon":
                return pace.UncommonShare;
            case "Rare":
                return pace.RareShare;
            case "Key Ingredient":
                return pace.KeyIngredientShare;
            default:
                return 0f;
        }
    }

    private static float ForCards(int cardCount, float with2, float with4, float with6)
    {
        if (cardCount >= 6) return with6;
        if (cardCount >= 4) return with4;
        return cardCount >= 2 ? with2 : 0f;
    }
}