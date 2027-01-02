using System;
using UnityEngine;

// Prototype economy and progression tuning in one place instead of scattered constants.
// Defaults below are the values the prototype has always used; Resources/config/economy_tuning.json overrides any of
// them without a code change, and the same shape can later be served from Remote Config.
// TODO(product): every value here is a Beta draft, not approved tuning. See Docs/09_OPEN_DECISIONS.md and
// Docs/12_BETA_1_PRODUCTION_READINESS.md ("Config And Tuning").
[Serializable]
public sealed class EconomyTuning
{
    public const string ResourcePath = "config/economy_tuning";

    public StartingInventorySettings StartingInventory = new StartingInventorySettings();
    public ManaCauldronSettings ManaCauldron = new ManaCauldronSettings();
    public DailyBonusSettings DailyBonus = new DailyBonusSettings();
    public DailySpinRewardEntry[] DailySpinRewards =
    {
        DailySpinRewardEntry.ManaOnly(25), DailySpinRewardEntry.ManaOnly(30), DailySpinRewardEntry.ManaOnly(35), DailySpinRewardEntry.ManaOnly(45),
        DailySpinRewardEntry.ManaOnly(50), DailySpinRewardEntry.ManaOnly(60), DailySpinRewardEntry.ManaOnly(70), DailySpinRewardEntry.ManaOnly(75),
        DailySpinRewardEntry.ManaOnly(80), DailySpinRewardEntry.ManaOnly(90), DailySpinRewardEntry.ManaOnly(100), DailySpinRewardEntry.ManaOnly(120),
        DailySpinRewardEntry.ManaOnly(150), new DailySpinRewardEntry { Crystals = 5 },
        new DailySpinRewardEntry { ItemName = "Single Sigil", ItemQuantity = 1 },
        new DailySpinRewardEntry { ItemName = "Multi Sigil", ItemQuantity = 1 },
    };
    public JackpotWheelSettings JackpotWheel = new JackpotWheelSettings();
    public BlackoutReserveSettings BlackoutReserve = new BlackoutReserveSettings();
    public StandardRoundSettings StandardRounds = new StandardRoundSettings();
    public JackpotBingoSettings JackpotBingos = new JackpotBingoSettings();
    public RewardChanceSettings RewardChances = new RewardChanceSettings();
    public IngredientPaceSettings IngredientPace = new IngredientPaceSettings();
    public IngredientMultiplierSettings IngredientMultiplier = new IngredientMultiplierSettings();
    public RoomProgressionSettings RoomProgression = new RoomProgressionSettings();
    public SocialSettings Social = new SocialSettings();
    public PowerUpSettings PowerUps = new PowerUpSettings();
    public PlayerLevelSettings PlayerLevels = new PlayerLevelSettings();
    public RankPointSettings RankPoints = new RankPointSettings();
    // Rank comes from rank points (LOCKED, Docs/LOCKED_DECISIONS.md). Lowest rank first. StartLevel is the level where
    // level-ups alone have earned enough points for the rank; other points get a player there sooner, never later.
    // BonusPercent boosts Daily Bonus mana, Daily Spin mana and album rewards; purchases and Enchanted Trail rewards will
    // use it once those exist. It never touches odds, jackpots, drops or trade value (LOCKED).
    // TODO(product): every amount except StartLevel, Title and BonusPercent is a draft (Docs/11_RANK_REWARDS_V0.1.md).
    public PlayerRankEntry[] PlayerRanks =
    {
        new PlayerRankEntry { StartLevel = 1, Title = "Novice", PointsPerLevel = 100, BonusPercent = 0, MaxBetPercent = 100, DailyMana = 0, FriendManaPerDay = 3, CardGiftsPerDay = 0, GiftMana = 0, GiftCrystals = 0, GiftPowerUps = 0, Look = "Starter avatar" },
        new PlayerRankEntry { StartLevel = 20, Title = "Apprentice", PointsPerLevel = 110, BonusPercent = 2, MaxBetPercent = 150, DailyMana = 25, FriendManaPerDay = 5, CardGiftsPerDay = 0, GiftMana = 1000, GiftCrystals = 50, GiftPowerUps = 2, Look = "New frame" },
        new PlayerRankEntry { StartLevel = 50, Title = "Spellbinder", PointsPerLevel = 125, BonusPercent = 4, MaxBetPercent = 200, DailyMana = 50, FriendManaPerDay = 7, CardGiftsPerDay = 1, GiftMana = 2000, GiftCrystals = 75, GiftPowerUps = 3, Look = "New avatar" },
        new PlayerRankEntry { StartLevel = 90, Title = "Mage", PointsPerLevel = 150, BonusPercent = 5, MaxBetPercent = 250, DailyMana = 75, FriendManaPerDay = 10, CardGiftsPerDay = 1, GiftMana = 3000, GiftCrystals = 100, GiftPowerUps = 4, Look = "New frame" },
        new PlayerRankEntry { StartLevel = 140, Title = "Thaumaturge", PointsPerLevel = 175, BonusPercent = 10, MaxBetPercent = 300, DailyMana = 100, FriendManaPerDay = 12, CardGiftsPerDay = 1, GiftMana = 4500, GiftCrystals = 150, GiftPowerUps = 5, Look = "New avatar" },
        new PlayerRankEntry { StartLevel = 200, Title = "Mystic", PointsPerLevel = 200, BonusPercent = 12, MaxBetPercent = 400, DailyMana = 125, FriendManaPerDay = 15, CardGiftsPerDay = 2, GiftMana = 6000, GiftCrystals = 200, GiftPowerUps = 6, Look = "New frame" },
        new PlayerRankEntry { StartLevel = 275, Title = "Enchanter", PointsPerLevel = 250, BonusPercent = 15, MaxBetPercent = 500, DailyMana = 150, FriendManaPerDay = 18, CardGiftsPerDay = 2, GiftMana = 8000, GiftCrystals = 250, GiftPowerUps = 8, Look = "New avatar" },
        new PlayerRankEntry { StartLevel = 350, Title = "Wizard", PointsPerLevel = 300, BonusPercent = 20, MaxBetPercent = 600, DailyMana = 200, FriendManaPerDay = 20, CardGiftsPerDay = 2, GiftMana = 10000, GiftCrystals = 300, GiftPowerUps = 10, Look = "New frame" },
        new PlayerRankEntry { StartLevel = 425, Title = "Spellmaster", PointsPerLevel = 350, BonusPercent = 25, MaxBetPercent = 800, DailyMana = 250, FriendManaPerDay = 25, CardGiftsPerDay = 3, GiftMana = 13000, GiftCrystals = 400, GiftPowerUps = 12, Look = "New avatar" },
        new PlayerRankEntry { StartLevel = 500, Title = "Archmage", PointsPerLevel = 400, BonusPercent = 30, MaxBetPercent = 1000, DailyMana = 300, FriendManaPerDay = 30, CardGiftsPerDay = 3, GiftMana = 16000, GiftCrystals = 500, GiftPowerUps = 15, Look = "New frame" },
        new PlayerRankEntry { StartLevel = 625, Title = "Grand Archmage", PointsPerLevel = 500, BonusPercent = 35, MaxBetPercent = 1250, DailyMana = 350, FriendManaPerDay = 35, CardGiftsPerDay = 3, GiftMana = 20000, GiftCrystals = 650, GiftPowerUps = 18, Look = "New avatar" },
        new PlayerRankEntry { StartLevel = 775, Title = "Paragon", PointsPerLevel = 600, BonusPercent = 40, MaxBetPercent = 1500, DailyMana = 400, FriendManaPerDay = 40, CardGiftsPerDay = 4, GiftMana = 25000, GiftCrystals = 800, GiftPowerUps = 22, Look = "Avatar + frame" },
        new PlayerRankEntry { StartLevel = 950, Title = "Ascendant", PointsPerLevel = 800, BonusPercent = 45, MaxBetPercent = 1750, DailyMana = 450, FriendManaPerDay = 45, CardGiftsPerDay = 4, GiftMana = 30000, GiftCrystals = 1000, GiftPowerUps = 26, Look = "Avatar + frame" },
        new PlayerRankEntry { StartLevel = 1000, Title = "Sorcerer Supreme", PointsPerLevel = 1000, BonusPercent = 50, MaxBetPercent = 2000, DailyMana = 500, FriendManaPerDay = 50, CardGiftsPerDay = 5, GiftMana = 50000, GiftCrystals = 1500, GiftPowerUps = 30, Look = "Avatar + frame" },
    };

