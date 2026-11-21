using System.Collections.Generic;

// What RealmProgression needs to know about the player's save. PlayerInventoryState implements it; tests use a fake.
public interface IRoomProgressSource
{
    bool IsRoomRestored(RoomDefinition room);
    RoomStateOverride GetRoomStateOverride(RoomDefinition room);
}

// Answers "is this realm unlocked / complete" and "is this room locked, open or complete" for the whole game, combining
// normal progression with Prototype Settings > Room Controls overrides. The per-room decision lives in RoomAccessRules.
public sealed class RealmProgression
{
    private readonly IRoomProgressSource source;
    private readonly IReadOnlyList<RealmDefinition> realms;

    public RealmProgression(IRoomProgressSource source, IReadOnlyList<RealmDefinition> realms)
    {
        this.source = source;
        this.realms = realms;
    }

    public int RealmCount => realms.Count;

    public bool IsRealmUnlocked(int realmIndex)
    {
        if (realmIndex <= 0)
        {
            return true;
        }

        if (realmIndex >= realms.Count)
        {
            return false;
        }

        return RoomAccessRules.IsRealmUnlocked(false, IsRealmComplete(realmIndex - 1), HasForcedAccessibleRoom(realmIndex));
    }

    public bool IsRealmComplete(int realmIndex)
    {
        if (realmIndex < 0 || realmIndex >= realms.Count)
        {
            return false;
        }

        IReadOnlyList<RoomDefinition> rooms = realms[realmIndex].Rooms;
        for (int index = 0; index < rooms.Count; index++)
        {
            if (!source.IsRoomRestored(rooms[index]))
            {
                return false;
            }
        }

        return true;
    }

    public RoomProgressState GetRoomState(int realmIndex, int roomIndex)
    {
        if (realmIndex < 0 || realmIndex >= realms.Count)
        {
            return RoomProgressState.Locked;
        }

        IReadOnlyList<RoomDefinition> rooms = realms[realmIndex].Rooms;
        if (roomIndex < 0 || roomIndex >= rooms.Count)
        {
            return RoomProgressState.Locked;
        }

        RoomDefinition room = rooms[roomIndex];
        return RoomAccessRules.ResolveRoom(
            source.IsRoomRestored(room),
            source.GetRoomStateOverride(room),
            IsRealmUnlocked(realmIndex),
            roomIndex == 0,
            roomIndex > 0 && source.IsRoomRestored(rooms[roomIndex - 1]));
    }

    public bool IsRoomUnlocked(int realmIndex, int roomIndex)
    {
        return GetRoomState(realmIndex, roomIndex) != RoomProgressState.Locked;
    }

    public int GetRestoredRoomCount(int realmIndex)
    {
        if (realmIndex < 0 || realmIndex >= realms.Count)
        {
            return 0;
        }

        int count = 0;
        IReadOnlyList<RoomDefinition> rooms = realms[realmIndex].Rooms;
        for (int index = 0; index < rooms.Count; index++)
        {
            if (source.IsRoomRestored(rooms[index]))
            {
                count++;
            }
        }

        return count;
    }

    private bool HasForcedAccessibleRoom(int realmIndex)
    {
        IReadOnlyList<RoomDefinition> rooms = realms[realmIndex].Rooms;
        for (int index = 0; index < rooms.Count; index++)
        {
            RoomStateOverride roomOverride = source.GetRoomStateOverride(rooms[index]);
            if (roomOverride == RoomStateOverride.Open || roomOverride == RoomStateOverride.Complete)
            {
                return true;
            }
        }

        return false;
    }
}
