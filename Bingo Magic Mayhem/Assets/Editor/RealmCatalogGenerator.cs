using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

// Turns the BMM Potions sheet snapshot (Assets/Tests/Editor/Data/bmm_potions_sheet.txt) into
// Assets/Scripts/RealmContentCatalog.Generated.cs. The sheet is the source of truth for realm, room, potion and ingredient
// names, amounts and rarities. Room mode and progression stay per-position (room 4 = Blackout) until the sheet carries them.
public static class RealmCatalogGenerator
{
    public const string GeneratedAssetPath = "Assets/Scripts/RealmContentCatalog.Generated.cs";

    // The first ten sheet realms are the launch set; any after that go to UpcomingRealms (e.g. Everfrost Vale).
    public const int LaunchRealmCount = 10;
    public const int BlackoutRoomNumber = 4;

    public static readonly string[] KnownRarities = { "Common", "Uncommon", "Rare", "Key Ingredient" };

    private static readonly HashSet<string> LowercaseJoinWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "of", "the", "and", "a", "an", "in", "on", "to", "at", "by", "for"
    };

    public sealed class SheetIngredient
    {
        public string Name;
        public int Amount;
        public string Rarity;
    }

    public sealed class SheetRoom
    {
        public string Id;
        public string Name;
        public string Potion;
        public List<SheetIngredient> Ingredients = new List<SheetIngredient>();
    }

    public sealed class SheetRealm
    {
        public string Name;
        public List<SheetRoom> Rooms = new List<SheetRoom>();
    }

    public sealed class Result
    {
        public List<SheetRealm> Realms = new List<SheetRealm>();
        public List<string> Errors = new List<string>();
        public List<string> Notes = new List<string>();
        public string CapturedLine = "";
        public string Source = "";
        // Updated room ID registry (RoomIdRegistry.AssetPath) to write back alongside Source.
        public string Registry = "";
        public bool Ok => Errors.Count == 0;
    }

    // registry: the current room_ids.txt text (null or empty for a first run). Every room gets a permanent ID from it.
    public static Result Generate(string snapshot, string registry = null)
    {
        Result result = Parse(snapshot);
        if (result.Ok)
        {
            result.Registry = RoomIdRegistry.Assign(result, registry);
        }

        if (result.Ok)
        {
            result.Source = Emit(result);
        }

        return result;
    }

    public static Result Parse(string snapshot)
    {
        Result result = new Result();
        SheetRealm realm = null;
        string[] lines = (snapshot ?? string.Empty).Replace("\r\n", "\n").Split('\n');
        for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++)
        {
            string line = lines[lineIndex].Trim();
            int lineNumber = lineIndex + 1;
            if (line.Length == 0)
            {
                continue;
            }

            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                realm = new SheetRealm { Name = NormalizeName(line.Substring(3), result) };
                result.Realms.Add(realm);
                continue;
            }

            if (line.StartsWith("#", StringComparison.Ordinal))
            {
                if (line.StartsWith("# Captured", StringComparison.Ordinal))
                {
                    result.CapturedLine = line.Substring(1).Trim();
                }

                continue;
            }

            if (realm == null)
            {
                result.Errors.Add($"line {lineNumber}: room before any realm heading");
                continue;
            }

            string[] parts = line.Split(new[] { " | " }, StringSplitOptions.None);
            if (parts.Length != 3)
            {
                result.Errors.Add($"line {lineNumber}: expected 'Room | Potion | ingredients'");
                continue;
            }

            SheetRoom room = new SheetRoom
            {
                Name = NormalizeName(parts[0], result),
                Potion = NormalizeName(parts[1], result)
            };

            foreach (string entry in parts[2].Split(new[] { "; " }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] fields = entry.Split('=');
                string ingredientName = fields.Length > 0 ? fields[0].Trim() : "";
                if (fields.Length != 3 || ingredientName.Length == 0)
                {
                    result.Errors.Add($"line {lineNumber} ({room.Name}): '{entry}' should be Name=Amount=Rarity");
                    continue;
                }

                if (!int.TryParse(fields[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int amount) || amount <= 0)
                {
                    result.Errors.Add($"line {lineNumber} ({room.Name}): '{ingredientName}' amount '{fields[1].Trim()}' is not a positive number");
                    continue;
                }

                string rarity = MatchRarity(fields[2].Trim());
                if (rarity == null)
                {
                    result.Errors.Add($"line {lineNumber} ({room.Name}): '{ingredientName}' rarity '{fields[2].Trim()}' is not one of {string.Join(", ", KnownRarities)}");
                    continue;
                }

                room.Ingredients.Add(new SheetIngredient { Name = NormalizeName(ingredientName, result), Amount = amount, Rarity = rarity });
            }

            if (room.Ingredients.Count == 0)
            {
                result.Errors.Add($"line {lineNumber} ({room.Name}): no ingredients");
            }

            realm.Rooms.Add(room);
        }

        if (result.Realms.Count < LaunchRealmCount)
        {
            result.Errors.Add($"expected at least {LaunchRealmCount} realms, found {result.Realms.Count}");
        }

        foreach (SheetRealm sheetRealm in result.Realms)
        {
            if (sheetRealm.Rooms.Count == 0)
            {
                result.Errors.Add($"realm '{sheetRealm.Name}' has no rooms");
            }
        }

        CheckUnique(result, "room", EnumerateRoomNames(result.Realms));
        return result;
    }

    // Ingredient save data is keyed by name (rooms use permanent IDs), so casing slips in the sheet ("Luminara garden") are title-cased
    // rather than silently renaming a room. Words after hyphens and apostrophes are left as typed.
    public static string NormalizeName(string raw, Result result)
    {
        string trimmed = (raw ?? string.Empty).Trim();
        string[] words = trimmed.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        for (int index = 0; index < words.Length; index++)
        {
            string word = words[index];
            if (index > 0 && LowercaseJoinWords.Contains(word))
            {
                continue;
            }

            if (char.IsLower(word[0]))
            {
                words[index] = char.ToUpperInvariant(word[0]) + word.Substring(1);
            }
        }

        string normalized = string.Join(" ", words);
        if (result != null && normalized != trimmed)
        {
            result.Notes.Add($"capitalised '{trimmed}' as '{normalized}'");
        }

        return normalized;
    }

    private static string MatchRarity(string rarity)
    {
        foreach (string known in KnownRarities)
        {
            if (string.Equals(known, rarity, StringComparison.OrdinalIgnoreCase))
            {
                return known;
            }
        }

        return null;
    }

    private static IEnumerable<string> EnumerateRoomNames(List<SheetRealm> realms)
    {
        foreach (SheetRealm realm in realms)
        {
            foreach (SheetRoom room in realm.Rooms)
            {
                yield return room.Name;
            }
        }
    }

    private static void CheckUnique(Result result, string kind, IEnumerable<string> names)
    {
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string name in names)
        {
            if (!seen.Add(name))
            {
                result.Errors.Add($"duplicate {kind} name '{name}' (rooms are matched to their permanent IDs by name)");
            }
        }
    }

    private static string Emit(Result result)
    {
        StringBuilder builder = new StringBuilder();
        builder.Append("// <auto-generated>\n");
        builder.Append("// Generated from the BMM Potions Google Sheet by Tools > Bingo Magic Mayhem > Sync Realm Content From Sheet.\n");
        builder.Append("// Do not edit by hand: change the sheet and sync. Generator: Assets/Editor/RealmCatalogGenerator.cs.\n");
        if (result.CapturedLine.Length > 0)
        {
            builder.Append("// Sheet ").Append(result.CapturedLine.Substring(0, 1).ToLowerInvariant()).Append(result.CapturedLine.Substring(1)).Append('\n');
        }

        builder.Append("// </auto-generated>\n");
        builder.Append("using System.Collections.Generic;\n\n");
        builder.Append("public static partial class RealmContentCatalog\n{\n");
        builder.Append("    public static readonly IReadOnlyList<RealmDefinition> AllRealms = new List<RealmDefinition>\n    {\n");
        for (int realmIndex = 0; realmIndex < LaunchRealmCount && realmIndex < result.Realms.Count; realmIndex++)
        {
            EmitRealm(builder, result.Realms[realmIndex], realmIndex + 1);
        }

        builder.Append("    };\n\n");
        builder.Append("    // Sheet realms after the ten-realm launch set, kept for when they are added.\n");
        builder.Append("    public static readonly IReadOnlyList<RealmDefinition> UpcomingRealms = new List<RealmDefinition>\n    {\n");
        for (int realmIndex = LaunchRealmCount; realmIndex < result.Realms.Count; realmIndex++)
        {
            EmitRealm(builder, result.Realms[realmIndex], realmIndex + 1);
        }

        builder.Append("    };\n}\n");
        return builder.ToString();
    }

    private static void EmitRealm(StringBuilder builder, SheetRealm realm, int realmNumber)
    {
        builder.Append("        new RealmDefinition(").Append(Quote(realm.Name)).Append(",\n");
        builder.Append("            new List<RoomDefinition>\n            {\n");
        for (int roomIndex = 0; roomIndex < realm.Rooms.Count; roomIndex++)
        {
            SheetRoom room = realm.Rooms[roomIndex];
            int roomNumber = roomIndex + 1;
            bool blackout = roomNumber == BlackoutRoomNumber;
            builder.Append("                new RoomDefinition(\n");
            builder.Append("                    ").Append(Quote(room.Id)).Append(",\n");
            builder.Append("                    ").Append(Quote(room.Name)).Append(",\n");
            builder.Append("                    ").Append(Quote(room.Potion)).Append(",\n");
            builder.Append("                    new List<IngredientRequirement>\n                    {\n");
            foreach (SheetIngredient ingredient in room.Ingredients)
            {
                builder.Append("                        new IngredientRequirement(")
                    .Append(Quote(ingredient.Name)).Append(", ")
                    .Append(ingredient.Amount.ToString(CultureInfo.InvariantCulture)).Append(", ")
                    .Append(Quote(ingredient.Rarity)).Append(", \"\"),\n");
            }

            builder.Append("                    },\n");
            builder.Append("                    ").Append(blackout ? "BingoRoomMode.Special" : "BingoRoomMode.Standard").Append(",\n");
            builder.Append("                    ").Append(blackout ? "\"Blackout\"" : "\"Standard\"").Append(",\n");
            builder.Append("                    RoomProgressionProfile.Create(").Append(realmNumber).Append(", ").Append(roomNumber).Append(", ").Append(roomIndex).Append(")),\n");
        }

        builder.Append("            }),\n");
    }

    private static string Quote(string value)
    {
        return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
    }
}