    private static EconomyTuning current;

    // Loaded on first use. If that first use happens somewhere Unity forbids Resources.Load (a MonoBehaviour constructor
    // or field initializer), the built-in defaults are returned for that call only and the file is loaded next time.
    public static EconomyTuning Current
    {
        get
        {
            if (current != null)
            {
                return current;
            }

            EconomyTuning loaded = Load(out bool loadAllowed);
            if (loadAllowed)
            {
                current = loaded;
            }

            return loaded;
        }
    }

    // How many reads fell back to defaults because they happened during object construction (should stay 0).
    public static int DeferredLoadCount { get; private set; }

    // Test hook: replace (or clear, with null) the active tuning.
    public static void OverrideForTests(EconomyTuning tuning)
    {
        current = tuning;
    }

    public static EconomyTuning Load()
    {
        return Load(out _);
    }

    private static EconomyTuning Load(out bool loadAllowed)
    {
        loadAllowed = true;
        EconomyTuning tuning = new EconomyTuning();
        TextAsset asset;
        try
        {
            asset = Resources.Load<TextAsset>(ResourcePath);
        }
        catch (UnityException exception)
        {
            loadAllowed = false;
            DeferredLoadCount++;
            Debug.LogWarning($"{ResourcePath}.json was requested during object construction; using built-in defaults for this read. Move the read to Awake/Start. {exception.Message}");
            return tuning;
        }

        if (asset == null || string.IsNullOrWhiteSpace(asset.text))
        {
            return tuning;
        }

        try
        {
            JsonUtility.FromJsonOverwrite(asset.text, tuning);
        }
        catch (ArgumentException exception)
        {
            Debug.LogWarning($"Ignoring malformed {ResourcePath}.json; using built-in defaults. {exception.Message}");
            return new EconomyTuning();
        }

        return tuning;
    }

