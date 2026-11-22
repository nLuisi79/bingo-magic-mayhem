using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

public sealed class RealmCatalogGeneratorTests
{
    private const string Header = "# Captured 2026-11-20.\n";

    [Test]
    public void GeneratedCatalogIsUpToDateWithTheSheetSnapshot()
    {
        string snapshot = File.ReadAllText(Path.Combine(Application.dataPath, "Tests", "Editor", "Data", "bmm_potions_sheet.txt"), new UTF8Encoding(false));
        string registry = File.ReadAllText(Path.Combine(Path.GetDirectoryName(Application.dataPath), RoomIdRegistry.AssetPath), new UTF8Encoding(false));
        RealmCatalogGenerator.Result result = RealmCatalogGenerator.Generate(snapshot, registry);
        Assert.IsTrue(result.Ok, string.Join("\n", result.Errors));

        string generatedPath = Path.Combine(Path.GetDirectoryName(Application.dataPath), RealmCatalogGenerator.GeneratedAssetPath);
        string onDisk = File.ReadAllText(generatedPath, new UTF8Encoding(false)).Replace("\r\n", "\n");
        Assert.AreEqual(result.Source, onDisk,
            "RealmContentCatalog.Generated.cs is out of date. Run Tools > Bingo Magic Mayhem > Rebuild Realm Content From Snapshot.");
    }

    [Test]
    public void ValidSheetGeneratesLaunchAndUpcomingRealms()
    {
        RealmCatalogGenerator.Result result = RealmCatalogGenerator.Generate(BuildSheet(11, "Common"));

        Assert.IsTrue(result.Ok, string.Join("\n", result.Errors));
        Assert.AreEqual(11, result.Realms.Count);
        StringAssert.Contains("UpcomingRealms", result.Source);
        StringAssert.Contains("RoomProgressionProfile.Create(11, 4, 3)", result.Source);
        StringAssert.Contains("BingoRoomMode.Special", result.Source);
    }

    [Test]
    public void UnknownRarityIsRejected()
    {
        RealmCatalogGenerator.Result result = RealmCatalogGenerator.Generate(BuildSheet(10, "Legendary"));

        Assert.IsFalse(result.Ok);
        StringAssert.Contains("Legendary", result.Errors[0]);
    }

    [Test]
    public void BadAmountIsRejected()
    {
        string sheet = BuildSheet(10, "Common").Replace("Leaf 1A=3=", "Leaf 1A=three=");
        RealmCatalogGenerator.Result result = RealmCatalogGenerator.Generate(sheet);

        Assert.IsFalse(result.Ok);
        StringAssert.Contains("three", string.Join("\n", result.Errors));
    }

    [Test]
    public void DuplicateRoomNamesAreRejected()
    {
        string sheet = BuildSheet(10, "Common").Replace("Room 2-1 |", "Room 1-1 |");
        RealmCatalogGenerator.Result result = RealmCatalogGenerator.Generate(sheet);

        Assert.IsFalse(result.Ok);
        StringAssert.Contains("duplicate room name 'Room 1-1'", string.Join("\n", result.Errors));
    }

    [Test]
    public void TooFewRealmsIsRejected()
    {
        Assert.IsFalse(RealmCatalogGenerator.Generate(BuildSheet(9, "Common")).Ok);
    }

    [Test]
    public void LowercaseNamesAreCapitalisedButJoinWordsAreKept()
    {
        RealmCatalogGenerator.Result result = new RealmCatalogGenerator.Result();

        Assert.AreEqual("Luminara Garden", RealmCatalogGenerator.NormalizeName("Luminara garden", result));
        Assert.AreEqual("Bell of the Moon", RealmCatalogGenerator.NormalizeName("bell of the moon", result));
        Assert.AreEqual("Thorn-tangled Terrace", RealmCatalogGenerator.NormalizeName("Thorn-tangled Terrace", result));
        Assert.AreEqual(2, result.Notes.Count);
    }

    private static string BuildSheet(int realmCount, string rarity)
    {
        StringBuilder builder = new StringBuilder(Header);
        for (int realm = 1; realm <= realmCount; realm++)
        {
            builder.Append("## Realm ").Append(realm).Append('\n');
            for (int room = 1; room <= 4; room++)
            {
                builder.Append($"Room {realm}-{room} | Potion {realm}-{room} | Leaf {room}A=3={rarity}; Seed {room}B=2=Key Ingredient\n");
            }
        }

        return builder.ToString();
    }
}
