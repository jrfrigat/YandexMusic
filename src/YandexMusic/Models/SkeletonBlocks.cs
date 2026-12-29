using YandexMusic.Models.Albums;
using YandexMusic.Models.Artists;
using YandexMusic.Models.Concerts;
using YandexMusic.Models.Landing;
using YandexMusic.Models.Playlists;
using YandexMusic.Models.Radio;
using YandexMusic.Models.Tracks;

namespace YandexMusic.Models;

/// <summary>A skeleton block pointing at an external artist link.</summary>
public sealed class SkeletonArtistLink
{
    /// <summary>The link, when present.</summary>
    public ArtistLink? Link { get; init; }
}

/// <summary>A skeleton block pairing an artist playlist with the artist list.</summary>
public sealed class SkeletonArtistPick
{
    /// <summary>The playlist, when present.</summary>
    public Playlist? Playlist { get; init; }

    /// <summary>The artists shown with the playlist, when present.</summary>
    public IReadOnlyList<Artist>? Artists { get; init; }
}

/// <summary>A skeleton block announcing an artist release.</summary>
public sealed class SkeletonArtistRelease
{
    /// <summary>The release information, when present.</summary>
    public SkeletonRelease? Release { get; init; }

    /// <summary>Whether the listener pre-saved the release, when reported.</summary>
    public bool? Presaved { get; init; }
}

/// <summary>A banner skeleton block with a text and an action button.</summary>
public sealed class SkeletonBanner
{
    /// <summary>The banner identifier, when present.</summary>
    public string? Id { get; init; }

    /// <summary>The banner text, when present.</summary>
    public string? Text { get; init; }

    /// <summary>The button label, when present.</summary>
    public string? ButtonText { get; init; }

    /// <summary>The action triggered by the banner, when present.</summary>
    public SkeletonViewAllAction? Action { get; init; }
}

/// <summary>A skeleton block showing the listener's liked and created collections.</summary>
public sealed class SkeletonCollection
{
    /// <summary>The liked albums, when present.</summary>
    public IReadOnlyList<LandingItem>? LikedAlbums { get; init; }

    /// <summary>The liked artists, when present.</summary>
    public IReadOnlyList<LandingItem>? LikedArtists { get; init; }

    /// <summary>The liked playlists, when present.</summary>
    public IReadOnlyList<LandingItem>? LikedPlaylists { get; init; }

    /// <summary>The playlists created by the listener, when present.</summary>
    public IReadOnlyList<LandingItem>? CreatedPlaylists { get; init; }
}

/// <summary>A card summarising a collection (favorites or history).</summary>
public sealed class SkeletonCollectionCard
{
    /// <summary>The card title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The number of items in the collection, when present.</summary>
    public int? Count { get; init; }

    /// <summary>The playlist UUID of the collection, when present.</summary>
    public string? PlaylistUuid { get; init; }

    /// <summary>The main cover, when present.</summary>
    public Cover? Cover { get; init; }

    /// <summary>The covers of a few tracks of the collection, when present.</summary>
    public IReadOnlyList<Cover>? TrackCovers { get; init; }

    /// <summary>The subtitle elements shown on the card, when present.</summary>
    public IReadOnlyList<string>? SubtitleElements { get; init; }
}

/// <summary>The map link of a concert venue.</summary>
public sealed class SkeletonConcertMap
{
    /// <summary>The map image URL, when present.</summary>
    public string? ImageUrl { get; init; }

    /// <summary>The map link, when present.</summary>
    public string? Url { get; init; }
}

/// <summary>A metro station serving a concert venue.</summary>
public sealed class SkeletonMetroStation
{
    /// <summary>The station title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The metro line color, when present.</summary>
    public string? LineColor { get; init; }
}

/// <summary>The venue block of a concert page.</summary>
public sealed class SkeletonConcertPlace
{
    /// <summary>The venue name, when present.</summary>
    public string? Place { get; init; }

    /// <summary>The city of the venue, when present.</summary>
    public string? City { get; init; }

    /// <summary>The venue address, when present.</summary>
    public string? Address { get; init; }

    /// <summary>The metro stations near the venue, when present.</summary>
    public IReadOnlyList<SkeletonMetroStation>? MetroStations { get; init; }

