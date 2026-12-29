using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Gameplay motion that does not depend on the art: called-ball pop, daub pulses and the bingo sweep.
public partial class BingoPrototype
{
    private const float PopDuration = 0.26f;

    // Quick grow-and-settle. Always ends at normal size, so overlapping pops cannot leave text the wrong size.
    private IEnumerator PopScale(Transform target)
    {
        float elapsed = 0f;
        while (elapsed < PopDuration)
        {
            if (target == null)
            {
                yield break; // the screen was rebuilt
            }

            float progress = elapsed / PopDuration;
            float scale = progress < 0.6f
                ? Mathf.Lerp(0.6f, 1.18f, progress / 0.6f)
                : Mathf.Lerp(1.18f, 1f, (progress - 0.6f) / 0.4f);
            target.localScale = Vector3.one * scale;
            yield return null;
            elapsed += Time.deltaTime;
        }

        if (target != null)
        {
            target.localScale = Vector3.one;
        }
    }

    // Settles to the square's current colour, so a square that joins a bingo mid-pulse still ends gold.
    private IEnumerator PulseVisibleCell(Transform cell, int cardIndex, int row, int column, float delay)
    {
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        Color flashColor = new Color(1f, 0.78f, 0.18f);
        Image image = cell != null ? cell.GetComponent<Image>() : null;
        const float upDuration = 0.14f;
        const float totalDuration = 0.36f;
        for (float elapsed = 0f; elapsed < totalDuration; elapsed += Time.deltaTime)
        {
            if (cell == null)
            {
                yield break; // the cards were rebuilt
            }

            float settle = Mathf.Clamp01((elapsed - upDuration) / (totalDuration - upDuration));
            float scale = elapsed < upDuration ? Mathf.Lerp(1f, 1.22f, elapsed / upDuration) : Mathf.Lerp(1.22f, 1f, settle);
            cell.localScale = Vector3.one * scale;
            if (image != null)
            {
                image.color = Color.Lerp(flashColor, GetCurrentVisibleCellColor(cardIndex, row, column), settle);
            }

            yield return null;
        }

        if (cell == null)
        {
            yield break;
        }

        cell.localScale = Vector3.one;
        if (image != null)
        {
            image.color = GetCurrentVisibleCellColor(cardIndex, row, column);
        }
    }

    // Ripples across the card's winning squares, corner to corner.
    private void PlayBingoSweep(int cardIndex)
    {
        for (int row = 0; row < BoardSize; row++)
        {
            for (int column = 0; column < BoardSize; column++)
            {
                if (playerCards.IsWinningCell(cardIndex, row, column)
                    && visibleCardCells.TryGetValue($"{cardIndex}:{row}:{column}", out Button button))
                {
                    StartCoroutine(PulseVisibleCell(button.transform, cardIndex, row, column, 0.2f + (row + column) * 0.05f));
                }
            }
        }
    }

    private static string GetBingoBurstText(int bingoCount)
    {
        return bingoCount > 1 ? $"BINGO x{bingoCount}!" : "BINGO!";
    }

    // Keeps an earlier message from hiding the round-end countdown.
    private void StopPowerUpBurst()
    {
        if (powerUpBurstRoutine != null)
        {
            StopCoroutine(powerUpBurstRoutine);
            powerUpBurstRoutine = null;
        }

        if (gameplayPowerUpBurstText != null)
        {
            gameplayPowerUpBurstText.transform.localScale = Vector3.one;
        }
    }
}