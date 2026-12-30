using System.Collections.Generic;
using BingoMagicMayhem.Rounds;
using UnityEngine;
using UnityEngine.UI;

// Two different power-ups live here:
// - Wild Sigil (standard): drops on a square; daubing that square lets the player tap any one open square, untimed.
// - Telekinetic Sigil (rare): a timed choice of one uncalled number, with an optional paid upgrade that daubs it on every board.
// Rules and open questions: Docs/OPEN_DECISIONS.md, Wild Daubs.
public partial class BingoPrototype
{
    private const string TelekineticSigilName = PlayerInventoryState.TelekineticSigilName;
    private const string WildPickHighlightName = "WildPickHighlight";
    private const float WildPickRoundEndSeconds = 4.5f;

    private static float WildDaubPickSeconds => EconomyTuning.Current.PowerUps.WildDaubPickSeconds;
    private static int WildDaubAllBoardsCrystalCost => EconomyTuning.Current.PowerUps.WildDaubAllBoardsCrystalCost;

    private bool wildPickActive;
    private bool wildPickAllBoards;
    private float wildPickSecondsLeft;
    private int wildPickLastTick;
    private int wildSigilTapsReady;
    private string testerQueuedPowerUp = "";
    private GameObject wildPickBar;
    private Text wildPickText;
    private Button wildPickAllBoardsButton;

    private void BeginWildPick()
    {
        wildPickActive = true;
        wildPickAllBoards = false;
        wildPickSecondsLeft = WildDaubPickSeconds;
        wildPickLastTick = 0;
        ShowPowerUpBurst("PICK A NUMBER");
        RefreshWildPickDisplay();
    }

    private void EndWildPick()
    {
        wildPickActive = false;
        wildPickAllBoards = false;
        RefreshWildPickDisplay();
    }

    private void TickWildPick(float deltaTime)
    {
        if (!wildPickActive)
        {
            return;
        }

        if (!roundFlow.IsActive)
        {
            EndWildPick();
            return;
        }

        if (AreCallsPausedForTip())
        {
            return;
        }

        wildPickSecondsLeft -= deltaTime;
        if (roundEndCoordinator.CountdownActive)
        {
            wildPickSecondsLeft = Mathf.Min(wildPickSecondsLeft, WildPickRoundEndSeconds);
        }

        if (wildPickSecondsLeft <= 0f)
        {
            ResolveUnusedWildPick();
            return;
        }

        int seconds = Mathf.CeilToInt(wildPickSecondsLeft);
        if (seconds != wildPickLastTick)
        {
            wildPickLastTick = seconds;
            RefreshWildPickBar();
            if (seconds <= 3 && !roundEndCoordinator.CountdownActive)
            {
                BingoMagicMayhem.Audio.GameAudio.Play(BingoMagicMayhem.Audio.GameSound.CountdownTick);
            }
        }
    }

    // The player ran out of time: the game picks an open number, so the wild is never lost. Nothing is charged.
    private void ResolveUnusedWildPick()
    {
        if (!wildPickActive)
        {
            return;
        }

        List<Vector3Int> open = new List<Vector3Int>();
        for (int cardIndex = 0; cardIndex < playerCards.Count; cardIndex++)
        {
            AddRandomCardTargets(open, cardIndex, 1);
        }

        List<Vector3Int> targets = new List<Vector3Int>();
        if (open.Count > 0)
        {
            targets.Add(open[Random.Range(0, open.Count)]);
        }

        FinishWildPick(targets);
    }

    private void ChooseWildDaub(int cardIndex, int row, int column)
    {
        List<Vector3Int> targets = FreeDaubRules.GetWildTargets(playerCards, cardIndex, row, column, wildPickAllBoards);
        int cost = FreeDaubRules.GetWildCost(targets.Count, WildDaubAllBoardsCrystalCost);
        if (!inventory.TrySpendCrystals(cost))
        {
            wildPickAllBoards = false;
            RefreshWildPickDisplay();
            return;
        }

        FinishWildPick(targets);
        if (cost > 0 && statusText != null && !roundEndCoordinator.CountdownActive)
        {
            statusText.text += $" Spent {cost} crystals.";
        }
    }

    private void FinishWildPick(List<Vector3Int> targets)
    {
        EndWildPick();
        ApplyWildMarks(TelekineticSigilName, targets);
        if (CanAutoReleasePowerUpBank())
        {
            StartCoroutine(UsePowerUpBankAfterDaub());
        }
    }

    private void UseWildSigilTap(int cardIndex, int row, int column)
    {
        wildSigilTapsReady--;
        ApplyWildMarks("Wild Sigil", new List<Vector3Int> { new Vector3Int(cardIndex, row, column) });
    }

