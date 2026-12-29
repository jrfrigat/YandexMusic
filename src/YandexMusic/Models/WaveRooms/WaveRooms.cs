namespace YandexMusic.Models.WaveRooms;

/// <summary>A wave room: several users listening to one wave whose recommendations are shared.</summary>
public sealed class WaveRoom
{
    /// <summary>The room identifier.</summary>
    public string? Id { get; init; }

    /// <summary>The room name.</summary>
    public string? Name { get; init; }

    /// <summary>The room owner, when present.</summary>
    public WaveRoomMember? Owner { get; init; }

    /// <summary>The members of the room.</summary>
    public IReadOnlyList<WaveRoomMember>? Members { get; init; }

    /// <summary>The shared wave of the room, when present.</summary>
    public Wave? Wave { get; init; }

    /// <summary>The room lifecycle status reported by the server.</summary>
    public string? Status { get; init; }

    /// <summary>The timestamp of the last room change.</summary>
    public string? Timestamp { get; init; }
}

/// <summary>A participant of a wave room.</summary>
public sealed class WaveRoomMember
{
    /// <summary>The user identifier of the member.</summary>
    public long? Uid { get; init; }

    /// <summary>The member display name.</summary>
    public string? Name { get; init; }

    /// <summary>The member avatar, when present.</summary>
    public Cover? Cover { get; init; }

    /// <summary>The member status reported by the server.</summary>
    public string? Status { get; init; }
}

/// <summary>A reference to a room found by its wave seeds.</summary>
public sealed class WaveRoomReference
{
    /// <summary>The identifier of the resolved room.</summary>
    public string? RoomId { get; init; }
}
