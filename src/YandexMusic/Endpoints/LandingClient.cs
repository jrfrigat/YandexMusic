using System.Globalization;
using System.Text.Json;
using YandexMusic.Http;
using YandexMusic.Models;
using YandexMusic.Models.Landing;

namespace YandexMusic.Endpoints;

/// <summary>The default <see cref="ILandingClient"/> implementation.</summary>
internal sealed class LandingClient : ILandingClient
{
    private readonly IYandexMusicConnection _connection;

    /// <summary>Initializes a new landing endpoint over the shared connection.</summary>
    /// <param name="connection">The request engine.</param>
    public LandingClient(IYandexMusicConnection connection)
    {
        _connection = connection;
    }

    /// <inheritdoc />
    public Task<Feed?> GetFeedAsync(CancellationToken cancellationToken = default)
    {
        return _connection.GetAsync<Feed>("/feed", cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> GetFeedWizardPassedAsync(CancellationToken cancellationToken = default)
    {
        var status = await _connection
            .GetAsync<WizardStatus>("/feed/wizard/is-passed", cancellationToken)
            .ConfigureAwait(false);
        return status?.IsWizardPassed ?? false;
    }

    /// <inheritdoc />
    public Task<Landing?> GetAsync(IReadOnlyList<string> blocks, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(blocks);

        var blocksValue = string.Join(',', blocks);
        var url = $"/landing3?blocks={Uri.EscapeDataString(blocksValue)}";
        return _connection.GetAsync<Landing>(url, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ChartInfo?> GetChartAsync(string? chartOption = null, CancellationToken cancellationToken = default)
    {
        var url = string.IsNullOrWhiteSpace(chartOption)
            ? "/landing3/chart"
            : $"/landing3/chart/{Uri.EscapeDataString(chartOption)}";
        return _connection.GetAsync<ChartInfo>(url, cancellationToken);
    }

    /// <inheritdoc />
    public Task<LandingList?> GetNewReleasesAsync(CancellationToken cancellationToken = default)
    {
        return _connection.GetAsync<LandingList>("/landing3/new-releases", cancellationToken);
    }

    /// <inheritdoc />
    public Task<LandingList?> GetNewPlaylistsAsync(CancellationToken cancellationToken = default)
    {
        return _connection.GetAsync<LandingList>("/landing3/new-playlists", cancellationToken);
    }

    /// <inheritdoc />
    public Task<LandingList?> GetPodcastsAsync(CancellationToken cancellationToken = default)
    {
        return _connection.GetAsync<LandingList>("/landing3/podcasts", cancellationToken);
    }

    /// <inheritdoc />
    public Task<TagResult?> GetTagAsync(string tagId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tagId);
        return _connection.GetAsync<TagResult>($"/tags/{Uri.EscapeDataString(tagId)}/playlist-ids", cancellationToken);
    }

    /// <inheritdoc />
    public Task<LandingItems?> GetBlockEntitiesAsync(string blockId, int page = 0, int pageSize = 20, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(blockId);
        var url =
            $"/landing/block/{Uri.EscapeDataString(blockId)}/entities" +
            $"?page={page.ToString(CultureInfo.InvariantCulture)}" +
            $"&pageSize={pageSize.ToString(CultureInfo.InvariantCulture)}";
        return _connection.GetAsync<LandingItems>(url, cancellationToken);
    }

    /// <inheritdoc />
    public Task<Skeleton?> GetSkeletonAsync(string skeletonId = "main", bool? showWizard = null, string? locations = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(skeletonId);

        var query = new List<string>(2);
        if (showWizard is { } wizard)
        {
            query.Add($"showWizard={(wizard ? "true" : "false")}");
        }

        if (locations is not null)
        {
            query.Add($"locations={Uri.EscapeDataString(locations)}");
        }

        var url = $"/landing/skeleton/{Uri.EscapeDataString(skeletonId)}";
        if (query.Count > 0)
        {
            url += "?" + string.Join('&', query);
        }

        return _connection.GetAsync<Skeleton>(url, cancellationToken);
    }

    /// <inheritdoc />
    public Task<SkeletonBlockContent?> GetSkeletonBlockAsync(SkeletonSource source, int? count = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        return GetSkeletonBlockCoreAsync(source.Uri, nameof(source), count, cancellationToken);
    }

    /// <inheritdoc />
    public Task<SkeletonBlockContent?> GetSkeletonBlockAsync(string uri, int? count = null, CancellationToken cancellationToken = default)
        => GetSkeletonBlockCoreAsync(uri, nameof(uri), count, cancellationToken);

    /// <inheritdoc />
    public async Task<SpecialHeader?> GetSpecialHeaderAsync(CancellationToken cancellationToken = default)
    {
        var header = await _connection
            .GetAsync<SpecialHeader>("/landing/special-header", cancellationToken)
            .ConfigureAwait(false);

        // An absent header comes back as an empty object; expose it as null like the API contract says.
        return header is null
            || (header.Title is null && header.LightTheme is null && header.DarkTheme is null && header.Button is null && header.Doodle is null)
            ? null
            : header;
    }

    /// <inheritdoc />
    public Task<InfiniteFeed?> GetInfiniteFeedAsync(int batchNumber = 0, string? landingType = null, string supportedBlocks = "generic", CancellationToken cancellationToken = default)
    {
        var url =
            $"/infinite-feed?batchNumber={batchNumber.ToString(CultureInfo.InvariantCulture)}" +
            $"&supportedBlocks={Uri.EscapeDataString(supportedBlocks)}";
        if (landingType is not null)
        {
            url += $"&landingType={Uri.EscapeDataString(landingType)}";
        }

        return _connection.GetAsync<InfiniteFeed>(url, cancellationToken);
    }

    /// <inheritdoc />
    public Task<TopByGenre?> GetTopByGenreAsync(
        string category,
        string genre,
        string period = "week",
        int page = 0,
        int pageSize = 20,
        int? popularTracksPerArtist = null,
        string? chartRegion = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(category);
        ArgumentException.ThrowIfNullOrWhiteSpace(genre);
        ArgumentException.ThrowIfNullOrWhiteSpace(period);

        var url =
            $"/top/{Uri.EscapeDataString(category)}" +
            $"?genre={Uri.EscapeDataString(genre)}" +
            $"&period={Uri.EscapeDataString(period)}" +
            $"&page={page.ToString(CultureInfo.InvariantCulture)}" +
            $"&pageSize={pageSize.ToString(CultureInfo.InvariantCulture)}";
        if (popularTracksPerArtist is { } tracksPerArtist)
        {
            url += $"&popularTracksPerArtist={tracksPerArtist.ToString(CultureInfo.InvariantCulture)}";
        }

        if (chartRegion is not null)
        {
            url += $"&chartRegion={Uri.EscapeDataString(chartRegion)}";
        }

        return _connection.GetAsync<TopByGenre>(url, cancellationToken);
    }

    /// <inheritdoc />
    public Task<FeedPromotion?> GetFeedPromotionAsync(string promoId, bool? checkContent = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(promoId);

        var url = $"/feed/promotions/{Uri.EscapeDataString(promoId)}";
        if (checkContent is { } check)
        {
            url += $"?checkContent={(check ? "true" : "false")}";
        }

        return _connection.GetAsync<FeedPromotion>(url, cancellationToken);
    }

    /// <inheritdoc />
    public Task<FeedWizardGenres?> GetFeedWizardGenresAsync(CancellationToken cancellationToken = default)
        => _connection.GetAsync<FeedWizardGenres>("/feed/wizard2-new/get-genres", cancellationToken);

    /// <inheritdoc />
    public async Task<FeedWizardArtists?> GetFeedWizardArtistsAsync(
        string genre,
        int countOfNewArtists,
        IEnumerable<string>? showedArtists = null,
        IEnumerable<string>? likedArtists = null,
        IEnumerable<string>? unlikedArtists = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(genre);

        using var content = JsonBody.FromObject(writer =>
        {
            writer.WriteString("genre", genre);
            writer.WriteNumber("countOfNewArtists", countOfNewArtists);
            WriteStringArray(writer, "showedArtists", showedArtists);
            WriteStringArray(writer, "likedArtists", likedArtists);
            WriteStringArray(writer, "unlikedArtists", unlikedArtists);
        });

        return await _connection
            .PostAsync<FeedWizardArtists>("/feed/wizard2-new/get-artists-by-genre", content, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<bool> FinishFeedWizardAsync(
        string genre,
        IEnumerable<string> likedArtists,
        IEnumerable<string>? unlikedArtists = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(genre);
        ArgumentNullException.ThrowIfNull(likedArtists);

        using var content = JsonBody.FromObject(writer =>
        {
            writer.WriteString("genre", genre);
            WriteStringArray(writer, "likedArtists", likedArtists);
            WriteStringArray(writer, "unlikedArtists", unlikedArtists);
        });

        _ = await _connection
            .PostAsync<JsonElement>("/feed/wizard2-new/finish", content, cancellationToken)
            .ConfigureAwait(false);
        return true;
    }

    /// <inheritdoc />
    public Task<PersonalTopArtists?> GetPersonalTopArtistsAsync(CancellationToken cancellationToken = default)
        => _connection.GetAsync<PersonalTopArtists>("/personal/top/artists/month", cancellationToken);

    /// <inheritdoc />
    public Task<LandingItems?> GetTagBlockEntitiesAsync(string metatagId, string blockType, int page = 0, int pageSize = 20, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(metatagId);
        ArgumentException.ThrowIfNullOrWhiteSpace(blockType);

        var url =
            $"/landing-blocks/entities/tag/{Uri.EscapeDataString(metatagId)}/block/{Uri.EscapeDataString(blockType)}" +
            $"?page={page.ToString(CultureInfo.InvariantCulture)}" +
            $"&page-size={pageSize.ToString(CultureInfo.InvariantCulture)}";
        return _connection.GetAsync<LandingItems>(url, cancellationToken);
    }

    /// <inheritdoc />
    public Task<PromotionPreview?> GetPromoPreviewAsync(string promoId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(promoId);
        return _connection.GetAsync<PromotionPreview>(
            $"/landing/promo/preview?promoId={Uri.EscapeDataString(promoId)}",
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<FeedWizardEntryBlock?> GetFeedWizardEntryBlockAsync(IEnumerable<string> artistIds, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(artistIds);

        var ids = string.Join(',', artistIds.Select(Uri.EscapeDataString));
        return _connection.GetAsync<FeedWizardEntryBlock>(
            $"/feed/wizard/entry-block?artist-ids={ids}",
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> MarkFeedPlaylistSeenAsync(string playlistId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(playlistId);

        _ = await _connection
            .GetAsync<JsonElement>($"/feed/playlists/seen?playlistId={Uri.EscapeDataString(playlistId)}", cancellationToken)
            .ConfigureAwait(false);
        return true;
    }

    private async Task<SkeletonBlockContent?> GetSkeletonBlockCoreAsync(string? uri, string paramName, int? count, CancellationToken cancellationToken)
    {
        if (uri is null || !uri.StartsWith('/') || uri.StartsWith("//", StringComparison.Ordinal))
        {
            throw new ArgumentException("The skeleton source must be a path relative to the API base URL.", paramName);
        }

        var url = uri;
        if (count is { } value)
        {
            var separator = uri.Contains('?') ? "&" : "?";
            url += $"{separator}count={value.ToString(CultureInfo.InvariantCulture)}";
        }

        var data = await _connection
            .GetAsync<JsonElement>(url, cancellationToken)
            .ConfigureAwait(false);

        if (data.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
        {
            return null;
        }

        return SkeletonBlockContent.Parse(data);
    }

    private static void WriteStringArray(Utf8JsonWriter writer, string name, IEnumerable<string>? values)
    {
        writer.WriteStartArray(name);
        if (values is not null)
        {
            foreach (var value in values)
            {
                writer.WriteStringValue(value);
            }
        }

        writer.WriteEndArray();
    }
}