    /// <summary>The map of the venue, when present.</summary>
    public SkeletonConcertMap? Map { get; init; }
}

/// <summary>A skeleton block with a list of concerts.</summary>
public sealed class SkeletonConcerts
{
    /// <summary>The concerts, when present.</summary>
    public IReadOnlyList<ConcertFeedItemData>? Concerts { get; init; }
}

/// <summary>A tab inside a content-tabs skeleton block.</summary>
public sealed class SkeletonContentTab
{
    /// <summary>The tab identifier, when present.</summary>
    public string? Id { get; init; }

    /// <summary>The tab type, when present.</summary>
    public string? Type { get; init; }

    /// <summary>The tab title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The tab subtitle, when present.</summary>
    public string? Subtitle { get; init; }

    /// <summary>The cover image URLs of the tab, when present.</summary>
    public IReadOnlyList<string>? Covers { get; init; }

    /// <summary>The items of the tab, when present.</summary>
    public IReadOnlyList<LandingItem>? Items { get; init; }
}

/// <summary>A skeleton block with several content tabs.</summary>
public sealed class SkeletonContentTabs
{
    /// <summary>The tabs of the block, when present.</summary>
    public IReadOnlyList<SkeletonContentTab>? Tabs { get; init; }
}

/// <summary>A tab of the "in style" skeleton block.</summary>
public sealed class SkeletonInStyleTab
{
    /// <summary>The tab identifier, when present.</summary>
    public int? Id { get; init; }

    /// <summary>The tab title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The tab cover, when present.</summary>
    public Cover? Cover { get; init; }

    /// <summary>The releases shown in the tab, when present.</summary>
    public IReadOnlyList<SkeletonRelease>? Items { get; init; }
}

/// <summary>The "in style" skeleton block with tabbed releases.</summary>
public sealed class SkeletonInStyle
{
    /// <summary>The tabs of the block, when present.</summary>
    public IReadOnlyList<SkeletonInStyleTab>? InStyleTabs { get; init; }
}

/// <summary>A skeleton block with cards for the listener's favorites and listening history.</summary>
public sealed class SkeletonLikesAndHistory
{
    /// <summary>The favorites card, when present.</summary>
    public SkeletonCollectionCard? Favorites { get; init; }

    /// <summary>The history card, when present.</summary>
    public SkeletonCollectionCard? History { get; init; }
}

/// <summary>A skeleton block listing new releases.</summary>
public sealed class SkeletonNewReleases
{
    /// <summary>The releases, when present.</summary>
    public IReadOnlyList<SkeletonRelease>? NewReleases { get; init; }
}

/// <summary>A skeleton block describing an open playlist.</summary>
public sealed class SkeletonOpenPlaylist
{
    /// <summary>The playlist, when present.</summary>
    public Playlist? Playlist { get; init; }

    /// <summary>The tracks of the playlist, when present.</summary>
    public IReadOnlyList<Track>? Tracks { get; init; }

    /// <summary>The playlist cover, when present.</summary>
    public Cover? Cover { get; init; }

    /// <summary>The playlist summary, when present.</summary>
    public SkeletonPlaylistSummary? Summary { get; init; }
}

/// <summary>The track count summary of an open playlist block.</summary>
public sealed class SkeletonPlaylistSummary
{
    /// <summary>The number of tracks, when present.</summary>
    public int? Count { get; init; }
}

/// <summary>A single promotion card inside a promotions skeleton block.</summary>
public sealed class SkeletonPromotion
{
    /// <summary>The feature identifier, when present.</summary>
    public string? FeatureId { get; init; }

    /// <summary>The heading of the promotion, when present.</summary>
    public string? Heading { get; init; }

    /// <summary>The title of the promotion, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The subtitle of the promotion, when present.</summary>
    public string? Subtitle { get; init; }

    /// <summary>The image URL of the promotion, when present.</summary>
    public string? ImageUrl { get; init; }

    /// <summary>The advertising disclaimer text, when present.</summary>
    public string? AdvDisclaimer { get; init; }

    /// <summary>The action triggered by the promotion, when present.</summary>
    public SkeletonViewAllAction? Action { get; init; }
}

/// <summary>A skeleton block with several promotion cards.</summary>
public sealed class SkeletonPromotions
{
    /// <summary>The promotions, when present.</summary>
    public IReadOnlyList<SkeletonPromotion>? Promotions { get; init; }
}

