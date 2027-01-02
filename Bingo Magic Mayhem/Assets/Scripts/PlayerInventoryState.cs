using System.Collections.Generic;
using System;
using BingoMagicMayhem.Infrastructure;
using UnityEngine;

public sealed class PlayerInventoryState : IRoomProgressSource
{
    private const string SavePrefix = "BMM.Inventory.";
    private const string FreebieCodeRedeemedPrefix = SavePrefix + "FreebieCodeRedeemed.";
    // Tunable values come from EconomyTuning (Resources/config/economy_tuning.json); defaults match the old constants.
    private static int DefaultMana => EconomyTuning.Current.StartingInventory.Mana;
    private static int DefaultCrystals => EconomyTuning.Current.StartingInventory.Crystals;
    private static int DefaultClairvoyanceMinutes => EconomyTuning.Current.StartingInventory.ClairvoyanceMinutes;
    private static int DefaultSingleSigils => EconomyTuning.Current.StartingInventory.SingleSigils;
    private static int DefaultMultiSigils => EconomyTuning.Current.StartingInventory.MultiSigils;
    private static int DefaultPandoraSigils => EconomyTuning.Current.StartingInventory.PandoraSigils;
    private static int DefaultManaCauldronAmount => EconomyTuning.Current.ManaCauldron.StartingAmount;
    private static int DefaultManaCauldronCapacity => EconomyTuning.Current.ManaCauldron.Capacity;
    private static int BaseManaCauldronRefillAmount => EconomyTuning.Current.ManaCauldron.BaseRefill;
    private static int ManaCauldronRefillPerRestoredRoom => EconomyTuning.Current.ManaCauldron.RefillPerRestoredRoom;
    private static int ManaCauldronRefillSeconds => EconomyTuning.Current.ManaCauldron.RefillSeconds;
    private static int ClairvoyanceActivationMinutes => EconomyTuning.Current.PowerUps.ClairvoyanceActivationMinutes;
    // Season lengths are locked product rules (Docs/LOCKED_DECISIONS.md), not tuning.
    private const int AlbumSeasonDays = 90;
    private const int BookOfShadowsSetDays = 30;
    private static int DailyBonusBaseMana => EconomyTuning.Current.DailyBonus.BaseMana;
    private static int DailyBonusManaPerRestoredRoom => EconomyTuning.Current.DailyBonus.ManaPerRestoredRoom;
    private static int PrototypeDailyHelpRequestLimit => EconomyTuning.Current.Social.DailyHelpRequestLimit;
    private static int[] DailyBonusStreakSaveCosts => EconomyTuning.Current.DailyBonus.StreakSaveCrystalCosts;
    private PrototypeRewardGrant[] DailySpinPrototypeRewards => BuildDailySpinRewards();
    private static readonly DateTime PrototypeGlobalAlbumSeasonStartUtc = new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc);
    public static int GameplayPowerUpCrystalCost => EconomyTuning.Current.PowerUps.CrystalCost;
    // The rare timed pick. Unlike the standard sigils it is never in the normal bank, Pandora or bundle pools.
    public const string TelekineticSigilName = "Telekinetic Sigil";
    // LOCKED (product owner, 2027-01-02): only comes from purchased packages. It is left out of the list below on purpose,
    // so no bank offer, crystal purchase, prize square, Pandora or bundle can ever give one.
    // TODO(product): the name is a first idea, and the packages that hold it do not exist yet (Docs/OPEN_DECISIONS.md).
    public const string AstralProjectionSigilName = "Astral Projection Sigil";
    public static readonly GameplayPowerUpTuning[] GameplayPowerUps =
    {
        new GameplayPowerUpTuning("Single Sigil", 1, 0, 1, 16, true),
        new GameplayPowerUpTuning("Multi Sigil", 1, 0, 1, 12, true),
        new GameplayPowerUpTuning("Arcane Spark", 1, 0, 1, 8, true),
        new GameplayPowerUpTuning("Fortune Sigil", 1, 0, 1, 9, true),
        new GameplayPowerUpTuning("Wild Sigil", 2, 0, 1, 1, true),
        new GameplayPowerUpTuning("Presto Sigil", 1, 0, 1, 2, true),
        new GameplayPowerUpTuning("Pandora Sigil", 1, 0, 1, 5, false),
        new GameplayPowerUpTuning(TelekineticSigilName, 2, 0, 1, 1, false)
    };

    private readonly Dictionary<string, int> ingredients = new Dictionary<string, int>
    {
        { "Gilded Azalea Petals", 0 },
        { "Sunwarm Dewdrops", 0 },
        { "Honeyglow Pollen", 0 },
        { "Amberroot Shavings", 0 },
        { "Arboretum Heartseed", 0 }
    };

    private readonly Dictionary<string, int> cellRewards = new Dictionary<string, int>
    {
        { "Single Sigil", DefaultSingleSigils },
        { "Multi Sigil", DefaultMultiSigils },
        { "Pandora Sigil", DefaultPandoraSigils }
    };

    private readonly Dictionary<string, int> grimoireCardCopies = new Dictionary<string, int>();
    private readonly Dictionary<string, int> bookOfShadowsCardCopies = new Dictionary<string, int>();
    private readonly List<AwardedAlbumCardRecord> lastAwardedAlbumCards = new List<AwardedAlbumCardRecord>();

    public int Mana { get; private set; } = DefaultMana;
    public int Crystals { get; private set; } = DefaultCrystals;
    public int ClairvoyanceMinutes { get; private set; } = DefaultClairvoyanceMinutes;
    public float ActiveClairvoyanceSeconds { get; private set; }
    public long ActiveClairvoyanceExpiresAtTicks { get; private set; }
    public int PendingJackpotSpins { get; private set; }
    public int ManaCauldronAmount { get; private set; } = DefaultManaCauldronAmount;
    public int ManaCauldronCapacity { get; private set; } = DefaultManaCauldronCapacity;
    public long ManaCauldronNextFillAtTicks { get; private set; }
    // Seasons run back to back for everyone from the global start date, reusing the same sets.
    // TODO(product): swap in new sets per season once they exist (Docs/OPEN_DECISIONS.md, Album / Cards).
    public static Func<DateTime> AlbumClock = () => DateTime.UtcNow;
    private static int CurrentAlbumSeasonIndex => Math.Max(0, (int)Math.Floor((AlbumClock() - PrototypeGlobalAlbumSeasonStartUtc).TotalDays / AlbumSeasonDays));
    private static DateTime AlbumSeasonStartUtc => PrototypeGlobalAlbumSeasonStartUtc.AddDays(CurrentAlbumSeasonIndex * AlbumSeasonDays);
    // The season the saved cards belong to. When the clock moves past it, the albums start over.
    private int albumSeasonIndex;
    public string AlbumSeasonNotice { get; private set; } = "";
    public bool BookOfShadowsPurchased { get; private set; } = true;
    public int JokerWildCards { get; private set; }
    // Daily Bonus / Daily Spin rules and dates live in DailyRewardsState; the inventory pays and grants rewards.
    private readonly DailyRewardsState daily = new DailyRewardsState();
    public int DailyBonusStreak => daily.BonusStreak;
    public string LastDailyBonusClaimDate => daily.LastBonusClaimDate;
    public int DailyBonusStreakSaveUses => daily.StreakSaveUses;
    public string LastDailySpinClaimDate => daily.LastSpinClaimDate;
    public string LastSocialHelpRequestDate { get; private set; } = "";
    public int SocialHelpRequestsUsedToday { get; private set; }
    public int CurrentRoomJackpotPot { get; private set; } = RoomProgressionProfile.LevelOne.MinimumJackpotPot;
    public bool ActiveRoomRestored { get; private set; }
    public bool AutoDropPowerUps { get; private set; }
    public IReadOnlyList<AwardedAlbumCardRecord> LastAwardedAlbumCards => lastAwardedAlbumCards;

    private RoomProgressionProfile ActiveProgression => RealmContentCatalog.ActivePrototypeRoom.Progression;

    public struct GameplayPowerUpTuning
    {
        public readonly string Name;
        public readonly int MinCards;
        public readonly int MinBet;
        public readonly int MinLevel;
        public readonly int BankWeight;
        public readonly bool CanDropFromPandora;

        public GameplayPowerUpTuning(string name, int minCards, int minBet, int minLevel, int bankWeight, bool canDropFromPandora)
        {
            Name = name;
            MinCards = minCards;
            MinBet = minBet;
            MinLevel = minLevel;
            BankWeight = bankWeight;
            CanDropFromPandora = canDropFromPandora;
        }
    }

    public bool IsRoomRestored(RoomDefinition room)
    {
        return DurablePrefs.GetInt(GetRoomRestoreKey(room), 0) == 1;
    }

    public int GetRestoredRoomCount()
    {
        int restoredCount = 0;
        foreach (RoomDefinition room in RealmContentCatalog.AllRooms)
        {
            if (IsRoomRestored(room))
            {
                restoredCount++;
            }
        }

        return restoredCount;
    }

    // Restored potions, each counted as its realm number: later potions are harder to make and worth more.
    private int GetPotionStrength()
    {
        int strength = 0;
        IReadOnlyList<RealmDefinition> realms = RealmContentCatalog.AllRealms;
        for (int index = 0; index < realms.Count; index++)
        {
            foreach (RoomDefinition room in realms[index].Rooms)
            {
                strength += IsRoomRestored(room) ? index + 1 : 0;
            }
        }

        return strength;
    }

    private int GetScaledDailyMana()
    {
        return DailyBonusBaseMana + GetPotionStrength() * DailyBonusManaPerRestoredRoom;
    }

    // Mana prizes grow with restored potions by the same factor as the Daily Bonus, in steps of 5.
    private int GrowWithPotions(int mana)
    {
        int scaled = GetScaledDailyMana();
        return scaled <= DailyBonusBaseMana ? mana : (int)(((long)mana * scaled / DailyBonusBaseMana + 4) / 5 * 5);
    }

    // Call whenever a restore flag changes. Kept in a field because the cauldron is checked every frame.
    private void RefreshManaCauldronCapacity()
    {
        ManaCauldronCapacity = DefaultManaCauldronCapacity + GetPotionStrength() * EconomyTuning.Current.ManaCauldron.CapacityPerRestoredRoom;
        ManaCauldronAmount = Mathf.Min(ManaCauldronAmount, ManaCauldronCapacity);
        if (ManaCauldronAmount < ManaCauldronCapacity && ManaCauldronNextFillAtTicks <= 0L)
        {
            ManaCauldronNextFillAtTicks = DateTime.UtcNow.AddSeconds(ManaCauldronRefillSeconds).Ticks; // was full; brew again
        }
    }

    public void ReconcileSequentialRoomRestores()
    {
        bool repaired = false;
        IReadOnlyList<RealmDefinition> realms = RealmContentCatalog.AllRealms;
        for (int realmIndex = 0; realmIndex < realms.Count; realmIndex++)
        {
            // Room Controls set rooms out of order on purpose; leave those realms as the tester arranged them.
            if (HasRoomStateOverride(realms[realmIndex]))
            {
                continue;
            }

            IReadOnlyList<RoomDefinition> rooms = realms[realmIndex].Rooms;
            int furthestRestoredRoom = -1;
            for (int roomIndex = 0; roomIndex < rooms.Count; roomIndex++)
            {
                if (IsRoomRestored(rooms[roomIndex]))
                {
                    furthestRestoredRoom = roomIndex;
                }
            }

            // Older prototype saves could record a later room without its predecessors.
            // Preserve that earned progress by completing the missing earlier links.
            for (int roomIndex = 0; roomIndex < furthestRestoredRoom; roomIndex++)
            {
                if (IsRoomRestored(rooms[roomIndex]))
                {
                    continue;
                }

                DurablePrefs.SetInt(GetRoomRestoreKey(rooms[roomIndex]), 1);
                repaired = true;
            }
        }

        if (repaired)
        {
            DurablePrefs.Save();
            RefreshActiveRoomState();
        }
    }

    public int GetManaCauldronHourlyRefillAmount()
    {
        int scaledAmount = BaseManaCauldronRefillAmount + GetPotionStrength() * ManaCauldronRefillPerRestoredRoom;
        return Mathf.Clamp(scaledAmount, 0, ManaCauldronCapacity);
    }

    // The room with the bet range this player's rank allows.
    public RoomProgressionProfile GetPlayerProgression(RoomDefinition room)
    {
        return room.Progression.WithMaxBetPercent(CurrentRank.MaxBetPercent);
    }

    public int GetSavedManaBetForRoom(RoomDefinition room)
    {
        int savedBet = DurablePrefs.GetInt(GetRoomManaBetKey(room), room.Progression.MinManaBet);
        return RoomBet.Clamp(savedBet, GetPlayerProgression(room));
    }

    public int GetSavedManaBetForActiveRoom()
    {
        return GetSavedManaBetForRoom(RealmContentCatalog.ActivePrototypeRoom);
    }

    public void SaveManaBetForActiveRoom(int manaBetPerCard)
    {
        RoomDefinition room = RealmContentCatalog.ActivePrototypeRoom;
        int clampedBet = RoomBet.Clamp(manaBetPerCard, GetPlayerProgression(room));
        DurablePrefs.SetInt(GetRoomManaBetKey(room), clampedBet);
        DurablePrefs.Save();
    }

    // False until Load() runs. Save() is refused before then so default values can never overwrite saved progress.
    public bool IsLoaded { get; private set; }

    public void Load()
    {
        IsLoaded = true;
        MigrateRoomKeysToIds();
        StartLevelPrizesIfNew();
        Mana =DurablePrefs.GetInt(SavePrefix + "Mana", Mana);
        Crystals = DurablePrefs.GetInt(SavePrefix + "Crystals", Crystals);
        ClairvoyanceMinutes = DurablePrefs.GetInt(SavePrefix + "ClairvoyanceMinutes", ClairvoyanceMinutes);
        ActiveClairvoyanceSeconds = DurablePrefs.GetFloat(SavePrefix + "ActiveClairvoyanceSeconds", ActiveClairvoyanceSeconds);
        if (!long.TryParse(DurablePrefs.GetString(SavePrefix + "ActiveClairvoyanceExpiresAtTicks", "0"), out long savedExpiryTicks))
        {
            savedExpiryTicks = 0L;
        }

        ActiveClairvoyanceExpiresAtTicks = savedExpiryTicks;
        SyncTimedPowerUpsFromClock();
        PendingJackpotSpins = DurablePrefs.GetInt(SavePrefix + "PendingJackpotSpins", PendingJackpotSpins);
        ManaCauldronAmount = Mathf.Max(0, DurablePrefs.GetInt(SavePrefix + "ManaCauldronAmount", ManaCauldronAmount));
        if (!long.TryParse(DurablePrefs.GetString(SavePrefix + "ManaCauldronNextFillAtTicks", "0"), out long cauldronTicks))
        {
            cauldronTicks = 0L;
        }

        ManaCauldronNextFillAtTicks = cauldronTicks;
        RefreshManaCauldronCapacity();
        SyncManaCauldronFromClock();
        BookOfShadowsPurchased = DurablePrefs.GetInt(SavePrefix + "BookOfShadowsPurchased", BookOfShadowsPurchased ? 1 : 0) == 1;
        JokerWildCards = DurablePrefs.GetInt(SavePrefix + "JokerWildCards", JokerWildCards);
        daily.Load();
        LastSocialHelpRequestDate = DurablePrefs.GetString(SavePrefix + "LastSocialHelpRequestDate", LastSocialHelpRequestDate);
        SocialHelpRequestsUsedToday = DurablePrefs.GetInt(SavePrefix + "SocialHelpRequestsUsedToday", SocialHelpRequestsUsedToday);
        SyncSocialHelpRequestDate();
        AutoDropPowerUps = DurablePrefs.GetInt(SavePrefix + "AutoDropPowerUps", AutoDropPowerUps ? 1 : 0) == 1;
        LoadActiveRoomJackpotPot();
        ActiveRoomRestored = IsRoomRestored(RealmContentCatalog.ActivePrototypeRoom);

        LoadRoomIngredients();

        LoadCellRewards();
        LoadAlbumCards();

        // Saves from before seasons restarted have no season key; any cards in them came from the first season.
        bool hasCards = grimoireCardCopies.Count > 0 || bookOfShadowsCardCopies.Count > 0;
        albumSeasonIndex = DurablePrefs.GetInt(SavePrefix + "AlbumSeasonIndex", hasCards ? 0 : CurrentAlbumSeasonIndex);
        AlbumSeasonNotice = DurablePrefs.GetString(SavePrefix + "AlbumSeasonNotice", "");
        StartNewAlbumSeasonIfDue();
        CollectPrizesLeftByLastSession();
    }

    public void RefreshActiveRoomState()
    {
        ActiveRoomRestored = IsRoomRestored(RealmContentCatalog.ActivePrototypeRoom);
        LoadActiveRoomJackpotPot();
        LoadRoomIngredients();
        RefreshManaCauldronCapacity();
    }

    public void Save()
    {
        if (!IsLoaded)
        {
            // Startup loads after an await; the per-frame power-up tick used to save defaults over real progress here.
            Debug.LogWarning("Skipped inventory save before the saved inventory was loaded.");
            return;
        }

        DurablePrefs.SetInt(SavePrefix + "Mana", Mana);
        DurablePrefs.SetInt(SavePrefix + "Crystals", Crystals);
        DurablePrefs.SetInt(SavePrefix + "ClairvoyanceMinutes", ClairvoyanceMinutes);
        DurablePrefs.SetFloat(SavePrefix + "ActiveClairvoyanceSeconds", ActiveClairvoyanceSeconds);
        DurablePrefs.SetString(SavePrefix + "ActiveClairvoyanceExpiresAtTicks", ActiveClairvoyanceExpiresAtTicks.ToString());
        DurablePrefs.SetInt(SavePrefix + "PendingJackpotSpins", PendingJackpotSpins);
        DurablePrefs.SetInt(SavePrefix + "ManaCauldronAmount", ManaCauldronAmount);
        DurablePrefs.SetString(SavePrefix + "ManaCauldronNextFillAtTicks", ManaCauldronNextFillAtTicks.ToString());
        DurablePrefs.SetInt(SavePrefix + "BookOfShadowsPurchased", BookOfShadowsPurchased ? 1 : 0);
        DurablePrefs.SetInt(SavePrefix + "JokerWildCards", JokerWildCards);
        DurablePrefs.SetInt(SavePrefix + "AlbumSeasonIndex", albumSeasonIndex);
        DurablePrefs.SetString(SavePrefix + "AlbumSeasonNotice", AlbumSeasonNotice);
        daily.Write();
        DurablePrefs.SetString(SavePrefix + "LastSocialHelpRequestDate", LastSocialHelpRequestDate);
        DurablePrefs.SetInt(SavePrefix + "SocialHelpRequestsUsedToday", SocialHelpRequestsUsedToday);
        DurablePrefs.SetInt(SavePrefix + "AutoDropPowerUps", AutoDropPowerUps ? 1 : 0);
        DurablePrefs.SetInt(GetRoomJackpotPotKey(RealmContentCatalog.ActivePrototypeRoom), Mathf.Max(ActiveProgression.MinimumJackpotPot, CurrentRoomJackpotPot));
        DurablePrefs.SetInt(GetRoomRestoreKey(RealmContentCatalog.ActivePrototypeRoom), ActiveRoomRestored ? 1 : 0);

        SaveRoomIngredients();

        SaveCellRewards();
        SaveAlbumCards();

        DurablePrefs.Save();
    }

    public void ResetToDefaults()
    {
        Mana = DefaultMana;
        Crystals = DefaultCrystals;
        ClairvoyanceMinutes = DefaultClairvoyanceMinutes;
        ActiveClairvoyanceSeconds = 0f;
        ActiveClairvoyanceExpiresAtTicks = 0L;
        PendingJackpotSpins = 0;
        ManaCauldronAmount = DefaultManaCauldronAmount;
        ManaCauldronCapacity = DefaultManaCauldronCapacity;
        ManaCauldronNextFillAtTicks = DateTime.UtcNow.AddSeconds(ManaCauldronRefillSeconds).Ticks;
        albumSeasonIndex = CurrentAlbumSeasonIndex;
        AlbumSeasonNotice = "";
        BookOfShadowsPurchased = true;
        JokerWildCards = 0;
        daily.Reset();
        LastSocialHelpRequestDate = "";
        SocialHelpRequestsUsedToday = 0;
        AutoDropPowerUps = false;
        CurrentRoomJackpotPot = ActiveProgression.MinimumJackpotPot;
        ActiveRoomRestored = false;

        ingredients.Clear();
        ingredients["Gilded Azalea Petals"] = 0;
        ingredients["Sunwarm Dewdrops"] = 0;
        ingredients["Honeyglow Pollen"] = 0;
        ingredients["Amberroot Shavings"] = 0;
        ingredients["Arboretum Heartseed"] = 0;
        cellRewards.Clear();
        grimoireCardCopies.Clear();
        bookOfShadowsCardCopies.Clear();
        SeedStarterPowerUps();

        ClearSavedKeys();
        Save();
    }

    public void ResetRoomProgressKeepingInventory()
    {
        ForgetUnclaimedPrizes();
        ClearRoomRestoreKeys();
        ClearRoomIngredientKeys();
        ClearRoomJackpotPotKeys();
        ClearRoomManaBetKeys();

        ingredients.Clear();
        IReadOnlyList<IngredientRequirement> requirements = RealmContentCatalog.ActivePrototypeRoom.Ingredients;
        for (int index = 0; index < requirements.Count; index++)
        {
            ingredients[requirements[index].Name] = 0;
        }

        CurrentRoomJackpotPot = ActiveProgression.MinimumJackpotPot;
        ActiveRoomRestored = false;
        Save();
    }

    public void SetSunpetalMixedStateForTesting()
    {
        IReadOnlyList<RoomDefinition> rooms = RealmContentCatalog.SunpetalConservatory.Rooms;
        for (int roomIndex = 0; roomIndex < rooms.Count; roomIndex++)
        {
            RoomDefinition room = rooms[roomIndex];
            DurablePrefs.DeleteKey(GetRoomRestoreKey(room));
            IReadOnlyList<IngredientRequirement> requirements = room.Ingredients;
            for (int requirementIndex = 0; requirementIndex < requirements.Count; requirementIndex++)
            {
                DurablePrefs.DeleteKey(SavePrefix + "Ingredient." + requirements[requirementIndex].Name);
            }
        }

        DurablePrefs.SetInt(GetRoomRestoreKey(rooms[0]), 1);
        IReadOnlyList<IngredientRequirement> previewRequirements = rooms[1].Ingredients;
        for (int index = 0; index < previewRequirements.Count; index++)
        {
            IngredientRequirement requirement = previewRequirements[index];
            int previewCount = Mathf.Max(1, requirement.Required / 2);
            DurablePrefs.SetInt(SavePrefix + "Ingredient." + requirement.Name, previewCount);
        }

        DurablePrefs.Save();
        RefreshActiveRoomState();
    }

    public void UnlockRealmForTesting(int realmIndex)
    {
        if (realmIndex <= 0 || realmIndex >= RealmContentCatalog.AllRealms.Count)
        {
            return;
        }

        // A realm unlocks only when every room of the realm before it is restored (RealmProgression.IsRealmComplete),
        // so restore them all, not just the last one.
        IReadOnlyList<RoomDefinition> previousRooms = RealmContentCatalog.AllRealms[realmIndex - 1].Rooms;
        for (int index = 0; index < previousRooms.Count; index++)
        {
            DurablePrefs.SetInt(GetRoomRestoreKey(previousRooms[index]), 1);
        }

        ActiveRoomRestored = IsRoomRestored(RealmContentCatalog.ActivePrototypeRoom);
        RefreshManaCauldronCapacity();
        DurablePrefs.Save();
    }

    // Prototype Settings > Room Controls. See RoomAccessRules for how overrides combine with normal progression.
    public RoomStateOverride GetRoomStateOverride(RoomDefinition room)
    {
        int value = DurablePrefs.GetInt(GetRoomStateOverrideKey(room), 0);
        return value >= (int)RoomStateOverride.Locked && value <= (int)RoomStateOverride.Complete
            ? (RoomStateOverride)value
            : RoomStateOverride.None;
    }

    public bool HasRoomStateOverride(RealmDefinition realm)
    {
        IReadOnlyList<RoomDefinition> rooms = realm.Rooms;
        for (int index = 0; index < rooms.Count; index++)
        {
            if (GetRoomStateOverride(rooms[index]) != RoomStateOverride.None)
            {
                return true;
            }
        }

        return false;
    }

    public void SetRoomStateForTesting(RoomDefinition room, RoomProgressState state)
    {
        // Persist in-memory state first: Save() writes ActiveRoomRestored over the active room's restore flag.
        Save();
        DurablePrefs.SetInt(GetRoomStateOverrideKey(room), (int)RoomAccessRules.ToOverride(state));
        if (state == RoomProgressState.Complete)
        {
            DurablePrefs.SetInt(GetRoomRestoreKey(room), 1);
        }
        else
        {
            DurablePrefs.DeleteKey(GetRoomRestoreKey(room));
        }

        DurablePrefs.Save();
        RefreshActiveRoomState();
    }

    // Drops overrides and restore flags for one realm so it follows normal progression from scratch.
    public void ClearRoomStatesForTesting(RealmDefinition realm)
    {
        Save();
        IReadOnlyList<RoomDefinition> rooms = realm.Rooms;
        for (int index = 0; index < rooms.Count; index++)
        {
            DurablePrefs.DeleteKey(GetRoomStateOverrideKey(rooms[index]));
            DurablePrefs.DeleteKey(GetRoomRestoreKey(rooms[index]));
        }

        DurablePrefs.Save();
        RefreshActiveRoomState();
    }

    public bool TrySpendMana(int amount)
    {
        if (amount <= 0)
        {
            return true;
        }

        if (Mana < amount)
        {
            return false;
        }

        Mana -= amount;
        Save();
        return true;
    }

    // Only the part of a bet every rank can make grows the pot (LOCKED: rank must not improve jackpot values).
    public void ContributeRoomJackpotFromEntry(int cardCount, int manaBetPerCard)
    {
        int manaSpent = RoomBet.EntryCost(cardCount, Mathf.Min(manaBetPerCard, ActiveProgression.MaxManaBet));
        if (manaSpent <= 0)
        {
            return;
        }

        int contribution = Mathf.Max(1, Mathf.RoundToInt(manaSpent * ActiveProgression.JackpotContributionRate));
        CurrentRoomJackpotPot = Mathf.Max(ActiveProgression.MinimumJackpotPot, CurrentRoomJackpotPot + contribution);
        Save();
    }

    public bool CanAffordMana(int amount)
    {
        return amount <= Mana;
    }

    public bool TrySpendCrystals(int amount)
    {
        if (amount <= 0)
        {
            return true;
        }

        if (Crystals < amount)
        {
            return false;
        }

        Crystals -= amount;
        Save();
        return true;
    }

    public bool CanCollectManaCauldron()
    {
        return ManaCauldronAmount > 0;
    }

    public int CollectManaCauldron()
    {
        int collected = ManaCauldronAmount;
        if (collected <= 0)
        {
            return 0;
        }

        ManaCauldronAmount = 0;
        ManaCauldronNextFillAtTicks = DateTime.UtcNow.AddSeconds(ManaCauldronRefillSeconds).Ticks;
        AddMana(collected);
        Save();
        return collected;
    }

    // The player level lives in BingoRewardTracker; the game connects it here so rewards can follow the player's rank.
    public Func<int> LevelSource = () => 1;
    public Func<int> RankSource; // null = the rank that level-ups alone give
    private int CurrentRankIndex => RankSource != null ? RankSource() : BingoRewardTracker.GetRankIndexForLevel(LevelSource());
    private EconomyTuning.PlayerRankEntry CurrentRank => EconomyTuning.Current.PlayerRanks[CurrentRankIndex];
    private const string RankGiftsClaimedKey = SavePrefix + "RankGiftsClaimed"; // one bit per rank

    // Only for the reward sources listed on EconomyTuning.PlayerRanks. Rounds up, so small rewards still grow.
    public int WithRankBonus(int amount)
    {
        return amount + (int)((Math.Max(0, amount) * (long)CurrentRank.BonusPercent + 99) / 100);
    }

    public AlbumRewardDefinition WithRankBonus(AlbumRewardDefinition reward)
    {
        return new AlbumRewardDefinition(WithRankBonus(reward.Mana), WithRankBonus(reward.Crystals), reward.PowerUps, reward.ClairvoyanceHours, reward.Note);
    }

    public bool IsRankGiftClaimed(int rankIndex)
    {
        return (DurablePrefs.GetInt(RankGiftsClaimedKey, 0) & (1 << rankIndex)) != 0;
    }

    public bool CanClaimRankGift(int rankIndex)
    {
        EconomyTuning.PlayerRankEntry rank = EconomyTuning.Current.PlayerRanks[rankIndex];
        return rankIndex <= CurrentRankIndex && !IsRankGiftClaimed(rankIndex) && rank.GiftMana + rank.GiftCrystals + rank.GiftPowerUps > 0;
    }

    // The lowest rank with a gift waiting, or -1.
    public int GetWaitingRankGift()
    {
        for (int index = 0; index <= CurrentRankIndex; index++)
        {
            if (CanClaimRankGift(index))
            {
                return index;
            }
        }

        return -1;
    }

    public bool TryClaimRankGift(int rankIndex)
    {
        if (!CanClaimRankGift(rankIndex))
        {
            return false;
        }

        EconomyTuning.PlayerRankEntry rank = EconomyTuning.Current.PlayerRanks[rankIndex];
        DurablePrefs.SetInt(RankGiftsClaimedKey, DurablePrefs.GetInt(RankGiftsClaimedKey, 0) | (1 << rankIndex));
        AddMana(rank.GiftMana);
        AddCrystals(rank.GiftCrystals);
        AwardPowerUpBundle(rank.GiftPowerUps);
        Save();
        return true;
    }

    // ---- Level-up prizes ----

    private const string LevelPrizePaidKey = SavePrefix + "LevelPrizePaid"; // the last level whose prize was collected

    // The level whose prize is waiting, or 0. Saved, so closing the game before collecting does not lose it.
    public int GetWaitingLevelPrize()
    {
        int next = DurablePrefs.GetInt(LevelPrizePaidKey, LevelSource()) + 1;
        return next <= LevelSource() ? next : 0;
    }

    // Ranks move with rank points, so a rank-up can come from a streak as well as from a level-up.
    private const string RankCelebratedKey = SavePrefix + "RankCelebrated"; // the last rank the player has been shown

    private int LastCelebratedRank => DurablePrefs.GetInt(RankCelebratedKey, CurrentRankIndex);

    // The rank waiting to be celebrated, or 0 (everyone starts at rank 0).
    public int GetWaitingRankUp()
    {
        int next = LastCelebratedRank + 1;
        return next <= CurrentRankIndex ? next : 0;
    }

    public bool HasWaitingCelebration => GetWaitingLevelPrize() != 0 || GetWaitingRankUp() != 0;

    // Prizes start with the next level gained: levels and ranks reached before prizes existed are not celebrated again.
    private void StartLevelPrizesIfNew()
    {
        if (!DurablePrefs.HasKey(RankCelebratedKey))
        {
            DurablePrefs.SetInt(RankCelebratedKey, CurrentRankIndex);
        }

        if (!DurablePrefs.HasKey(LevelPrizePaidKey))
        {
            SetLevelPrizePaid(LevelSource());
        }
    }

    public void SetLevelPrizePaid(int level)
    {
        DurablePrefs.SetInt(LevelPrizePaidKey, level);
        DurablePrefs.Save();
    }

    // Everything the next celebration gives: a level-up prize, a rank gift, or both together.
    public LevelPrize GetWaitingPrize()
    {
        int level = GetWaitingLevelPrize();
        int rankUp = GetWaitingRankUp();
        LevelPrize prize = new LevelPrize
        {
            Level = level != 0 ? level : LevelSource(),
            IsLevelUp = level != 0,
            IsRankUp = rankUp != 0,
            RankIndex = rankUp != 0 ? rankUp : LastCelebratedRank
        };
        if (prize.IsLevelUp)
        {
            EconomyTuning.PlayerLevelSettings tuning = EconomyTuning.Current.PlayerLevels;
            prize.Mana = GrowWithPotions(tuning.PrizeManaBase + tuning.PrizeManaPerLevel * level);
            prize.Crystals = tuning.PrizeCrystals + level / Math.Max(1, tuning.PrizeLevelsPerExtraCrystal);
            prize.PowerUps = tuning.PrizePowerUps + level / Math.Max(1, tuning.PrizeLevelsPerExtraPowerUp);
            // Already added when the level was reached; shown here so the player sees where rank comes from.
            prize.RankPoints = EconomyTuning.Current.PlayerRanks[LastCelebratedRank].PointsPerLevel;
        }

        if (prize.IsRankUp && CanClaimRankGift(rankUp))
        {
            EconomyTuning.PlayerRankEntry rank = EconomyTuning.Current.PlayerRanks[rankUp];
            prize.Mana += rank.GiftMana;
            prize.Crystals += rank.GiftCrystals;
            prize.PowerUps += rank.GiftPowerUps;
        }

        return prize;
    }

    public bool TryClaimWaitingPrize()
    {
        if (!HasWaitingCelebration)
        {
            return false;
        }

        LevelPrize prize = GetWaitingPrize();
        if (prize.IsLevelUp)
        {
            DurablePrefs.SetInt(LevelPrizePaidKey, prize.Level);
        }

        if (prize.IsRankUp)
        {
            if (CanClaimRankGift(prize.RankIndex))
            {
                DurablePrefs.SetInt(RankGiftsClaimedKey, DurablePrefs.GetInt(RankGiftsClaimedKey, 0) | (1 << prize.RankIndex));
            }

            DurablePrefs.SetInt(RankCelebratedKey, prize.RankIndex);
        }

        AddMana(prize.Mana);
        AddCrystals(prize.Crystals);
        AwardPowerUpBundle(prize.PowerUps);
        Save();
        return true;
    }

    public bool CanClaimDailyBonus() => daily.CanClaimBonus();

    public bool HasMissedDailyBonusStreak() => daily.HasMissedStreak();

    public int GetDailyBonusStreakSaveCost() => daily.GetStreakSaveCost(DailyBonusStreakSaveCosts);

    public bool CanUseDailyBonusStreakSave()
    {
        return HasMissedDailyBonusStreak() && Crystals >= GetDailyBonusStreakSaveCost();
    }

    public string GetDailyBonusStreakSaveSummary()
    {
        if (!HasMissedDailyBonusStreak())
        {
            return "Streak protected";
        }

        int cost = GetDailyBonusStreakSaveCost();
        return cost <= 0 ? "Save this streak free" : $"Save this streak for {cost} Crystals";
    }

    public bool TryUseDailyBonusStreakSave()
    {
        if (!HasMissedDailyBonusStreak())
        {
            return false;
        }

        int cost = GetDailyBonusStreakSaveCost();
        if (Crystals < cost)
        {
            return false;
        }

        Crystals -= cost;
        daily.RegisterStreakSave();
        Save();
        return true;
    }

    public int GetDailyBonusDisplayDay() => daily.GetDisplayDay();

    public int GetNextDailyBonusChestDay() => daily.GetNextChestDay();

    public string GetDailyBonusClaimStateText() => daily.GetBonusClaimStateText();

    public DailyBonusRewardDefinition GetDailyBonusRewardForDay(int day)
    {
        int scaledMana = GetScaledDailyMana();
        EconomyTuning.DailyBonusDayEntry[] days = EconomyTuning.Current.DailyBonus.Days;
        if (days == null || days.Length == 0)
        {
            return DailyBonusRewardDefinition.Empty;
        }

        EconomyTuning.DailyBonusDayEntry entry = days[Mathf.Clamp(day, 1, days.Length) - 1];
        int mana = WithRankBonus(GrowWithPotions(entry.Mana) + (entry.AddScaledMana ? scaledMana : 0)) + CurrentRank.DailyMana;
        return new DailyBonusRewardDefinition(day, mana, entry.Crystals, entry.ItemName ?? "", entry.ItemQuantity, entry.Label ?? "");
    }

    private PrototypeRewardGrant[] BuildDailySpinRewards()
    {
        EconomyTuning.DailySpinRewardEntry[] entries = EconomyTuning.Current.DailySpinRewards ?? Array.Empty<EconomyTuning.DailySpinRewardEntry>();
        PrototypeRewardGrant[] grants = new PrototypeRewardGrant[entries.Length];
        for (int index = 0; index < entries.Length; index++)
        {
            EconomyTuning.DailySpinRewardEntry entry = entries[index];
            List<PrototypeRewardItem> items = new List<PrototypeRewardItem>();
            if (!string.IsNullOrEmpty(entry.ItemName) && entry.ItemQuantity > 0)
            {
                items.Add(new PrototypeRewardItem(entry.ItemName, entry.ItemQuantity));
            }

            grants[index] = new PrototypeRewardGrant("Daily Spin", WithRankBonus(GrowWithPotions(entry.Mana)), entry.Crystals, 0, 0, items);
        }

        return grants;
    }

    public DailyBonusRewardDefinition GetNextDailyBonusReward()
    {
        return GetDailyBonusRewardForDay(GetDailyBonusDisplayDay());
    }

    public DailyBonusRewardDefinition ClaimDailyBonus()
    {
        if (!CanClaimDailyBonus())
        {
            return DailyBonusRewardDefinition.Empty;
        }

        lastAwardedAlbumCards.Clear(); // the reveal shows only this bonus
        int cycleDay = daily.RegisterBonusClaim();
        DailyBonusRewardDefinition reward = GetDailyBonusRewardForDay(cycleDay);
        ApplyDailyBonusReward(reward);
        Save();
        return reward;
    }

    public bool CanClaimDailySpin() => daily.CanClaimSpin();

    public string GetDailySpinClaimStateText() => daily.GetSpinClaimStateText();

    public IReadOnlyList<PrototypeRewardGrant> GetDailySpinPrototypeRewards()
    {
        return DailySpinPrototypeRewards;
    }

    public PrototypeRewardGrant ClaimDailySpin()
    {
        if (!CanClaimDailySpin())
        {
            return new PrototypeRewardGrant("Daily Spin", 0, 0, 0, 0, new List<PrototypeRewardItem>());
        }

        PrototypeRewardGrant[] rewards = DailySpinPrototypeRewards;
        PrototypeRewardGrant reward = rewards[UnityEngine.Random.Range(0, rewards.Length)];
        ApplyRewardGrant(reward);
        daily.RegisterSpinClaim();
        Save();
        return reward;
    }

    public void DevResetDailySpinClaim() => daily.DevResetSpinClaim();

    // QA: marks the last Daily Bonus claim as yesterday, so today is claimable and the streak advances one day.
    public void DevAdvanceDailyBonusDay()
    {
        daily.DevAdvanceBonusDay();
        Save();
    }

    // QA: back to a never-claimed Daily Bonus, including the streak and streak-save cost ladder.
    public void DevResetDailyBonusStreak()
    {
        daily.DevResetBonusStreak();
        Save();
    }

    public void DevResetSocialHelpRequests()
    {
        SocialHelpRequestsUsedToday = 0;
        Save();
    }

    // QA: tops the active room's ingredients up to its potion requirement so the restore flow can be tested quickly.
    public void DevFillActiveRoomIngredients()
    {
        IReadOnlyList<IngredientRequirement> requirements = RealmContentCatalog.ActivePrototypeRoom.Ingredients;
        for (int index = 0; index < requirements.Count; index++)
        {
            IngredientRequirement requirement = requirements[index];
            ingredients[requirement.Name] = Mathf.Max(GetIngredientCount(requirement.Name), requirement.Required);
        }

        Save();
    }

    public string GetManaCauldronCountdownText()
    {
        SyncManaCauldronFromClock();
        if (ManaCauldronAmount >= ManaCauldronCapacity)
        {
            return "Full - ready to collect";
        }

        if (ManaCauldronNextFillAtTicks <= 0L)
        {
            return "Refill pending";
        }

        return $"Next fill in {GetManaCauldronRemainingTimeText()}";
    }

    public string GetManaCauldronRemainingTimeText()
    {
        if (ManaCauldronNextFillAtTicks <= 0L)
        {
            return "--";
        }

        TimeSpan remaining = new DateTime(ManaCauldronNextFillAtTicks, DateTimeKind.Utc) - DateTime.UtcNow;
        if (remaining.TotalSeconds <= 0)
        {
            return "now";
        }

        int hours = Mathf.FloorToInt((float)remaining.TotalHours);
        int minutes = remaining.Minutes;
        int seconds = remaining.Seconds;
        if (hours > 0)
        {
            return $"{hours}h {minutes:00}m";
        }

        return $"{minutes:00}m {seconds:00}s";
    }

    public bool TickManaCauldron()
    {
        int previousAmount = ManaCauldronAmount;
        long previousTicks = ManaCauldronNextFillAtTicks;
        SyncManaCauldronFromClock();
        return previousAmount != ManaCauldronAmount || previousTicks != ManaCauldronNextFillAtTicks;
    }

    // Only ever moves forward, so setting a device clock back does not wipe cards.
    public bool StartNewAlbumSeasonIfDue()
    {
        if (CurrentAlbumSeasonIndex <= albumSeasonIndex)
        {
            return false;
        }

        StartNewAlbumSeason();
        return true;
    }

    // Pays anything earned but unclaimed, turns extra Grimoire copies into Joker Wilds (LOCKED), then empties both albums.
    // TODO(product): Book of Shadows stays purchased across seasons until its purchase rules are decided.
    public void StartNewAlbumSeason()
    {
        int rewardsCollected = 0;
        foreach (GrimoireEntryDefinition entry in CardAlbumCatalog.GrimoireOneEntries)
        {
            rewardsCollected += TryClaimGrimoireEntryReward(entry) ? 1 : 0;
        }

        foreach (BookOfShadowsSetDefinition set in CardAlbumCatalog.BookOfShadowsSets)
        {
            foreach (BookOfShadowsEntryDefinition entry in set.Entries)
            {
                rewardsCollected += TryClaimBookOfShadowsEntryReward(entry) ? 1 : 0;
            }
        }

        int cardsCleared = GetOwnedGrimoireCardCount() + GetOwnedBookOfShadowsCardCount();
        int wildsBefore = JokerWildCards;
        rewardsCollected += TryClaimGrimoireCompletionReward() ? 1 : 0;
        rewardsCollected += TryClaimBookOfShadowsCompletionReward() ? 1 : 0;
        ConvertGrimoireDuplicatesToJokerWilds();
        int wildsGained = JokerWildCards - wildsBefore;

        grimoireCardCopies.Clear();
        bookOfShadowsCardCopies.Clear();
        ClearAlbumCardKeys();
        ClearAlbumRewardClaimKeys();
        albumSeasonIndex = Math.Max(albumSeasonIndex, CurrentAlbumSeasonIndex);
        AlbumSeasonNotice = cardsCleared > 0 ? BuildAlbumSeasonNotice(wildsGained, rewardsCollected) : "";
        Save();
    }

    public void ClearAlbumSeasonNotice()
    {
        if (AlbumSeasonNotice.Length > 0)
        {
            AlbumSeasonNotice = "";
            Save();
        }
    }

    private static string BuildAlbumSeasonNotice(int wildsGained, int rewardsCollected)
    {
        string notice = "A new season has begun! Both books start fresh.";
        if (wildsGained > 0)
        {
            notice += $" Extra cards became Joker Wilds: {wildsGained}.";
        }

        if (rewardsCollected > 0)
        {
            notice += $" Unclaimed rewards collected: {rewardsCollected}.";
        }

        return notice;
    }

    public int GetAlbumSeasonDay()
    {
        double elapsedDays = (AlbumClock() - AlbumSeasonStartUtc).TotalDays;
        return Mathf.Clamp(Mathf.FloorToInt((float)elapsedDays) + 1, 1, AlbumSeasonDays);
    }

    public int GetAlbumSeasonDaysRemaining()
    {
        double elapsedDays = (AlbumClock() - AlbumSeasonStartUtc).TotalDays;
        return Mathf.Clamp(Mathf.CeilToInt((float)(AlbumSeasonDays - elapsedDays)), 0, AlbumSeasonDays);
    }

    public int GetActiveBookOfShadowsSetNumber()
    {
        int seasonDay = GetAlbumSeasonDay();
        return Mathf.Clamp(((seasonDay - 1) / BookOfShadowsSetDays) + 1, 1, 3);
    }

    public int GetBookOfShadowsSetDaysRemaining()
    {
        int activeSet = GetActiveBookOfShadowsSetNumber();
        DateTime setEnd = AlbumSeasonStartUtc.AddDays(activeSet * BookOfShadowsSetDays);
        TimeSpan remaining = setEnd - AlbumClock();
        return Mathf.Clamp(Mathf.CeilToInt((float)remaining.TotalDays), 0, BookOfShadowsSetDays);
    }

    public string GetAlbumSeasonSummaryText()
    {
        return $"Season day {GetAlbumSeasonDay()}/{AlbumSeasonDays} | {GetAlbumSeasonDaysRemaining()} days left";
    }

    public string GetBookOfShadowsSeasonSummaryText()
    {
        return $"Set {GetActiveBookOfShadowsSetNumber()}/3 | {GetBookOfShadowsSetDaysRemaining()} days left";
    }

    public void Redeem(RewardPreview preview)
    {
        GrantRound(UnclaimedRound.From(preview));
    }

    // ---- Prizes won but not collected yet ----
    // LOCKED (product owner, 2027-01-02): a prize that was won never disappears because the app closed. Round and wheel
    // prizes are written to the save as they are won, and the next launch collects whatever was left.

    private const string UnclaimedRoundKey = SavePrefix + "UnclaimedRound";
    private const string UnclaimedWheelManaKey = SavePrefix + "UnclaimedWheelMana";
    private const string UnclaimedWheelPotRoomKey = SavePrefix + "UnclaimedWheelPotRoom"; // the room whose pot was won

    // What the last launch collected for the player, one prize per line. Empty when there was nothing.
    public string RecoveredPrizesText { get; private set; } = "";

    public void HoldRound(RewardPreview preview)
    {
        DurablePrefs.SetString(UnclaimedRoundKey, JsonUtility.ToJson(UnclaimedRound.From(preview)));
        DurablePrefs.Save();
    }

    // Returns what was collected, or null.
    public UnclaimedRound CollectUnclaimedRound()
    {
        string saved = DurablePrefs.GetString(UnclaimedRoundKey, "");
        UnclaimedRound round = saved.Length > 0 ? JsonUtility.FromJson<UnclaimedRound>(saved) : null;
        if (round != null)
        {
            GrantRound(round);
        }

        return round;
    }

    private void GrantRound(UnclaimedRound round)
    {
        // Cleared in the same save that adds the prizes, so they can be neither lost nor paid twice.
        DurablePrefs.DeleteKey(UnclaimedRoundKey);
        lastAwardedAlbumCards.Clear();
        AddMana(round.Mana);
        for (int index = 0; index < round.IngredientNames.Count; index++)
        {
            AddIngredient(round.IngredientNames[index], round.IngredientCounts[index]);
        }

        AddCellRewardCounts(round.GetCellRewards());
        AddJackpotSpins(round.JackpotSpins);
        if (round.BlackoutReservePercent >= 0)
        {
            DurablePrefs.SetInt(SavePrefix + "BlackoutReserve." + round.RoomId, round.BlackoutReservePercent);
        }

        if (round.JackpotDryStreak >= 0)
        {
            SetJackpotDryStreak(round.JackpotDryStreak);
        }

        Save();
    }

    private void CollectPrizesLeftByLastSession()
    {
        UnclaimedRound round = CollectUnclaimedRound();
        int wheelMana = DurablePrefs.GetInt(UnclaimedWheelManaKey, 0);
        if (wheelMana > 0)
        {
            string potRoomId = DurablePrefs.GetString(UnclaimedWheelPotRoomKey, "");
            foreach (RoomDefinition room in RealmContentCatalog.AllRooms)
            {
                if (room.Id == potRoomId && room.Id != RealmContentCatalog.ActivePrototypeRoom.Id)
                {
                    DurablePrefs.SetInt(GetRoomJackpotPotKey(room), room.Progression.MinimumJackpotPot);
                }
            }

            if (potRoomId == RealmContentCatalog.ActivePrototypeRoom.Id)
            {
                ResetRoomJackpotPot();
            }

            GrantJackpotMana(wheelMana);
        }

        RecoveredPrizesText = UnclaimedRound.Describe(round, wheelMana);
    }

    public void ClearRecoveredPrizes()
    {
        RecoveredPrizesText = "";
    }

    private void ForgetUnclaimedPrizes()
    {
        DurablePrefs.DeleteKey(UnclaimedRoundKey);
        ClearUnclaimedWheelPrize();
    }

    private static void ClearUnclaimedWheelPrize()
    {
        DurablePrefs.DeleteKey(UnclaimedWheelManaKey);
        DurablePrefs.DeleteKey(UnclaimedWheelPotRoomKey);
    }

    // Shared by every standard room, so moving on never restarts the wait.
    public int GetJackpotDryStreak() => DurablePrefs.GetInt(JackpotDryStreakKey, 0);

    public void SetJackpotDryStreak(int value) => DurablePrefs.SetInt(JackpotDryStreakKey, value);

    private const string JackpotDryStreakKey = SavePrefix + "JackpotDryStreak";

    public int GetBlackoutReservePercent()
    {
        return Mathf.Clamp(DurablePrefs.GetInt(GetBlackoutReserveKey(RealmContentCatalog.ActivePrototypeRoom), 0), 0, BlackoutReserve.FullPercent - 1);
    }

    // The prize is saved together with the spin it used, before the wheel turns; GrantJackpotMana pays it on Collect.
    public bool TryConsumeJackpotSpin(int prizeMana = 0, bool winsPot = false)
    {
        if (PendingJackpotSpins <= 0)
        {
            return false;
        }

        PendingJackpotSpins--;
        DurablePrefs.SetInt(UnclaimedWheelManaKey, DurablePrefs.GetInt(UnclaimedWheelManaKey, 0) + Mathf.Max(0, prizeMana));
        if (winsPot)
        {
            DurablePrefs.SetString(UnclaimedWheelPotRoomKey, RealmContentCatalog.ActivePrototypeRoom.Id);
        }

        Save();
        return true;
    }

    public void AddPrototypeJackpotSpin()
    {
        AddJackpotSpins(1);
        Save();
    }

    public void GrantJackpotMana(int amount)
    {
        ClearUnclaimedWheelPrize();
        AddMana(amount);
        Save();
    }

    public void GrantJackpotSpecialMana(int amount)
    {
        ClearUnclaimedWheelPrize();
        AddMana(amount);
        ResetRoomJackpotPot();
        Save();
    }

    public void ResetRoomJackpotPot()
    {
        CurrentRoomJackpotPot = ActiveProgression.MinimumJackpotPot;
    }

    public string GetJackpotSpinText()
    {
        return $"{PendingJackpotSpins} pending";
    }

    public string GetCurrentJackpotPotText()
    {
        return CurrentRoomJackpotPot.ToString("N0");
    }

    public int GetWheelStandardValue(float potMultiplier)
    {
        return RoundWheelValue(CurrentRoomJackpotPot * potMultiplier);
    }

    public int GetJackpotValue()
    {
        return RoundWheelValue(CurrentRoomJackpotPot);
    }

    public int GetEpicValue()
    {
        return RoundWheelValue(CurrentRoomJackpotPot * 2f);
    }

    public int GetLegendaryValue()
    {
        return RoundWheelValue(CurrentRoomJackpotPot * 3f);
    }

    public string GetManaText()
    {
        return Mana.ToString("N0");
    }

    public string GetCrystalText()
    {
        return Crystals.ToString("N0");
    }

    public string GetPowerUpText()
    {
        return GetPowerUpInventoryCount().ToString();
    }

    public string GetClairvoyanceRoomStatusText()
    {
        return HasActiveClairvoyance() ? GetActiveClairvoyanceTimeText() : "OFF";
    }

    public string GetPowerUpInventoryText()
    {
        return $"Mana: {GetManaText()}  |  Crystals: {GetCrystalText()}\n"
            + $"Mana Cauldron: {ManaCauldronAmount}/{ManaCauldronCapacity}\n"
            + $"Cards: Regular {GetInventoryRewardCount("Regular Card")}  Gilded {GetInventoryRewardCount("Gilded Card")}  Ancient {GetInventoryRewardCount("Ancient Card")}  Special {GetInventoryRewardCount("Special Card")}\n"
            + $"Club Orbs: {GetInventoryRewardCount("Club Orbs")}  |  Pandora Chests: {GetInventoryRewardCount("Pandora Sigil")}\n"
            + $"Clairvoyance stock: {ClairvoyanceMinutes}m  |  Active: {(HasActiveClairvoyance() ? GetActiveClairvoyanceTimeText() : "OFF")}\n"
            + $"Single Sigil: {GetInventoryRewardCount("Single Sigil")}\n"
            + $"Multi Sigil: {GetInventoryRewardCount("Multi Sigil")}\n"
            + $"Arcane Spark: {GetInventoryRewardCount("Arcane Spark")}\n"
            + $"Fortune Sigil: {GetInventoryRewardCount("Fortune Sigil")}\n"
            + $"Wild Sigil: {GetInventoryRewardCount("Wild Sigil")}\n"
            + $"{TelekineticSigilName}: {GetInventoryRewardCount(TelekineticSigilName)}\n"
            + $"{AstralProjectionSigilName}: {GetInventoryRewardCount(AstralProjectionSigilName)}\n"
            + $"Presto Sigil: {GetInventoryRewardCount("Presto Sigil")}";
    }

    public bool HasActiveClairvoyance()
    {
        return ActiveClairvoyanceSeconds > 0.01f;
    }

    public bool CanActivateClairvoyance()
    {
        return ClairvoyanceMinutes >= ClairvoyanceActivationMinutes;
    }

    public bool TryActivateClairvoyance()
    {
        if (!CanActivateClairvoyance())
        {
            return false;
        }

        ClairvoyanceMinutes -= ClairvoyanceActivationMinutes;
        ActiveClairvoyanceSeconds += ClairvoyanceActivationMinutes * 60f;
        ActiveClairvoyanceExpiresAtTicks = DateTime.UtcNow.AddSeconds(ActiveClairvoyanceSeconds).Ticks;
        Save();
        return true;
    }

    public bool TickPowerUps(float deltaSeconds)
    {
        float previousSeconds = ActiveClairvoyanceSeconds;
        SyncTimedPowerUpsFromClock();
        bool cauldronChanged = TickManaCauldron();
        StartNewAlbumSeasonIfDue();
        return previousSeconds > 0f || ActiveClairvoyanceSeconds > 0f || cauldronChanged;
    }

    private void SyncManaCauldronFromClock()
    {
        if (ManaCauldronAmount >= ManaCauldronCapacity)
        {
            ManaCauldronNextFillAtTicks = 0L;
            return;
        }

        if (ManaCauldronNextFillAtTicks <= 0L)
        {
            return;
        }

        if (DateTime.UtcNow.Ticks < ManaCauldronNextFillAtTicks)
        {
            return;
        }

        DateTime now = DateTime.UtcNow;
        DateTime nextFillAt = new DateTime(ManaCauldronNextFillAtTicks, DateTimeKind.Utc);
        int fillsToApply = Mathf.Max(1, Mathf.FloorToInt((float)((now - nextFillAt).TotalSeconds / ManaCauldronRefillSeconds)) + 1);
        int refillAmount = GetManaCauldronHourlyRefillAmount() * fillsToApply;
        ManaCauldronAmount = Mathf.Min(ManaCauldronCapacity, ManaCauldronAmount + refillAmount);
        ManaCauldronNextFillAtTicks = ManaCauldronAmount >= ManaCauldronCapacity
            ? 0L
            : nextFillAt.AddSeconds(ManaCauldronRefillSeconds * fillsToApply).Ticks;
    }

    private void SyncTimedPowerUpsFromClock()
    {
        if (ActiveClairvoyanceExpiresAtTicks <= 0L)
        {
            ActiveClairvoyanceSeconds = 0f;
            return;
        }

        double remainingSeconds = new DateTime(ActiveClairvoyanceExpiresAtTicks, DateTimeKind.Utc)
            .Subtract(DateTime.UtcNow)
            .TotalSeconds;
        ActiveClairvoyanceSeconds = Mathf.Max(0f, (float)remainingSeconds);
        if (ActiveClairvoyanceSeconds <= 0f)
        {
            ActiveClairvoyanceExpiresAtTicks = 0L;
        }
    }

    public string GetActiveClairvoyanceTimeText()
    {
        int totalSeconds = Mathf.CeilToInt(Mathf.Max(0f, ActiveClairvoyanceSeconds));
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;
        return $"{minutes:00}:{seconds:00}";
    }

    public void AddClairvoyanceMinutes(int minutes)
    {
        if (minutes <= 0)
        {
            return;
        }

        ClairvoyanceMinutes += minutes;
        Save();
    }

    public void DevGrantMana(int amount)
    {
        AddMana(amount);
        Save();
    }

    public void DevGrantCrystals(int amount)
    {
        AddCrystals(amount);
        Save();
    }

    public void AddCrystalsForPrototype(int amount)
    {
        AddCrystals(amount);
        Save();
    }

    public string GetIngredientProgressText()
    {
        return GetIngredientProgressText(RealmContentCatalog.ActivePrototypeRoom);
    }

    public string GetIngredientProgressText(RoomDefinition room)
    {
        IReadOnlyList<IngredientRequirement> requirements = room.Ingredients;
        return $"{GetShortIngredientName(requirements[0].Name)} {GetIngredientCountForRoom(requirements[0])}/{requirements[0].Required}\n"
            + $"{GetShortIngredientName(requirements[1].Name)} {GetIngredientCountForRoom(requirements[1])}/{requirements[1].Required}\n"
            + $"{GetShortIngredientName(requirements[2].Name)} {GetIngredientCountForRoom(requirements[2])}/{requirements[2].Required}";
    }

    public string GetCombinedIngredientProgressText(RoomDefinition room)
    {
        int collected = 0;
        int required = 0;
        IReadOnlyList<IngredientRequirement> requirements = room.Ingredients;
        for (int index = 0; index < requirements.Count; index++)
        {
            IngredientRequirement requirement = requirements[index];
            collected += Mathf.Min(GetIngredientCountForRoom(requirement), requirement.Required);
            required += requirement.Required;
        }

        return $"{collected}/{required}";
    }

    public string GetFullIngredientProgressText()
    {
        return GetFullIngredientProgressText(RealmContentCatalog.ActivePrototypeRoom);
    }

    public string GetFullIngredientProgressText(RoomDefinition room)
    {
        IReadOnlyList<IngredientRequirement> requirements = room.Ingredients;
        List<string> lines = new List<string>();
        for (int index = 0; index < requirements.Count; index++)
        {
            IngredientRequirement requirement = requirements[index];
            lines.Add($"{GetShortIngredientName(requirement.Name)} {GetIngredientCountForRoom(requirement)}/{requirement.Required}");
        }

        return string.Join("\n", lines);
    }

    public string GetRestoreStatusText()
    {
        if (ActiveRoomRestored)
        {
            return CanBrewActiveRoomAgain() ? "Potion Ready" : "Potion Restored";
        }

        return CanRestoreActiveRoom() ? "Potion Ready" : "Ingredients Needed";
    }

    public string GetRestoreRewardText()
    {
        return ActiveRoomRestored
            ? $"+{GetBrewAgainManaReward()} Mana\n{GetPotionCardText()}"
            : $"+{ActiveProgression.RestoreManaReward} Mana\n{GetPotionCardText()}";
    }

    private static string GetPotionCardText()
    {
        EconomyTuning.RoomProgressionSettings tuning = EconomyTuning.Current.RoomProgression;
        return $"+{tuning.PotionCardPacks} Card Pack ({tuning.CardPackSize})\n+{tuning.PotionGildedCards} Gilded Card";
    }

    private void AwardPotionCards()
    {
        lastAwardedAlbumCards.Clear(); // the reveal shows only this potion's cards
        AwardCardPacks(EconomyTuning.Current.RoomProgression.PotionCardPacks);
        AddCellRewardCount("Gilded Card", EconomyTuning.Current.RoomProgression.PotionGildedCards);
    }

    private void AwardCardPacks(int packs)
    {
        AddCellRewardCount("Regular Card", packs * EconomyTuning.Current.RoomProgression.CardPackSize);
    }

    // Only a first restore can finish a realm, so this is paid once per realm.
    private void AwardRealmCardsIfFinished()
    {
        foreach (RoomDefinition room in RealmContentCatalog.ActivePrototypeRealm.Rooms)
        {
            if (!IsRoomRestored(room))
            {
                return;
            }
        }

        AwardCardPacks(EconomyTuning.Current.RoomProgression.RealmCardPacks);
        AddCellRewardCount("Ancient Card", EconomyTuning.Current.RoomProgression.RealmAncientCards);
    }

    public int GetBrewAgainManaReward()
    {
        return Mathf.Max(0, Mathf.RoundToInt(ActiveProgression.RestoreManaReward * EconomyTuning.Current.RoomProgression.BrewAgainManaFraction));
    }

    // A restored room keeps collecting ingredients; each further full set can be brewed for a smaller reward.
    public bool CanBrewActiveRoomAgain()
    {
        RoomDefinition room = RealmContentCatalog.ActivePrototypeRoom;
        return IsRoomRestored(room) && HasFullIngredientSet(room);
    }

    // Spends one set and pays the smaller reward. The room is already restored, so nothing else changes.
    public bool TryBrewActiveRoomAgain()
    {
        if (!CanBrewActiveRoomAgain())
        {
            return false;
        }

        SpendActiveRoomIngredientSet();
        AddMana(GetBrewAgainManaReward());
        AwardPotionCards();
        Save();
        return true;
    }

    public bool CanRestoreActiveRoom()
    {
        return CanRestoreRoom(RealmContentCatalog.ActivePrototypeRoom);
    }

    public bool CanRestoreRoom(RoomDefinition room)
    {
        return !IsRoomRestored(room) && HasFullIngredientSet(room);
    }

    private bool HasFullIngredientSet(RoomDefinition room)
    {
        IReadOnlyList<IngredientRequirement> requirements = room.Ingredients;
        for (int index = 0; index < requirements.Count; index++)
        {
            IngredientRequirement requirement = requirements[index];
            if (GetIngredientCountForRoom(requirement) < requirement.Required)
            {
                return false;
            }
        }

        return true;
    }

    public string GetRoomRestoreStatusText(RoomDefinition room)
    {
        if (IsRoomRestored(room))
        {
            return "Restored";
        }

        return CanRestoreRoom(room) ? "Potion Ready" : "In Progress";
    }

    public bool TryRestoreActiveRoom()
    {
        if (!CanRestoreActiveRoom())
        {
            return false;
        }

        SpendActiveRoomIngredientSet();
        ActiveRoomRestored = true;
        DurablePrefs.SetInt(GetRoomRestoreKey(RealmContentCatalog.ActivePrototypeRoom), 1);
        RefreshManaCauldronCapacity();
        AddMana(ActiveProgression.RestoreManaReward);
        AwardPotionCards();
        AwardRealmCardsIfFinished();
        Save();
        return true;
    }

    private void SpendActiveRoomIngredientSet()
    {
        IReadOnlyList<IngredientRequirement> requirements = RealmContentCatalog.ActivePrototypeRoom.Ingredients;
        for (int index = 0; index < requirements.Count; index++)
        {
            IngredientRequirement requirement = requirements[index];
            ingredients[requirement.Name] = GetIngredientCount(requirement.Name) - requirement.Required;
        }
    }

    public string GetCellRewardInventoryText()
    {
        if (cellRewards.Count == 0)
        {
            return "Cards 0\nChests 0\nPower-Ups 0";
        }

        int cardCount = GetCellRewardCount("Regular Card") + GetCellRewardCount("Gilded Card") + GetCellRewardCount("Ancient Card");
        int powerUpCount = GetCellRewardCount("Single Sigil") + GetCellRewardCount("Multi Sigil") + GetCellRewardCount("Arcane Spark")
            + GetCellRewardCount("Fortune Sigil") + GetCellRewardCount("Wild Sigil") + GetCellRewardCount(TelekineticSigilName) + GetCellRewardCount(AstralProjectionSigilName) + GetCellRewardCount("Presto Sigil") + GetCellRewardCount("Pandora Sigil");
        return $"Cards {cardCount}\nPandora {GetCellRewardCount("Pandora Sigil")}\nPower-Ups {powerUpCount}";
    }

    public int GetPowerUpInventoryCount()
    {
        int clairvoyanceCharges = Mathf.CeilToInt(ClairvoyanceMinutes / 15f);
        return clairvoyanceCharges
            + GetSigilInventoryCount()
            + GetCellRewardCount("Pandora Sigil");
    }

    public int GetInventoryRewardCount(string name)
    {
        return GetCellRewardCount(name);
    }

    public int GetOwnedGrimoireCardCount()
    {
        int owned = 0;
        IReadOnlyList<AlbumCardDefinition> cards = CardAlbumCatalog.AllCards;
        for (int index = 0; index < cards.Count; index++)
        {
            if (GetGrimoireCardCopies(cards[index].Id) > 0)
            {
                owned++;
            }
        }

        return owned;
    }

    public int GetOwnedGrimoireCardCountByTier(AlbumCardTier tier)
    {
        int owned = 0;
        IReadOnlyList<AlbumCardDefinition> cards = CardAlbumCatalog.AllCards;
        for (int index = 0; index < cards.Count; index++)
        {
            if (cards[index].Tier == tier && GetGrimoireCardCopies(cards[index].Id) > 0)
            {
                owned++;
            }
        }

        return owned;
    }

    public int GetOwnedGrimoireCardCountByStars(int stars)
    {
        int owned = 0;
        IReadOnlyList<AlbumCardDefinition> cards = CardAlbumCatalog.AllCards;
        for (int index = 0; index < cards.Count; index++)
        {
            if (cards[index].Stars == stars && GetGrimoireCardCopies(cards[index].Id) > 0)
            {
                owned++;
            }
        }

        return owned;
    }

    public int GetOwnedGrimoireEntryCardCount(GrimoireEntryDefinition entry)
    {
        int owned = 0;
        for (int index = 0; index < entry.Cards.Count; index++)
        {
            if (GetGrimoireCardCopies(entry.Cards[index].Id) > 0)
            {
                owned++;
            }
        }

        return owned;
    }

    public int GetGrimoireCardCopies(string cardId)
    {
        return grimoireCardCopies.TryGetValue(cardId, out int copies) ? copies : 0;
    }

    public bool IsGrimoireCardUnseen(string cardId)
    {
        return DurablePrefs.GetInt(GetGrimoireCardUnseenKey(cardId), 0) == 1;
    }

    public bool HasUnseenGrimoireEntryCards(GrimoireEntryDefinition entry)
    {
        for (int index = 0; index < entry.Cards.Count; index++)
        {
            if (IsGrimoireCardUnseen(entry.Cards[index].Id))
            {
                return true;
            }
        }

        return false;
    }

    public void MarkGrimoireEntryCardsSeen(GrimoireEntryDefinition entry)
    {
        for (int index = 0; index < entry.Cards.Count; index++)
        {
            DurablePrefs.DeleteKey(GetGrimoireCardUnseenKey(entry.Cards[index].Id));
        }

        DurablePrefs.Save();
    }

    public bool IsGrimoireEntryComplete(GrimoireEntryDefinition entry)
    {
        return GetOwnedGrimoireEntryCardCount(entry) >= entry.Cards.Count;
    }

    public bool IsGrimoireAlbumComplete()
    {
        return GetOwnedGrimoireCardCount() >= CardAlbumCatalog.TotalCards;
    }

    public bool IsGrimoireEntryRewardClaimed(GrimoireEntryDefinition entry)
    {
        return DurablePrefs.GetInt(GetGrimoireEntryRewardClaimedKey(entry), 0) == 1;
    }

    public bool CanClaimGrimoireEntryReward(GrimoireEntryDefinition entry)
    {
        return IsGrimoireEntryComplete(entry) && !IsGrimoireEntryRewardClaimed(entry);
    }

    public bool TryClaimGrimoireEntryReward(GrimoireEntryDefinition entry)
    {
        if (!CanClaimGrimoireEntryReward(entry))
        {
            return false;
        }

        ApplyAlbumReward(entry.Reward);
        DurablePrefs.SetInt(GetGrimoireEntryRewardClaimedKey(entry), 1);
        Save();
        return true;
    }

    public bool IsGrimoireCompletionRewardClaimed()
    {
        return DurablePrefs.GetInt(GetGrimoireCompletionRewardClaimedKey(), 0) == 1;
    }

    public bool CanClaimGrimoireCompletionReward()
    {
        return IsGrimoireAlbumComplete() && !IsGrimoireCompletionRewardClaimed();
    }

    public bool TryClaimGrimoireCompletionReward()
    {
        if (!CanClaimGrimoireCompletionReward())
        {
            return false;
        }

        ApplyAlbumReward(CardAlbumCatalog.GrimoireOneCompletionReward);
        ConvertGrimoireDuplicatesToJokerWilds();
        DurablePrefs.SetInt(GetGrimoireCompletionRewardClaimedKey(), 1);
        Save();
        return true;
    }

    public int GetGrimoireDuplicateCount()
    {
        int duplicates = 0;
        IReadOnlyList<AlbumCardDefinition> cards = CardAlbumCatalog.AllCards;
        for (int index = 0; index < cards.Count; index++)
        {
            duplicates += Mathf.Max(0, GetGrimoireCardCopies(cards[index].Id) - 1);
        }

        return duplicates;
    }

    public int GetOwnedBookOfShadowsCardCount()
    {
        int owned = 0;
        IReadOnlyList<BookOfShadowsCardDefinition> cards = CardAlbumCatalog.AllBookOfShadowsCards;
        for (int index = 0; index < cards.Count; index++)
        {
            if (GetBookOfShadowsCardCopies(cards[index].Id) > 0)
            {
                owned++;
            }
        }

        return owned;
    }

    public int GetOwnedBookOfShadowsSetCardCount(BookOfShadowsSetDefinition set)
    {
        int owned = 0;
        for (int entryIndex = 0; entryIndex < set.Entries.Count; entryIndex++)
        {
            owned += GetOwnedBookOfShadowsEntryCardCount(set.Entries[entryIndex]);
        }

        return owned;
    }

    public int GetOwnedBookOfShadowsEntryCardCount(BookOfShadowsEntryDefinition entry)
    {
        int owned = 0;
        for (int index = 0; index < entry.Cards.Count; index++)
        {
            if (GetBookOfShadowsCardCopies(entry.Cards[index].Id) > 0)
            {
                owned++;
            }
        }

        return owned;
    }

    public int GetBookOfShadowsCardCopies(string cardId)
    {
        return bookOfShadowsCardCopies.TryGetValue(cardId, out int copies) ? copies : 0;
    }

    public bool IsBookOfShadowsCardUnseen(string cardId)
    {
        return DurablePrefs.GetInt(GetBookOfShadowsCardUnseenKey(cardId), 0) == 1;
    }

    public bool HasUnseenBookOfShadowsEntryCards(BookOfShadowsEntryDefinition entry)
    {
        for (int index = 0; index < entry.Cards.Count; index++)
        {
            if (IsBookOfShadowsCardUnseen(entry.Cards[index].Id))
            {
                return true;
            }
        }

        return false;
    }

    public void MarkBookOfShadowsEntryCardsSeen(BookOfShadowsEntryDefinition entry)
    {
        for (int index = 0; index < entry.Cards.Count; index++)
        {
            DurablePrefs.DeleteKey(GetBookOfShadowsCardUnseenKey(entry.Cards[index].Id));
        }

        DurablePrefs.Save();
    }

    public bool IsBookOfShadowsEntryComplete(BookOfShadowsEntryDefinition entry)
    {
        return GetOwnedBookOfShadowsEntryCardCount(entry) >= entry.Cards.Count;
    }

    public bool IsBookOfShadowsSetComplete(BookOfShadowsSetDefinition set)
    {
        return GetOwnedBookOfShadowsSetCardCount(set) >= CardAlbumCatalog.CountBookOfShadowsInSet(set);
    }

    public bool IsBookOfShadowsEntryRewardClaimed(BookOfShadowsEntryDefinition entry)
    {
        return DurablePrefs.GetInt(GetBookOfShadowsEntryRewardClaimedKey(entry), 0) == 1;
    }

    public bool CanClaimBookOfShadowsEntryReward(BookOfShadowsEntryDefinition entry)
    {
        return BookOfShadowsPurchased && IsBookOfShadowsEntryComplete(entry) && !IsBookOfShadowsEntryRewardClaimed(entry);
    }

    public bool TryClaimBookOfShadowsEntryReward(BookOfShadowsEntryDefinition entry)
    {
        if (!CanClaimBookOfShadowsEntryReward(entry))
        {
            return false;
        }

        ApplyAlbumReward(entry.Reward);
        DurablePrefs.SetInt(GetBookOfShadowsEntryRewardClaimedKey(entry), 1);
        Save();
        return true;
    }

    public bool IsBookOfShadowsCompletionRewardClaimed()
    {
        return DurablePrefs.GetInt(GetBookOfShadowsCompletionRewardClaimedKey(), 0) == 1;
    }

    public bool CanClaimBookOfShadowsCompletionReward()
    {
        if (!BookOfShadowsPurchased || IsBookOfShadowsCompletionRewardClaimed())
        {
            return false;
        }

        IReadOnlyList<BookOfShadowsSetDefinition> sets = CardAlbumCatalog.BookOfShadowsSets;
        for (int index = 0; index < sets.Count; index++)
        {
            if (!IsBookOfShadowsSetComplete(sets[index]))
            {
                return false;
            }
        }

        return true;
    }

    public bool TryClaimBookOfShadowsCompletionReward()
    {
        if (!CanClaimBookOfShadowsCompletionReward())
        {
            return false;
        }

        ApplyAlbumReward(CardAlbumCatalog.BookOfShadowsCompletionReward);
        DurablePrefs.SetInt(GetBookOfShadowsCompletionRewardClaimedKey(), 1);
        Save();
        return true;
    }

    public string GetAlbumCompletionHookText()
    {
        string grimoireStatus = IsGrimoireAlbumComplete()
            ? $"Grimoire complete. Reward: {CardAlbumCatalog.BuildCompactRewardLine(WithRankBonus(CardAlbumCatalog.GrimoireOneCompletionReward))}. Duplicate Jokers ready: {GetGrimoireDuplicateCount()}."
            : $"Grimoire reward: {CardAlbumCatalog.BuildCompactRewardLine(WithRankBonus(CardAlbumCatalog.GrimoireOneCompletionReward))}. Duplicates: {GetGrimoireDuplicateCount()}.";
        string shadowsStatus = BookOfShadowsPurchased
            ? $"Book of Shadows reward: {CardAlbumCatalog.BuildCompactRewardLine(WithRankBonus(CardAlbumCatalog.BookOfShadowsCompletionReward))}."
            : "Book of Shadows locked until purchased.";
        return grimoireStatus + "\n" + shadowsStatus;
    }

    public int GetIngredientInventoryCount(string name)
    {
        return GetIngredientCount(name);
    }

    public void AddIngredientForPrototype(string name, int amount)
    {
        if (string.IsNullOrWhiteSpace(name) || amount <= 0)
        {
            return;
        }

        ingredients[name] = GetIngredientCount(name) + amount;
        Save();
    }

    public bool TryGiftIngredient(string name, int amount)
    {
        if (string.IsNullOrWhiteSpace(name) || amount <= 0)
        {
            return false;
        }

        int current = GetIngredientCount(name);
        if (current < amount)
        {
            return false;
        }

        ingredients[name] = current - amount;
        Save();
        return true;
    }

    public int GetDailyHelpRequestLimit()
    {
        return PrototypeDailyHelpRequestLimit;
    }

    public int GetDailyHelpRequestsUsedToday()
    {
        SyncSocialHelpRequestDate();
        return SocialHelpRequestsUsedToday;
    }

    public bool CanSendSocialHelpRequest()
    {
        return GetDailyHelpRequestsUsedToday() < GetDailyHelpRequestLimit();
    }

    public bool TrySendSocialHelpRequest()
    {
        SyncSocialHelpRequestDate();
        if (SocialHelpRequestsUsedToday >= PrototypeDailyHelpRequestLimit)
        {
            return false;
        }

        SocialHelpRequestsUsedToday++;
        LastSocialHelpRequestDate = GetTodayClaimDateKey();
        Save();
        return true;
    }

    public bool TryUseJokerWildForGrimoireCard(string cardId)
    {
        if (string.IsNullOrWhiteSpace(cardId) || JokerWildCards <= 0)
        {
            return false;
        }

        JokerWildCards--;
        int previousCopies = GetGrimoireCardCopies(cardId);
        grimoireCardCopies[cardId] = previousCopies + 1;
        if (previousCopies == 0)
        {
            DurablePrefs.SetInt(GetGrimoireCardUnseenKey(cardId), 1);
        }

        Save();
        return true;
    }

    public bool TryGiftGrimoireRegularDuplicate(string cardId)
    {
        if (!CanGiftGrimoireRegularDuplicate(cardId))
        {
            return false;
        }

        grimoireCardCopies[cardId] = GetGrimoireCardCopies(cardId) - 1;
        Save();
        return true;
    }

    public bool CanGiftGrimoireRegularDuplicate(string cardId)
    {
        if (!CardAlbumCatalog.TryGetGrimoireCardById(cardId, out AlbumCardDefinition card))
        {
            return false;
        }

        return card.Tier == AlbumCardTier.Regular && GetGrimoireCardCopies(cardId) > 1;
    }

    public bool AddSpecificGrimoireCardForPrototype(string cardId)
    {
        if (!CardAlbumCatalog.TryGetGrimoireCardById(cardId, out _))
        {
            return false;
        }

        AddGrimoireCardCopyWithoutSave(cardId);
        Save();
        return true;
    }

    public void SetAutoDropPowerUps(bool enabled)
    {
        AutoDropPowerUps = enabled;
        Save();
    }

    public string RollEligibleGameplayPowerUp(int selectedCardCount, int manaBetPerCard, int roomLevel)
    {
        List<string> available = new List<string>();
        for (int index = 0; index < GameplayPowerUps.Length; index++)
        {
            GameplayPowerUpTuning powerUp = GameplayPowerUps[index];
            AddEligibleGameplayPowerUp(available, powerUp.Name, powerUp.MinCards, powerUp.MinBet, powerUp.MinLevel, selectedCardCount, manaBetPerCard, roomLevel, powerUp.BankWeight);
        }

        if (available.Count == 0)
        {
            return "";
        }

        return available[UnityEngine.Random.Range(0, available.Count)];
    }

    public List<string> GetEligibleGameplayPowerUps(int selectedCardCount, int manaBetPerCard, int roomLevel)
    {
        List<string> available = new List<string>();
        for (int index = 0; index < GameplayPowerUps.Length; index++)
        {
            GameplayPowerUpTuning powerUp = GameplayPowerUps[index];
            if (powerUp.Name == TelekineticSigilName)
            {
                continue;
            }

            if (selectedCardCount >= powerUp.MinCards && manaBetPerCard >= powerUp.MinBet && roomLevel >= powerUp.MinLevel)
            {
                available.Add(powerUp.Name);
            }
        }

        return available;
    }

    public void AddInventoryReward(string name, int amount)
    {
        AddCellRewardCount(name, amount);
        Save();
    }

    public void UnlockBookOfShadowsForPrototype()
    {
        BookOfShadowsPurchased = true;
        Save();
    }

    public void AwardBookOfShadowsCardForPrototype(int amount)
    {
        if (!BookOfShadowsPurchased || amount <= 0)
        {
            return;
        }

        for (int index = 0; index < amount; index++)
        {
            AwardBookOfShadowsCard();
        }

        Save();
    }

    public List<string> OpenPandoraPowerUps()
    {
        int rewardCount = UnityEngine.Random.Range(4, 6);
        List<string> pool = new List<string>();
        for (int index = 0; index < GameplayPowerUps.Length; index++)
        {
            if (GameplayPowerUps[index].CanDropFromPandora)
            {
                pool.Add(GameplayPowerUps[index].Name);
            }
        }

        List<string> granted = new List<string>();
        for (int index = 0; index < rewardCount; index++)
        {
            if (UnityEngine.Random.value < 0.22f)
            {
                int crystalAmount = UnityEngine.Random.Range(2, 6);
                AddCrystals(crystalAmount);
                granted.Add($"Crystals +{crystalAmount}");
                continue;
            }

            string rewardName = pool[UnityEngine.Random.Range(0, pool.Count)];
            AddCellRewardCount(rewardName, 1);
            granted.Add(rewardName);
        }

        Save();
        return granted;
    }

    public bool TryConsumeInventoryReward(string name, int amount)
    {
        if (amount <= 0)
        {
            return true;
        }

        int current = GetCellRewardCount(name);
        if (current < amount)
        {
            return false;
        }

        cellRewards[name] = current - amount;
        Save();
        return true;
    }

    private int GetSigilInventoryCount()
    {
        return GetCellRewardCount("Single Sigil")
            + GetCellRewardCount("Multi Sigil")
            + GetCellRewardCount("Arcane Spark")
            + GetCellRewardCount("Fortune Sigil")
            + GetCellRewardCount("Wild Sigil")
            + GetCellRewardCount(TelekineticSigilName)
            + GetCellRewardCount(AstralProjectionSigilName)
            + GetCellRewardCount("Presto Sigil");
    }

    private void AddEligibleGameplayPowerUp(List<string> available, string name, int minCards, int minBet, int minLevel, int selectedCardCount, int manaBetPerCard, int roomLevel, int weight)
    {
        if (selectedCardCount < minCards || manaBetPerCard < minBet || roomLevel < minLevel)
        {
            return;
        }

        for (int index = 0; index < weight; index++)
        {
            available.Add(name);
        }
    }


    // Save() only writes the active room's ingredients, so any other room's go straight to the save.
    private void AddIngredient(string name, int quantity)
    {
        IReadOnlyList<IngredientRequirement> active = RealmContentCatalog.ActivePrototypeRoom.Ingredients;
        for (int index = 0; index < active.Count; index++)
        {
            if (active[index].Name == name)
            {
                ingredients[name] = GetIngredientCount(name) + quantity;
                return;
            }
        }

        string key = SavePrefix + "Ingredient." + name;
        ingredients[name] = DurablePrefs.GetInt(key, 0) + quantity;
        DurablePrefs.SetInt(key, ingredients[name]);
    }

    private void ApplyAlbumReward(AlbumRewardDefinition reward)
    {
        reward = WithRankBonus(reward);
        AddMana(reward.Mana);
        AddCrystals(reward.Crystals);
        AddClairvoyanceMinutesWithoutSave(reward.ClairvoyanceHours * 60);
        AwardPowerUpBundle(reward.PowerUps);
    }

    private void ApplyDailyBonusReward(DailyBonusRewardDefinition reward)
    {
        ApplyRewardGrant(reward.ToRewardGrant());
    }

    public void ApplyRewardGrant(PrototypeRewardGrant reward)
    {
        AddMana(reward.Mana);
        AddCrystals(reward.Crystals);

        if (reward.ClairvoyanceMinutes > 0)
        {
            AddClairvoyanceMinutesWithoutSave(reward.ClairvoyanceMinutes);
        }

        if (reward.JackpotSpins > 0)
        {
            AddJackpotSpins(reward.JackpotSpins);
        }

        for (int index = 0; index < reward.Items.Count; index++)
        {
            PrototypeRewardItem item = reward.Items[index];
            AddInventoryRewardWithoutSave(item.Name, item.Quantity);
        }

        Save();
    }

    public bool TryRedeemSocialFreebieCode(string code, PrototypeRewardGrant reward, DateTime expiresAtUtc, out string resultMessage)
    {
        string normalizedCode = NormalizeFreebieCode(code);
        if (string.IsNullOrWhiteSpace(normalizedCode))
        {
            resultMessage = "Freebie link is missing a code.";
            return false;
        }

        if (expiresAtUtc <= DateTime.MinValue)
        {
            resultMessage = "Freebie link is missing a valid expiration.";
            return false;
        }

        if (DateTime.UtcNow >= expiresAtUtc)
        {
            resultMessage = "This social freebie link has expired.";
            return false;
        }

        string redeemedKey = FreebieCodeRedeemedPrefix + normalizedCode;
        if (DurablePrefs.GetInt(redeemedKey, 0) == 1)
        {
            resultMessage = "This social freebie link was already redeemed.";
            return false;
        }

        ApplyRewardGrant(reward);
        DurablePrefs.SetInt(redeemedKey, 1);
        DurablePrefs.Save();
        resultMessage = "Social freebie redeemed.";
        return true;
    }

    private static string NormalizeFreebieCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return "";
        }

        string trimmed = code.Trim().ToLowerInvariant();
        char[] chars = new char[trimmed.Length];
        int count = 0;
        for (int index = 0; index < trimmed.Length; index++)
        {
            char c = trimmed[index];
            if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_')
            {
                chars[count] = c;
                count++;
            }
        }

        return new string(chars, 0, count);
    }

    private void AwardPowerUpBundle(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        List<string> pool = new List<string>();
        for (int index = 0; index < GameplayPowerUps.Length; index++)
        {
            if (GameplayPowerUps[index].Name == TelekineticSigilName)
            {
                continue;
            }

            int weight = Mathf.Max(1, GameplayPowerUps[index].BankWeight);
            for (int weightIndex = 0; weightIndex < weight; weightIndex++)
            {
                pool.Add(GameplayPowerUps[index].Name);
            }
        }

        if (pool.Count == 0)
        {
            return;
        }

        for (int index = 0; index < amount; index++)
        {
            string rewardName = pool[UnityEngine.Random.Range(0, pool.Count)];
            AddCellRewardCount(rewardName, 1);
        }
    }

    private void AddClairvoyanceMinutesWithoutSave(int minutes)
    {
        if (minutes > 0)
        {
            ClairvoyanceMinutes += minutes;
        }
    }

    private void ConvertGrimoireDuplicatesToJokerWilds()
    {
        int converted = 0;
        IReadOnlyList<AlbumCardDefinition> cards = CardAlbumCatalog.AllCards;
        for (int index = 0; index < cards.Count; index++)
        {
            string cardId = cards[index].Id;
            int copies = GetGrimoireCardCopies(cardId);
            if (copies <= 1)
            {
                continue;
            }

            converted += copies - 1;
            grimoireCardCopies[cardId] = 1;
        }

        JokerWildCards += converted;
    }

    private static string GetTodayClaimDateKey()
    {
        return DateTime.UtcNow.Date.ToString("yyyy-MM-dd");
    }

    private void SyncSocialHelpRequestDate()
    {
        string today = GetTodayClaimDateKey();
        if (LastSocialHelpRequestDate == today)
        {
            return;
        }

        LastSocialHelpRequestDate = today;
        SocialHelpRequestsUsedToday = 0;
    }

    private void AddMana(int amount)
    {
        if (amount > 0)
        {
            Mana += amount;
        }
    }

    private void AddJackpotSpins(int amount)
    {
        if (amount > 0)
        {
            PendingJackpotSpins += amount;
        }
    }

    private void AddCellRewardCounts(IReadOnlyList<CellReward> rewards)
    {
        for (int index = 0; index < rewards.Count; index++)
        {
            CellReward reward = rewards[index];
            if (reward.Kind == CellRewardKind.Crystals)
            {
                AddCrystals(reward.Quantity);
                continue;
            }

            if (reward.Kind == CellRewardKind.ClairvoyanceMinutes)
            {
                AddClairvoyanceMinutesWithoutSave(reward.Quantity);
                continue;
            }

            AddCellRewardCount(reward.Name, reward.Quantity);
        }
    }

    private void AddCellRewardCount(string name, int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        if (TryRouteAlbumCardReward(name, amount))
        {
            return;
        }

        cellRewards[name] = GetCellRewardCount(name) + amount;
    }

    private void AddInventoryRewardWithoutSave(string name, int amount)
    {
        if (string.IsNullOrEmpty(name) || amount <= 0)
        {
            return;
        }

        if (name == "Clairvoyance")
        {
            AddClairvoyanceMinutesWithoutSave(amount);
            return;
        }

        AddCellRewardCount(name, amount);
    }

    private bool TryRouteAlbumCardReward(string name, int amount)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        if (name.StartsWith(CardAlbumCatalog.SpecificGrimoireCardRewardPrefix))
        {
            string cardId = name.Substring(CardAlbumCatalog.SpecificGrimoireCardRewardPrefix.Length);
            if (!CardAlbumCatalog.TryGetGrimoireCardById(cardId, out _))
            {
                return false;
            }

            for (int index = 0; index < amount; index++)
            {
                AddGrimoireCardCopyWithoutSave(cardId);
            }

            return true;
        }

        if (name == "Card Pack")
        {
            AwardCardPacks(amount);
            return true;
        }

        AlbumCardTier tier;
        if (name == "Regular Card")
        {
            tier = AlbumCardTier.Regular;
        }
        else if (name == "Gilded Card")
        {
            tier = AlbumCardTier.Gilded;
        }
        else if (name == "Ancient Card")
        {
            tier = AlbumCardTier.Ancient;
        }
        else
        {
            return false;
        }

        for (int index = 0; index < amount; index++)
        {
            if (tier == AlbumCardTier.Regular)
            {
                AwardRegularCard();
            }
            else
            {
                AwardGrimoireCard(tier);
            }
        }

        return true;
    }

    // LOCKED (product owner, 2027-01-02): Book of Shadows cards share one pot with the Grimoire's regular cards, whether
    // or not the book was purchased. Every draw is truly random, so duplicates can turn up from the start.
    private void AwardRegularCard()
    {
        int grimoireCards = CardAlbumCatalog.CountByTier(AlbumCardTier.Regular);
        int shadowsCards = CardAlbumCatalog.CountBookOfShadowsInSet(CardAlbumCatalog.BookOfShadowsSets[GetActiveBookOfShadowsSetNumber() - 1]);
        if (UnityEngine.Random.Range(0, grimoireCards + shadowsCards) < grimoireCards)
        {
            AwardGrimoireCard(AlbumCardTier.Regular);
        }
        else
        {
            AwardBookOfShadowsCard();
        }
    }

    private void AddGrimoireCardCopyWithoutSave(string cardId)
    {
        int previousCopies = GetGrimoireCardCopies(cardId);
        grimoireCardCopies[cardId] = previousCopies + 1;
        if (previousCopies == 0)
        {
            DurablePrefs.SetInt(GetGrimoireCardUnseenKey(cardId), 1);
        }
    }

    private void AwardGrimoireCard(AlbumCardTier tier)
    {
        List<AlbumCardDefinition> pool = new List<AlbumCardDefinition>();
        IReadOnlyList<AlbumCardDefinition> cards = CardAlbumCatalog.AllCards;
        for (int index = 0; index < cards.Count; index++)
        {
            AlbumCardDefinition card = cards[index];
            if (card.Tier != tier)
            {
                continue;
            }

            pool.Add(card);
        }

        if (pool.Count == 0)
        {
            return;
        }

        AlbumCardDefinition awarded = pool[UnityEngine.Random.Range(0, pool.Count)];
        int previousCopies = GetGrimoireCardCopies(awarded.Id);
        grimoireCardCopies[awarded.Id] = previousCopies + 1;
        bool isNew = previousCopies == 0;
        if (isNew)
        {
            DurablePrefs.SetInt(GetGrimoireCardUnseenKey(awarded.Id), 1);
        }

        lastAwardedAlbumCards.Add(AwardedAlbumCardRecord.FromGrimoire(awarded, isNew, grimoireCardCopies[awarded.Id]));
    }

    private void AwardBookOfShadowsCard()
    {
        IReadOnlyList<BookOfShadowsSetDefinition> sets = CardAlbumCatalog.BookOfShadowsSets;
        int activeSetIndex = Mathf.Clamp(GetActiveBookOfShadowsSetNumber() - 1, 0, sets.Count - 1);
        BookOfShadowsSetDefinition activeSet = sets[activeSetIndex];
        List<BookOfShadowsCardDefinition> pool = new List<BookOfShadowsCardDefinition>();

        for (int entryIndex = 0; entryIndex < activeSet.Entries.Count; entryIndex++)
        {
            IReadOnlyList<BookOfShadowsCardDefinition> cards = activeSet.Entries[entryIndex].Cards;
            for (int cardIndex = 0; cardIndex < cards.Count; cardIndex++)
            {
                BookOfShadowsCardDefinition card = cards[cardIndex];
                pool.Add(card);
            }
        }

        if (pool.Count == 0)
        {
            return;
        }

        BookOfShadowsCardDefinition awarded = pool[UnityEngine.Random.Range(0, pool.Count)];
        int previousCopies = GetBookOfShadowsCardCopies(awarded.Id);
        bookOfShadowsCardCopies[awarded.Id] = previousCopies + 1;
        bool isNew = previousCopies == 0;
        if (isNew)
        {
            DurablePrefs.SetInt(GetBookOfShadowsCardUnseenKey(awarded.Id), 1);
        }

        lastAwardedAlbumCards.Add(AwardedAlbumCardRecord.FromBookOfShadows(awarded, isNew, bookOfShadowsCardCopies[awarded.Id]));
    }

    private void AddCrystals(int amount)
    {
        if (amount > 0)
        {
            Crystals += amount;
        }
    }

    private void SeedStarterPowerUps()
    {
        cellRewards["Single Sigil"] = DefaultSingleSigils;
        cellRewards["Multi Sigil"] = DefaultMultiSigils;
        cellRewards["Pandora Sigil"] = DefaultPandoraSigils;
    }

    private int GetIngredientCount(string name)
    {
        return ingredients.TryGetValue(name, out int count) ? count : 0;
    }

    private int GetIngredientCountForRoom(IngredientRequirement requirement)
    {
        return DurablePrefs.GetInt(SavePrefix + "Ingredient." + requirement.Name, GetIngredientCount(requirement.Name));
    }

    private int GetCellRewardCount(string name)
    {
        return cellRewards.TryGetValue(name, out int count) ? count : 0;
    }

    private void LoadIngredient(string name)
    {
        ingredients[name] = DurablePrefs.GetInt(SavePrefix + "Ingredient." + name, GetIngredientCount(name));
    }

    private void LoadRoomIngredients()
    {
        IReadOnlyList<IngredientRequirement> requirements = RealmContentCatalog.ActivePrototypeRoom.Ingredients;
        for (int index = 0; index < requirements.Count; index++)
        {
            LoadIngredient(requirements[index].Name);
        }
    }

    private void SaveIngredient(string name)
    {
        DurablePrefs.SetInt(SavePrefix + "Ingredient." + name, GetIngredientCount(name));
    }

    private void SaveRoomIngredients()
    {
        IReadOnlyList<IngredientRequirement> requirements = RealmContentCatalog.ActivePrototypeRoom.Ingredients;
        for (int index = 0; index < requirements.Count; index++)
        {
            SaveIngredient(requirements[index].Name);
        }
    }

    private void LoadCellRewards()
    {
        for (int index = 0; index < CellReward.InventoryRewardNames.Count; index++)
        {
            LoadCellReward(CellReward.InventoryRewardNames[index]);
        }
    }

    private void LoadCellReward(string name)
    {
        if (DurablePrefs.HasKey(SavePrefix + "CellReward." + name))
        {
            cellRewards[name] = DurablePrefs.GetInt(SavePrefix + "CellReward." + name, 0);
        }
    }

    private void SaveCellRewards()
    {
        for (int index = 0; index < CellReward.InventoryRewardNames.Count; index++)
        {
            SaveCellReward(CellReward.InventoryRewardNames[index]);
        }
    }

    private void SaveCellReward(string name)
    {
        DurablePrefs.SetInt(SavePrefix + "CellReward." + name, GetCellRewardCount(name));
    }

    private void LoadAlbumCards()
    {
        grimoireCardCopies.Clear();
        IReadOnlyList<AlbumCardDefinition> grimoireCards = CardAlbumCatalog.AllCards;
        for (int index = 0; index < grimoireCards.Count; index++)
        {
            string cardId = grimoireCards[index].Id;
            int copies = DurablePrefs.GetInt(GetGrimoireCardKey(cardId), 0);
            if (copies > 0)
            {
                grimoireCardCopies[cardId] = copies;
            }
        }

        bookOfShadowsCardCopies.Clear();
        IReadOnlyList<BookOfShadowsCardDefinition> shadowsCards = CardAlbumCatalog.AllBookOfShadowsCards;
        for (int index = 0; index < shadowsCards.Count; index++)
        {
            string cardId = shadowsCards[index].Id;
            int copies = DurablePrefs.GetInt(GetBookOfShadowsCardKey(cardId), 0);
            if (copies > 0)
            {
                bookOfShadowsCardCopies[cardId] = copies;
            }
        }
    }

    private void SaveAlbumCards()
    {
        IReadOnlyList<AlbumCardDefinition> grimoireCards = CardAlbumCatalog.AllCards;
        for (int index = 0; index < grimoireCards.Count; index++)
        {
            string cardId = grimoireCards[index].Id;
            DurablePrefs.SetInt(GetGrimoireCardKey(cardId), GetGrimoireCardCopies(cardId));
        }

        IReadOnlyList<BookOfShadowsCardDefinition> shadowsCards = CardAlbumCatalog.AllBookOfShadowsCards;
        for (int index = 0; index < shadowsCards.Count; index++)
        {
            string cardId = shadowsCards[index].Id;
            DurablePrefs.SetInt(GetBookOfShadowsCardKey(cardId), GetBookOfShadowsCardCopies(cardId));
        }
    }

    private void ClearSavedKeys()
    {
        ForgetUnclaimedPrizes();
        DurablePrefs.DeleteKey(SavePrefix + "Mana");
        DurablePrefs.DeleteKey(SavePrefix + "Crystals");
        DurablePrefs.DeleteKey(SavePrefix + "ActivePowerUps");
        DurablePrefs.DeleteKey(SavePrefix + "ClairvoyanceMinutes");
        DurablePrefs.DeleteKey(SavePrefix + "ActiveClairvoyanceSeconds");
        DurablePrefs.DeleteKey(SavePrefix + "ActiveClairvoyanceExpiresAtTicks");
        DurablePrefs.DeleteKey(SavePrefix + "PendingJackpotSpins");
        DurablePrefs.DeleteKey(SavePrefix + "ManaCauldronAmount");
        DurablePrefs.DeleteKey(SavePrefix + "ManaCauldronCapacity");
        DurablePrefs.DeleteKey(SavePrefix + "ManaCauldronNextFillAtTicks");
        DurablePrefs.DeleteKey(SavePrefix + "BookOfShadowsPurchased");
        DurablePrefs.DeleteKey(SavePrefix + "JokerWildCards");
        DurablePrefs.DeleteKey(RankGiftsClaimedKey);
        DurablePrefs.DeleteKey(LevelPrizePaidKey);
        DurablePrefs.DeleteKey(RankCelebratedKey);
        StartLevelPrizesIfNew();
        DurablePrefs.DeleteKey(SavePrefix + "AlbumSeasonIndex");
        DurablePrefs.DeleteKey(SavePrefix + "AlbumSeasonNotice");
        DurablePrefs.DeleteKey(SavePrefix + "DailyBonusStreak");
        DurablePrefs.DeleteKey(SavePrefix + "LastDailyBonusClaimDate");
        DurablePrefs.DeleteKey(SavePrefix + "DailyBonusStreakSaveUses");
        DurablePrefs.DeleteKey(SavePrefix + "LastDailySpinClaimDate");
        DurablePrefs.DeleteKey(SavePrefix + "LastSocialHelpRequestDate");
        DurablePrefs.DeleteKey(SavePrefix + "SocialHelpRequestsUsedToday");
        DurablePrefs.DeleteKey(SavePrefix + "AutoDropPowerUps");
        DurablePrefs.DeleteKey(SavePrefix + "RoomJackpotPot");
        ClearRoomJackpotPotKeys();
        ClearRoomRestoreKeys();
        ClearRoomManaBetKeys();

        ClearRoomIngredientKeys();

        ClearCellRewardKeys();
        ClearAlbumCardKeys();
        ClearAlbumRewardClaimKeys();
    }

    private void ClearAlbumCardKeys()
    {
        IReadOnlyList<AlbumCardDefinition> grimoireCards = CardAlbumCatalog.AllCards;
        for (int index = 0; index < grimoireCards.Count; index++)
        {
            DurablePrefs.DeleteKey(GetGrimoireCardKey(grimoireCards[index].Id));
            DurablePrefs.DeleteKey(GetGrimoireCardUnseenKey(grimoireCards[index].Id));
        }

        IReadOnlyList<BookOfShadowsCardDefinition> shadowsCards = CardAlbumCatalog.AllBookOfShadowsCards;
        for (int index = 0; index < shadowsCards.Count; index++)
        {
            DurablePrefs.DeleteKey(GetBookOfShadowsCardKey(shadowsCards[index].Id));
            DurablePrefs.DeleteKey(GetBookOfShadowsCardUnseenKey(shadowsCards[index].Id));
        }
    }

    private void ClearAlbumRewardClaimKeys()
    {
        IReadOnlyList<GrimoireEntryDefinition> grimoireEntries = CardAlbumCatalog.GrimoireOneEntries;
        for (int index = 0; index < grimoireEntries.Count; index++)
        {
            DurablePrefs.DeleteKey(GetGrimoireEntryRewardClaimedKey(grimoireEntries[index]));
        }

        DurablePrefs.DeleteKey(GetGrimoireCompletionRewardClaimedKey());

        IReadOnlyList<BookOfShadowsSetDefinition> shadowSets = CardAlbumCatalog.BookOfShadowsSets;
        for (int setIndex = 0; setIndex < shadowSets.Count; setIndex++)
        {
            IReadOnlyList<BookOfShadowsEntryDefinition> entries = shadowSets[setIndex].Entries;
            for (int entryIndex = 0; entryIndex < entries.Count; entryIndex++)
            {
                DurablePrefs.DeleteKey(GetBookOfShadowsEntryRewardClaimedKey(entries[entryIndex]));
            }
        }

        DurablePrefs.DeleteKey(GetBookOfShadowsCompletionRewardClaimedKey());
    }

    private static string GetGrimoireCardKey(string cardId)
    {
        return SavePrefix + "Album.Grimoire." + cardId;
    }

    private static string GetBookOfShadowsCardKey(string cardId)
    {
        return SavePrefix + "Album.BookOfShadows." + cardId;
    }

    private static string GetGrimoireCardUnseenKey(string cardId)
    {
        return SavePrefix + "Album.Grimoire.Unseen." + cardId;
    }

    private static string GetBookOfShadowsCardUnseenKey(string cardId)
    {
        return SavePrefix + "Album.BookOfShadows.Unseen." + cardId;
    }

    private static string GetGrimoireEntryRewardClaimedKey(GrimoireEntryDefinition entry)
    {
        return SavePrefix + $"Album.Grimoire.EntryRewardClaimed.{entry.GrimoireNumber}.{entry.EntryNumber}";
    }

    private static string GetGrimoireCompletionRewardClaimedKey()
    {
        return SavePrefix + "Album.Grimoire.CompletionRewardClaimed.1";
    }

    private static string GetBookOfShadowsEntryRewardClaimedKey(BookOfShadowsEntryDefinition entry)
    {
        return SavePrefix + $"Album.BookOfShadows.EntryRewardClaimed.{entry.SetNumber}.{entry.EntryNumber}";
    }

    private static string GetBookOfShadowsCompletionRewardClaimedKey()
    {
        return SavePrefix + "Album.BookOfShadows.CompletionRewardClaimed.1";
    }

    private void ClearRoomIngredientKeys()
    {
        foreach (RoomDefinition room in RealmContentCatalog.AllRooms)
        {
            IReadOnlyList<IngredientRequirement> requirements = room.Ingredients;
            for (int index = 0; index < requirements.Count; index++)
            {
                DurablePrefs.DeleteKey(SavePrefix + "Ingredient." + requirements[index].Name);
            }
        }
    }

    private void ClearCellRewardKeys()
    {
        DurablePrefs.DeleteKey(SavePrefix + "CellReward.Card");
        DurablePrefs.DeleteKey(SavePrefix + "CellReward.Double Prize");
        DurablePrefs.DeleteKey(SavePrefix + "CellReward.Chest");
        for (int index = 0; index < CellReward.InventoryRewardNames.Count; index++)
        {
            DurablePrefs.DeleteKey(SavePrefix + "CellReward." + CellReward.InventoryRewardNames[index]);
        }
    }

    private void ClearRoomRestoreKeys()
    {
        foreach (RoomDefinition room in RealmContentCatalog.AllRooms)
        {
            DurablePrefs.DeleteKey(GetRoomRestoreKey(room));
            DurablePrefs.DeleteKey(GetRoomStateOverrideKey(room));
        }
    }

    private void ClearRoomJackpotPotKeys()
    {
        DurablePrefs.DeleteKey(JackpotDryStreakKey);
        foreach (RoomDefinition room in RealmContentCatalog.AllRooms)
        {
            DurablePrefs.DeleteKey(GetRoomJackpotPotKey(room));
            DurablePrefs.DeleteKey(GetBlackoutReserveKey(room));
        }
    }

    private void ClearRoomManaBetKeys()
    {
        foreach (RoomDefinition room in RealmContentCatalog.AllRooms)
        {
            DurablePrefs.DeleteKey(GetRoomManaBetKey(room));
        }
    }

    private void LoadActiveRoomJackpotPot()
    {
        int minimumPot = ActiveProgression.MinimumJackpotPot;
        CurrentRoomJackpotPot = Mathf.Max(minimumPot, DurablePrefs.GetInt(GetRoomJackpotPotKey(RealmContentCatalog.ActivePrototypeRoom), minimumPot));
    }

    private static string GetShortIngredientName(string name)
    {
        if (name == "Gilded Azalea Petals") return "Azalea";
        if (name == "Sunwarm Dewdrops") return "Dewdrops";
        if (name == "Honeyglow Pollen") return "Pollen";
        if (name == "Amberroot Shavings") return "Amberroot";
        if (name == "Arboretum Heartseed") return "Heartseed";
        return name;
    }

    // Per-room save keys use the room's permanent Id (Assets/Editor/room_ids.txt) so renaming a room in the sheet keeps
    // its progress. Saves from before the Ids were keyed by room name; MigrateRoomKeysToIds moves those over on load.
    private static readonly string[] RoomKeyKinds = { "Restored.", "DevRoomState.", "RoomJackpotPot.", "RoomManaBet." };

    private static string GetRoomRestoreKey(RoomDefinition room)
    {
        return SavePrefix + "Restored." + room.Id;
    }

    private static string GetRoomStateOverrideKey(RoomDefinition room)
    {
        return SavePrefix + "DevRoomState." + room.Id;
    }

    private static string GetRoomJackpotPotKey(RoomDefinition room)
    {
        return SavePrefix + "RoomJackpotPot." + room.Id;
    }

    private static string GetBlackoutReserveKey(RoomDefinition room)
    {
        return SavePrefix + "BlackoutReserve." + room.Id;
    }

    private static string GetRoomManaBetKey(RoomDefinition room)
    {
        return SavePrefix + "RoomManaBet." + room.Id;
    }

    // Moves name-keyed room data to Id keys. Idempotent: an existing Id key wins and the name key is removed.
    private static void MigrateRoomKeysToIds()
    {
        bool moved = false;
        foreach (RoomDefinition room in RealmContentCatalog.AllRooms)
        {
            if (room.Id == room.Name)
            {
                continue;
            }

            foreach (string kind in RoomKeyKinds)
            {
                string nameKey = SavePrefix + kind + room.Name;
                if (!DurablePrefs.HasKey(nameKey))
                {
                    continue;
                }

                string idKey = SavePrefix + kind + room.Id;
                if (!DurablePrefs.HasKey(idKey))
                {
                    DurablePrefs.SetInt(idKey, DurablePrefs.GetInt(nameKey, 0));
                }

                DurablePrefs.DeleteKey(nameKey);
                moved = true;
            }
        }

        if (moved)
        {
            DurablePrefs.Save();
        }
    }

    private static int RoundWheelValue(float value)
    {
        if (value >= 1000f)
        {
            return Mathf.RoundToInt(value / 100f) * 100;
        }

        if (value >= 250f)
        {
            return Mathf.RoundToInt(value / 25f) * 25;
        }

        return Mathf.RoundToInt(value / 5f) * 5;
    }
}

