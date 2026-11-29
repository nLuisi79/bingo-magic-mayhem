using BingoMagicMayhem.Infrastructure;

// One-time tips for a brand-new player (closed beta, Docs/22_BETA_TESTER_READINESS.md). Each shows on its screen until
// dismissed; "Skip all tips" turns them all off. Fresh New Player in Prototype Settings brings them back.
// TODO(product): final tutorial/onboarding copy and flow. These are short beta tips, not the onboarding design.
public static class FirstTimeTips
{
    public const string SeenPrefix = "BMM.Tips.Seen.";
    public const string SkipAllKey = "BMM.Tips.SkipAll";

    public sealed class Tip
    {
        public Tip(PrototypeScreen screen, string id, string title, string body)
        {
            Screen = screen;
            Id = id;
            Title = title;
            Body = body;
        }

        public PrototypeScreen Screen { get; }
        public string Id { get; }
        public string Title { get; }
        public string Body { get; }
    }

    public static readonly Tip[] All =
    {
        new Tip(PrototypeScreen.WorldMap, "world_map", "Welcome to Bingo Magic Mayhem!",
            "Tap a realm to enter it. Your journey starts in Sunpetal Conservatory."),
        new Tip(PrototypeScreen.RealmMap, "realm_map", "Rooms and restoring",
            "Each medallion is a bingo room. Play a room to collect its ingredients, then restore it to open the next room."),
        new Tip(PrototypeScreen.RoomEntry, "room_entry", "Cards and mana",
            "Pick 1, 2, 4 or 6 cards and your mana per card. More cards means more chances to find ingredients. More mana per card makes potions worth more, up to x4."),
        new Tip(PrototypeScreen.Gameplay, "gameplay", "Daub to win",
            "Numbers are called for you. Tap them on your cards to daub them. Lines, columns and diagonals count as bingos automatically, so keep daubing until the round ends."),
        new Tip(PrototypeScreen.PlayerDen, "player_den", "Your Player's Den",
            "Daily rewards, your Inbox, the Library and more live here. Settings has the Tester Report for sending feedback."),
    };

    public static Tip NextFor(PrototypeScreen screen)
    {
        if (DurablePrefs.GetInt(SkipAllKey, 0) == 1)
        {
            return null;
        }

        foreach (Tip tip in All)
        {
            if (tip.Screen == screen && DurablePrefs.GetInt(SeenPrefix + tip.Id, 0) == 0)
            {
                return tip;
            }
        }

        return null;
    }

    public static void MarkSeen(Tip tip)
    {
        if (tip == null)
        {
            return;
        }

        DurablePrefs.SetInt(SeenPrefix + tip.Id, 1);
        DurablePrefs.Save();
    }

    public static void SkipAll()
    {
        DurablePrefs.SetInt(SkipAllKey, 1);
        DurablePrefs.Save();
    }

    public static void ResetAll()
    {
        DurablePrefs.DeleteKey(SkipAllKey);
        foreach (Tip tip in All)
        {
            DurablePrefs.DeleteKey(SeenPrefix + tip.Id);
        }

        DurablePrefs.Save();
    }
}
