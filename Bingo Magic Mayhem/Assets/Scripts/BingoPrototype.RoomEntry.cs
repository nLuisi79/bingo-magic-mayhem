using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using BingoMagicMayhem.Cosmetics;
using BingoMagicMayhem.Infrastructure;
using BingoMagicMayhem.Jackpot;
using BingoMagicMayhem.Multiplayer;
using BingoMagicMayhem.Rounds;
using BingoMagicMayhem.UI.Common;
using BingoMagicMayhem.UI.Bazaar;
using BingoMagicMayhem.UI.Collections;
using BingoMagicMayhem.UI.Coven;
using BingoMagicMayhem.UI.Den;
using BingoMagicMayhem.UI.Friends;
using BingoMagicMayhem.UI.Inbox;
using BingoMagicMayhem.UI.Leaderboard;
using BingoMagicMayhem.UI.Market;
using BingoMagicMayhem.UI.Rewards;
using BingoMagicMayhem.UI.RoomEntry;
using BingoMagicMayhem.UI.Trail;
using BingoMagicMayhem.UI.Navigation;
using BingoMagicMayhem.UI.Profile;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Room entry (lobby) screen: header, jackpot and restore panels, card-count options.
// Split out of BingoPrototype.cs to keep that file manageable.
public partial class BingoPrototype
{
    private void BuildLobbyUi()
    {
        EnterScreen(PrototypeScreen.RoomEntry);
        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        StopRoundAndClearCalledHistory();
        ClampManaBetToActiveRoom();

        VerticalLayoutGroup layout = PrepareStage(LobbyStageWidth, LobbyStageHeight, new Color(0.12f, 0.25f, 0.18f, 0.98f), 0, 0);
        layout.enabled = false;
        roomEntryPanelView = contentRoot.gameObject.GetComponent<RoomEntryPanelView>();
        if (roomEntryPanelView == null)
        {
            roomEntryPanelView = contentRoot.gameObject.AddComponent<RoomEntryPanelView>();
        }

        roomEntryPanelView.ResetRuntimeBindings();
        RoomEntryPanelAnimator roomEntryAnimator = contentRoot.gameObject.GetComponent<RoomEntryPanelAnimator>();
        if (roomEntryAnimator == null)
        {
            roomEntryAnimator = contentRoot.gameObject.AddComponent<RoomEntryPanelAnimator>();
        }

        roomEntryPanelView.BindAnimator(roomEntryAnimator);

        BuildLobbyHeader();

        Button back = CreateAnchoredButton(contentRoot, "Back", 18, 112, 54, new Color(0.35f, 0.12f, 0.62f), -710f, 382f);
        back.onClick.AddListener(() => BeginLoadingTransition(BuildRealmMapUi));
        BuildLobbyClairvoyanceRail();

        BuildLobbyRestorePanel();
        BuildLobbyJackpotPanel();
        if (IsBlackoutRoom())
        {
            BuildLobbyReservePanel();
        }

        string pickTitle = IsBlackoutRoom() ? "Pick Cards for Blackout" : "Pick Cards to Play";
        CreateAnchoredText(contentRoot, pickTitle, 44, FontStyle.Bold, new Color(1f, 0.94f, 0.72f), 1180, 58, 0f, -66f);
        string pickNote = IsBlackoutRoom() ? $"Blackouts restore your magic. Fill your reserve to win a spin. {EconomyTuning.Current.BlackoutReserve.BonusSpinBlackouts} blackouts in one game win a spin too, and {EconomyTuning.Current.BlackoutReserve.DoubleBonusBlackouts} win 2." : "Any bingo can win a jackpot spin. 5 bingos on one card always win one.";
        if (rewards.NextRoundHasReducedXp)
        {
            // Shown before the player spends mana on a round that pays less XP.
            pickNote = $"{pickNote} {rewards.GetReducedXpNoteText()}".Trim();
        }

        if (pickNote.Length > 0)
        {
            CreateAnchoredText(contentRoot, pickNote, pickNote.Length > 110 ? 17 : 22, FontStyle.Bold, new Color(0.86f, 0.9f, 1f), 1500, 32, 0f, -106f);
        }

        CreateCardOptionAnchored(1, -570f, -252f);
        CreateCardOptionAnchored(2, -190f, -252f);
        CreateCardOptionAnchored(4, 190f, -252f);
        CreateCardOptionAnchored(6, 570f, -252f);

        GameObject betRow = CreateAnchoredPanel(contentRoot, "LobbyBetRow", new Color(0.97f, 0.89f, 0.68f), RoomEntryBetRowLayout.RowSize.x, RoomEntryBetRowLayout.RowSize.y, RoomEntryBetRowLayout.RowPosition.x, RoomEntryBetRowLayout.RowPosition.y);
        Vector2 stepSize = RoomEntryBetRowLayout.StepButtonSize;
        Button minus = CreateAnchoredButton(betRow.transform, "-", 30, stepSize.x, stepSize.y, new Color(0.35f, 0.12f, 0.62f), -RoomEntryBetRowLayout.StepButtonX, 0f);
        Button plus = CreateAnchoredButton(betRow.transform, "+", 30, stepSize.x, stepSize.y, new Color(0.35f, 0.12f, 0.62f), RoomEntryBetRowLayout.StepButtonX, 0f);
        roomText = CreateAnchoredText(betRow.transform, "", 24, FontStyle.Bold, new Color(0.15f, 0.1f, 0.32f), RoomEntryBetRowLayout.BetTextSize.x, RoomEntryBetRowLayout.BetTextSize.y, 0f, 0f);
        // Potion multiplier earned at this bet (locked rule: higher bet -> more ingredients per bingo).
        Vector2 multiplierSize = RoomEntryBetRowLayout.MultiplierSize;
        lobbyBetMultiplierText = CreateAnchoredText(betRow.transform, "", RoomEntryBetRowLayout.MultiplierValueFontSize, FontStyle.Bold, new Color(0.35f, 0.12f, 0.62f), multiplierSize.x, multiplierSize.y, RoomEntryBetRowLayout.MultiplierX, 0f);
        lobbyBetMultiplierText.supportRichText = true;
        lobbyBetMultiplierText.lineSpacing = RoomEntryBetRowLayout.MultiplierLineSpacing;

        RoomEntryBetRowView betRowView = betRow.AddComponent<RoomEntryBetRowView>();
        betRowView.ResetRuntimeBindings();
        betRowView.Initialize(minus, plus, roomText);
        betRowView.DecreaseRequested += () => AdjustLobbyBet(-GetActiveProgression().BetStep);
        betRowView.IncreaseRequested += () => AdjustLobbyBet(GetActiveProgression().BetStep);
        roomEntryPanelView.BindBetRow(betRowView);
        RefreshLobbyBetText();
        SyncPrototypeMultiplayerLobbyState();
        RefreshLobbyMultiplayerStatus();

        ApplyStageScale(true);
        roomEntryPanelView.ShowIdleState();
    }

