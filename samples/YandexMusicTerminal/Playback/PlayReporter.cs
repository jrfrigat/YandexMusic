using System.Diagnostics;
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
    private readonly IYandexMusicClient _client;
    private readonly PlaybackController _controller;
    private readonly Stopwatch _played = new();
    private string? _currentPlayId;
    private PlaybackItem? _currentItem;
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
        _currentPlayId = playId;
        _currentItem = item;
        _ = ReportStartAsync(item, playId);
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
        var playId = ReferenceEquals(_currentItem, item) ? _currentPlayId : null;
        _currentItem = null;
        _currentPlayId = null;

        if (playId is not null)
        {
            _ = TryAsync(() => _client.Tracks.SendPlaysAsync(new Play
            {
                From = item.Origin?.From ?? "ymt",
                PlayId = playId,
                TrackId = item.Id,
                AlbumId = item.Origin?.AlbumId,
                PlaylistId = item.Origin?.PlaylistId,
                TrackLengthSeconds = item.Duration.TotalSeconds,
                TotalPlayedSeconds = playedSeconds,
                EndPositionSeconds = playedSeconds,
                ChangeReason = endedNaturally ? "finish" : "skip",
            }));
        }

        if (item.Origin?.RadioSessionId is not { Length: > 0 } session)
        {
            return;
        }

        _ = endedNaturally
            ? TryAsync(() => _client.RadioSessions.SendTrackFinishedAsync(
                session, item.Id, playedSeconds, item.Origin.BatchId))
            : TryAsync(() => _client.RadioSessions.SendSkipAsync(
                session, item.Id, playedSeconds, item.Origin.BatchId));
    }

    private async Task ReportStartAsync(PlaybackItem item, string playId)
    {
        var origin = item.Origin;
        await TryAsync(() => _client.Tracks.SendPlaysAsync(new Play
        {
            From = origin?.From ?? "ymt",
            PlayId = playId,
            TrackId = item.Id,
            AlbumId = origin?.AlbumId,
            PlaylistId = origin?.PlaylistId,
            TrackLengthSeconds = item.Duration.TotalSeconds,
            TotalPlayedSeconds = 0,
            StartPositionSeconds = 0,
            EndPositionSeconds = 0,
            ChangeReason = "in_progress",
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
