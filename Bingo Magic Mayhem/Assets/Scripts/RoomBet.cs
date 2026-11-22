using UnityEngine;

// Mana bet rules for a room, pulled out of BingoPrototype so they can be tested without the scene.
// Cards and mana scale rewards independently: each card brings its own potion cells (more chances), while the mana bet
// per card sets the potion multiplier on every card (IngredientMultiplier, LOCKED_DECISIONS.md). Entry cost is both.
public static class RoomBet
{
    public static int Clamp(int manaBetPerCard, RoomProgressionProfile progression)
    {
        return Mathf.Clamp(manaBetPerCard, progression.MinManaBet, progression.MaxManaBet);
    }

    public static int Step(int manaBetPerCard, int delta, RoomProgressionProfile progression)
    {
        return Clamp(manaBetPerCard + delta, progression);
    }

    public static int EntryCost(int cardCount, int manaBetPerCard)
    {
        return Mathf.Max(0, cardCount) * Mathf.Max(0, manaBetPerCard);
    }

    public static int PotionMultiplier(int manaBetPerCard, RoomProgressionProfile progression)
    {
        return IngredientMultiplier.ForBet(manaBetPerCard, progression.MaxManaBet);
    }

    public static string Summary(int manaBetPerCard, RoomProgressionProfile progression)
    {
        return $"{manaBetPerCard} Mana / Card\nRange {progression.MinManaBet}-{progression.MaxManaBet}";
    }
}