    private void BuildLobbyJackpotPanel()
    {
        GameObject tile = CreateAnchoredPanel(contentRoot, "JackpotWheelspin", new Color(0.35f, 0.08f, 0.48f), 300, 178, 610f, 118f);
        Color textColor = Color.white;
        Text titleText = CreateAnchoredText(tile.transform, "Jackpot\nWheelspin", 22, FontStyle.Bold, textColor, 274f, 62f, 0f, 42f);
        Text detailText = CreateAnchoredText(tile.transform, $"Pot {inventory.GetCurrentJackpotPotText()}\n{inventory.GetJackpotSpinText()}", 30, FontStyle.Bold, textColor, 274f, 78f, 0f, -34f);

        Button spinPendingButton = CreateAnchoredButton(contentRoot, "Spin Pending", 16, 178, 34, new Color(0.12f, 0.55f, 0.08f), 610f, 36f);
        Text spinPendingText = spinPendingButton.GetComponentInChildren<Text>();

        RoomEntryJackpotView jackpotView = tile.AddComponent<RoomEntryJackpotView>();
        jackpotView.ResetRuntimeBindings();
        jackpotView.Initialize(titleText, detailText, spinPendingButton, spinPendingText);
        jackpotView.SpinPendingRequested += BuildJackpotSpinUi;
        roomEntryPanelView?.BindJackpotPanel(jackpotView);
        roomEntryPanelView?.ApplyJackpotPanel(BuildRoomEntryJackpotDisplayModel());
    }