/// <summary>A release entry inside a skeleton block.</summary>
public sealed class SkeletonRelease
{
    /// <summary>The album of the release, when present.</summary>
    public Album? Album { get; init; }

    /// <summary>The artists of the release, when present.</summary>
    public IReadOnlyList<Artist>? Artists { get; init; }

    /// <summary>The cover of the release, when present.</summary>
    public Cover? Cover { get; init; }

    /// <summary>The release date, when present.</summary>
    public string? ReleaseDate { get; init; }

    /// <summary>The trailer availability of the release, when present.</summary>
    public AlbumTrailerStatus? Trailer { get; init; }
}

/// <summary>The theme-specific styling of a <see cref="SkeletonSpecial"/> block.</summary>
public sealed class SkeletonSpecialTheme
{
    /// <summary>The background image URL, when present.</summary>
    public string? BgImageUrl { get; init; }

    /// <summary>The image URL, when present.</summary>
    public string? ImageUrl { get; init; }

    /// <summary>The text color, when present.</summary>
    public string? TextColor { get; init; }

    /// <summary>The button background color, when present.</summary>
    public string? ButtonColor { get; init; }

    /// <summary>The button text color, when present.</summary>
    public string? ButtonTextColor { get; init; }
}

/// <summary>A special themed skeleton block with a call-to-action.</summary>
public sealed class SkeletonSpecial
{
    /// <summary>The block identifier, when present.</summary>
    public string? Id { get; init; }

    /// <summary>The block title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The block subtitle, when present.</summary>
    public string? Subtitle { get; init; }

    /// <summary>The button label, when present.</summary>
    public string? ButtonTitle { get; init; }

    /// <summary>The image URL, when present.</summary>
    public string? ImageUrl { get; init; }

    /// <summary>The content alignment, when present.</summary>
    public string? Align { get; init; }

    /// <summary>The advertising disclaimer text, when present.</summary>
    public string? AdvDisclaimer { get; init; }

    /// <summary>The action triggered by the block, when present.</summary>
    public SkeletonViewAllAction? Action { get; init; }

    /// <summary>The light theme styling, when present.</summary>
    public SkeletonSpecialTheme? LightTheme { get; init; }

    /// <summary>The dark theme styling, when present.</summary>
    public SkeletonSpecialTheme? DarkTheme { get; init; }
}

/// <summary>A wave entry inside a skeleton block.</summary>
public sealed class SkeletonWave
{
    /// <summary>The wave title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The wave header, when present.</summary>
    public string? Header { get; init; }

    /// <summary>The station identifier, when present.</summary>
    public string? StationId { get; init; }

    /// <summary>The wave seeds, when present.</summary>
    public IReadOnlyList<string>? Seeds { get; init; }

    /// <summary>The animation URL, when present.</summary>
    public string? AnimationUrl { get; init; }

    /// <summary>The background image URL, when present.</summary>
    public string? BackgroundImageUrl { get; init; }

    /// <summary>The compact image URL, when present.</summary>
    public string? CompactImageUrl { get; init; }

    /// <summary>The wave colors, when present.</summary>
    public WaveColors? Colors { get; init; }

    /// <summary>The wave agent, when present.</summary>
    public WaveAgent? Agent { get; init; }

    /// <summary>The wave, when present.</summary>
    public Wave? Wave { get; init; }
}

/// <summary>A skeleton block with several waves.</summary>
public sealed class SkeletonWaves
{
    /// <summary>The waves, when present.</summary>
    public IReadOnlyList<SkeletonWave>? Items { get; init; }
}

/// <summary>A tab of the waves-tabs skeleton block.</summary>
public sealed class SkeletonWavesTab
{
    /// <summary>The tab identifier, when present.</summary>
    public string? Id { get; init; }

    /// <summary>The tab title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The waves of the tab, when present.</summary>
    public IReadOnlyList<SkeletonWave>? Items { get; init; }
}

/// <summary>A skeleton block with tabbed wave lists.</summary>
public sealed class SkeletonWavesTabs
{
    /// <summary>The tabs of the block, when present.</summary>
    public IReadOnlyList<SkeletonWavesTab>? Waves { get; init; }
}
