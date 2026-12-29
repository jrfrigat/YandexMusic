using System.Text.Json;
using YandexMusic.Models.Artists;
using YandexMusic.Models.Catalogue;
using YandexMusic.Models.DynamicPages;
using YandexMusic.Models.Landing;
using YandexMusic.Models.Promo;
using YandexMusic.Models.Radio;
using YandexMusic.Models.Search;
using YandexMusic.Serialization;

namespace YandexMusic.Models;

/// <summary>
/// The placeholder layout (skeleton) of a landing-style page: its identifier, title and the
/// ordered blocks that describe which sections to render and in what order.
/// </summary>
public sealed class Skeleton
{
    /// <summary>The skeleton identifier, when present.</summary>
    public string? Id { get; init; }

    /// <summary>The skeleton title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The blocks that make up the page, when present.</summary>
    public IReadOnlyList<SkeletonBlock>? Blocks { get; init; }
}

/// <summary>
/// The content of a skeleton block resolved from its source URI. The API does not name the kind of
/// the payload, so the kind is inferred from its shape: <see cref="Content"/> holds the matching
/// typed model when the shape is known, or a <see cref="SkeletonUnknownBlock"/> otherwise.
/// <see cref="Raw"/> always keeps the original payload.
/// </summary>
public sealed class SkeletonBlockContent
{
    /// <summary>The raw JSON payload exactly as the server sent it.</summary>
    public JsonElement Raw { get; init; }

    /// <summary>
    /// The inferred kind identifier (for example <c>landing-items</c> or <c>skeleton-waves</c>),
    /// or <see langword="null"/> when the payload shape is not recognized.
    /// </summary>
    public string? Kind { get; init; }

    /// <summary>
    /// The typed payload: one of the known skeleton block models, a landing list or another
    /// typed response model, or a <see cref="SkeletonUnknownBlock"/> when the kind is unknown.
    /// </summary>
    public object? Content { get; init; }

    /// <summary>Returns <see cref="Content"/> when it is compatible with <typeparamref name="T"/>.</summary>
    /// <typeparam name="T">The expected model type.</typeparam>
    /// <returns>The typed content, or <see langword="null"/> when the payload has another kind.</returns>
    public T? As<T>()
        where T : class
        => Content as T;

