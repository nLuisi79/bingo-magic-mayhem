// What the Android back button (Escape in the editor) does on each screen. Pure so it can be tested.
// Open pop-ups always close first; a round in progress or the jackpot spin ignores back so a tap can't lose a round.
public enum PrototypeScreen
{
    None,
    WorldMap,
    RealmMap,
    RoomEntry,
    Gameplay,
    PlayerDen,
    ManaCauldron,
    JackpotSpin,
}

public enum BackAction
{
    Ignore,
    CloseModal,
    ConfirmQuit,
    GoToWorldMap,
    GoToRealmMap,
    GoToRoomEntry,
    GoToDen,
}

public static class PhoneNavigation
{
    // roundEndOpen: the round-end reward panel (or card reveal) is up. Its Collect/Continue button is the only way out,
    // so back does nothing; leaving any other way would skip collecting the round's rewards.
    public static BackAction Resolve(PrototypeScreen screen, bool modalOpen, bool roundActive, bool roundEndOpen = false)
    {
        if (modalOpen)
        {
            return BackAction.CloseModal;
        }

        if (roundEndOpen)
        {
            return BackAction.Ignore;
        }

        switch (screen)
        {
            case PrototypeScreen.WorldMap:
                return BackAction.ConfirmQuit;
            case PrototypeScreen.RealmMap:
            case PrototypeScreen.PlayerDen:
                return BackAction.GoToWorldMap;
            case PrototypeScreen.RoomEntry:
                return BackAction.GoToRealmMap;
            case PrototypeScreen.Gameplay:
                return roundActive ? BackAction.Ignore : BackAction.GoToRoomEntry;
            case PrototypeScreen.ManaCauldron:
                return BackAction.GoToDen;
            default:
                return BackAction.Ignore;
        }
    }

    // Labels of buttons that dismiss a pop-up, best first. Matched case-insensitively against the button's text.
    public static readonly string[] DismissLabels = { "close", "back", "ok", "cancel", "no", "not now", "stay", "done", "got it", "continue" };

    public static int DismissRank(string label)
    {
        string text = (label ?? string.Empty).Trim().ToLowerInvariant();
        for (int index = 0; index < DismissLabels.Length; index++)
        {
            if (text == DismissLabels[index] || text.StartsWith(DismissLabels[index] + " "))
            {
                return index;
            }
        }

        return -1;
    }
}