public sealed class AwardedAlbumCardRecord
{
    private AwardedAlbumCardRecord(string albumName, string cardName, string potionName, string rarityLabel, int stars, bool isNew, int copies)
    {
        AlbumName = albumName;
        CardName = cardName;
        PotionName = potionName;
        RarityLabel = rarityLabel;
        Stars = stars;
        IsNew = isNew;
        Copies = copies;
    }

    public string AlbumName { get; }
    public bool IsBookOfShadows => AlbumName == "Book of Shadows";
    public string CardName { get; }
    public string PotionName { get; }
    public string RarityLabel { get; }
    public int Stars { get; }
    public bool IsNew { get; }
    public int Copies { get; }

    public static AwardedAlbumCardRecord FromGrimoire(AlbumCardDefinition card, bool isNew, int copies)
    {
        return new AwardedAlbumCardRecord("Grimoire", card.CardName, card.PotionName, card.Tier.ToString(), card.Stars, isNew, copies);
    }

    public static AwardedAlbumCardRecord FromBookOfShadows(BookOfShadowsCardDefinition card, bool isNew, int copies)
    {
        return new AwardedAlbumCardRecord("Book of Shadows", card.CardName, card.PotionName, "Regular", card.Stars, isNew, copies);
    }
}

public readonly struct DailyBonusRewardDefinition
{
    public static readonly DailyBonusRewardDefinition Empty = new DailyBonusRewardDefinition(0, 0, 0, "", 0, "");

    public DailyBonusRewardDefinition(int day, int mana, int crystals, string itemName, int itemQuantity, string label)
    {
        Day = day;
        Mana = mana;
        Crystals = crystals;
        ItemName = itemName;
        ItemQuantity = itemQuantity;
        Label = label;
    }

    public int Day { get; }
    public int Mana { get; }
    public int Crystals { get; }
    public string ItemName { get; }
    public int ItemQuantity { get; }
    public string Label { get; }

    public string Summary
    {
        get
        {
            List<string> parts = new List<string>();
            if (Mana > 0)
            {
                parts.Add($"{Mana:N0} Mana");
            }

            if (Crystals > 0)
            {
                parts.Add($"{Crystals:N0} Crystals");
            }

            if (!string.IsNullOrEmpty(ItemName) && ItemQuantity > 0)
            {
                string quantityText = ItemName == "Clairvoyance" ? $"{ItemQuantity}m" : $"x{ItemQuantity}";
                parts.Add($"{ItemName} {quantityText}");
            }

            return parts.Count == 0 ? "No reward" : string.Join(" + ", parts);
        }
    }

    public PrototypeRewardGrant ToRewardGrant()
    {
        List<PrototypeRewardItem> items = new List<PrototypeRewardItem>();
        int clairvoyanceMinutes = 0;
        if (!string.IsNullOrEmpty(ItemName) && ItemQuantity > 0)
        {
            if (ItemName == "Clairvoyance")
            {
                clairvoyanceMinutes = ItemQuantity;
            }
            else
            {
                items.Add(new PrototypeRewardItem(ItemName, ItemQuantity));
            }
        }

        return new PrototypeRewardGrant(Label, Mana, Crystals, clairvoyanceMinutes, 0, items);
    }
}

public readonly struct PrototypeRewardGrant
{
    public PrototypeRewardGrant(string source, int mana, int crystals, int clairvoyanceMinutes, int jackpotSpins, IReadOnlyList<PrototypeRewardItem> items)
    {
        Source = source;
        Mana = mana;
        Crystals = crystals;
        ClairvoyanceMinutes = clairvoyanceMinutes;
        JackpotSpins = jackpotSpins;
        Items = items ?? new List<PrototypeRewardItem>();
    }

    public string Source { get; }
    public int Mana { get; }
    public int Crystals { get; }
    public int ClairvoyanceMinutes { get; }
    public int JackpotSpins { get; }
    public IReadOnlyList<PrototypeRewardItem> Items { get; }
}

public readonly struct PrototypeRewardItem
{
    public PrototypeRewardItem(string name, int quantity)
    {
        Name = name;
        Quantity = quantity;
    }

    public string Name { get; }
    public int Quantity { get; }
}
