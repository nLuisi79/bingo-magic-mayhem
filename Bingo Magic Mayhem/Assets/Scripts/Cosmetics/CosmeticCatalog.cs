using System;
using System.Collections.Generic;
using UnityEngine;

namespace BingoMagicMayhem.Cosmetics
{
    public enum CosmeticKind
    {
        Avatar,
        Frame,
        Dauber
    }

    public sealed class CosmeticDefinition
    {
        public string Id { get; }
        public string DisplayName { get; }
        public CosmeticKind Kind { get; }
        public string PrimaryAssetKey { get; }
        public string SecondaryAssetKey { get; }
        // No production art yet: kept so saved ids stay known, but not offered in the profile.
        public bool IsPlaceholder { get; }
        // Frames only: where the round opening sits in the image, as fractions of its size (Y from the top).
        public Vector2 OpeningCenter { get; }
        public float OpeningSize { get; }

        public CosmeticDefinition(
            string id,
            string displayName,
            CosmeticKind kind,
            string primaryAssetKey,
            string secondaryAssetKey = "",
            bool isPlaceholder = false,
            float openingX = 0.5f,
            float openingY = 0.5f,
            float openingSize = 0.83f)
        {
            Id = id;
            DisplayName = displayName;
            Kind = kind;
            PrimaryAssetKey = primaryAssetKey;
            SecondaryAssetKey = secondaryAssetKey;
            IsPlaceholder = isPlaceholder;
            OpeningCenter = new Vector2(openingX, openingY);
            OpeningSize = openingSize;
        }
    }

    public interface ICosmeticSpriteResolver
    {
        Sprite Load(string assetKey);
    }

    /// <summary>
    /// Local Beta resolver. A future Addressables resolver can replace it while
    /// retaining catalog ids and logical asset keys.
    /// </summary>
    public sealed class ResourcesCosmeticSpriteResolver : ICosmeticSpriteResolver
    {
        public Sprite Load(string assetKey)
        {
            if (string.IsNullOrWhiteSpace(assetKey))
            {
                return null;
            }

            Sprite sprite = Resources.Load<Sprite>(assetKey);
            if (sprite != null)
            {
                return sprite;
            }

            // Art imported as a plain texture (not Sprite) still shows rather than silently falling back to text.
            if (!TextureFallbacks.TryGetValue(assetKey, out sprite))
            {
                Texture2D texture = Resources.Load<Texture2D>(assetKey);
                sprite = texture == null
                    ? null
                    : Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
                TextureFallbacks[assetKey] = sprite;
            }

            return sprite;
        }

        private static readonly System.Collections.Generic.Dictionary<string, Sprite> TextureFallbacks =
            new System.Collections.Generic.Dictionary<string, Sprite>();
    }

    public static class CosmeticCatalog
    {
        private static readonly CosmeticDefinition[] AvatarDefinitions =
        {
            new CosmeticDefinition("avatar_moon_witch", "Moon Witch", CosmeticKind.Avatar, "cosmetics/avatars/avatar_moon_witch_v001"),
            new CosmeticDefinition("avatar_sun_mage", "Sun Mage", CosmeticKind.Avatar, "cosmetics/avatars/avatar_sun_mage_v001"),
            new CosmeticDefinition("avatar_garden_seer", "Garden Seer", CosmeticKind.Avatar, "cosmetics/avatars/avatar_garden_seer_v001", isPlaceholder: true),
            new CosmeticDefinition("avatar_star_caller", "Star Caller", CosmeticKind.Avatar, "cosmetics/avatars/avatar_star_caller_v001"),
            new CosmeticDefinition("avatar_moon_owl", "Moon Owl", CosmeticKind.Avatar, "cosmetics/avatars/avatar_moon_owl_v001")
        };

        private static readonly CosmeticDefinition[] FrameDefinitions =
        {
            new CosmeticDefinition("frame_plain_gold", "Plain Gold", CosmeticKind.Frame, "cosmetics/frames/frame_plain_gold_v001", openingX: 0.5005f, openingY: 0.4794f, openingSize: 0.8327f),
            new CosmeticDefinition("frame_violet_gem", "Violet Gem", CosmeticKind.Frame, "cosmetics/frames/frame_violet_gem_v001", isPlaceholder: true),
            new CosmeticDefinition("frame_moonlit_vine", "Moonlit Vine", CosmeticKind.Frame, "cosmetics/frames/frame_moonlit_vine_v001", openingX: 0.502f, openingY: 0.4572f, openingSize: 0.6663f),
            new CosmeticDefinition("frame_golden_star", "Golden Star", CosmeticKind.Frame, "cosmetics/frames/frame_golden_star_v001", openingX: 0.5f, openingY: 0.4613f, openingSize: 0.7351f),
            new CosmeticDefinition("frame_rank_placeholder", "Rank Frame", CosmeticKind.Frame, "", isPlaceholder: true)
        };

        private static readonly CosmeticDefinition[] DauberDefinitions =
        {
            new CosmeticDefinition("dauber_classic_star", "Classic Star", CosmeticKind.Dauber, "cosmetics/daubers/icons/dauber_classic_star_icon_v001", "cosmetics/daubers/marks/dauber_classic_star_mark_v001"),
            new CosmeticDefinition("dauber_moon_drop", "Moon Drop", CosmeticKind.Dauber, "cosmetics/daubers/icons/dauber_moon_drop_icon_v001", "cosmetics/daubers/marks/dauber_moon_drop_mark_v001"),
            new CosmeticDefinition("dauber_crystal_spark", "Crystal Spark", CosmeticKind.Dauber, "cosmetics/daubers/icons/dauber_crystal_spark_icon_v001", "cosmetics/daubers/marks/dauber_crystal_spark_mark_v001"),
            new CosmeticDefinition("dauber_garden_bloom", "Garden Bloom", CosmeticKind.Dauber, "cosmetics/daubers/icons/dauber_garden_bloom_icon_v001", "cosmetics/daubers/marks/dauber_garden_bloom_mark_v001")
        };

        public static IReadOnlyList<CosmeticDefinition> Avatars => AvatarDefinitions;
        public static IReadOnlyList<CosmeticDefinition> Frames => FrameDefinitions;
        public static IReadOnlyList<CosmeticDefinition> Daubers => DauberDefinitions;

        // What the player can pick: everything that has art.
        public static IReadOnlyList<CosmeticDefinition> Selectable(IReadOnlyList<CosmeticDefinition> definitions)
        {
            List<CosmeticDefinition> selectable = new List<CosmeticDefinition>();
            foreach (CosmeticDefinition definition in definitions)
            {
                if (!definition.IsPlaceholder)
                {
                    selectable.Add(definition);
                }
            }

            return selectable;
        }

        public static CosmeticDefinition Find(CosmeticKind kind, string id)
        {
            IReadOnlyList<CosmeticDefinition> definitions = kind == CosmeticKind.Avatar
                ? Avatars
                : kind == CosmeticKind.Frame ? Frames : Daubers;

            foreach (CosmeticDefinition definition in definitions)
            {
                if (string.Equals(definition.Id, id, StringComparison.Ordinal))
                {
                    return definition;
                }
            }

            return definitions[0];
        }
    }
}
