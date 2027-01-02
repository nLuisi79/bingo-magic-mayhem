using System.Collections.Generic;
using UnityEngine;

public sealed class RealmDefinition
{
    public RealmDefinition(string name, IReadOnlyList<RoomDefinition> rooms)
    {
        Name = name;
        Rooms = rooms;
    }

    public string Name { get; private set; }
    public IReadOnlyList<RoomDefinition> Rooms { get; private set; }
}

public sealed class RoomDefinition
{
    public RoomDefinition(string name, string potionName, IReadOnlyList<IngredientRequirement> ingredients)
        : this(name, potionName, ingredients, BingoRoomMode.Standard, "Standard", RoomProgressionProfile.LevelOne)
    {
    }

    public RoomDefinition(string name, string potionName, IReadOnlyList<IngredientRequirement> ingredients, BingoRoomMode mode, string modeLabel)
        : this(name, potionName, ingredients, mode, modeLabel, RoomProgressionProfile.LevelOne)
    {
    }

    public RoomDefinition(string name, string potionName, IReadOnlyList<IngredientRequirement> ingredients, RoomProgressionProfile progression)
        : this(name, potionName, ingredients, BingoRoomMode.Standard, "Standard", progression)
    {
    }

    public RoomDefinition(string name, string potionName, IReadOnlyList<IngredientRequirement> ingredients, BingoRoomMode mode, string modeLabel, RoomProgressionProfile progression)
        : this(name, name, potionName, ingredients, mode, modeLabel, progression)
    {
    }

    // id: permanent key for save data (Assets/Editor/room_ids.txt). Hand-built rooms without one use their name.
    public RoomDefinition(string id, string name, string potionName, IReadOnlyList<IngredientRequirement> ingredients, BingoRoomMode mode, string modeLabel, RoomProgressionProfile progression)
    {
        Id = string.IsNullOrEmpty(id) ? name : id;
        Name = name;
        PotionName = potionName;
        Ingredients = ingredients;
        Mode = mode;
        ModeLabel = modeLabel;
        Progression = progression;
    }

    public string Id { get; private set; }
    public string Name { get; private set; }
    public string PotionName { get; private set; }
    public IReadOnlyList<IngredientRequirement> Ingredients { get; private set; }
    public BingoRoomMode Mode { get; private set; }
    public string ModeLabel { get; private set; }
    public RoomProgressionProfile Progression { get; private set; }
    public bool IsSpecial => Mode == BingoRoomMode.Special;
}

public sealed class RoomProgressionProfile
{
    private static RoomProgressionProfile levelOne;

    // Lazy so that touching this type never loads the tuning Resource from a static initializer.
    public static RoomProgressionProfile LevelOne => levelOne ??= Create(1, 1, 0);

    public RoomProgressionProfile(
        int level,
        int minManaBet,
        int maxManaBet,
        int betStep,
        int minimumJackpotPot,
        float jackpotContributionRate,
        float xpMultiplier,
        float noBingoIngredientDropChance,
        float cellRewardChance,
        int restoreManaReward)
    {
        Level = level;
        MinManaBet = minManaBet;
        MaxManaBet = maxManaBet;
        BetStep = betStep;
        MinimumJackpotPot = minimumJackpotPot;
        JackpotContributionRate = jackpotContributionRate;
        XpMultiplier = xpMultiplier;
        NoBingoIngredientDropChance = noBingoIngredientDropChance;
        CellRewardChance = cellRewardChance;
        RestoreManaReward = restoreManaReward;
    }

    public int Level { get; private set; }
    public int MinManaBet { get; private set; }
    public int MaxManaBet { get; private set; }
    public int BetStep { get; private set; }
    public int MinimumJackpotPot { get; private set; }
    public float JackpotContributionRate { get; private set; }
    public float XpMultiplier { get; private set; }
    public float NoBingoIngredientDropChance { get; private set; }
    public float CellRewardChance { get; private set; }
    public int RestoreManaReward { get; private set; }

    // This room for a player whose rank raises the highest bet. Chances follow the bet's share of this range, so a higher
    // rank bets more mana but is never luckier (LOCKED: rank must not improve odds).
    public RoomProgressionProfile WithMaxBetPercent(int percent)
    {
        RoomProgressionProfile player = (RoomProgressionProfile)MemberwiseClone();
        player.MaxManaBet = Mathf.Max(MaxManaBet, MaxManaBet * percent / 100 / BetStep * BetStep);
        // About 12 taps from the lowest bet to the highest, however wide the range gets.
        player.BetStep = BetStep * Mathf.Max(1, Mathf.CeilToInt((player.MaxManaBet - MinManaBet) / (BetStep * 12f)));
        return player;
    }

    // The bet on the scale CellReward's minimum bets use.
    public int GetPrizeBet(int manaBetPerCard)
    {
        EconomyTuning.RoomProgressionSettings tuning = EconomyTuning.Current.RoomProgression;
        int multiplier = Level % 4 == 0 ? tuning.SpecialPrizeBetMultiplier : tuning.StandardPrizeBetMultiplier;
        return Mathf.RoundToInt(Mathf.Lerp(MinManaBet, MinManaBet * multiplier, RewardChances.GetBetShare(manaBetPerCard, this)));
    }

