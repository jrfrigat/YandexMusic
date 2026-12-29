using YandexMusic.Exceptions;
using YandexMusic.Models.Playlists;
using YandexMusic.Models.Radio;
using YandexMusic.Models.Tracks;

namespace YandexMusic.Ynison;

/// <summary>
/// Builds Ynison queues from catalogue sources (album, playlist, artist, similar tracks and wave)
/// through the REST client, and continues a wave when its recommendations run out.
/// </summary>
public sealed class QueueBuilder : IYnisonQueueProvider
{
    private const int TracksBatchSize = 250;
    private const int ArtistPageSize = 1000;

    private readonly IYandexMusicClient _client;
    private readonly WaveQueueSource _wave;

    /// <summary>Creates a builder over the REST client.</summary>
    /// <param name="client">The Yandex Music client used to fetch tracks.</param>
    public QueueBuilder(IYandexMusicClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        _client = client;
        _wave = new WaveQueueSource(client);
    }

    /// <inheritdoc />
    public async Task<Queue> BuildAsync(Source source, StartOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(options);

        if (source.Type == SourceType.Wave)
        {
            return await BuildWaveAsync(source, options, cancellationToken).ConfigureAwait(false);
        }

        var items = source.Type switch
        {
            SourceType.Album => await LoadAlbumAsync(source, cancellationToken).ConfigureAwait(false),
            SourceType.Playlist => await LoadPlaylistAsync(source, cancellationToken).ConfigureAwait(false),
            SourceType.Artist => await LoadArtistAsync(source, cancellationToken).ConfigureAwait(false),
            SourceType.SimilarTracks => await LoadSimilarAsync(source, cancellationToken).ConfigureAwait(false),
            _ => throw new YandexMusicYnisonUnsupportedException($"A queue cannot be built from source {source.Type}."),
        };

        return BuildQueue(source, options, items);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<QueueItem>> ExtendAsync(Queue queue, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(queue);
        return _wave.ExtendAsync(queue, cancellationToken);
    }

    internal static QueueItem? MakeItem(Track? track, Source? source = null)
        => track is null || !track.Available ? null : QueueItem.FromTrack(track, source);

    internal static string TrackIdOf(QueueItem item)
        => string.IsNullOrEmpty(item.AlbumId) ? item.Id : $"{item.Id}:{item.AlbumId}";

    internal static bool IsCatalogueTrack(QueueItem item) => item.Id.Length > 0 && item.Id.All(char.IsAsciiDigit);

    private static Queue BuildQueue(Source source, StartOptions options, IReadOnlyList<QueueItem?> sourceItems)
    {
        var playable = sourceItems.Where(item => item is not null).Select(item => item!).ToList();
        if (playable.Count == 0)
        {
            throw new YandexMusicYnisonException($"Source {source.Type} {source.Id} has no available tracks.");
        }

        var index = SelectStartIndex(options, sourceItems, playable.Count);
        var withAnalytics = playable.Select(item => item with { Analytics = source.Analytics }).ToList();
        var queue = Queue.FromItems(withAnalytics, source, index, options.RepeatMode);
        var isStartReplaced = options.Index is { } requested && (requested < 0 || requested >= sourceItems.Count || sourceItems[requested] is null);
        return queue with { Analytics = source.Analytics, IsStartReplaced = isStartReplaced };
    }

    private static int SelectStartIndex(StartOptions options, IReadOnlyList<QueueItem?> items, int playableCount)
    {
        if (options.Index is not { } requested)
        {
            return options.Shuffle ? Random.Shared.Next(playableCount) : 0;
        }

        if (requested < 0 || requested >= items.Count)
        {
            throw new YandexMusicYnisonException($"Index {requested} is outside a source of {items.Count} tracks.");
        }

        var skipped = 0;
        for (var i = 0; i < requested; i++)
        {
            if (items[i] is not null)
            {
                skipped++;
            }
        }

        return Math.Min(skipped, playableCount - 1);
    }

    private async Task<IReadOnlyList<QueueItem?>> LoadAlbumAsync(Source source, CancellationToken cancellationToken)
    {
        var album = await _client.Albums.GetWithTracksAsync(source.Id, cancellationToken).ConfigureAwait(false)
            ?? throw new YandexMusicYnisonException($"Album {source.Id} was not found.");

        var result = new List<QueueItem?>();
        foreach (var volume in album.Volumes ?? [])
        {
            foreach (var track in volume)
            {
                result.Add(MakeItem(track));
            }
        }

        return result;
    }

    private async Task<IReadOnlyList<QueueItem?>> LoadPlaylistAsync(Source source, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(source.FilterId))
        {
            throw new YandexMusicYnisonUnsupportedException("Playlist filters are not supported.");
        }

        Playlist? playlist;
        var separator = source.Id.IndexOf(':');
        if (separator >= 0)
        {
            var owner = source.Id[..separator];
            var kind = source.Id[(separator + 1)..];
            playlist = await _client.Playlists.GetAsync(owner, kind, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            playlist = await _client.Playlists.GetByUuidAsync(source.Id, cancellationToken).ConfigureAwait(false);
        }

        if (playlist is null)
        {
            throw new YandexMusicYnisonException($"Playlist {source.Id} was not found.");
        }

        var missingIds = playlist.Tracks
            .Where(shortTrack => shortTrack.Track is null)
            .Select(shortTrack => PlainId(shortTrack.Id))
            .Where(id => !string.IsNullOrEmpty(id))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        var loaded = await FetchTracksAsync(missingIds, cancellationToken).ConfigureAwait(false);
        var known = IndexTracks(loaded);

        var result = new List<QueueItem?>(playlist.Tracks.Count);
        foreach (var shortTrack in playlist.Tracks)
        {
            var track = shortTrack.Track ?? known.GetValueOrDefault(PlainId(shortTrack.Id));
            var item = MakeItem(track);
            if (item is not null && !string.IsNullOrEmpty(shortTrack.AlbumId))
            {
                item = item with { AlbumId = shortTrack.AlbumId };
            }

            result.Add(item);
        }

        return result;
    }

    private async Task<IReadOnlyList<QueueItem?>> LoadArtistAsync(Source source, CancellationToken cancellationToken)
    {
        var trackIds = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var page = 0;
        while (true)
        {
            var pageIds = await _client.Artists.GetTrackIdsAsync(source.Id, page, ArtistPageSize, cancellationToken).ConfigureAwait(false);
            if (pageIds.Count == 0)
            {
                break;
            }

            var added = 0;
            foreach (var id in pageIds)
            {
                if (seen.Add(id))
                {
                    trackIds.Add(id);
                    added++;
                }
            }

            if (added == 0 || pageIds.Count < ArtistPageSize)
            {
                break;
            }

            page++;
        }

        var loaded = await FetchTracksAsync(trackIds, cancellationToken).ConfigureAwait(false);
        var known = IndexTracks(loaded);
        return trackIds.Select(id => MakeItem(known.GetValueOrDefault(PlainId(id)))).ToList();
    }

    private async Task<IReadOnlyList<QueueItem?>> LoadSimilarAsync(Source source, CancellationToken cancellationToken)
    {
        var similar = await _client.Tracks.GetSimilarAsync(source.Id, cancellationToken).ConfigureAwait(false)
            ?? throw new YandexMusicYnisonException($"Similar tracks for {source.Id} were not found.");
        return similar.Tracks.Select(track => MakeItem(track)).ToList();
    }

    private async Task<List<Track>> FetchTracksAsync(List<string> trackIds, CancellationToken cancellationToken)
    {
        var tracks = new List<Track>();
        for (var start = 0; start < trackIds.Count; start += TracksBatchSize)
        {
            var batch = trackIds.Skip(start).Take(TracksBatchSize).ToList();
            var loaded = await _client.Tracks.GetManyAsync(batch, cancellationToken).ConfigureAwait(false);
            if (loaded.Count == 0 && batch.Count >= TracksBatchSize)
            {
                throw new YandexMusicYnisonException($"The server returned none of the {batch.Count} requested tracks.");
            }

            tracks.AddRange(loaded);
        }

        return tracks;
    }

    private static Dictionary<string, Track> IndexTracks(IEnumerable<Track> tracks)
    {
        var index = new Dictionary<string, Track>(StringComparer.Ordinal);
        foreach (var track in tracks)
        {
            if (!string.IsNullOrEmpty(track.RealId))
            {
                index[PlainId(track.RealId)] = track;
            }

            index[PlainId(track.Id)] = track;
        }

        return index;
    }

    private static string PlainId(string? id)
        => string.IsNullOrEmpty(id) ? string.Empty : id.Split(':', 2)[0];

    private async Task<Queue> BuildWaveAsync(Source source, StartOptions options, CancellationToken cancellationToken)
    {
        if (source.Seeds.Count == 0)
        {
            throw new YandexMusicYnisonException("Starting a wave requires at least one seed.");
        }

        var hasKnown = options.Items.Count > 0 || options.FromRecommendation;
        if (!hasKnown && options.Index is { } requestedIndex && requestedIndex != 0)
        {
            throw new YandexMusicYnisonException(
                $"Index {requestedIndex} does not fit: the wave has no starting tracks (StartOptions.Items).");
        }

        var history = GetHistory(options.Items.Concat(options.Recommended));
        var session = await _client.RadioSessions
            .CreateAsync(
                source.Seeds,
                new RotorSessionOptions { Queue = history, IncludeTracksInResponse = true },
                cancellationToken)
            .ConfigureAwait(false);
        if (session is null || string.IsNullOrEmpty(session.RadioSessionId))
        {
            throw new YandexMusicYnisonException("The server did not create a wave session.");
        }

        var radioSessionId = session.RadioSessionId!;

        var known = options.Items.Concat(options.Recommended);
        var received = MakeWaveItems(session.Sequence, session.BatchId, source, known);
        var items = options.Items.ToList();
        var recommended = options.Recommended.Concat(received).ToList();
        var isFromKnown = options.Index is null && options.Recommended.Count > 0;
        var isRecommendationFirst = options.FromRecommendation || items.Count == 0 || isFromKnown;

        if (options.FromRecommendation && recommended.Count == 0)
        {
            throw new YandexMusicYnisonException("The wave has no recommendations to start from.");
        }

        if (isRecommendationFirst && recommended.Count > 0)
        {
            items.Add(recommended[0]);
            recommended.RemoveAt(0);
        }

        if (items.Count == 0)
        {
            throw new YandexMusicYnisonException("The wave has no available tracks.");
        }

        var hasIndex = options.Items.Count > 0 && !options.FromRecommendation;
        var currentIndex = hasIndex && options.Index is { } index ? index : items.Count - 1;
        if (currentIndex < 0 || currentIndex >= items.Count)
        {
            throw new YandexMusicYnisonException($"Index {currentIndex} is outside a queue of {items.Count} tracks.");
        }

        var wave = new WaveSession(radioSessionId)
        {
            Seeds = source.Seeds,
            Recommended = recommended.Select(item => item.WithSource(source)).ToList(),
        };
        var queue = Queue.FromItems(items, source, currentIndex, options.RepeatMode, wave);
        var liveIndex = hasIndex && options.LiveIndex is { } live ? live : currentIndex;
        liveIndex = Math.Min(Math.Max(liveIndex, currentIndex), items.Count - 1);
        return queue with { LiveIndex = liveIndex, Analytics = source.Analytics };
    }

    internal static List<string> GetHistory(IEnumerable<QueueItem> items)
    {
        var ids = items.Where(IsCatalogueTrack).Select(TrackIdOf).ToList();
        return ids.Count > 100 ? ids.Skip(ids.Count - 100).ToList() : ids;
    }

    internal static List<QueueItem> MakeWaveItems(
        IReadOnlyList<YandexMusic.Models.Radio.Sequence>? sequence,
        string? batchId,
        Source source,
        IEnumerable<QueueItem> known)
    {
        var seen = new HashSet<string>(known.Select(item => item.Id), StringComparer.Ordinal);
        var items = new List<QueueItem>();
        foreach (var link in sequence ?? [])
        {
            var item = MakeItem(link.Track);
            if (item is null || !seen.Add(item.Id))
            {
                continue;
            }

            items.Add(item with
            {
                BatchId = batchId,
                Source = source,
                Analytics = source.Analytics,
            });
        }

        return items;
    }
}

/// <summary>
/// Continues a wave queue from its rotor session when the server-side recommendations run out.
/// New tracks are requested from the same session; a new session would produce a different sequence.
/// </summary>
public sealed class WaveQueueSource
{
    private const int MaxRequests = 3;
    private const int HistorySize = 100;

