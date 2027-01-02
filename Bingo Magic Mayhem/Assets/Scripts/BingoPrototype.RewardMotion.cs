using BingoMagicMayhem.UI.Common;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Reward motion: the round summary count-up, the card reveal flip and the potion restore celebration.
// Rewards are already saved before any of this plays, so closing the game part-way loses nothing.
public partial class BingoPrototype
{
    private const string PotionRestoredModalName = "PotionRestoredModal"; // "Modal" lets the back button press Continue
    private const string PotionCardPackModalName = "PotionCardPackModal";
    private Sprite softGlowSprite;

    // ---- Round summary ----

    // Collect works from the start, so nobody has to wait for the animation.
    private void PlayRewardPreviewIntro(GameObject panel, RewardPreview preview, Text roundResult, Text mana, Text xp, Text level)
    {
        UiSequence sequence = panel.AddComponent<UiSequence>();
        sequence.Add(0f, 0.25f, progress => panel.transform.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, UiMotion.Pop(progress)));
        AddPopIn(sequence, roundResult.gameObject, 0.15f);
        AddPopIn(sequence, mana.transform.parent.gameObject, 0.25f);
        AddPopIn(sequence, xp.transform.parent.gameObject, 0.35f);
        AddPopIn(sequence, level.transform.parent.gameObject, 0.45f);
        AddCountUp(sequence, mana, preview.ManaReward, "*  {0}", 0.35f);
        AddCountUp(sequence, xp, preview.PlayerXp, "XP  {0}", 0.45f);

