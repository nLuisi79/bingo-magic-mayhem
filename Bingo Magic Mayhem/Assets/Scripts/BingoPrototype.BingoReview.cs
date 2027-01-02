using System.Collections;
using System.Collections.Generic;
using BingoMagicMayhem.Audio;
using UnityEngine;
using UnityEngine.UI;

// Between the last call and the reward panel: the player's own cards stay on screen, the ones that landed bingos are
// labelled and their lines light up one at a time. The player moves on when ready; nothing is on a timer.
public partial class BingoPrototype
{
    private const string BingoReviewName = "BingoReview";

    // Goes straight to the rewards when no card landed a bingo.
    private void ShowBingoReview(System.Action onContinue)
    {
        Transform root = statusText != null ? statusText.transform.parent : null;
        Dictionary<int, List<List<Vector2Int>>> winners = GetBingoReviewLines();
        if (root == null || winners.Count == 0)
        {
            onContinue();
            return;
        }

        CloseFirstTimeTipForRoundEnd();
        EnsureRoundEndBlocker(root, 0f); // the cards stay bright, but only the button below can be tapped
        statusText.text = string.Empty; // it lists the rewards, which come next
        GameAudio.Play(GameSound.Bingo);

        foreach (Button cell in visibleCardCells.Values)
        {
            if (cell != null)
            {
                RefreshNearBingoTint(cell.transform, false); // the round is over, so only finished bingos matter now
            }
        }

        List<GameObject> cardOverlays = new List<GameObject>();
        int totalBingos = 0;
        foreach (KeyValuePair<int, Text> entry in visibleCardBingoTexts)
        {
            if (entry.Value == null || entry.Key >= playerCards.Count)
            {
                continue;
            }

            Transform card = entry.Value.transform.parent;
            if (!winners.ContainsKey(entry.Key))
            {
                cardOverlays.Add(CreateReviewOverlay(card, "ReviewDim", new Color(0.03f, 0.01f, 0.08f, 0.68f)));
                continue;
            }

            int bingos = playerCards.GetBingoCount(entry.Key);
            totalBingos += bingos;
            bool wonSpin = jackpotBingoWon && jackpotBingoCardIndex == entry.Key;
            GameObject banner = CreateReviewOverlay(card.Find("BingoHeader") ?? card, "ReviewBanner", wonSpin ? new Color(0.5f, 0.1f, 0.68f) : new Color(0.08f, 0.5f, 0.16f));
            Text bannerText = CreateChildText(banner.transform);
            bannerText.text = GetBingoReviewBanner(bingos, IsBlackoutRoom(), wonSpin);
            bannerText.fontSize = 24;
            bannerText.resizeTextForBestFit = true;
            bannerText.resizeTextMinSize = 12;
            bannerText.resizeTextMaxSize = 24;
            bannerText.fontStyle = FontStyle.Bold;
            bannerText.color = new Color(1f, 0.93f, 0.45f);
            cardOverlays.Add(banner);
            StartCoroutine(PopScale(banner.transform));
        }

        GameObject title = CreateAnchoredPanel(root, BingoReviewName, new Color(0.2f, 0.07f, 0.34f), 620f, 30f, 0f, 335f); // between the counters and the cards
        IgnoreReviewLayout(title);
        string titleText = GetBingoReviewTitle(totalBingos, winners.Count, placedSigilBonusBingos, IsBlackoutRoom());
        if (IsBlackoutRoom())
        {
            AddReserveFillToReview(title, 620f, 30f);
            titleText = GetRoundReserve().Spins > 0 ? GetRoundReserve().GetResultText() : $"{titleText}  |  {GetRoundReserve().GetResultText()}"; // kept to what fits
        }
        else if (jackpotBingoWon)
        {
            titleText = jackpotBingoCardIndex >= 0 ? $"CARD {jackpotBingoCardIndex + 1} WON A JACKPOT SPIN!" : "YOUR PRESTO BINGO WON A JACKPOT SPIN!";
        }

        CreateAnchoredText(title.transform, titleText, 21, FontStyle.Bold, new Color(1f, 0.9f, 0.32f), 600f, 30f, 0f, 0f);

        Button next = CreateAnchoredButton(root, "See My Rewards", 24, 320f, 62f, new Color(0.12f, 0.55f, 0.08f), 0f, -412f);
        IgnoreReviewLayout(next.gameObject);
        next.onClick.AddListener(() =>
        {
            next.interactable = false;
            foreach (GameObject overlay in cardOverlays)
            {
                Destroy(overlay);
            }

            title.SetActive(false); // also stops the line highlights
            Destroy(title);
            Destroy(next.gameObject);
            onContinue();
        });
        StartCoroutine(HighlightReviewLines(title, winners));
    }