    private void ApplyWildMarks(string powerUpName, List<Vector3Int> targets)
    {
        // A dropped sigil under a chosen square still triggers. It waits until the wild has landed, so an
        // Arcane Spark cannot take one of the wild's own squares first.
        Dictionary<string, string> coveredSigils = new Dictionary<string, string>();
        for (int index = 0; index < targets.Count; index++)
        {
            string key = $"{targets[index].x}:{targets[index].y}:{targets[index].z}";
            if (placedPowerUpSigils.TryGetValue(key, out string sigilName))
            {
                coveredSigils[key] = sigilName;
            }
        }

        ApplyPowerUpMarks(powerUpName, targets);

        foreach (KeyValuePair<string, string> covered in coveredSigils)
        {
            placedPowerUpSigils[covered.Key] = covered.Value;
            string triggeredText = TriggerPlacedPowerUpSigil(covered.Key, int.Parse(covered.Key.Split(':')[0]));
            if (statusText != null)
            {
                statusText.text += triggeredText;
            }
        }
    }

    private void ToggleWildAllBoards()
    {
        if (!wildPickActive)
        {
            return;
        }

        wildPickAllBoards = !wildPickAllBoards && inventory.Crystals >= WildDaubAllBoardsCrystalCost;
        RefreshWildPickDisplay();
    }

    private void BuildWildPickBar(Transform parent)
    {
        wildPickBar = CreateAnchoredPanel(parent, "WildPickBar", new Color(0.3f, 0.08f, 0.5f), 1010, 62, 0f, -409f);
        wildPickText = CreateAnchoredText(wildPickBar.transform, "", 22, FontStyle.Bold, Color.white, 650, 56, -165f, 0f);
        wildPickAllBoardsButton = CreateAnchoredButton(wildPickBar.transform, "", 18, 310, 50, Color.black, 340f, 0f);
        wildPickAllBoardsButton.onClick.AddListener(ToggleWildAllBoards);
        RefreshWildPickDisplay();
    }

    private void RefreshWildPickDisplay()
    {
        RefreshWildPickBar();
        RefreshWildPickHighlights();
    }

    private void RefreshWildPickBar()
    {
        if (wildPickBar == null)
        {
            return;
        }

        wildPickBar.SetActive(wildPickActive);
        if (!wildPickActive)
        {
            return;
        }

        int cost = WildDaubAllBoardsCrystalCost;
        bool canAfford = inventory.Crystals >= cost;
        int seconds = Mathf.Max(0, Mathf.CeilToInt(wildPickSecondsLeft));
        wildPickText.text = wildPickAllBoards
            ? $"TELEKINETIC  {seconds}s   Tap a number. Pink ones are on 2+ boards."
            : $"TELEKINETIC  {seconds}s   Tap any glowing number to daub it free.";

        wildPickAllBoardsButton.gameObject.SetActive(selectedCardCount > 1);
        wildPickAllBoardsButton.interactable = canAfford;
        wildPickAllBoardsButton.GetComponentInChildren<Text>().text = wildPickAllBoards
            ? $"ALL BOARDS ON: {cost} crystals"
            : canAfford ? $"All boards: {cost} crystals" : $"All boards: need {cost} crystals";
        wildPickAllBoardsButton.GetComponent<Image>().color = wildPickAllBoards
            ? new Color(0.78f, 0.14f, 0.58f)
            : new Color(0.08f, 0.42f, 0.62f);
    }

    private void RefreshWildPickHighlights()
    {
        for (int cardIndex = 0; cardIndex < playerCards.Count; cardIndex++)
        {
            for (int row = 0; row < BoardSize; row++)
            {
                for (int column = 0; column < BoardSize; column++)
                {
                    if (!visibleCardCells.TryGetValue($"{cardIndex}:{row}:{column}", out Button button) || button == null)
                    {
                        continue;
                    }

                    bool choosable = wildPickActive
                        && IsMarkablePowerUpSquare(cardIndex, row, column)
                        && !roundFlow.IsNumberCalled(playerCards.GetNumber(cardIndex, row, column));
                    if (!choosable)
                    {
                        HideWildPickHighlight(button.transform);
                        continue;
                    }

                    bool reachesMoreBoards = wildPickAllBoards
                        && FreeDaubRules.GetWildTargets(playerCards, cardIndex, row, column, true).Count > 1;
                    ShowWildPickHighlight(button.transform, reachesMoreBoards
                        ? new Color(0.95f, 0.2f, 0.75f, 0.55f)
                        : new Color(0.35f, 0.75f, 1f, 0.6f));
                }
            }
        }
    }

    private static void ShowWildPickHighlight(Transform cell, Color color)
    {
        Transform existing = cell.Find(WildPickHighlightName);
        Image image;
        if (existing != null)
        {
            image = existing.GetComponent<Image>();
        }
        else
        {
            GameObject highlight = new GameObject(WildPickHighlightName);
            highlight.transform.SetParent(cell, false);
            RectTransform rect = highlight.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            image = highlight.AddComponent<Image>();
            image.raycastTarget = false;
            highlight.transform.SetAsFirstSibling(); // behind the number and badges
        }

        image.color = color;
        image.gameObject.SetActive(true);
    }

    private static void HideWildPickHighlight(Transform cell)
    {
        Transform highlight = cell.Find(WildPickHighlightName);
        if (highlight != null)
        {
            highlight.gameObject.SetActive(false);
        }
    }

    // Tester tool: the next bank power-up is this one, with one in stock.
    private void QueuePowerUpForTesting(string powerUpName)
    {
        testerQueuedPowerUp = powerUpName;
        inventory.AddInventoryReward(powerUpName, 1);
    }
}