    [Serializable]
    public sealed class StartingInventorySettings
    {
        public int Mana = 5420;
        public int Crystals = 50;
        public int ClairvoyanceMinutes = 0;
        public int SingleSigils = 3;
        public int MultiSigils = 1;
        public int PandoraSigils = 1;
    }

    [Serializable]
    public sealed class ManaCauldronSettings
    {
        public int StartingAmount = 80;
        public int Capacity = 120;
        public int BaseRefill = 40;
        // Each restored potion adds these times its realm number, so a realm 5 potion counts five times.
        public int CapacityPerRestoredRoom = 20;
        public int RefillPerRestoredRoom = 20;
        public int RefillSeconds = 3600;
    }

    [Serializable]
    public sealed class DailyBonusSettings
    {
        // "Scaled mana" = BaseMana + ManaPerRestoredRoom x realm number for each restored potion; days with AddScaledMana
        // add it to Mana. Scaled mana / BaseMana is also how much Daily Spin and level-up mana have grown, so rewards keep
        // pace with bets, which rise by realm. Crystal and power-up prizes stay flat because crystal prices do.
        public int BaseMana = 300;
        public int ManaPerRestoredRoom = 25;
        public int[] StreakSaveCrystalCosts = { 0, 50, 100, 200, 300 };
        public DailyBonusDayEntry[] Days =
        {
            new DailyBonusDayEntry { AddScaledMana = true, Label = "Mana" },
            new DailyBonusDayEntry { Crystals = 20, Label = "Crystals" },
            new DailyBonusDayEntry { ItemName = "Single Sigil", ItemQuantity = 1, Label = "Power-Up" },
            new DailyBonusDayEntry { ItemName = "Clairvoyance", ItemQuantity = 15, Label = "Timed Boost" },
            new DailyBonusDayEntry { ItemName = "Card Pack", ItemQuantity = 1, Label = "Card Pack" },
            new DailyBonusDayEntry { ItemName = "Pandora Sigil", ItemQuantity = 1, Label = "Curiosity" },
            new DailyBonusDayEntry { AddScaledMana = true, Mana = 250, Crystals = 25, ItemName = "Pandora Sigil", ItemQuantity = 1, Label = "Daily Chest" },
        };
    }

    [Serializable]
    public sealed class DailyBonusDayEntry
    {
        public bool AddScaledMana;
        public int Mana;
        public int Crystals;
        public string ItemName = "";
        public int ItemQuantity;
        public string Label = "";
    }

