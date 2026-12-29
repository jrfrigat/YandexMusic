namespace YandexMusic.Models.Account;

/// <summary>
/// A short public profile of the signed-in account, with subscription flags and region metadata.
/// Returned by the account "about" endpoint.
/// </summary>
public sealed class AccountAbout
{
    /// <summary>The account user identifier, when present.</summary>
    public long? Uid { get; init; }

    /// <summary>The account login, when present.</summary>
    public string? Login { get; init; }

    /// <summary>The contact email address, when present.</summary>
    public string? Email { get; init; }

    /// <summary>The public identifier of the account, when present.</summary>
    public string? PublicId { get; init; }

    /// <summary>The public display name of the account, when present.</summary>
    public string? PublicName { get; init; }

    /// <summary>The avatar identifier, when present.</summary>
    public string? AvatarId { get; init; }

    /// <summary>Whether the account has an active Yandex Plus subscription, when reported.</summary>
    public bool? HasPlus { get; init; }

    /// <summary>Whether the account has an active music subscription, when reported.</summary>
    public bool? HasMusicSubscription { get; init; }

    /// <summary>Whether the account belongs to a child profile, when reported.</summary>
    public bool? IsChild { get; init; }

    /// <summary>Whether the music service is available to the account, when reported.</summary>
    public bool? ServiceAvailable { get; init; }

    /// <summary>The ISO region code of the account, when present.</summary>
    public string? GeoRegionIso { get; init; }

    /// <summary>The ISO region code of the current session, when present.</summary>
    public string? UserSessionRegionIso { get; init; }

    /// <summary>The feature options enabled for the account, when reported.</summary>
    public IReadOnlyList<string>? Options { get; init; }
}

/// <summary>
/// Public information about the user who issued a family subscription invitation.
/// </summary>
public sealed class FamilyInviteInfo
{
    /// <summary>The inviter display name, when present.</summary>
    public string? Name { get; init; }

    /// <summary>The inviter avatar URL, when present.</summary>
    public string? AvatarUrl { get; init; }

    /// <summary>Whether the inviter has an active Yandex Plus subscription, when reported.</summary>
    public bool? HasPlus { get; init; }
}
