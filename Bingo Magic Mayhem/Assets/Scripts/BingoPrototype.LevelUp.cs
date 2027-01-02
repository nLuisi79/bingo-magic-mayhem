using System.Collections.Generic;
using BingoMagicMayhem.Audio;
using BingoMagicMayhem.UI.Common;
using UnityEngine;
using UnityEngine.UI;

// The level-up and rank-up celebrations: the new level in big numbers, the prize, and one Collect button.
public partial class BingoPrototype
{
    private const string LevelUpModalName = "LevelUpModal";

    // Shows every level-up and rank-up still waiting, then continues. Does nothing extra when there is none.
    private void ShowWaitingLevelUps(System.Action onDone)
    {
        if (!inventory.HasWaitingCelebration)
        {
            onDone();
            return;
        }

        ShowLevelUpCelebration(inventory.GetWaitingPrize(), () => ShowWaitingLevelUps(onDone));
    }

    // The last session closed before its prizes were collected: show what was added, turn over any cards, then carry on.
    private void ShowRecoveredPrizesThenLevelUps()
    {
        string prizes = inventory.RecoveredPrizesText;
        if (prizes.Length == 0)
        {
            ShowWaitingLevelUpsOnWorldMap();
            return;
        }

        inventory.ClearRecoveredPrizes();
        GameObject modal = CreateAnchoredPanel(contentRoot, "RecoveredPrizesModal", new Color(0.05f, 0.02f, 0.12f, 0.985f), 12000f, 12000f, 0f, 0f);
        modal.transform.SetAsLastSibling();
        CreateAnchoredText(modal.transform, "YOUR PRIZES ARE SAFE", 54, FontStyle.Bold, new Color(1f, 0.9f, 0.32f), 1200f, 74f, 0f, 250f);
        CreateAnchoredText(modal.transform, "The game closed before you could collect these, so we added them for you.", 24, FontStyle.Bold, Color.white, 1200f, 40f, 0f, 180f);
        CreateAnchoredText(modal.transform, prizes, 34, FontStyle.Bold, new Color(0.7f, 0.95f, 0.75f), 1000f, 240f, 0f, 20f);
        System.Action finish = () =>
        {
            BuildWorldMapUi();
            ShowWaitingLevelUpsOnWorldMap();
        };
        Button next = CreateAnchoredButton(modal.transform, "Continue", 24, 280f, 58f, new Color(0.12f, 0.55f, 0.08f), 0f, -200f);
        next.onClick.AddListener(() =>
        {
            if (inventory.LastAwardedAlbumCards.Count > 0)
            {
                ShowPotionCardPack(finish);
                return;
            }

            finish();
        });
    }

    // For a prize left waiting when the game was closed, shown on the world map.
    private void ShowWaitingLevelUpsOnWorldMap()
    {
        if (inventory.HasWaitingCelebration)
        {
            ShowWaitingLevelUps(BuildWorldMapUi); // rebuilt so the totals at the top include the prize
        }
    }

    private void ShowLevelUpCelebration(LevelPrize prize, System.Action onCollected)
    {
        const float numberY = 235f;
        const float rowY = -112f;
        Color gold = new Color(1f, 0.9f, 0.32f);
        EconomyTuning.PlayerRankEntry rank = EconomyTuning.Current.PlayerRanks[prize.RankIndex];
        GameAudio.Play(prize.IsRankUp ? GameSound.RoomRestored : GameSound.WheelWin);

        // Bigger than any screen, so nothing behind it can be tapped.
        GameObject modal = CreateAnchoredPanel(contentRoot, LevelUpModalName, new Color(0.05f, 0.02f, 0.12f, 0.985f), 12000f, 12000f, 0f, 0f);
        modal.transform.SetAsLastSibling();
        CanvasGroup modalGroup = modal.AddComponent<CanvasGroup>();
        UiSequence sequence = modal.AddComponent<UiSequence>();
        sequence.Add(0f, 0.25f, progress => modalGroup.alpha = progress);

        Color glowColor = prize.IsRankUp ? new Color(0.78f, 0.45f, 1f) : new Color(1f, 0.8f, 0.35f);
        Image glow = CreateSoftGlow(modal.transform, "LevelUpGlow", Color.clear, prize.IsRankUp ? 900f : 640f, 0f, numberY);
        sequence.Add(0.1f, 0.9f, progress =>
        {
            glow.color = new Color(glowColor.r, glowColor.g, glowColor.b, 0.85f * progress);
            glow.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, UiMotion.Pop(progress));
        });
        AddPotionSparkles(sequence, modal.transform, 0.35f, numberY);
        AddPotionSparkles(sequence, modal.transform, 1f, numberY);
        if (prize.IsRankUp)
        {
            AddPotionSparkles(sequence, modal.transform, 1.7f, numberY);
        }

        Text number = CreateAnchoredText(modal.transform, prize.Level.ToString("N0"), 150, FontStyle.Bold, Color.white, 700f, 180f, 0f, numberY + 20f);
        AddThickOutline(number, new Color(0.3f, 0.08f, 0.5f), 5f);
        AddPopIn(sequence, number.gameObject, 0.25f);