    [Serializable]
    public sealed class DailySpinRewardEntry
    {
        public int Mana;
        public int Crystals;
        public string ItemName = "";
        public int ItemQuantity;

        public static DailySpinRewardEntry ManaOnly(int amount)
        {
            return new DailySpinRewardEntry { Mana = amount };
        }
    }

    [Serializable]
    public sealed class JackpotWheelSettings
    {
        // Relative odds per segment out of their total (segments 0-7 standard, 8 Jackpot, 9 Epic, 10 Legendary).
        public int[] SegmentWeights = { 18, 14, 14, 12, 11, 10, 8, 7, 3, 2, 1 };
        // Standard segment payouts as a fraction of the room's jackpot pot.
        public float[] StandardMultipliers = { 0.2f, 0.3f, 0.4f, 0.6f, 0.8f, 1f, 1.25f, 1.5f };
    }

    // TODO(product): draft amounts for the 4th room's Magic Reserve; see Docs/OPEN_DECISIONS.md.
    [Serializable]
    public sealed class BlackoutReserveSettings
    {
        // What one blackout adds, by how many cards the round was played with.
        public int PercentWith1Card = 2;
        public int PercentWith2Cards = 2;
        public int PercentWith4Cards = 3;
        public int PercentWith6Cards = 5;
        // Blackouts in one round that earn a spin of their own (Power of Four), and two (Total Eclipse).
        public int BonusSpinBlackouts = 4;
        public int DoubleBonusBlackouts = 6;
        public int MaxBallCalls = 72;
    }

    // Balls called in a standard room: between the generous 0.1.40 counts and the too tight 0.1.41 ones, so a round without
    // a Bingo is now and then with 4 cards, not often (product owner, 2027-01-02).
    // TODO(product): draft values; see Docs/OPEN_DECISIONS.md.
    [Serializable]
    public sealed class StandardRoundSettings
    {
        public int CallsWith1Card = 35;
        public int CallsWith2Cards = 37;
        public int CallsWith4Cards = 39;
        public int CallsWith6Cards = 41;
        // Free daubs shorten the round by less than they are worth, so power-ups always help, down to MinCalls.
        public int MinCalls = 24;
        public int FewerCallsPerFreeDaub = 2; // for each free daub per card, on average
    }

    // Jackpot spins from single bingos in standard rooms; see JackpotBingo.
    // TODO(product): draft values; see Docs/OPEN_DECISIONS.md.
    [Serializable]
    public sealed class JackpotBingoSettings
    {
        public float ChancePerBingo = 0.04f;
        // After this many plays in a row without a spin, the next bingo wins one.
        public int SureAfterPlaysWith1Card = 55;
        public int SureAfterPlaysWith2Cards = 28;
        public int SureAfterPlaysWith4Cards = 16;
        public int SureAfterPlaysWith6Cards = 10;
    }

    // Bets and card counts raise every chance (product owner, 2027-01-02). Bonuses add up on top of 1 card at the lowest
    // bet: 0.2 = 20% likelier. TODO(product): every amount is a draft; see Docs/OPEN_DECISIONS.md.
    [Serializable]
    public sealed class RewardChanceSettings
    {
        public float SquareBonusAtMaxBet = 0.2f;
        public float SquareBonusWith2Cards = 0.05f;
        public float SquareBonusWith4Cards = 0.1f;
        public float SquareBonusWith6Cards = 0.2f;
        public float MaxSquareChance = 0.95f;
        public float RareBonusAtMaxBet = 1f;
        public float RareBonusWith2Cards = 0.1f;
        public float RareBonusWith4Cards = 0.25f;
        public float RareBonusWith6Cards = 0.5f;
        // Next to the other prizes in CellReward's list (crystals are 16). Ancient cards never come from a round (LOCKED).
        public float GildedSquareWeight = 0.7f;
        public int MaxGildedSquaresPerRound = 1;
    }