        float delay = 0.7f;
        delay = AddTilePopIns(sequence, panel.transform, "RewardTile_", delay);
        AddTilePopIns(sequence, panel.transform, "IngredientTile_", delay);
    }

    private static float AddTilePopIns(UiSequence sequence, Transform parent, string namePrefix, float delay)
    {
        for (int index = 0; ; index++)
        {
            Transform tile = parent.Find(namePrefix + index);
            if (tile == null)
            {
                return delay;
            }

            AddPopIn(sequence, tile.gameObject, delay);
            delay += 0.08f;
        }
    }

    private static void AddPopIn(UiSequence sequence, GameObject target, float delay)
    {
        CanvasGroup group = target.GetComponent<CanvasGroup>();
        if (group == null)
        {
            group = target.AddComponent<CanvasGroup>();
        }

        sequence.Add(delay, 0.3f, progress =>
        {
            group.alpha = Mathf.Clamp01(progress * 3f);
            target.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, UiMotion.Pop(progress));
        });
    }

    private static void AddCountUp(UiSequence sequence, Text text, int target, string format, float delay)
    {
        sequence.Add(delay, 0.8f, progress => text.text = string.Format(format, UiMotion.CountUp(target, progress).ToString("N0")));
    }

    // ---- Card reveal ----

    // The card starts face down and turns over; the NEW badge pops once the card is readable.
    private void AddCardFlip(UiSequence sequence, GameObject tile, float delay)
    {
        GameObject back = CreateAnchoredPanel(tile.transform, "CardBack", new Color(0.24f, 0.1f, 0.44f), 210f, 300f, 0f, 0f);
        back.GetComponent<Image>().raycastTarget = false;
        CreateAnchoredPanel(back.transform, "CardBackInner", new Color(0.36f, 0.17f, 0.6f), 182f, 272f, 0f, 0f);
        CreateSoftGlow(back.transform, "CardBackGlow", new Color(1f, 0.85f, 0.4f, 0.75f), 150f, 0f, 0f);

        sequence.Add(delay, 0.45f, progress =>
        {
            tile.transform.localScale = new Vector3(UiMotion.FlipWidth(progress), 1f, 1f);
            back.SetActive(progress < 0.5f);
        });

        Transform badge = tile.transform.Find("NewBadge");
        if (badge != null)
        {
            AddPopIn(sequence, badge.gameObject, delay + 0.45f);
        }
    }

    // ---- Potion restore ----

    private void ShowPotionCelebration(string unlockedText, string titleText, int manaReward, bool finishesRealm, System.Action onContinue)
    {
        RoomDefinition room = RealmContentCatalog.ActivePrototypeRoom;
        Color gold = new Color(1f, 0.9f, 0.32f);

        // Bigger than any screen, so nothing behind it can be tapped.
        GameObject modal = CreateAnchoredPanel(contentRoot, PotionRestoredModalName, new Color(0.05f, 0.02f, 0.12f, 0.985f), 12000f, 12000f, 0f, 0f);
        modal.transform.SetAsLastSibling();
        CanvasGroup modalGroup = modal.AddComponent<CanvasGroup>();
        UiSequence sequence = modal.AddComponent<UiSequence>();
        sequence.Add(0f, 0.25f, progress => modalGroup.alpha = progress);

        Image glow = CreateSoftGlow(modal.transform, "PotionGlow", Color.clear, 620f, 0f, 70f);
        sequence.Add(0.3f, 0.9f, progress =>
        {
            glow.color = new Color(1f, 0.82f, 0.4f, 0.75f * progress);
            glow.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, UiMotion.Pop(progress));
        });

        AddPotionSparkles(sequence, modal.transform, 0.75f);
        AddPotionSparkles(sequence, modal.transform, 1.35f);
        AddPotionFill(sequence, modal.transform, 0.35f);

        Text title = CreateAnchoredText(modal.transform, titleText, 58, FontStyle.Bold, gold, 1100f, 76f, 0f, 350f);
        Text potionName = CreateAnchoredText(modal.transform, room.PotionName, 32, FontStyle.Bold, Color.white, 1000f, 44f, 0f, 290f);
        AddPopIn(sequence, title.gameObject, 0.8f);
        AddPopIn(sequence, potionName.gameObject, 0.95f);

        EconomyTuning.RoomProgressionSettings tuning = EconomyTuning.Current.RoomProgression;
        var cardTiles = new List<(string Label, int Count)>
        {
            ("CARD PACK", tuning.PotionCardPacks + (finishesRealm ? tuning.RealmCardPacks : 0)),
            ("GILDED CARD", tuning.PotionGildedCards),
            ("ANCIENT CARD", finishesRealm ? tuning.RealmAncientCards : 0)
        };
        cardTiles.RemoveAll(tile => tile.Count <= 0);
        float tileX = -150f * cardTiles.Count;
        Text mana = CreatePotionRewardTile(modal.transform, "MANA", "*  0", tileX);
        AddPopIn(sequence, mana.transform.parent.gameObject, 1.2f);
        AddCountUp(sequence, mana, manaReward, "*  +{0}", 1.3f);
        for (int index = 0; index < cardTiles.Count; index++)
        {
            tileX += 300f;
            Text cards = CreatePotionRewardTile(modal.transform, cardTiles[index].Label, $"+{cardTiles[index].Count}", tileX);
            AddPopIn(sequence, cards.transform.parent.gameObject, 1.35f + index * 0.15f);
        }

        if (!string.IsNullOrEmpty(unlockedText))
        {
            Text unlocked = CreateAnchoredText(modal.transform, unlockedText, 26, FontStyle.Bold, new Color(0.7f, 0.95f, 0.75f), 1100f, 38f, 0f, -276f);
            AddPopIn(sequence, unlocked.gameObject, 1.7f);
        }

        // Disabled briefly so a double tap on Restore cannot skip the celebration.
        Button next = CreateAnchoredButton(modal.transform, "Continue", 24, 280f, 58f, new Color(0.12f, 0.55f, 0.08f), 0f, -350f);
        next.interactable = false;
        next.onClick.AddListener(() =>
        {
            next.interactable = false;
            if (inventory.LastAwardedAlbumCards.Count > 0)
            {
                ShowPotionCardPack(onContinue);
                return;
            }

            onContinue();
        });
        AddPopIn(sequence, next.gameObject, 1f);
        sequence.AddCue(1f, () => next.interactable = true);
    }

    // Turns over the cards just won. Covers the whole screen; the next screen clears it away.
    private void ShowPotionCardPack(System.Action onContinue)
    {
        GameObject modal = CreateAnchoredPanel(contentRoot, PotionCardPackModalName, new Color(0.05f, 0.02f, 0.12f, 1f), 12000f, 12000f, 0f, 0f);
        modal.transform.SetAsLastSibling();
        BuildCardRevealPanel(modal.transform, 0f, inventory.LastAwardedAlbumCards, onContinue);
    }

    private Text CreatePotionRewardTile(Transform parent, string label, string value, float x)
    {
        GameObject tile = CreateAnchoredPanel(parent, $"PotionReward_{label}", new Color(0.99f, 0.91f, 0.72f), 270f, 100f, x, -186f);
        Color ink = new Color(0.15f, 0.08f, 0.24f);
        CreateAnchoredText(tile.transform, label, 17, FontStyle.Bold, ink, 240f, 24f, 0f, 30f);
        return CreateAnchoredText(tile.transform, value, 34, FontStyle.Bold, ink, 250f, 46f, 0f, -12f);
    }

    // The empty bottle turns into the finished potion. Realms without their own potion art use the world map's bottle
    // in the realm's colour.
    private void AddPotionFill(UiSequence sequence, Transform parent, float delay)
    {
        const float height = 290f;
        GameObject holder = CreateAnchoredPanel(parent, "RestoredPotion", Color.clear, 1f, 1f, 0f, 70f);
        int realmIndex = RealmContentCatalog.ActivePrototypeRealmIndex;
        int roomIndex = RealmContentCatalog.ActivePrototypeRoomIndex;
        RealmHomeLayout realmHome = RealmHomeLayoutCatalog.ForRealm(realmIndex);
        RealmHomeRoomLayout roomLayout = realmHome != null && roomIndex < realmHome.Rooms.Count ? realmHome.Rooms[roomIndex] : null;
        string potionArt = roomLayout != null ? GetRealmHomePotionResource(realmHome, roomLayout, "potion") : null;

        Image empty = null;
        Image full;
        if (potionArt != null && RealmHomeArtExists(potionArt))
        {
            float width = height * roomLayout.MedallionPotionSize.x / roomLayout.MedallionPotionSize.y;
            string shadowArt = GetRealmHomePotionResource(realmHome, roomLayout, "shadow");
            if (RealmHomeArtExists(shadowArt))
            {
                empty = CreateAnchoredImage(holder.transform, shadowArt, width, height, 0f, 0f);
                empty.preserveAspect = false;
            }

            full = CreateAnchoredImage(holder.transform, potionArt, width, height, 0f, 0f);
            full.preserveAspect = false;
        }
        else
        {
            const float width = height * 44f / 69f;
            full = CreateMapImage(holder.transform, "Potion inner", "rooms unity ready/title_bottle/potion_inner", width, height, 0f, 0f);
            full.color = WorldMapRealmPotionColors[Mathf.Clamp(realmIndex, 0, WorldMapRealmPotionColors.Length - 1)];
            CreateMapImage(holder.transform, "Potion outer", "rooms unity ready/title_bottle/potion_outer", width, height, 0f, 0f);
        }

        Color fullColor = full.color;
        sequence.Add(delay, 0.6f, progress =>
        {
            full.color = new Color(fullColor.r, fullColor.g, fullColor.b, fullColor.a * progress);
            if (empty != null)
            {
                empty.color = new Color(1f, 1f, 1f, 1f - progress);
            }
        });
        sequence.Add(delay, 0.75f, progress => holder.transform.localScale = Vector3.one * Mathf.Lerp(0.75f, 1f, UiMotion.Pop(progress)));
    }

    private void AddPotionSparkles(UiSequence sequence, Transform parent, float delay, float y = 70f)
    {
        const int count = 16;
        Color[] colors =
        {
            new Color(1f, 0.92f, 0.45f),
            new Color(1f, 0.62f, 0.85f),
            new Color(0.6f, 0.92f, 1f),
        };

        for (int index = 0; index < count; index++)
        {
            float angle = (index + delay) * Mathf.PI * 2f / count;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float distance = 230f + index % 3 * 60f;
            Color color = colors[index % colors.Length];
            Image sparkle = CreateSoftGlow(parent, "PotionSparkle", Color.clear, 34f + index % 4 * 10f, 0f, y);
            RectTransform rect = sparkle.rectTransform;
            sequence.Add(delay + index % 4 * 0.05f, 1f, progress =>
            {
                float travel = 1f - (1f - progress) * (1f - progress);
                rect.anchoredPosition = new Vector2(0f, y) + direction * (distance * travel);
                sparkle.color = new Color(color.r, color.g, color.b, Mathf.Sin(progress * Mathf.PI));
            });
        }
    }

    private Image CreateSoftGlow(Transform parent, string name, Color color, float size, float x, float y)
    {
        Image glow = CreateAnchoredPanel(parent, name, color, size, size, x, y).GetComponent<Image>();
        glow.sprite = GetSoftGlowSprite();
        glow.raycastTarget = false;
        return glow;
    }

    private Sprite GetSoftGlowSprite()
    {
        if (softGlowSprite != null)
        {
            return softGlowSprite;
        }

        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "SoftGlow",
            wrapMode = TextureWrapMode.Clamp
        };
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 offset = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                float edge = Mathf.Clamp01(1f - offset.magnitude);
                pixels[y * size + x] = new Color(1f, 1f, 1f, edge * edge);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        softGlowSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        return softGlowSprite;
    }
}