    /// <summary>Infers the block kind from the payload shape and deserializes the matching model.</summary>
    /// <param name="data">The raw block payload.</param>
    /// <returns>The typed content wrapper.</returns>
    internal static SkeletonBlockContent Parse(JsonElement data)
    {
        if (data.ValueKind != JsonValueKind.Object)
        {
            return Unknown(data);
        }

        if (Has(data, "suggestionsRequestId"))
        {
            return Known<Q2vSuggestions>(data, "q2v-suggestions");
        }

        if (Has(data, "needToPassWizard"))
        {
            return Known<FeedWizardEntryBlock>(data, "feed-wizard-entry-block");
        }

        if (Has(data, "albumBanners"))
        {
            return Known<PromoBanners>(data, "promo-banners");
        }

        if (Has(data, "newReleases"))
        {
            return Known<SkeletonNewReleases>(data, "skeleton-new-releases");
        }

        if (Has(data, "release"))
        {
            return Known<SkeletonArtistRelease>(data, "skeleton-artist-release");
        }

        if (Has(data, "concerts"))
        {
            return Known<SkeletonConcerts>(data, "skeleton-concerts");
        }

        if (Has(data, "promotions"))
        {
            return Known<SkeletonPromotions>(data, "skeleton-promotions");
        }

        if (Has(data, "donations"))
        {
            return Known<ArtistDonations>(data, "artist-donations");
        }

        if (Has(data, "waves"))
        {
            return Known<SkeletonWavesTabs>(data, "skeleton-waves-tabs");
        }

        if (Has(data, "inStyleTabs"))
        {
            return Known<SkeletonInStyle>(data, "skeleton-in-style");
        }

        if (Has(data, "tabs"))
        {
            return Known<SkeletonContentTabs>(data, "skeleton-content-tabs");
        }

        if (Has(data, "favorites"))
        {
            return Known<SkeletonLikesAndHistory>(data, "skeleton-likes-and-history");
        }

        if (Has(data, "likedAlbums") || Has(data, "likedArtists") || Has(data, "likedPlaylists") || Has(data, "createdPlaylists"))
        {
            return Known<SkeletonCollection>(data, "skeleton-collection");
        }

        if (Has(data, "div"))
        {
            return Known<DynamicPageScreen>(data, "dynamic-page-screen");
        }

        if (Has(data, "link"))
        {
            return Known<SkeletonArtistLink>(data, "skeleton-artist-link");
        }

        if (Has(data, "bookshelf") || Has(data, "newEpisodes") || Has(data, "lastPlayed"))
        {
            return Known<ContinueListen>(data, "continue-listen");
        }

        if (Has(data, "place") && Has(data, "map"))
        {
            return Known<SkeletonConcertPlace>(data, "skeleton-concert-place");
        }

        if (Has(data, "chart") && Has(data, "menu"))
        {
            return Known<ChartInfo>(data, "chart-info");
        }

        if (Has(data, "playlist") && Has(data, "artists"))
        {
            return Known<SkeletonArtistPick>(data, "skeleton-artist-pick");
        }

        if (Has(data, "playlist") && Has(data, "tracks"))
        {
            return Known<SkeletonOpenPlaylist>(data, "skeleton-open-playlist");
        }

        if (Has(data, "buttonText"))
        {
            return Known<SkeletonBanner>(data, "skeleton-banner");
        }

        if (Has(data, "lightTheme") || Has(data, "buttonTitle"))
        {
            return Known<SkeletonSpecial>(data, "skeleton-special");
        }

        if (Has(data, "wave") && Has(data, "agent"))
        {
            return Known<CollectionWaveData>(data, "collection-wave-data");
        }

        if (Has(data, "wave") || Has(data, "collection"))
        {
            return Known<ArtistFamiliarYou>(data, "artist-familiar-you");
        }

        if (Has(data, "tracks"))
        {
            return Known<ArtistTracksPage>(data, "artist-tracks");
        }

        if (TryGetFirstArrayItem(data, "items", out var firstItem) && firstItem.ValueKind == JsonValueKind.Object)
        {
            if (Has(firstItem, "type"))
            {
                return Known<LandingItems>(data, "landing-items");
            }

            if (Has(firstItem, "stationId") || Has(firstItem, "wave"))
            {
                return Known<SkeletonWaves>(data, "skeleton-waves");
            }
        }

        if (TryGetFirstArrayItem(data, "artists", out var firstArtist) && firstArtist.ValueKind == JsonValueKind.Object)
        {
            if (Has(firstArtist, "top"))
            {
                return Known<PersonalTopArtists>(data, "personal-top-artists");
            }

            if (Has(firstArtist, "artist"))
            {
                return Unknown(data);
            }
        }

        if (TryGet(data, "items", out var items) && items.ValueKind == JsonValueKind.Array && items.GetArrayLength() == 0)
        {
            return Known<LandingItems>(data, "landing-items");
        }

        if (Has(data, "title") && Has(data, "artists"))
        {
            return Known<FeedWizardEntryBlock>(data, "feed-wizard-entry-block");
        }

        return Unknown(data);
    }

    private static SkeletonBlockContent Known<T>(JsonElement data, string kind)
        where T : class
    {
        var value = data.Deserialize(YandexMusicJson.TypeInfo<T>());
        return new SkeletonBlockContent
        {
            Raw = data.Clone(),
            Kind = kind,
            Content = value,
        };
    }

    private static SkeletonBlockContent Unknown(JsonElement data)
        => new()
        {
            Raw = data.Clone(),
            Kind = null,
            Content = new SkeletonUnknownBlock { Data = data.Clone() },
        };

    private static bool Has(JsonElement element, string name)
        => TryGet(element, name, out _);

    private static bool TryGet(JsonElement element, string name, out JsonElement value)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            if (element.TryGetProperty(name, out value))
            {
                return true;
            }

            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
            }
        }

        value = default;
        return false;
    }

    private static bool TryGetFirstArrayItem(JsonElement element, string name, out JsonElement first)
    {
        first = default;
        if (!TryGet(element, name, out var array) || array.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        foreach (var item in array.EnumerateArray())
        {
            first = item;
            return true;
        }

        return false;
    }
}

/// <summary>
/// The fallback content of a skeleton block whose shape is not recognized: the original payload
/// is preserved in <see cref="Data"/>.
/// </summary>
public sealed class SkeletonUnknownBlock
{
    /// <summary>The original JSON payload of the block.</summary>
    public JsonElement? Data { get; init; }
}
