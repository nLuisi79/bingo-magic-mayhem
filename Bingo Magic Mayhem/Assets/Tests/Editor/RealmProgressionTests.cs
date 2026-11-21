using System.Collections.Generic;
using NUnit.Framework;

public sealed class RealmProgressionTests
{
    private sealed class FakeSave : IRoomProgressSource
    {
        public readonly HashSet<RoomDefinition> Restored = new HashSet<RoomDefinition>();
        public readonly Dictionary<RoomDefinition, RoomStateOverride> Overrides = new Dictionary<RoomDefinition, RoomStateOverride>();

        public bool IsRoomRestored(RoomDefinition room) => Restored.Contains(room);

        public RoomStateOverride GetRoomStateOverride(RoomDefinition room)
        {
            return Overrides.TryGetValue(room, out RoomStateOverride value) ? value : RoomStateOverride.None;
        }
    }

    private FakeSave save;
    private List<RealmDefinition> realms;
    private RealmProgression progression;

    [SetUp]
    public void SetUp()
    {
        save = new FakeSave();
        realms = new List<RealmDefinition> { MakeRealm("A"), MakeRealm("B"), MakeRealm("C") };
        progression = new RealmProgression(save, realms);
    }

    [Test]
    public void FreshSaveOpensOnlyTheFirstRoomOfTheFirstRealm()
    {
        Assert.IsTrue(progression.IsRealmUnlocked(0));
        Assert.IsFalse(progression.IsRealmUnlocked(1));
        Assert.AreEqual(RoomProgressState.Open, progression.GetRoomState(0, 0));
        Assert.AreEqual(RoomProgressState.Locked, progression.GetRoomState(0, 1));
        Assert.AreEqual(RoomProgressState.Locked, progression.GetRoomState(1, 0));
    }

    [Test]
    public void RestoringARoomOpensTheNextOne()
    {
        save.Restored.Add(Room(0, 0));

        Assert.AreEqual(RoomProgressState.Complete, progression.GetRoomState(0, 0));
        Assert.AreEqual(RoomProgressState.Open, progression.GetRoomState(0, 1));
        Assert.AreEqual(RoomProgressState.Locked, progression.GetRoomState(0, 2));
        Assert.AreEqual(1, progression.GetRestoredRoomCount(0));
    }

    [Test]
    public void CompletingARealmUnlocksTheNextRealm()
    {
        foreach (RoomDefinition room in realms[0].Rooms)
        {
            save.Restored.Add(room);
        }

        Assert.IsTrue(progression.IsRealmComplete(0));
        Assert.IsTrue(progression.IsRealmUnlocked(1));
        Assert.AreEqual(RoomProgressState.Open, progression.GetRoomState(1, 0));
        Assert.IsFalse(progression.IsRealmUnlocked(2));
    }

    [Test]
    public void OpeningARoomInALockedRealmUnlocksThatRealm()
    {
        save.Overrides[Room(2, 2)] = RoomStateOverride.Open;

        Assert.IsTrue(progression.IsRealmUnlocked(2));
        Assert.AreEqual(RoomProgressState.Open, progression.GetRoomState(2, 2));
        Assert.AreEqual(RoomProgressState.Open, progression.GetRoomState(2, 0));
        Assert.AreEqual(RoomProgressState.Locked, progression.GetRoomState(2, 1));
        Assert.IsFalse(progression.IsRealmUnlocked(1));
    }

    [Test]
    public void LockOverrideKeepsAnOtherwiseOpenRoomLocked()
    {
        save.Overrides[Room(0, 0)] = RoomStateOverride.Locked;

        Assert.AreEqual(RoomProgressState.Locked, progression.GetRoomState(0, 0));
        Assert.IsFalse(progression.IsRoomUnlocked(0, 0));
    }

    [Test]
    public void OutOfRangeIndexesAreLocked()
    {
        Assert.AreEqual(RoomProgressState.Locked, progression.GetRoomState(-1, 0));
        Assert.AreEqual(RoomProgressState.Locked, progression.GetRoomState(3, 0));
        Assert.AreEqual(RoomProgressState.Locked, progression.GetRoomState(0, 9));
        Assert.IsFalse(progression.IsRealmUnlocked(3));
        Assert.IsFalse(progression.IsRealmComplete(-1));
    }

    private RoomDefinition Room(int realm, int room) => realms[realm].Rooms[room];

    private static RealmDefinition MakeRealm(string name)
    {
        List<RoomDefinition> rooms = new List<RoomDefinition>();
        for (int index = 1; index <= 4; index++)
        {
            RoomProgressionProfile profile = new RoomProgressionProfile(1, 1, 2, 1, 0, 0f, 1f, 0f, 0f, 0);
            rooms.Add(new RoomDefinition($"{name} room {index}", $"{name} potion {index}", new List<IngredientRequirement>(), profile));
        }

        return new RealmDefinition(name, rooms);
    }
}
