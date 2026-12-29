using System.Text.Json.Serialization;
using YandexMusic.Models.Artists;
using YandexMusic.Models.Catalogue;
using YandexMusic.Models.Wizard;
using YandexMusic.Serialization;

namespace YandexMusic.Models.Landing;

/// <summary>The genre selection step of the favorite-artists wizard.</summary>
public sealed class FeedWizardGenres
{
    /// <summary>The genres available for selection, when present.</summary>
    public IReadOnlyList<WizardGenre>? Genres { get; init; }
}

/// <summary>Artists suggested for a genre during the favorite-artists wizard.</summary>
public sealed class FeedWizardArtists
{
    /// <summary>The suggested artists, when present.</summary>
    public IReadOnlyList<Artist>? Artists { get; init; }

    /// <summary>The identifiers of the artists already liked by the listener.</summary>
    [JsonConverter(typeof(FlexibleStringListConverter))]
    public IReadOnlyList<string>? LikedArtists { get; init; }
}

/// <summary>The invitation block that asks the listener to pick favorite artists.</summary>
public sealed class FeedWizardEntryBlock
{
    /// <summary>The block title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The block description, when present.</summary>
    public string? Description { get; init; }

    /// <summary>The artists shown in the block, when present.</summary>
    public IReadOnlyList<Artist>? Artists { get; init; }

    /// <summary>Whether the listener still has to pass the wizard, when reported.</summary>
    public bool? NeedToPassWizard { get; init; }
}

/// <summary>The listener's top artists for the last month together with their listening time.</summary>
public sealed class PersonalTopArtists
{
    /// <summary>The top artists, in ranking order, when present.</summary>
    public IReadOnlyList<PersonalTopArtist>? Artists { get; init; }
}

/// <summary>One entry of the monthly personal top artists.</summary>
public sealed class PersonalTopArtist
{
    /// <summary>The artist, when present.</summary>
    public Artist? Artist { get; init; }

    /// <summary>The listening time of the artist in seconds, when present.</summary>
    public long? ListenTimeSeconds { get; init; }

    /// <summary>The chart position of the artist, when present.</summary>
    public ChartPosition? Top { get; init; }
}
