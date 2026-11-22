using System;
using System.IO;
using System.Text;
using BingoMagicMayhem.Infrastructure;
using NUnit.Framework;
using UnityEngine;

// Permanent room IDs (Assets/Editor/room_ids.txt, RoomIdRegistry): renames keep the ID, new rooms get one, retired IDs
// are never reused, and saves keyed by the old room names move to the IDs on load.
public sealed class RoomIdTests
{
    private const string Prefix = "BMM.Inventory.";
    private string root;

    [SetUp]
    public void SetUp()
    {
        root = Path.Combine(Path.GetTempPath(), "BingoMagicMayhemTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        DurablePrefs.ResetForTests(root);
        RealmContentCatalog.SetActivePrototypeRoom(0, 0);
    }

    [TearDown]
    public void TearDown()
    {
        DurablePrefs.ResetForTests(Path.Combine(Path.GetTempPath(), "BingoMagicMayhemTests", Guid.NewGuid().ToString("N")));
        if (Directory.Exists(root))
        {
            Directory.Delete(root, true);
        }
    }

    [Test]
    public void RegistryOnDiskMatchesTheSheetSnapshot()
    {
        string registry = ReadAsset(RoomIdRegistry.AssetPath);
        RealmCatalogGenerator.Result result = RealmCatalogGenerator.Generate(ReadAsset("Assets/Tests/Editor/Data/bmm_potions_sheet.txt"), registry);

        Assert.IsTrue(result.Ok, string.Join("\n", result.Errors));
        Assert.AreEqual(result.Registry, registry, "room_ids.txt is out of date. Run Tools > Bingo Magic Mayhem > Rebuild Realm Content From Snapshot.");
    }

    [Test]
    public void EveryLaunchRoomHasAUniqueIdThatIsNotItsName()
    {
        var seen = new System.Collections.Generic.HashSet<string>();
        foreach (RoomDefinition room in RealmContentCatalog.AllRooms)
        {
            Assert.AreNotEqual(room.Name, room.Id, room.Name);
            Assert.IsTrue(seen.Add(room.Id), "duplicate id " + room.Id);
        }
    }

    [Test]
    public void RenamedRoomKeepsItsId()
    {
        RealmCatalogGenerator.Result first = RealmCatalogGenerator.Generate(Sheet("Room 1-2"));
        RealmCatalogGenerator.Result renamed = RealmCatalogGenerator.Generate(Sheet("Garden of Echoes"), first.Registry);

        Assert.IsTrue(renamed.Ok, string.Join("\n", renamed.Errors));
        Assert.AreEqual("room-1-2", renamed.Realms[0].Rooms[1].Id);
        StringAssert.Contains("room-1-2 | 1 | 2 | Garden of Echoes", renamed.Registry);
        StringAssert.Contains("renamed", string.Join("\n", renamed.Notes));
    }

    [Test]
    public void RemovedRoomIsRetiredAndItsIdIsNotReused()
    {
        RealmCatalogGenerator.Result first = RealmCatalogGenerator.Generate(Sheet("Room 1-2"));
        string withoutRoom = Sheet("Room 1-2").Replace("Room 1-2 | Potion 1-2 | Leaf 2A=3=Common; Seed 2B=2=Key Ingredient\n", "");
        RealmCatalogGenerator.Result removed = RealmCatalogGenerator.Generate(withoutRoom, first.Registry);
        StringAssert.Contains("room-1-2 | 0 | 0 | Room 1-2", removed.Registry);

        string readded = withoutRoom.Replace("Room 1-3 |", "Room 1-2 |");
        RealmCatalogGenerator.Result again = RealmCatalogGenerator.Generate(readded, removed.Registry);
        Assert.AreEqual("room-1-2", again.Realms[0].Rooms[1].Id, "a room returning under its old name gets its old id back");
    }

    [Test]
    public void NewRoomWithACollidingNameGetsASuffixedId()
    {
        RealmCatalogGenerator.Result first = RealmCatalogGenerator.Generate(Sheet("Room 1-2"));
        string sheet = Sheet("Room 1-2").Replace("Room 1-3 |", "Room 1 2 |");
        RealmCatalogGenerator.Result result = RealmCatalogGenerator.Generate(sheet, first.Registry);

        // "Room 1-3" vanished from slot 1/3, so "Room 1 2" takes it over as a rename; its id stays room-1-3.
        Assert.AreEqual("room-1-3", result.Realms[0].Rooms[2].Id);
        Assert.AreEqual("room-1-2-2", RealmCatalogGenerator.Generate(sheet, "").Realms[0].Rooms[2].Id);
    }

    [Test]
    public void BadRegistryLineIsRejected()
    {
        RealmCatalogGenerator.Result result = RealmCatalogGenerator.Generate(Sheet("Room 1-2"), "Not An Id | 1 | 1 | Room 1-1\n");

        Assert.IsFalse(result.Ok);
        StringAssert.Contains("room_ids.txt line 1", result.Errors[0]);
    }

    [Test]
    public void NameKeyedRoomSavesMoveToIdsOnLoad()
    {
        RoomDefinition first = RealmContentCatalog.AllRealms[0].Rooms[0];
        RoomDefinition second = RealmContentCatalog.AllRealms[0].Rooms[1];
        int bet = second.Progression.MinManaBet + second.Progression.BetStep;
        DurablePrefs.SetInt(Prefix + "Restored." + first.Name, 1);
        DurablePrefs.SetInt(Prefix + "RoomManaBet." + second.Name, bet);
        DurablePrefs.Save();

        PlayerInventoryState inventory = new PlayerInventoryState();
        inventory.Load();

        Assert.IsTrue(inventory.IsRoomRestored(first));
        Assert.AreEqual(bet, inventory.GetSavedManaBetForRoom(second));
        Assert.IsFalse(DurablePrefs.HasKey(Prefix + "Restored." + first.Name), "old name key should be removed");
        Assert.IsTrue(DurablePrefs.HasKey(Prefix + "Restored." + first.Id));
    }

    private static string Sheet(string secondRoomName)
    {
        StringBuilder builder = new StringBuilder("# Captured 2026-11-22.\n");
        for (int realm = 1; realm <= 10; realm++)
        {
            builder.Append("## Realm ").Append(realm).Append('\n');
            for (int room = 1; room <= 4; room++)
            {
                string name = realm == 1 && room == 2 ? secondRoomName : $"Room {realm}-{room}";
                builder.Append($"{name} | Potion {realm}-{room} | Leaf {room}A=3=Common; Seed {room}B=2=Key Ingredient\n");
            }
        }

        return builder.ToString();
    }

    private static string ReadAsset(string assetPath)
    {
        string path = Path.Combine(Path.GetDirectoryName(Application.dataPath), assetPath);
        return File.ReadAllText(path, new UTF8Encoding(false)).Replace("\r\n", "\n");
    }
}