    private RoomEntryJackpotDisplayModel BuildRoomEntryJackpotDisplayModel()
    {
        return new RoomEntryJackpotDisplayModel(
            "Jackpot\nWheelspin",
            $"Pot {inventory.GetCurrentJackpotPotText()}\n{inventory.GetJackpotSpinText()}",
            inventory.PendingJackpotSpins > 0,
            "Spin Pending");
    }

    private void BuildLobbyClairvoyanceRail()
    {
        GameObject rail = CreateAnchoredPanel(contentRoot, "LobbyClairvoyanceRail", new Color(0.16f, 0.07f, 0.25f), 150, 132, -710f, -20f);
        Button activate = rail.AddComponent<Button>();
        activate.targetGraphic = rail.GetComponent<Image>();
        activate.interactable = inventory.CanActivateClairvoyance() && !inventory.HasActiveClairvoyance();
        activate.onClick.AddListener(ActivatePrototypeClairvoyance);

        Text title = CreateAnchoredText(rail.transform, "EYE", 26, FontStyle.Bold, new Color(1f, 0.9f, 0.32f), 120, 36, 0f, 34f);
        Text label = CreateAnchoredText(rail.transform, "Clairvoyance", 13, FontStyle.Bold, Color.white, 130, 22, 0f, 4f);
        lobbyClairvoyanceStatusText = CreateAnchoredText(rail.transform, GetLobbyClairvoyanceActionText(), 17, FontStyle.Bold, inventory.HasActiveClairvoyance() ? new Color(0.55f, 1f, 0.85f) : new Color(0.78f, 0.74f, 0.88f), 140, 38, 0f, -34f);
        title.raycastTarget = false;
        label.raycastTarget = false;
        lobbyClairvoyanceStatusText.raycastTarget = false;
    }

    private string GetLobbyClairvoyanceActionText()
    {
        if (inventory.HasActiveClairvoyance())
        {
            return inventory.GetActiveClairvoyanceTimeText();
        }

        return inventory.CanActivateClairvoyance()
            ? "TAP TO ACTIVATE"
            : $"{inventory.ClairvoyanceMinutes}m / NEED 15m";
    }

