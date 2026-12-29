using System.Diagnostics;
using System.Globalization;
using YandexMusic;
using YandexMusic.Models.Tracks;

namespace YandexMusicTerminal.Playback;

/// <summary>
/// Reports listening activity to the API so recommendations and "My Wave" react to what is played:
/// listening events on the modern <c>plays</c> endpoint (start when a track starts, finish or skip
/// when it leaves), and radio feedback (radio started / track started / finished / skipped) to the
/// radio session a radio queue came from. Failures are swallowed - reporting must never break playback.
/// </summary>
public sealed class PlayReporter : IDisposable
{
    private const string IsoFormat = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";
    private readonly IYandexMusicClient _client;
    private readonly PlaybackController _controller;
    private readonly Stopwatch _played = new();
    private string? _currentPlayId;
    private PlaybackItem? _currentItem;
    private DateTimeOffset? _startedAt;
    private string? _reportedSession;

    /// <summary>Creates a reporter bound to a playback controller.</summary>
    /// <param name="client">The signed-in API client.</param>
    /// <param name="controller">The playback controller to observe.</param>
    public PlayReporter(IYandexMusicClient client, PlaybackController controller)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(controller);
        _client = client;
        _controller = controller;
        _controller.TrackStarted += OnTrackStarted;
        _controller.TrackLeft += OnTrackLeft;
        _controller.Changed += OnChanged;
    }

    private void OnTrackStarted(PlaybackItem item)
    {
        _played.Restart();

        // The play id travels with every event of one listening, so a start and its finish or skip
        // are matched even when the next track starts before the first report is sent.
        var playId = Guid.NewGuid().ToString("N");
        var startedAt = DateTimeOffset.UtcNow;
        _currentPlayId = playId;
        _currentItem = item;
        _startedAt = startedAt;
        _ = ReportStartAsync(item, playId, startedAt);
    }

    /// <summary>Keeps the listened-time clock honest: a paused or buffering track is not being played.</summary>
    private void OnChanged()
    {
        if (_controller.State == PlaybackState.Playing)
        {
            _played.Start();
        }
        else
        {
            _played.Stop();
        }
    }

    private void OnTrackLeft(PlaybackItem item, bool endedNaturally)
    {
        _played.Stop();
        var playedSeconds = _played.Elapsed.TotalSeconds;
        var durationSeconds = item.Duration.TotalSeconds;
        var endPosition = endedNaturally && durationSeconds > 0
            ? durationSeconds
            : Math.Clamp(_controller.Position.TotalSeconds, 0, durationSeconds > 0 ? durationSeconds : double.MaxValue);
        var now = DateTimeOffset.UtcNow;
        var startedAt = _startedAt ?? now;
        var playId = ReferenceEquals(_currentItem, item) ? _currentPlayId : null;
        _currentItem = null;
        _currentPlayId = null;
        _startedAt = null;
        var origin = item.Origin;
        var (context, contextItem) = BuildContext(item);

        if (playId is not null)
        {
            _ = TryAsync(() => _client.Tracks.SendPlaysAsync(new Play
            {
                From = origin?.From ?? "ymt",
                PlayId = playId,
                TrackId = item.Id,
                AlbumId = origin?.AlbumId,
                PlaylistId = context == "playlist" ? contextItem : null,
                Timestamp = ToIso(now),
                StartTimestamp = ToIso(startedAt),
                TrackLengthSeconds = durationSeconds,
                TotalPlayedSeconds = playedSeconds,
                EndPositionSeconds = endPosition,
                ChangeReason = endedNaturally ? "finish" : "skip",
                Context = context,
                ContextItem = contextItem,
                RadioSessionId = origin?.RadioSessionId,
                BatchId = origin?.BatchId,
            }));
        }

        if (origin?.RadioSessionId is not { Length: > 0 } session)
        {
            return;
        }

        _ = endedNaturally
            ? TryAsync(() => _client.RadioSessions.SendTrackFinishedAsync(
                session, item.Id, playedSeconds, origin.BatchId))
            : TryAsync(() => _client.RadioSessions.SendSkipAsync(
                session, item.Id, playedSeconds, origin.BatchId));
    }

    private async Task ReportStartAsync(PlaybackItem item, string playId, DateTimeOffset startedAt)
    {
        var origin = item.Origin;
        var (context, contextItem) = BuildContext(item);
        var timestamp = ToIso(startedAt);
        await TryAsync(() => _client.Tracks.SendPlaysAsync(new Play
        {
            From = origin?.From ?? "ymt",
            PlayId = playId,
            TrackId = item.Id,
            AlbumId = origin?.AlbumId,
            PlaylistId = context == "playlist" ? contextItem : null,
            Timestamp = timestamp,
            StartTimestamp = timestamp,
            TrackLengthSeconds = item.Duration.TotalSeconds,
            TotalPlayedSeconds = 0,
            StartPositionSeconds = 0,
            EndPositionSeconds = 0,
            Context = context,
            ContextItem = contextItem,
            RadioSessionId = origin?.RadioSessionId,
            BatchId = origin?.BatchId,
        })).ConfigureAwait(false);

        if (origin?.RadioSessionId is not { Length: > 0 } session)
        {
            return;
        }

        // "Radio started" once per session: a renewed session counts as a new start.
        if (_reportedSession != session)
        {
            _reportedSession = session;
            await TryAsync(() => _client.RadioSessions.SendRadioStartedAsync(
                session, origin.BatchId, origin.From)).ConfigureAwait(false);
        }

        await TryAsync(() => _client.RadioSessions.SendTrackStartedAsync(
            session, item.Id, origin.BatchId)).ConfigureAwait(false);
    }

    private static (string Context, string? ContextItem) BuildContext(PlaybackItem item)
    {
        var origin = item.Origin;
        if (origin is null)
        {
            return ("various", null);
        }

        if (!string.IsNullOrEmpty(origin.Context))
        {
            return (origin.Context, origin.ContextItem);
        }

        if (origin.RadioSessionId is { Length: > 0 } || origin.Station is { Length: > 0 })
        {
            return ("radio", origin.Station);
        }

        if (origin.PlaylistId is { Length: > 0 } playlist)
        {
            return ("playlist", playlist);
        }

        if (origin.AlbumId is { Length: > 0 } album)
        {
            return ("album", album);
        }

        return ("various", null);
    }

    private static string ToIso(DateTimeOffset value)
        => value.UtcDateTime.ToString(IsoFormat, CultureInfo.InvariantCulture);

    private static async Task TryAsync(Func<Task<bool>> call)
    {
        try
        {
            await call().ConfigureAwait(false);
        }
        catch (Exception)
        {
            // Reporting is best-effort; the player keeps going whatever the API says.
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _controller.TrackStarted -= OnTrackStarted;
        _controller.TrackLeft -= OnTrackLeft;
        _controller.Changed -= OnChanged;
    }
}
