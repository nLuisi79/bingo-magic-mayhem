using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

// Downloads the BMM Potions Google Sheet (the current source of truth for realm content) and rewrites the snapshot that
// PotionsSheetCatalogTests compares RealmContentCatalog against. The sheet must be viewable by link for this to work.
public static class PotionsSheetSnapshotTool
{
    private const string SheetId = "1DqMJ5OEEApMTrUETyeDbowfqiDpLdRBxOoGN6uavi-4";
    private const string CsvUrl = "https://docs.google.com/spreadsheets/d/" + SheetId + "/gviz/tq?tqx=out:csv&sheet=Sheet1";
    private const string SnapshotAssetPath = "Assets/Tests/Editor/Data/bmm_potions_sheet.txt";
    private const int FirstIngredientColumn = 2;
    private const int MaxIngredients = 7;

    // Downloads the sheet, then rewrites both the snapshot and RealmContentCatalog.Generated.cs. Nothing is written if the
    // sheet has a problem (bad amount, unknown rarity, duplicate room name...).
    [MenuItem("Tools/Bingo Magic Mayhem/Sync Realm Content From Sheet")]
    public static void SyncFromSheet()
    {
        if (!TryDownloadCsv(out string csv))
        {
            return;
        }

        string snapshot = BuildSnapshot(csv, out int realmCount, out int roomCount);
        if (!TryWriteGeneratedCatalog(snapshot, out string summary))
        {
            return;
        }

        WriteSnapshot(snapshot);
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Realm content synced", $"{realmCount} realms, {roomCount} rooms from the BMM Potions sheet.\n{summary}", "OK");
    }

    // Rebuilds the generated catalog from the snapshot already in the project (no download).
    [MenuItem("Tools/Bingo Magic Mayhem/Rebuild Realm Content From Snapshot")]
    public static void RebuildFromSnapshot()
    {
        string snapshot = File.ReadAllText(Path.GetFullPath(SnapshotAssetPath), new UTF8Encoding(false));
        if (TryWriteGeneratedCatalog(snapshot, out string summary))
        {
            AssetDatabase.Refresh();
            Debug.Log($"Realm content rebuilt from the sheet snapshot. {summary}");
        }
    }

    // Snapshot only: refreshes what PotionsSheetCatalogTests compares against, without touching game content.
    [MenuItem("Tools/Bingo Magic Mayhem/Refresh Potions Sheet Snapshot")]
    public static void Refresh()
    {
        if (!TryDownloadCsv(out string csv))
        {
            return;
        }

        string snapshot = BuildSnapshot(csv, out int realmCount, out int roomCount);
        WriteSnapshot(snapshot);
        AssetDatabase.ImportAsset(SnapshotAssetPath);
        Debug.Log($"Potions sheet snapshot refreshed: {realmCount} realms, {roomCount} rooms. Run PotionsSheetCatalogTests to compare with RealmContentCatalog.");
    }

    private static bool TryDownloadCsv(out string csv)
    {
        csv = null;
        using (UnityWebRequest request = UnityWebRequest.Get(CsvUrl))
        {
            UnityWebRequestAsyncOperation operation = request.SendWebRequest();
            while (!operation.isDone)
            {
                if (EditorUtility.DisplayCancelableProgressBar("Potions sheet", "Downloading the BMM Potions sheet...", request.downloadProgress))
                {
                    request.Abort();
                    break;
                }
            }

            EditorUtility.ClearProgressBar();
            if (request.result != UnityWebRequest.Result.Success)
            {
                EditorUtility.DisplayDialog("Potions sheet", $"Download failed: {request.error}\nCheck that the sheet is shared as viewable by link.", "OK");
                return false;
            }

            csv = request.downloadHandler.text;
            return true;
        }
    }

    private static void WriteSnapshot(string snapshot)
    {
        File.WriteAllText(Path.GetFullPath(SnapshotAssetPath), snapshot, new UTF8Encoding(false));
    }