    private void BuildLobbyHeader()
    {
        GameObject header = CreateAnchoredPanel(contentRoot, "LobbyHeader", new Color(0f, 0f, 0f, 0f), 1500, 184, 0f, 322f);

        CreateAnchoredPanel(header.transform, "LobbyTopBand", new Color(0.09f, 0.04f, 0.15f), 1500, 72, 0f, 52f);
        lobbyManaText = CreateResourcePill(header.transform, "Mana", inventory.GetManaText(), 210f, 185f, 52f);
        lobbyCrystalText = CreateResourcePill(header.transform, "Crystals", inventory.GetCrystalText(), 210f, 410f, 52f);
        lobbyPowerUpText = CreateResourcePill(header.transform, "Power-Ups", inventory.GetPowerUpText(), 210f, 635f, 52f);
        GameObject powerUpPill = lobbyPowerUpText.transform.parent.gameObject;
        Button powerUps = powerUpPill.AddComponent<Button>();
        powerUps.targetGraphic = powerUpPill.GetComponent<Image>();
        powerUps.onClick.AddListener(BuildPlayerDenUi);

        GameObject titlePanel = CreateAnchoredPanel(header.transform, "LobbyRoomTitle", new Color(0.15f, 0.08f, 0.22f), 900, 104, -280f, -44f);
        Text roomNameText = CreateAnchoredText(titlePanel.transform, RealmContentCatalog.ActivePrototypeRoom.Name, 42, FontStyle.Bold, new Color(1f, 0.94f, 0.72f), 860, 50, 0f, 20f);
        Text realmNameText = CreateAnchoredText(titlePanel.transform, RealmContentCatalog.ActivePrototypeRealm.Name, 22, FontStyle.Bold, new Color(1f, 0.78f, 0.35f), 820, 30, 0f, -16f);
        Text potionLabelText = CreateAnchoredText(titlePanel.transform, $"Potion: {RealmContentCatalog.ActivePrototypeRoom.PotionName}", 19, FontStyle.Bold, Color.white, 780, 28, 0f, -44f);
        lobbyMultiplayerTitleText = CreateAnchoredText(titlePanel.transform, string.Empty, 16, FontStyle.Bold, new Color(0.75f, 0.95f, 1f), 540, 22, -150f, -72f);
        lobbyMultiplayerReadinessText = CreateAnchoredText(titlePanel.transform, string.Empty, 14, FontStyle.Bold, new Color(1f, 0.9f, 0.32f), 260, 20, 276f, -72f);
        lobbyMultiplayerDetailText = CreateAnchoredText(titlePanel.transform, string.Empty, 12, FontStyle.Bold, new Color(0.86f, 0.9f, 1f), 860, 20, 0f, -92f);
        lobbyMultiplayerParticipantsText = CreateAnchoredText(titlePanel.transform, string.Empty, 11, FontStyle.Bold, new Color(0.84f, 0.82f, 0.94f), 860, 18, 0f, -112f);

        GameObject modeBadge = CreateAnchoredPanel(titlePanel.transform, $"{RealmContentCatalog.ActivePrototypeRoom.ModeLabel}ModeBadge", new Color(0.18f, 0.11f, 0.34f), 126f, 74f, 334f, -12f);
        Text modeBadgeText = CreateAnchoredText(modeBadge.transform, RealmContentCatalog.ActivePrototypeRoom.ModeLabel.ToUpperInvariant(), 13, FontStyle.Bold, new Color(1f, 0.9f, 0.32f), 116f, 18f, 0f, 20f);
        GameObject modeIcon = CreateAnchoredPanel(modeBadge.transform, $"{RealmContentCatalog.ActivePrototypeRoom.ModeLabel}ModeIcon", new Color(0.96f, 0.86f, 0.62f), 104f, 28f, 0f, -10f);
        Text modeIconText = CreateAnchoredText(modeIcon.transform, GetRoomModeIconText(RealmContentCatalog.ActivePrototypeRoom), 15, FontStyle.Bold, new Color(0.9f, 0.18f, 1f), 96f, 22f, 0f, 0f);

        Text rankText = CreateLevelPill(header.transform, 250f, -75f, 52f, out _);

        RoomEntryHeaderView headerView = header.AddComponent<RoomEntryHeaderView>();
        headerView.ResetRuntimeBindings();
        headerView.Initialize(
            roomNameText,
            realmNameText,
            potionLabelText,
            rankText,
            modeBadge.GetComponent<Image>(),
            modeBadgeText,
            modeIconText);
        roomEntryPanelView?.BindHeader(headerView);
        roomEntryPanelView?.ApplyHeader(BuildRoomEntryHeaderDisplayModel());
    }

    private RoomEntryHeaderDisplayModel BuildRoomEntryHeaderDisplayModel()
    {
        RoomDefinition room = RealmContentCatalog.ActivePrototypeRoom;
        return new RoomEntryHeaderDisplayModel(
            room.Name,
            RealmContentCatalog.ActivePrototypeRealm.Name,
            $"Potion: {room.PotionName}",
            rewards.GetLevelProgressText(),
            room.ModeLabel.ToUpperInvariant(),
            GetRoomModeIconText(room),
            room.IsSpecial);
    }

    private RoomEntryRestorePanelDisplayModel BuildRoomEntryRestorePanelDisplayModel()
    {
        return new RoomEntryRestorePanelDisplayModel(
            RealmContentCatalog.ActivePrototypeRoom.PotionName,
            "Collect ingredients while you play bingo.",
            inventory.GetRestoreStatusText(),
            "Ingredients",
            inventory.GetFullIngredientProgressText(),
            $"{(inventory.ActiveRoomRestored ? "Brew Again" : "Restore")} Reward\n{inventory.GetRestoreRewardText()}",
            GetPotionButtonText(),
            CanMakeActivePotion());
    }

    private bool CanMakeActivePotion()
    {
        return inventory.CanRestoreActiveRoom() || inventory.CanBrewActiveRoomAgain();
    }

    private string GetPotionButtonText()
    {
        if (!inventory.ActiveRoomRestored)
        {
            return "Restore";
        }

        return inventory.CanBrewActiveRoomAgain() ? "Brew Again" : "Restored";
    }

    private void MakeActivePotion()
    {
        if (inventory.ActiveRoomRestored)
        {
            BrewActiveRoomAgain();
        }
        else
        {
            RestoreActiveRoom();
        }
    }