    // How long rooms take (LOCKED: weeks, not minutes). Games are counted with 4 cards at the lowest bet; the highest bet
    // is 4 times faster. Recipe amounts stay as the Google Sheet has them. TODO(product): draft values.
    [Serializable]
    public sealed class IngredientPaceSettings
    {
        // The first realm takes a few days, to hook a first-time player (product owner, 2027-01-02); then rooms slow down.
        public int[] FirstRealmGames = { 10, 13, 15, 20 };
        public int SecondRealmFirstRoomGames = 100;
        public int ExtraGamesPerRoom = 200;
        public int MaxGames = 2500;
        // When each rarity is finished, as a share of the room's games.
        public float UncommonShare = 0.5f;
        public float RareShare = 0.75f;
        public float KeyIngredientShare = 1f;
        // At most this share of Bingos drops an uncommon, rare or key ingredient, so common ones always keep coming.
        public float MaxScarceShare = 0.6f;
        // For 4 cards; a blackout card counts as 5 Bingos. Standard rooms really average about 2.4 with 3 power-ups: counting
        // 2 makes ingredients a little quicker than the games above (product owner asked to win more, 2027-01-02).
        public float StandardRoomBingosPerGame = 2.0f;
        public float BlackoutRoomBingosPerGame = 6.2f;
    }

    // Locked rule (LOCKED_DECISIONS.md, Ingredients and Potion Restoration): the card potion multiplier follows the mana
    // bet. Past DoubleAbove of the room's max bet -> 2x, past TripleAbove -> 3x, the max bet -> MaxMultiplier (4x).
    // "Of possible bet" = a fraction of the room's max bet (not position in the min-max range). Provisionally approved
    // 2026-11-22: card count already scales potion chances (each card has its own potion cells), so the multiplier only
    // tracks mana per card and the two increases stay independent.
    // TODO(product): the 0.5 / 0.75 thresholds are still Beta draft values; retune here or in economy_tuning.json.
    [Serializable]
    public sealed class IngredientMultiplierSettings
    {
        public float DoubleAboveBetFraction = 0.5f;
        public float TripleAboveBetFraction = 0.75f;
        public int MaxMultiplier = 4;
    }

    [Serializable]
    public sealed class RoomProgressionSettings
    {
        // Per-room values derive from realm number (1-based) and room number (1-4, room 4 = special).
        public int MinBetBase = 25;
        public int MinBetPerRealm = 25;
        // Highest bet for the first rank, as a multiple of the room's lowest; PlayerRanks.MaxBetPercent raises it.
        public int StandardMaxBetMultiplier = 3;
        public int SpecialMaxBetMultiplier = 4;
        // Prizes that need a minimum bet (CellReward) measure the bet on this scale, so the same share of a player's own
        // range opens them at every rank.
        public int StandardPrizeBetMultiplier = 6;
        public int SpecialPrizeBetMultiplier = 8;
        public int BetStep = 25;
        public int LargeBetStep = 50;
        public int LargeBetStepFromRealm = 4;
        public int MinimumPotBase = 250;
        public int MinimumPotPerRealm = 250;
        public int MinimumPotPerRoom = 125;
        public float JackpotContributionBase = 0.10f;
        public float JackpotContributionPerRealm = 0.01f;
        public float JackpotContributionSpecialBonus = 0.03f;
        public float XpMultiplierPerLevel = 0.08f;
        public float StandardNoBingoIngredientChance = 0.022f;
        public float SpecialNoBingoIngredientChance = 0.016f;
        public float StandardCellRewardChance = 0.75f;
        public float SpecialCellRewardChance = 0.60f;
        public int RestoreManaBase = 1000;
        public int RestoreManaPerRealm = 1000; // keeps pace with the bets, which also rise evenly by realm
        public int RestoreManaPerRoom = 250;
        // Brewing a restored room's potion again pays this share of its restore mana, plus the same cards.
        // TODO(product): draft value; the final Brew Again mana is open (Docs/OPEN_DECISIONS.md).
        public float BrewAgainManaFraction = 0.25f;
        // LOCKED (product owner, 2027-01-02): every potion made gives a card pack and a gilded card, and finishing a
        // realm gives a card pack and an ancient card on top.
        public int CardPackSize = 5; // regular cards (product owner, 2027-01-02)
        public int PotionCardPacks = 1;
        public int PotionGildedCards = 1;
        public int RealmCardPacks = 1;
        public int RealmAncientCards = 1;
    }

    [Serializable]
    public sealed class SocialSettings
    {
        public int DailyHelpRequestLimit = 7;
        public int FriendManaAmount = 10;
        public int FriendDailyManaLimit = 3;
        public int FreebieExpirationDays = 14;
    }