    private static bool TryWriteGeneratedCatalog(string snapshot, out string summary)
    {
        string registryPath = Path.GetFullPath(RoomIdRegistry.AssetPath);
        string registry = File.Exists(registryPath) ? File.ReadAllText(registryPath, new UTF8Encoding(false)) : "";
        RealmCatalogGenerator.Result result = RealmCatalogGenerator.Generate(snapshot, registry);
        if (!result.Ok)
        {
            summary = string.Join("\n", result.Errors);
            Debug.LogError("Realm content not updated; fix these in the BMM Potions sheet:\n" + summary);
            EditorUtility.DisplayDialog("Realm content not updated", "Fix these in the BMM Potions sheet, then sync again:\n\n" + summary, "OK");
            return false;
        }

        string path = Path.GetFullPath(RealmCatalogGenerator.GeneratedAssetPath);
        string existing = File.Exists(path) ? File.ReadAllText(path, new UTF8Encoding(false)).Replace("\r\n", "\n") : "";
        bool changed = existing != result.Source;
        if (changed)
        {
            File.WriteAllText(path, result.Source, new UTF8Encoding(false));
        }

        if (registry.Replace("\r\n", "\n") != result.Registry)
        {
            File.WriteAllText(registryPath, result.Registry, new UTF8Encoding(false));
            changed = true;
        }

        foreach (string note in result.Notes)
        {
            Debug.LogWarning("Potions sheet: " + note);
        }

        summary = changed ? "Game content updated." : "Game content already matched the sheet.";
        if (result.Notes.Count > 0)
        {
            summary += $" {result.Notes.Count} note(s) (capitalisation, renamed or new rooms); see the Console.";
        }

        return true;
    }

    // Row 0 holds the first realm name in its first cell ("Realm/Room <name>"). After that, a row with a name and no
    // potion starts a new realm; a row with both is a room, followed by ingredient/amount/rarity column triples.
    public static string BuildSnapshot(string csv, out int realmCount, out int roomCount)
    {
        List<List<string>> rows = ParseCsv(csv);
        StringBuilder builder = new StringBuilder();
        builder.Append("# Snapshot of the BMM Potions Google Sheet (source of truth for realm/room/potion content).\n");
        builder.Append("# Refresh with Tools > Bingo Magic Mayhem > Refresh Potions Sheet Snapshot. Format: '## Realm' then 'Room | Potion | Ingredient=Amount=Rarity; ...'.\n");
        builder.Append($"# Captured {DateTime.UtcNow:yyyy-MM-dd}.\n");

        realmCount = 0;
        roomCount = 0;
        if (rows.Count == 0)
        {
            return builder.ToString();
        }

        builder.Append("## ").Append(Cell(rows[0], 0).Replace("Realm/Room", string.Empty).Trim()).Append('\n');
        realmCount++;
        for (int rowIndex = 1; rowIndex < rows.Count; rowIndex++)
        {
            List<string> row = rows[rowIndex];
            string name = Cell(row, 0);
            if (name.Length == 0)
            {
                continue;
            }

            string potion = Cell(row, 1);
            if (potion.Length == 0)
            {
                builder.Append("## ").Append(name).Append('\n');
                realmCount++;
                continue;
            }

            List<string> ingredients = new List<string>();
            for (int slot = 0; slot < MaxIngredients; slot++)
            {
                int column = FirstIngredientColumn + slot * 3;
                string ingredient = Cell(row, column);
                if (ingredient.Length > 0)
                {
                    ingredients.Add($"{ingredient}={Cell(row, column + 1)}={Cell(row, column + 2)}");
                }
            }

            builder.Append(name).Append(" | ").Append(potion).Append(" | ").Append(string.Join("; ", ingredients)).Append('\n');
            roomCount++;
        }

        return builder.ToString();
    }

    private static string Cell(List<string> row, int index) => index < row.Count ? row[index].Trim() : string.Empty;

    private static List<List<string>> ParseCsv(string text)
    {
        List<List<string>> rows = new List<List<string>>();
        List<string> row = new List<string>();
        StringBuilder field = new StringBuilder();
        bool quoted = false;
        for (int index = 0; index < text.Length; index++)
        {
            char c = text[index];
            if (quoted)
            {
                if (c == '"')
                {
                    if (index + 1 < text.Length && text[index + 1] == '"')
                    {
                        field.Append('"');
                        index++;
                    }
                    else
                    {
                        quoted = false;
                    }
                }
                else
                {
                    field.Append(c);
                }
            }
            else if (c == '"')
            {
                quoted = true;
            }
            else if (c == ',')
            {
                row.Add(field.ToString());
                field.Clear();
            }
            else if (c == '\n')
            {
                row.Add(field.ToString());
                field.Clear();
                rows.Add(row);
                row = new List<string>();
            }
            else if (c != '\r')
            {
                field.Append(c);
            }
        }

        row.Add(field.ToString());
        rows.Add(row);
        return rows;
    }
}