    private static string GetRoomModeIconText(RoomDefinition room)
    {
        return room.IsSpecial ? "25" : "*****";
    }

    // The world map's counter art (pill, round icon, green plus) at any width. The plus is only decoration, as on the map.
    private Text CreateResourcePill(Transform parent, string label, string value, float width, float x, float y)
    {
        const string art = "Nav unity ready/profile inventory/";
        const float height = 59f;
        const float capWidth = 47f;
        GameObject pill = CreateAnchoredPanel(parent, label, Color.clear, width, 69f, x, y);
        float left = -width * 0.5f;
        float bodyLeft = left + 12f; // the round icon sticks out past the pill's left end
        float bodyRight = width * 0.5f;
        CreateMapImage(pill.transform, "Pill left", art + "nav_profileInventoryPill_countPillLeft", capWidth, height, bodyLeft + capWidth * 0.5f, 0f);
        CreateMapImage(pill.transform, "Pill right", art + "nav_profileInventoryPill_countPillRight", capWidth, height, bodyRight - capWidth * 0.5f, 0f);
        // Overlaps both ends slightly to hide the seams.
        CreateMapImage(pill.transform, "Pill center", art + "nav_profileInventoryPill_countPillCenter", bodyRight - bodyLeft - capWidth * 2f + 4f, height, (bodyLeft + bodyRight) * 0.5f, 0f);
        CreateMapImage(pill.transform, "Icon background", art + "nav_profileInventory_countBG", 69f, 69f, left + 34.5f, 0f);
        switch (label)
        {
            case "Mana":
                CreateMapImage(pill.transform, "Icon", art + "nav_profileMana_count", 44f, 47f, left + 34.5f, 0f);
                break;
            case "Crystals":
                CreateMapImage(pill.transform, "Icon", art + "nav_profileCrystal_count", 27f, 58f, left + 34.5f, 0f);
                break;
            case "Power-Ups":
                CreateMapImage(pill.transform, "Icon", art + "nav_profilePowerUp_count", 44f, 46f, left + 34.5f, 0f);
                break;
            default:
                throw new System.ArgumentOutOfRangeException(nameof(label), label, "Unknown resource counter.");
        }

        CreateMapImage(pill.transform, "Add", art + "nav_profileInventory_countPillAdd", 36f, 36f, bodyRight - 24f, 0f);

        float textLeft = left + 72f;
        float textRight = bodyRight - 45f;
        Text valueText = CreateAnchoredText(pill.transform, value, 28, FontStyle.Normal, Color.white, textRight - textLeft, 44f, (textLeft + textRight) * 0.5f, 0f);
        ApplyResourcePillText(valueText);
        return valueText;
    }

    // Level badge with the XP counter beside it, in the world map's art. Returns the XP text.
    private Text CreateLevelPill(Transform parent, float width, float x, float y, out Text levelText)
    {
        const string art = "Nav unity ready/profile level/";
        const float height = 46f;
        const float capWidth = 70f;
        const float badge = 69f;
        GameObject pill = CreateAnchoredPanel(parent, "Level", Color.clear, width, badge, x, y);
        float left = -width * 0.5f;
        float bodyLeft = left + 20f;
        float bodyRight = width * 0.5f;
        CreateMapImage(pill.transform, "Pill left", art + "nav_profileLevelPill_left", capWidth, height, bodyLeft + capWidth * 0.5f, 0f);
        CreateMapImage(pill.transform, "Pill right", art + "nav_profileLevelPill_right", capWidth, height, bodyRight - capWidth * 0.5f, 0f);
        CreateMapImage(pill.transform, "Pill center", art + "nav_profileLevelPill_center", bodyRight - bodyLeft - capWidth * 2f + 4f, height, (bodyLeft + bodyRight) * 0.5f, 0f);
        CreateMapImage(pill.transform, "Level badge", art + "nav_profileLevelBG", badge, badge, left + badge * 0.5f, 0f);

        levelText = CreateAnchoredText(pill.transform, rewards.CurrentLevel.ToString(), 30, FontStyle.Normal, Color.white, badge - 16f, 42f, left + badge * 0.5f, 0f);
        ApplyResourcePillText(levelText);
        float textLeft = left + badge + 6f;
        float textRight = bodyRight - 18f;
        Text xp = CreateAnchoredText(pill.transform, rewards.GetLevelProgressText(), 22, FontStyle.Normal, Color.white, textRight - textLeft, 36f, (textLeft + textRight) * 0.5f, 0f);
        ApplyResourcePillText(xp);
        return xp;
    }