    private readonly IYandexMusicClient _client;

    /// <summary>Creates the source over the REST client.</summary>
    /// <param name="client">The Yandex Music client used to query the rotor session.</param>
    public WaveQueueSource(IYandexMusicClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        _client = client;
    }

    /// <summary>Gets the next recommendations of a wave queue.</summary>
    /// <param name="queue">The queue with a wave session.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>New recommendations, or an empty list when the wave has ended or has none.</returns>
    public async Task<IReadOnlyList<QueueItem>> ExtendAsync(Queue queue, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(queue);
        var wave = queue.Wave;
        if (wave is null || string.IsNullOrEmpty(wave.SessionId) || wave.Recommended.Count > 0)
        {
            return [];
        }

        var sessionId = wave.SessionId!;

        var history = QueueBuilder.GetHistory(queue.Items);
        IReadOnlyList<QueueItem> chosen = [];

        for (var attempt = 0; attempt < MaxRequests; attempt++)
        {
            RotorSessionTracks? response = await _client.RadioSessions
                .GetTracksAsync(sessionId, history, null, cancellationToken)
                .ConfigureAwait(false);

            if (response is null)
            {
                break;
            }

            if (response.UnknownSession == true)
            {
                throw new YandexMusicYnisonException("The server does not know the wave session.");
            }

            var source = queue.Source ?? new Source { Type = SourceType.Wave, Seeds = wave.Seeds };
            var currentWave = wave with { Recommended = chosen.ToList() };
            var received = QueueBuilder.MakeWaveItems(
                response.Sequence,
                response.BatchId,
                source,
                queue.Items.Concat(currentWave.Recommended));
            if (received.Count == 0 && response.Terminated == true)
            {
                break;
            }

            chosen = YnisonQueueOps.ChooseRecommendations(
                queue with { Wave = currentWave },
                received,
                isFinished: true);
            if (chosen.Count > 0)
            {
                return chosen;
            }

            if (response.Terminated == true)
            {
                break;
            }

            history.AddRange(received.Select(QueueBuilder.TrackIdOf));
            if (history.Count > HistorySize)
            {
                history = history.Skip(history.Count - HistorySize).ToList();
            }
        }

        return chosen;
    }
}