    private Dictionary<int, List<List<Vector2Int>>> GetBingoReviewLines()
    {
        Dictionary<int, List<List<Vector2Int>>> winners = new Dictionary<int, List<List<Vector2Int>>>();
        for (int cardIndex = 0; cardIndex < playerCards.Count; cardIndex++)
        {
            if (playerCards.GetBingoCount(cardIndex) > 0)
            {
                winners[cardIndex] = playerCards.GetCompletedLines(cardIndex);
            }
        }

        return winners;
    }

    public static string GetBingoReviewBanner(int bingos, bool blackout, bool wonSpin = false)
    {
        if (blackout)
        {
            return "BLACKOUT!";
        }

        if (wonSpin)
        {
            return bingos == 1 ? "JACKPOT BINGO!" : $"JACKPOT! {bingos} BINGOS";
        }

        return bingos >= BingoRoomRules.JackpotBingosPerCard ? $"JACKPOT! {bingos} BINGOS" : bingos == 1 ? "1 BINGO" : $"{bingos} BINGOS";
    }

    public static string GetBingoReviewTitle(int bingos, int winningCards, int sigilBingos, bool blackout)
    {
        string cards = winningCards == 1 ? "1 CARD" : $"{winningCards} CARDS";
        if (blackout)
        {
            return $"BLACKOUT ON {cards}";
        }

        string sigils = sigilBingos > 0 ? $"  (+{sigilBingos} FROM SIGILS)" : string.Empty;
        return $"{bingos} {(bingos == 1 ? "BINGO" : "BINGOS")} ON {cards}{sigils}";
    }

    // Each winning card steps through its own lines together with the others, over and over until the player continues.
    private IEnumerator HighlightReviewLines(GameObject review, Dictionary<int, List<List<Vector2Int>>> winners)
    {
        yield return new WaitForSeconds(0.4f); // lets the last daub and bingo animations settle
        const float lineSeconds = 0.9f;
        for (int step = 0; review != null && review.activeSelf; step++)
        {
            for (float elapsed = 0f; elapsed < lineSeconds && review != null && review.activeSelf; elapsed += Time.deltaTime)
            {
                ApplyReviewGlow(winners, step, Mathf.Sin(elapsed / lineSeconds * Mathf.PI));
                yield return null;
            }

            ApplyReviewGlow(winners, step, 0f);
        }
    }

    private void ApplyReviewGlow(Dictionary<int, List<List<Vector2Int>>> winners, int step, float glow)
    {
        foreach (KeyValuePair<int, List<List<Vector2Int>>> winner in winners)
        {
            if (winner.Value.Count == 0)
            {
                continue;
            }

            foreach (Vector2Int cell in winner.Value[step % winner.Value.Count])
            {
                if (visibleCardCells.TryGetValue($"{winner.Key}:{cell.x}:{cell.y}", out Button button) && button != null)
                {
                    button.transform.localScale = Vector3.one * (1f + 0.14f * glow);
                    button.GetComponent<Image>().color = Color.Lerp(GetCurrentVisibleCellColor(winner.Key, cell.x, cell.y), new Color(1f, 0.98f, 0.62f), glow);
                }
            }
        }
    }

    private static GameObject CreateReviewOverlay(Transform parent, string name, Color color)
    {
        GameObject overlay = new GameObject(name);
        overlay.transform.SetParent(parent, false);
        RectTransform rect = overlay.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        Image image = overlay.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        IgnoreReviewLayout(overlay);
        return overlay;
    }

    private static void IgnoreReviewLayout(GameObject target)
    {
        LayoutElement layout = target.GetComponent<LayoutElement>();
        if (layout == null)
        {
            layout = target.AddComponent<LayoutElement>();
        }

        layout.ignoreLayout = true;
    }
}