    // Long balances shrink to stay on one line inside the pill.
    private void ApplyResourcePillText(Text text)
    {
        ApplyWorldMapDisplayTextTreatment(text, WorldMapProfileFontResource, addShadow: false);
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 12;
        text.resizeTextMaxSize = text.fontSize;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
    }

    private void BuildLobbyRestorePanel()
    {
        GameObject panel = CreateAnchoredPanel(contentRoot, "RestorePanel", new Color(0.96f, 0.86f, 0.62f), 980, 168, -245f, 118f);
        Color textColor = new Color(0.15f, 0.09f, 0.22f);
        Text potionNameText = CreateAnchoredText(panel.transform, RealmContentCatalog.ActivePrototypeRoom.PotionName, 22, FontStyle.Bold, textColor, 280, 30, -338f, 54f);
        Text hintText = CreateAnchoredText(panel.transform, "Collect ingredients while you play bingo.", 18, FontStyle.Bold, textColor, 300, 30, -338f, 22f);
        Text statusText = CreateAnchoredText(panel.transform, inventory.GetRestoreStatusText(), 21, FontStyle.Bold, CanMakeActivePotion() ? new Color(0.06f, 0.45f, 0.08f) : textColor, 280, 30, -338f, -12f);

        Button restore = CreateAnchoredButton(panel.transform, GetPotionButtonText(), 20, 220, 44, CanMakeActivePotion() ? new Color(0.12f, 0.55f, 0.08f) : new Color(0.35f, 0.12f, 0.62f), -338f, -56f);
        Text restoreButtonText = restore.GetComponentInChildren<Text>();

        Text ingredientsHeaderText = CreateAnchoredText(panel.transform, "Ingredients", 19, FontStyle.Bold, textColor, 360, 26, 22f, 58f);
        Text ingredientsBodyText = CreateAnchoredText(panel.transform, inventory.GetFullIngredientProgressText(), 16, FontStyle.Bold, textColor, 420, 112, 22f, -14f);
        Text restoreRewardText = CreateAnchoredText(panel.transform, $"Restore Reward\n{inventory.GetRestoreRewardText()}", 18, FontStyle.Bold, textColor, 180, 118, 388f, 0f);

        RoomEntryRestorePanelView restorePanelView = panel.AddComponent<RoomEntryRestorePanelView>();
        restorePanelView.ResetRuntimeBindings();
        restorePanelView.Initialize(
            potionNameText,
            hintText,
            statusText,
            ingredientsHeaderText,
            ingredientsBodyText,
            restoreRewardText,
            restore,
            restoreButtonText);
        restorePanelView.RestoreRequested += MakeActivePotion;
        roomEntryPanelView?.BindRestorePanel(restorePanelView);
        roomEntryPanelView?.ApplyRestorePanel(BuildRoomEntryRestorePanelDisplayModel());
    }

    private void CreateLobbyInfoTile(string title, string detail, float width, float height, float x, float y, Color color)
    {
        GameObject tile = CreateAnchoredPanel(contentRoot, title, color, width, height, x, y);
        Color textColor = color.grayscale > 0.55f ? new Color(0.15f, 0.09f, 0.22f) : Color.white;
        CreateAnchoredText(tile.transform, title, 22, FontStyle.Bold, textColor, width - 26, 62, 0f, 42f);
        CreateAnchoredText(tile.transform, detail, 30, FontStyle.Bold, textColor, width - 26, 78, 0f, -34f);
    }