    [Serializable]
    public sealed class PowerUpSettings
    {
        public int CrystalCost = 10;
        public float WildDaubOfferChance = 1f / 15f;
        // TODO(product): draft value; the final pick time is open (Docs/OPEN_DECISIONS.md).
        public float WildDaubPickSeconds = 8f;
        public int ClairvoyanceActivationMinutes = 15;
    }

    [Serializable]
    public sealed class PlayerRankEntry
    {
        public int StartLevel;
        public string Title;
        public int PointsPerLevel = 100; // rank points for a level-up at this rank; other points scale with it (100 = x1)
        public int BonusPercent;
        public int MaxBetPercent = 100; // how far this rank can bet, as a share of a room's own highest bet
        public int DailyMana; // added to every Daily Bonus claim
        public int FriendManaPerDay; // friends a player can send mana to, and receive it from, each day
        public int CardGiftsPerDay; // duplicate cards sent, and received, each day; 0 = not open yet
        public int GiftMana; // one-time gift for reaching the rank
        public int GiftCrystals;
        public int GiftPowerUps;
        public string Look = ""; // avatar or frame unlocked; art not made yet
    }

    // TODO(product): draft amounts (Docs/OPEN_DECISIONS.md). All are multiplied by the rank's PointsPerLevel / 100.
    [Serializable]
    public sealed class RankPointSettings
    {
        public int PurchasePointsPerDollar = 10; // used once the store exists; no cap (product owner, 2027-01-02)
        public StreakPointEntry[] DailyStreak =
        {
            new StreakPointEntry { Day = 7, Points = 50 },
            new StreakPointEntry { Day = 14, Points = 75 },
            new StreakPointEntry { Day = 30, Points = 150 },
            new StreakPointEntry { Day = 60, Points = 250 },
            new StreakPointEntry { Day = 100, Points = 400 },
            new StreakPointEntry { Day = 180, Points = 600 },
            new StreakPointEntry { Day = 365, Points = 1000 },
        };

        // Points for reaching exactly this streak day, or 0. After the last milestone it repeats (day 730, 1095...).
        public int GetDailyStreakPoints(int day)
        {
            for (int index = 0; index < DailyStreak.Length; index++)
            {
                if (DailyStreak[index].Day == day)
                {
                    return DailyStreak[index].Points;
                }
            }

            StreakPointEntry last = DailyStreak.Length > 0 ? DailyStreak[DailyStreak.Length - 1] : null;
            return last != null && last.Day > 0 && day > last.Day && day % last.Day == 0 ? last.Points : 0;
        }
    }

    [Serializable]
    public sealed class StreakPointEntry
    {
        public int Day;
        public int Points;
    }

    [Serializable]
    public sealed class PlayerLevelSettings
    {
        // XP to finish a level = FirstLevelXp + XpStepPerLevel * n + XpGrowthPerLevelSquared * n * n, where n is levels
        // already finished. Tuned to the product owner's benchmark: about 6 years of daily play to reach Level 417, and
        // even the first level takes more than one game (assumes 15 rounds, about an hour, a day at about 1,000 XP each).
        // Changing these is safe for saves: BingoRewardTracker keeps every player's level.
        // TODO(product): draft values; the final XP curve is open (Docs/OPEN_DECISIONS.md).
        public int FirstLevelXp = 2000;
        public int XpStepPerLevel = 370;
        public int XpGrowthPerLevelSquared = 0;
        // Rounds each day that pay full XP (about 2.5 hours of play); later rounds that day pay the lower percentage.
        // Only XP changes. The day rolls over at midnight UTC, like the other daily limits.
        public int DailyFullXpRounds = 40;
        public int XpPercentAfterDailyRounds = 50;
        // Prize for every level gained: mana, crystals and power-ups, each growing slowly with the level.
        // TODO(product): draft amounts (Docs/OPEN_DECISIONS.md).
        public int PrizeManaBase = 100;
        public int PrizeManaPerLevel = 10;
        public int PrizeCrystals = 5;
        public int PrizeLevelsPerExtraCrystal = 30;
        public int PrizePowerUps = 1;
        public int PrizeLevelsPerExtraPowerUp = 200;
    }
}
