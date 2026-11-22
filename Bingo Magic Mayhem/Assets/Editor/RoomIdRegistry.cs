using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

// Permanent room IDs. Save data (restores, bets, jackpot pots, Room Controls) is keyed by RoomDefinition.Id, so a room
// renamed in the BMM Potions sheet keeps its players' progress. The IDs live in Assets/Editor/room_ids.txt, which the
// sheet sync maintains; nobody has to edit IDs in the sheet.
//
// Matching on each sync:
//   1. A sheet room whose name is in the registry keeps that ID.
//   2. Otherwise, if the registry room that sat in the same realm/room slot has vanished from the sheet, it is treated
//      as a rename: the new name takes over the old ID (logged as a Note).
//   3. Otherwise the room is new and gets an ID made from its name.
// Rooms dropped from the sheet stay in the registry as retired (slot 0 | 0) so their IDs are never reused.
public static class RoomIdRegistry
{
    public const string AssetPath = "Assets/Editor/room_ids.txt";

    public sealed class Entry
    {
        public string Id;
        public int Realm;
        public int Room;
        public string Name;
        public bool Matched;
    }

    public static string Assign(RealmCatalogGenerator.Result result, string registryText)
    {
        List<Entry> entries = ParseRegistry(registryText, result);
        if (!result.Ok)
        {
            return "";
        }

        HashSet<string> sheetNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (RealmCatalogGenerator.SheetRealm realm in result.Realms)
        {
            foreach (RealmCatalogGenerator.SheetRoom room in realm.Rooms)
            {
                sheetNames.Add(room.Name);
            }
        }

        Dictionary<RealmCatalogGenerator.SheetRoom, Entry> assigned = new Dictionary<RealmCatalogGenerator.SheetRoom, Entry>();

        // 1. Same name.
        ForEachRoom(result, (room, realmNumber, roomNumber) =>
        {
            Entry entry = entries.Find(candidate => !candidate.Matched && string.Equals(candidate.Name, room.Name, StringComparison.OrdinalIgnoreCase));
            if (entry != null)
            {
                Claim(entry, room, realmNumber, roomNumber, assigned);
            }
        });

        // 2. Same slot, old name gone from the sheet: a rename.
        ForEachRoom(result, (room, realmNumber, roomNumber) =>
        {
            if (assigned.ContainsKey(room))
            {
                return;
            }

            Entry entry = entries.Find(candidate => !candidate.Matched && candidate.Realm == realmNumber && candidate.Room == roomNumber && !sheetNames.Contains(candidate.Name));
            if (entry != null)
            {
                result.Notes.Add($"room '{entry.Name}' renamed to '{room.Name}' (id {entry.Id}); saved progress is kept. If it is really a new room, give it a new id in {AssetPath}.");
                Claim(entry, room, realmNumber, roomNumber, assigned);
            }
        });

        // 3. New rooms.
        ForEachRoom(result, (room, realmNumber, roomNumber) =>
        {
            if (assigned.ContainsKey(room))
            {
                return;
            }

            Entry entry = new Entry { Id = UniqueId(Slug(room.Name), entries) };
            entries.Add(entry);
            result.Notes.Add($"new room '{room.Name}' given id {entry.Id}");
            Claim(entry, room, realmNumber, roomNumber, assigned);
        });

        foreach (Entry entry in entries)
        {
            if (!entry.Matched)
            {
                entry.Realm = 0;
                entry.Room = 0;
            }
        }

        return Write(entries);
    }

    public static string Slug(string name)
    {
        StringBuilder builder = new StringBuilder();
        bool pendingDash = false;
        foreach (char c in name ?? string.Empty)
        {
            if (c < 128 && char.IsLetterOrDigit(c))
            {
                if (pendingDash && builder.Length > 0)
                {
                    builder.Append('-');
                }

                builder.Append(char.ToLowerInvariant(c));
                pendingDash = false;
            }
            else if (c != '\'' && c != '’')
            {
                pendingDash = true;
            }
        }

        return builder.Length > 0 ? builder.ToString() : "room";
    }