    private void CreateCardOptionAnchored(int cardCount, float x, float y)
    {
        int entryCost = cardCount * manaBetPerCard;
        bool canAfford = inventory.CanAffordMana(entryCost);
        Color fill = !canAfford
            ? new Color(0.5f, 0.48f, 0.44f)
            : cardCount == selectedCardCount ? new Color(1f, 0.86f, 0.46f) : new Color(0.96f, 0.88f, 0.68f);

        GameObject tile = CreateAnchoredPanel(contentRoot, $"{cardCount} Card Option", fill, 330, 244, x, y);
        Color textColor = new Color(0.14f, 0.08f, 0.24f);
        Text titleText = CreateAnchoredText(tile.transform, $"{cardCount} {(cardCount == 1 ? "Card" : "Cards")}", 34, FontStyle.Bold, textColor, 300, 42, 0f, 86f);
        Text flavorText = CreateAnchoredText(tile.transform, GetCardOptionFlavor(cardCount), 18, FontStyle.Bold, textColor, 290, 28, 0f, 48f);
        Text ingredientText = CreateAnchoredText(tile.transform, GetCardOptionIngredientText(cardCount), 18, FontStyle.Bold, textColor, 290, 30, 0f, 12f);
        Text chanceText = CreateAnchoredText(tile.transform, GetCardOptionChanceText(cardCount), 16, FontStyle.Bold, textColor, 290, 48, 0f, -28f);

        string buttonLabel = canAfford ? $"Play {entryCost} Mana" : $"Need {entryCost} Mana";
        Button play = CreateAnchoredButton(tile.transform, buttonLabel, 20, 260, 48, canAfford ? new Color(0.12f, 0.55f, 0.08f) : new Color(0.36f, 0.36f, 0.36f), 0f, -88f);
        Text playText = play.GetComponentInChildren<Text>();

        RoomEntryCardOptionView optionView = tile.AddComponent<RoomEntryCardOptionView>();
        optionView.ResetRuntimeBindings();
        optionView.Initialize(
            tile.GetComponent<Image>(),
            titleText,
            flavorText,
            ingredientText,
            chanceText,
            play,
            playText);
        optionView.Apply(
            new RoomEntryCardOptionDisplayModel(
                cardCount,
                $"{cardCount} {(cardCount == 1 ? "Card" : "Cards")}",
                GetCardOptionFlavor(cardCount),
                GetCardOptionIngredientText(cardCount),
                GetCardOptionChanceText(cardCount),
                buttonLabel,
                canAfford,
                fill,
                canAfford ? new Color(0.12f, 0.55f, 0.08f) : new Color(0.36f, 0.36f, 0.36f)));
        optionView.PlayRequested += BeginRoundFromLobby;
        roomEntryPanelView?.RegisterCardOption(optionView);
    }

    private string GetCardOptionFlavor(int cardCount)
    {
        if (IsBlackoutRoom())
        {
            return cardCount == 1 ? "One blackout chance" : $"{cardCount} blackout chances";
        }

        switch (cardCount)
        {
            case 1:
                return "Great for casual play";
            case 2:
                return "More chances, more fun";
            case 4:
                return "Best value for rewards";
            case 6:
                return "Maximum rewards";
            default:
                return "Choose cards to play";
        }
    }

    private string GetCardOptionIngredientText(int cardCount)
    {
        if (IsBlackoutRoom())
        {
            return $"Each blackout +{BlackoutReserve.GetPercentPerBlackout(cardCount)}% reserve  |  {roomRules.GetBlackoutCallRuleText()}";
        }

        return GetRareIngredientText(cardCount);
    }

    private string GetCardOptionChanceText(int cardCount)
    {
        if (IsBlackoutRoom())
        {
            return $"{GetRewardChanceText(cardCount)}\n{GetRareIngredientText(cardCount)}";
        }

        return GetRewardChanceText(cardCount);
    }

    private int GetMaxIngredientTypesForCardCount(int cardCount)
    {
        if (cardCount <= 1) return 2;
        if (cardCount <= 2) return 3;
        if (cardCount <= 4) return 4;
        return 5;
    }

    // Compared with 1 card at the lowest bet, so players see what more cards and a higher bet do before they pay.
    private string GetRareIngredientText(int cardCount)
    {
        return $"Rare ingredient chance x{RewardChances.GetRoundIngredientMultiplier(cardCount, GetBetIngredientMultiplier()):0.#}";
    }

    // Real odds for this card count at the current bet.
    private string GetRewardChanceText(int cardCount)
    {
        RoomProgressionProfile progression = GetActiveProgression();
        string squares = FormatPercent(RewardChances.GetRewardSquareChance(cardCount, manaBetPerCard, progression));
        float rare = RewardChances.GetRareFindMultiplier(cardCount, manaBetPerCard, progression);
        return $"Reward squares {squares}  |  Rare finds x{rare:0.##}";
    }
}
