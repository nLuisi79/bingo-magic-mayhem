using BingoMagicMayhem.UI.Common;
using UnityEngine;
using UnityEngine.UI;

// The 4th room's Magic Reserve meter: on room entry, beside the cards during the round, and filling on the review.
// TODO(art): plain bars until there is production art for the meter.
public partial class BingoPrototype
{
    private RectTransform gameplayReserveFill;
    private Text gameplayReserveText;

    private BlackoutReserve GetRoundReserve()
    {
        return BlackoutReserve.Resolve(inventory.GetBlackoutReservePercent(), playerCards.Count, GetTotalBingos());
    }

    private void BuildLobbyReservePanel()
    {
        GameObject panel = CreateAnchoredPanel(contentRoot, "MagicReserve", new Color(0.16f, 0.07f, 0.25f), 300f, 92f, 610f, -50f);
        int percent = inventory.GetBlackoutReservePercent();
        CreateAnchoredText(panel.transform, BlackoutReserve.MeterName, 20, FontStyle.Bold, new Color(1f, 0.9f, 0.32f), 280f, 28f, 0f, 26f);
        RectTransform fill = CreateReserveBar(panel.transform, 260f, 30f, 0f, -14f, out Text label);
        SetReserveBar(fill, percent);
        label.text = percent == 0 ? "Drained" : $"{percent}%";
    }

    private void BuildGameplayReserveMeter(Transform rail, float y)
    {
        gameplayReserveFill = CreateReserveBar(rail, 196f, 30f, 0f, y, out gameplayReserveText);
        gameplayReserveText.fontSize = 14;
        RefreshGameplayReserveMeter();
    }

    private void RefreshGameplayReserveMeter()
    {
        if (gameplayReserveFill == null || gameplayReserveText == null || !IsBlackoutRoom())
        {
            return;
        }

        BlackoutReserve reserve = GetRoundReserve();
        SetReserveBar(gameplayReserveFill, reserve.EndPercent);
        gameplayReserveText.text = reserve.Spins > 0
            ? $"{reserve.Spins} {(reserve.Spins == 1 ? "SPIN" : "SPINS")} WON | {reserve.EndPercent}%"
            : $"{BlackoutReserve.MeterName.ToUpperInvariant()} {reserve.EndPercent}%";
    }

    // The review's title strip doubles as the meter and fills from where the round started.
    private void AddReserveFillToReview(GameObject title, float width, float height)
    {
        BlackoutReserve reserve = GetRoundReserve();
        RectTransform fill = CreateReserveFill(title.transform, width, height);
        SetReserveBar(fill, reserve.StartPercent);
        title.AddComponent<UiSequence>().Add(0.5f, 1.4f, progress =>
        {
            int percent = reserve.StartPercent + Mathf.RoundToInt(reserve.GainedPercent * progress);
            SetReserveBar(fill, percent % BlackoutReserve.FullPercent);
        });
    }

    private RectTransform CreateReserveBar(Transform parent, float width, float height, float x, float y, out Text label)
    {
        GameObject bar = CreateAnchoredPanel(parent, "ReserveBar", new Color(0.06f, 0.02f, 0.12f), width, height, x, y);
        RectTransform fill = CreateReserveFill(bar.transform, width, height);
        label = CreateAnchoredText(bar.transform, string.Empty, 18, FontStyle.Bold, Color.white, width, height, 0f, 0f);
        return fill;
    }

    private RectTransform CreateReserveFill(Transform parent, float width, float height)
    {
        GameObject fill = CreateAnchoredPanel(parent, "ReserveFill", new Color(0.6f, 0.22f, 0.92f), width, height, 0f, 0f);
        RectTransform rect = fill.GetComponent<RectTransform>();
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(-width * 0.5f, 0f);
        return rect;
    }

    private static void SetReserveBar(RectTransform fill, int percent)
    {
        fill.localScale = new Vector3(Mathf.Clamp01(percent / (float)BlackoutReserve.FullPercent), 1f, 1f);
    }
}