    // realmIndex is the 1-based realm number; constants come from EconomyTuning.RoomProgression.
    public static RoomProgressionProfile Create(int realmIndex, int roomIndex, int roomOffset)
    {
        EconomyTuning.RoomProgressionSettings tuning = EconomyTuning.Current.RoomProgression;
        int level = ((realmIndex - 1) * 4) + roomIndex;
        bool special = roomIndex == 4;
        int minBet = tuning.MinBetBase + ((realmIndex - 1) * tuning.MinBetPerRealm);
        int maxBet = minBet * (special ? tuning.SpecialMaxBetMultiplier : tuning.StandardMaxBetMultiplier);
        int betStep = realmIndex >= tuning.LargeBetStepFromRealm ? tuning.LargeBetStep : tuning.BetStep;
        int minimumPot = tuning.MinimumPotBase + ((realmIndex - 1) * tuning.MinimumPotPerRealm) + (roomOffset * tuning.MinimumPotPerRoom);
        float contribution = tuning.JackpotContributionBase + (realmIndex * tuning.JackpotContributionPerRealm) + (special ? tuning.JackpotContributionSpecialBonus : 0f);
        float xp = 1f + ((level - 1) * tuning.XpMultiplierPerLevel);
        // A Bingo always earns an ingredient. This only controls the rare
        // consolation ingredient roll for cards that finish without a Bingo.
        float noBingoIngredient = special ? tuning.SpecialNoBingoIngredientChance : tuning.StandardNoBingoIngredientChance;
        float cellReward = special ? tuning.SpecialCellRewardChance : tuning.StandardCellRewardChance;
        int restoreReward = tuning.RestoreManaBase + ((realmIndex - 1) * tuning.RestoreManaPerRealm) + (roomOffset * tuning.RestoreManaPerRoom);
        return new RoomProgressionProfile(level, minBet, maxBet, betStep, minimumPot, contribution, xp, noBingoIngredient, cellReward, restoreReward);
    }
}

public sealed class IngredientRequirement
{
    public IngredientRequirement(string name, int required, string rarity, string description)
    {
        Name = name;
        Required = required;
        Rarity = rarity;
        Description = description;
    }

    public string Name { get; private set; }
    public int Required { get; private set; }
    public string Rarity { get; private set; }
    public string Description { get; private set; }
}

public static partial class RealmContentCatalog
{
    public static int ActivePrototypeRealmIndex { get; private set; }
    public static int ActivePrototypeRoomIndex { get; private set; }

    // AllRealms and UpcomingRealms live in RealmContentCatalog.Generated.cs, generated from the BMM Potions Google Sheet
    // (the current source of truth) by Tools > Bingo Magic Mayhem > Sync Realm Content From Sheet. Rarities come from the
    // sheet; room modes and progression are per-position (room 4 = Blackout). PotionsSheetCatalogTests checks both files.

    // Properties, not fields: static field order across partial files is undefined, so these must not run at type init.
    public static RealmDefinition SunpetalConservatory => AllRealms[0];

    // The 11th sheet realm, outside the current ten-realm launch set.
    public static RealmDefinition EverfrostVale => FindUpcomingRealm("Everfrost Vale");

    public static RealmDefinition FindUpcomingRealm(string name)
    {
        for (int index = 0; index < UpcomingRealms.Count; index++)
        {
            if (UpcomingRealms[index].Name == name)
            {
                return UpcomingRealms[index];
            }
        }

        return null;
    }

    public static RealmDefinition ActivePrototypeRealm => AllRealms[ActivePrototypeRealmIndex];
    public static RoomDefinition ActivePrototypeRoom => ActivePrototypeRealm.Rooms[ActivePrototypeRoomIndex];
    public static IEnumerable<RoomDefinition> AllRooms
    {
        get
        {
            for (int realmIndex = 0; realmIndex < AllRealms.Count; realmIndex++)
            {
                IReadOnlyList<RoomDefinition> rooms = AllRealms[realmIndex].Rooms;
                for (int roomIndex = 0; roomIndex < rooms.Count; roomIndex++)
                {
                    yield return rooms[roomIndex];
                }
            }
        }
    }

    public static void SetActivePrototypeRealm(int realmIndex)
    {
        if (realmIndex < 0 || realmIndex >= AllRealms.Count)
        {
            return;
        }

        ActivePrototypeRealmIndex = realmIndex;
        ActivePrototypeRoomIndex = 0;
    }

    public static void SetActivePrototypeRoom(int roomIndex)
    {
        if (roomIndex < 0 || roomIndex >= ActivePrototypeRealm.Rooms.Count)
        {
            return;
        }

        ActivePrototypeRoomIndex = roomIndex;
    }

    public static void SetActivePrototypeRoom(int realmIndex, int roomIndex)
    {
        SetActivePrototypeRealm(realmIndex);
        SetActivePrototypeRoom(roomIndex);
    }
}