        GameObject ribbon = CreateAnchoredPanel(modal.transform, "LevelUpRibbon", new Color(0.45f, 0.14f, 0.74f), prize.IsRankUp ? 560f : 400f, 68f, 0f, 124f);
        CreateAnchoredPanel(ribbon.transform, "RibbonTop", gold, prize.IsRankUp ? 560f : 400f, 4f, 0f, 34f);
        CreateAnchoredPanel(ribbon.transform, "RibbonBottom", gold, prize.IsRankUp ? 560f : 400f, 4f, 0f, -34f);
        Text ribbonText = CreateAnchoredText(ribbon.transform, prize.IsRankUp ? "RANK UP!" : "LEVEL UP!", 42, FontStyle.Bold, Color.white, 540f, 60f, 0f, 0f);
        AddThickOutline(ribbonText, new Color(0.2f, 0.05f, 0.36f), 2f);
        AddPopIn(sequence, ribbon, 0.5f);

        string headingText = prize.IsRankUp ? $"You are now {GetRankArticle(rank.Title)} {rank.Title}!" : "Your Rewards";
        Text heading = CreateAnchoredText(modal.transform, headingText, prize.IsRankUp ? 40 : 30, FontStyle.Bold, gold, 1200f, 56f, 0f, 38f);
        AddPopIn(sequence, heading.gameObject, 0.75f);

        AddPopIn(sequence, CreateAnchoredPanel(modal.transform, "RewardBand", new Color(0.18f, 0.07f, 0.34f, 0.95f), 1100f, 176f, 0f, rowY), 0.9f);
        const string icons = "Nav unity ready/profile inventory/nav_profile";
        var items = new List<(string Label, int Amount, string Icon)>
        {
            ("Mana", prize.Mana, icons + "Mana_count"),
            ("Crystals", prize.Crystals, icons + "Crystal_count"),
            ("Power-Ups", prize.PowerUps, icons + "PowerUp_count"),
            ("Rank Points", prize.RankPoints, null)
        };
        items.RemoveAll(item => item.Amount <= 0);
        for (int index = 0; index < items.Count; index++)
        {
            (string label, int amount, string icon) = items[index];
            GameObject item = CreateAnchoredPanel(modal.transform, $"LevelReward_{index}", Color.clear, 230f, 170f, (index - (items.Count - 1) * 0.5f) * 250f, rowY);
            if (icon != null)
            {
                CreateMapImage(item.transform, "Icon", icon, 76f, 76f, 0f, 38f).preserveAspect = true;
            }
            else
            {
                // TODO(art): rank point icon.
                CreateSoftGlow(item.transform, "RankPointGlow", new Color(0.85f, 0.6f, 1f), 110f, 0f, 38f);
                AddThickOutline(CreateAnchoredText(item.transform, "R", 50, FontStyle.Bold, gold, 80f, 64f, 0f, 38f), new Color(0.3f, 0.08f, 0.5f), 3f);
            }

            Text count = CreateAnchoredText(item.transform, "0", 34, FontStyle.Bold, Color.white, 230f, 44f, 0f, -26f);
            CreateAnchoredText(item.transform, label, 18, FontStyle.Bold, new Color(0.86f, 0.8f, 0.97f), 230f, 26f, 0f, -62f);
            AddPopIn(sequence, item, 1f + index * 0.12f);
            AddCountUp(sequence, count, amount, "{0}", 1.1f + index * 0.12f);
        }

        string detail = prize.IsRankUp ? BuildRankUpPerksText(prize.RankIndex) : rewards.GetNextRankHintText();
        Text detailText = CreateAnchoredText(modal.transform, detail, 22, FontStyle.Bold, new Color(0.7f, 0.95f, 0.75f), 1300f, 64f, 0f, -246f);
        AddPopIn(sequence, detailText.gameObject, 1.6f);

        // Disabled briefly so a double tap on the button before it cannot skip the celebration.
        Button collect = CreateAnchoredButton(modal.transform, "Collect", 30, 320f, 70f, new Color(0.12f, 0.55f, 0.08f), 0f, -340f);
        collect.interactable = false;
        collect.onClick.AddListener(() =>
        {
            collect.interactable = false;
            inventory.TryClaimWaitingPrize();
            GameAudio.Play(GameSound.RewardCollect);
            RefreshPowerUpDisplays();
            modal.name = "LevelUpClosing"; // Destroy waits until the end of the frame
            modal.SetActive(false);
            Destroy(modal);
            onCollected();
        });
        AddPopIn(sequence, collect.gameObject, 1f);
        sequence.AddCue(1f, () => collect.interactable = true);
    }

    private static void AddThickOutline(Text text, Color color, float size)
    {
        Outline outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(size, -size);
    }

    private static string GetRankArticle(string title)
    {
        return "AEIOU".IndexOf(title[0]) >= 0 ? "an" : "a";
    }

    // What got better compared with the rank before, in two short lines.
    private static string BuildRankUpPerksText(int rankIndex)
    {
        EconomyTuning.PlayerRankEntry before = EconomyTuning.Current.PlayerRanks[Mathf.Max(0, rankIndex - 1)];
        EconomyTuning.PlayerRankEntry now = EconomyTuning.Current.PlayerRanks[rankIndex];
        string cards = now.CardGiftsPerDay == before.CardGiftsPerDay
            ? string.Empty
            : before.CardGiftsPerDay == 0 ? "   |   Card gifts are now open!" : $"   |   Card gifts a day: {before.CardGiftsPerDay} > {now.CardGiftsPerDay}";
        return $"Max bet: x{before.MaxBetPercent / 100f:0.##} > x{now.MaxBetPercent / 100f:0.##}   |   Daily mana: {before.DailyMana} > {now.DailyMana}   |   Daily and album bonus: {before.BonusPercent}% > {now.BonusPercent}%\n"
            + $"Friend mana a day: {before.FriendManaPerDay} > {now.FriendManaPerDay}   |   Rank points per level: {before.PointsPerLevel} > {now.PointsPerLevel}{cards}";
    }
}
