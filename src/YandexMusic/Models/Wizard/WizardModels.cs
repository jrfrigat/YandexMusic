using System.Text.Json.Serialization;
using YandexMusic.Models;
using YandexMusic.Serialization;

namespace YandexMusic.Models.Wizard;

/// <summary>The position of an artist in the wizard's selection grid.</summary>
public sealed class WizardCoordinate
{
    /// <summary>The zero-based column number.</summary>
    public int? X { get; init; }

    /// <summary>The zero-based row number.</summary>
    public int? Y { get; init; }
}

/// <summary>A genre offered by the artist selection wizard.</summary>
public sealed class WizardGenre
{
    /// <summary>The genre identifier.</summary>
    public string? Id { get; init; }

    /// <summary>The genre display title.</summary>
    public string? Title { get; init; }
}

/// <summary>An artist shown in the wizard's selection grid.</summary>
public sealed class WizardArtist
{
    /// <summary>The artist identifier.</summary>
    public string? Id { get; init; }

    /// <summary>The artist name.</summary>
    public string? Name { get; init; }

    /// <summary>The artist cover, when present.</summary>
    public Cover? Cover { get; init; }

    /// <summary>The position of the artist in the grid, when present.</summary>
    public WizardCoordinate? Coordinate { get; init; }

    /// <summary>The artist genres, when present.</summary>
    public IReadOnlyList<WizardGenre>? Genres { get; init; }

    /// <summary>Whether the artist has a trailer.</summary>
    public bool? HasTrailer { get; init; }
}

/// <summary>The progress of picking favourite artists in the wizard.</summary>
public sealed class WizardProgress
{
    /// <summary>The progress hint text.</summary>
    public string? Text { get; init; }

    /// <summary>The progress kind.</summary>
    public string? Type { get; init; }

    /// <summary>How many artists must be picked to pass the wizard.</summary>
    public int? MinArtistsForPassedWizard { get; init; }

    /// <summary>How many artists have been picked so far.</summary>
    public int? CountOfLikedArtists { get; init; }

    /// <summary>The upper bound of likes, when reported.</summary>
    public int? UpperBoundOfLikes { get; init; }

    /// <summary>The number of likes needed to finish the selection.</summary>
    public int? PassBoundOfLikes { get; init; }

    /// <summary>Whether the artist selection is finished.</summary>
    public bool? WizardFinished { get; init; }
}

/// <summary>The first wizard page: the artists grid, genres and the current progress.</summary>
public sealed class WizardInitialArtists
{
    /// <summary>The artists shown in the grid.</summary>
    public IReadOnlyList<WizardArtist>? Artists { get; init; }

    /// <summary>The genres available for filtering the grid.</summary>
    public IReadOnlyList<WizardGenre>? Genres { get; init; }

    /// <summary>The identifiers of the artists the user already likes.</summary>
    [JsonConverter(typeof(FlexibleStringListConverter))]
    public IReadOnlyList<string>? LikedArtists { get; init; }

    /// <summary>The selection progress, when present.</summary>
    public WizardProgress? Progress { get; init; }

    /// <summary>Whether the seasonal presentation is active.</summary>
    public bool? Pumpkin { get; init; }
}

/// <summary>The answer to a like or unlike action: the liked artists and the updated progress.</summary>
public sealed class WizardLikes
{
    /// <summary>The identifiers of the artists the user likes.</summary>
    [JsonConverter(typeof(FlexibleStringListConverter))]
    public IReadOnlyList<string>? LikedArtists { get; init; }

    /// <summary>The selection progress, when present.</summary>
    public WizardProgress? Progress { get; init; }
}

/// <summary>An artist and its grid position sent in a similar-artists request.</summary>
public sealed class WizardSelectedArtist
{
    /// <summary>The artist identifier; use <c>-1</c> for a cell that has to be filled.</summary>
    public required string Id { get; init; }

    /// <summary>The position of the cell in the grid.</summary>
    public required WizardCoordinate Coordinate { get; init; }
}

/// <summary>The next artists grid returned after selecting or tapping an artist.</summary>
public sealed class WizardSimilarArtists
{
    /// <summary>The artists shown in the grid.</summary>
    public IReadOnlyList<WizardArtist>? Artists { get; init; }

    /// <summary>The identifiers of the artists the user likes.</summary>
    [JsonConverter(typeof(FlexibleStringListConverter))]
    public IReadOnlyList<string>? LikedArtists { get; init; }

    /// <summary>The selection progress, when present.</summary>
    public WizardProgress? Progress { get; init; }

    /// <summary>Whether the seasonal presentation is active.</summary>
    public bool? Pumpkin { get; init; }

    /// <summary>All genres of the selection, when present.</summary>
    public IReadOnlyList<WizardGenre>? Genres { get; init; }
}

/// <summary>Whether the favourite-artists wizard should be offered to the user.</summary>
public sealed class WizardV3Status
{
    /// <summary>Whether the user needs to pass the wizard.</summary>
    public bool? NeedToPassWizard { get; init; }

    /// <summary>Whether the wizard should be offered again after signing in again.</summary>
    public bool? NeedToPassOnRelogin { get; init; }

    /// <summary>Whether the wizard should be offered on the tabs.</summary>
    public bool? NeedToPassOnTabs { get; init; }
}