    private static void ForEachRoom(RealmCatalogGenerator.Result result, Action<RealmCatalogGenerator.SheetRoom, int, int> visit)
    {
        for (int realmIndex = 0; realmIndex < result.Realms.Count; realmIndex++)
        {
            List<RealmCatalogGenerator.SheetRoom> rooms = result.Realms[realmIndex].Rooms;
            for (int roomIndex = 0; roomIndex < rooms.Count; roomIndex++)
            {
                visit(rooms[roomIndex], realmIndex + 1, roomIndex + 1);
            }
        }
    }

    private static void Claim(Entry entry, RealmCatalogGenerator.SheetRoom room, int realmNumber, int roomNumber, Dictionary<RealmCatalogGenerator.SheetRoom, Entry> assigned)
    {
        entry.Matched = true;
        entry.Realm = realmNumber;
        entry.Room = roomNumber;
        entry.Name = room.Name;
        room.Id = entry.Id;
        assigned[room] = entry;
    }

    private static string UniqueId(string baseId, List<Entry> entries)
    {
        string id = baseId;
        for (int suffix = 2; entries.Exists(entry => entry.Id == id); suffix++)
        {
            id = baseId + "-" + suffix.ToString(CultureInfo.InvariantCulture);
        }

        return id;
    }

    private static List<Entry> ParseRegistry(string text, RealmCatalogGenerator.Result result)
    {
        List<Entry> entries = new List<Entry>();
        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        string[] lines = (text ?? string.Empty).Replace("\r\n", "\n").Split('\n');
        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index].Trim();
            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
            {
                continue;
            }

            string[] parts = line.Split(new[] { " | " }, StringSplitOptions.None);
            if (parts.Length != 4
                || !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int realm)
                || !int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int room)
                || Slug(parts[0]) != parts[0].Trim())
            {
                result.Errors.Add($"{AssetPath} line {index + 1}: expected 'id | realm | room | name' with a lowercase-hyphen id");
                continue;
            }

            string id = parts[0].Trim();
            if (!ids.Add(id))
            {
                result.Errors.Add($"{AssetPath} line {index + 1}: duplicate id '{id}'");
                continue;
            }

            entries.Add(new Entry { Id = id, Realm = realm, Room = room, Name = parts[3].Trim() });
        }

        return entries;
    }

    private static string Write(List<Entry> entries)
    {
        List<Entry> active = entries.FindAll(entry => entry.Matched);
        active.Sort((a, b) => a.Realm != b.Realm ? a.Realm.CompareTo(b.Realm) : a.Room.CompareTo(b.Room));
        StringBuilder builder = new StringBuilder();
        builder.Append("# Permanent room IDs: save data is keyed by these, so renaming a room in the BMM Potions sheet keeps progress.\n");
        builder.Append("# Maintained by Tools > Bingo Magic Mayhem > Sync Realm Content From Sheet (see Assets/Editor/RoomIdRegistry.cs).\n");
        builder.Append("# Format: id | realm | room | current name. Retired rooms have slot 0 | 0; never reuse or change an id.\n");
        foreach (Entry entry in active)
        {
            AppendEntry(builder, entry);
        }

        foreach (Entry entry in entries)
        {
            if (!entry.Matched)
            {
                AppendEntry(builder, entry);
            }
        }

        return builder.ToString();
    }

    private static void AppendEntry(StringBuilder builder, Entry entry)
    {
        builder.Append(entry.Id).Append(" | ")
            .Append(entry.Realm.ToString(CultureInfo.InvariantCulture)).Append(" | ")
            .Append(entry.Room.ToString(CultureInfo.InvariantCulture)).Append(" | ")
            .Append(entry.Name).Append('\n');
    }
}
