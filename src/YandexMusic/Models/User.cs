namespace YandexMusic.Models;

/// <summary>A Yandex user, as referenced by playlist owners and similar entities.</summary>
public sealed class User
{
    /// <summary>The user identifier.</summary>
    public long Uid { get; init; }

    /// <summary>The user login.</summary>
    public string? Login { get; init; }

    /// <summary>The display name.</summary>
    public string? Name { get; init; }

    /// <summary>The reported sex (<c>male</c>, <c>female</c> or <c>unknown</c>).</summary>
    public string? Sex { get; init; }

    /// <summary>Whether the user is verified.</summary>
    public bool Verified { get; init; }

    /// <summary>The display name of the user, when present.</summary>
    public string? DisplayName { get; init; }

    /// <summary>The full name of the user, when present.</summary>
    public string? FullName { get; init; }

    /// <summary>The regions the user is associated with, when reported.</summary>
    public IReadOnlyList<string> Regions { get; init; } = [];
}
