using System.Globalization;
using YandexMusic.Models.Radio;
using YandexMusic.Models.Tracks;

namespace YandexMusic.Ynison;

/// <summary>An API report waiting to be delivered.</summary>
internal abstract class YnisonPlayDelivery;

/// <summary>A listening event for the <c>plays</c> endpoint.</summary>
/// <param name="play">The event.</param>
internal sealed class YnisonPlayDeliveryReport(Play play) : YnisonPlayDelivery
{
    internal Play Play { get; } = play;
}

/// <summary>A wave feedback event.</summary>
/// <param name="sessionId">The radio session identifier.</param>
/// <param name="eventData">The event.</param>
/// <param name="from">Where playback was started from.</param>
/// <param name="batchId">The recommendation batch identifier, when applicable.</param>
internal sealed class YnisonFeedbackDelivery(
    string sessionId,
    SessionEvent eventData,
    string from,
    string? batchId) : YnisonPlayDelivery
{
    internal string SessionId { get; } = sessionId;

    internal SessionEvent Event { get; } = eventData;

    internal string From { get; } = from;

    internal string? BatchId { get; } = batchId;
}

/// <summary>A saved listening position for a podcast or audiobook.</summary>
/// <param name="trackId">The track identifier.</param>
/// <param name="positionSec">The position in seconds.</param>
/// <param name="durationSec">The duration in seconds.</param>
/// <param name="timestamp">The position time.</param>
internal sealed class YnisonProgressDelivery(
    string trackId,
    int positionSec,
    int durationSec,
    DateTimeOffset timestamp) : YnisonPlayDelivery
{
    internal string TrackId { get; } = trackId;

    internal int PositionSec { get; } = positionSec;

    internal int DurationSec { get; } = durationSec;

    internal DateTimeOffset Timestamp { get; } = timestamp;

    internal bool IsFinished => PositionSec >= DurationSec;
}

/// <summary>Builds API reports from playlist events, mirroring the reference reporter.</summary>
internal static class YnisonPlayReports
{
    private const string IsoFormat = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";

    internal static List<YnisonPlayDelivery> MakeDeliveries(
        YnisonPlayEvent playEvent,
        string defaultFrom,
        bool isWaveStarted)
    {
        var play = playEvent.Play;
        var analytics = GetAnalytics(play);
        var from = analytics.From.Length == 0 ? defaultFrom : analytics.From;
        if (playEvent.Kind == YnisonPlayEventKind.Progress)
        {
            return MakeProgress(playEvent);
        }

        if (playEvent.Kind == YnisonPlayEventKind.Started)
        {
            var started = new List<YnisonPlayDelivery>(3) { new YnisonPlayDeliveryReport(MakePlay(playEvent, from)) };
            AddStartFeedback(started, playEvent, from, isWaveStarted);
            return started;
        }

        var ended = new List<YnisonPlayDelivery>(4) { new YnisonPlayDeliveryReport(MakePlay(playEvent, from)) };
        AddEndFeedback(ended, playEvent, from);
        AddProgress(ended, playEvent);
        return ended;
    }

    private static Play MakePlay(YnisonPlayEvent playEvent, string from)
    {
        var play = playEvent.Play;
        var isStart = playEvent.Kind == YnisonPlayEventKind.Started;
        var analytics = GetAnalytics(play);
        var (context, contextItem) = GetContext(play);
        var isWave = IsWaveItem(play);
        var isPlaylist = context == "playlist"
            && contextItem is not null
            && contextItem.Contains(':', StringComparison.Ordinal);
        return new Play
        {
            From = from,
            PlayId = play.Id,
            TrackId = play.Item.Id,
            AlbumId = play.Item.AlbumId,
            PlaylistId = isPlaylist ? contextItem : null,
            Timestamp = ToIso(playEvent.AtMs),
            StartTimestamp = ToIso(play.StartedMs),
            TotalPlayedSeconds = isStart ? 0 : ToSeconds(play.PlayedMs),
            StartPositionSeconds = ToSeconds(play.StartPositionMs),
            EndPositionSeconds = isStart ? 0 : ToSeconds(play.PositionMs),
            TrackLengthSeconds = ToSeconds(play.DurationMs),
            ChangeReason = playEvent.Reason is { } reason ? ToValue(reason) : null,
            Context = context,
            ContextItem = contextItem,
            RadioSessionId = isWave && play.Queue.Wave is not null ? play.Queue.Wave.SessionId : null,
            BatchId = play.Item.BatchId,
            NavigationId = analytics.NavigationId,
            PlaybackActionId = analytics.PlaybackActionId,
            FromCache = false,
            Seek = play.WasSeeked,
            Pause = play.WasPaused,
            IsRepeated = play.IsRepeated,
            IsLivePlayableIndex = play.Queue.Wave is not null && play.Queue.CurrentIndex == play.Queue.LiveIndex,
        };
    }

    private static void AddStartFeedback(
        List<YnisonPlayDelivery> deliveries,
        YnisonPlayEvent playEvent,
        string from,
        bool isWaveStarted)
    {
        var play = playEvent.Play;
        if (play.Queue.Wave is not { } wave || !HasFeedback(play))
        {
            return;
        }

        var timestamp = FromUnix(playEvent.AtMs);
        var started = new YnisonFeedbackDelivery(
            wave.SessionId,
            new SessionEvent
            {
                Type = "trackStarted",
                Timestamp = timestamp,
                TrackId = GetTrackId(play.Item),
            },
            from,
            play.Item.BatchId);

        var hasPreviousBatch = false;
        for (var i = 0; i < play.Queue.CurrentIndex && i < play.Queue.Items.Count; i++)
        {
            if (play.Queue.Items[i].BatchId is not null)
            {
                hasPreviousBatch = true;
                break;
            }
        }

        if (!isWaveStarted && !hasPreviousBatch)
        {
            deliveries.Add(new YnisonFeedbackDelivery(
                wave.SessionId,
                new SessionEvent
                {
                    Type = "radioStarted",
                    Timestamp = timestamp,
                    From = from,
                },
                from,
                batchId: null));
        }

        deliveries.Add(started);
    }

    private static void AddEndFeedback(List<YnisonPlayDelivery> deliveries, YnisonPlayEvent playEvent, string from)
    {
        var play = playEvent.Play;
        if (play.Queue.Wave is not { } wave
            || !HasFeedback(play)
            || playEvent.Reason == PlayChangeReason.InProgress)
        {
            return;
        }

        var isFinished = playEvent.Reason == PlayChangeReason.Finish;
        var sessionEvent = new SessionEvent
        {
            Type = isFinished ? "trackFinished" : "skip",
            Timestamp = FromUnix(playEvent.AtMs),
            TrackId = GetTrackId(play.Item),
            TotalPlayedSeconds = ToSeconds(play.PlayedMs),
            TrackLengthSeconds = isFinished && play.DurationMs > 0 ? ToSeconds(play.DurationMs) : null,
        };
        deliveries.Add(new YnisonFeedbackDelivery(wave.SessionId, sessionEvent, from, play.Item.BatchId));
    }

    private static List<YnisonPlayDelivery> MakeProgress(YnisonPlayEvent playEvent)
    {
        var play = playEvent.Play;
        var durationSec = (int)(play.DurationMs / 1000);
        if (durationSec == 0)
        {
            return [];
        }

        return
        [
            new YnisonProgressDelivery(
                play.Item.Id,
                (int)(play.PositionMs / 1000),
                durationSec,
                FromUnix(playEvent.AtMs)),
        ];
    }

    private static void AddProgress(List<YnisonPlayDelivery> deliveries, YnisonPlayEvent playEvent)
    {
        deliveries.AddRange(MakeProgress(playEvent));
    }

    private static bool HasFeedback(YnisonTrackedPlay play)
        => play.Item.BatchId is not null && IsCatalogueTrack(play.Item);

    private static bool IsWaveItem(YnisonTrackedPlay play)
    {
        var source = GetSource(play);
        return play.Item.BatchId is not null || source?.Type == SourceType.Wave;
    }

    private static Source? GetSource(YnisonTrackedPlay play) => play.Item.Source ?? play.Queue.Source;

    private static (string Context, string? ContextItem) GetContext(YnisonTrackedPlay play)
    {
        if (IsWaveItem(play))
        {
            var seeds = play.Queue.Wave?.Seeds;
            return ("radio", seeds is { Count: > 0 } ? string.Join(",", seeds) : null);
        }

        var source = GetSource(play);
        return source?.Type switch
        {
            SourceType.Album => ("album", source.Id),
            SourceType.Artist => ("artist", source.Id),
            SourceType.Playlist => ("playlist", source.Id),
            _ => ("various", null),
        };
    }

    private static Analytics GetAnalytics(YnisonTrackedPlay play)
    {
        var from = play.Item.Analytics.From;
        var navigationId = play.Item.Analytics.NavigationId;
        var playbackActionId = play.Item.Analytics.PlaybackActionId;
        if (play.Item.Source is { } source)
        {
            if (from.Length == 0 && source.Analytics.From.Length > 0)
            {
                from = source.Analytics.From;
            }

            navigationId ??= source.Analytics.NavigationId;
            playbackActionId ??= source.Analytics.PlaybackActionId;
        }

        if (from.Length == 0)
        {
            from = play.Queue.Analytics.From;
        }

        navigationId ??= play.Queue.Analytics.NavigationId;
        playbackActionId ??= play.Queue.Analytics.PlaybackActionId;
        return new Analytics(from, navigationId, playbackActionId);
    }

    internal static bool IsCatalogueTrack(QueueItem item)
        => item.Id.Length > 0 && item.Id.All(char.IsAsciiDigit);

    internal static string GetTrackId(QueueItem item)
        => string.IsNullOrEmpty(item.AlbumId) ? item.Id : $"{item.Id}:{item.AlbumId}";

    private static string ToValue(PlayChangeReason reason)
        => reason switch
        {
            PlayChangeReason.Finish => "finish",
            PlayChangeReason.Skip => "skip",
            PlayChangeReason.BackSkip => "back_skip",
            PlayChangeReason.OtherTrack => "other_track",
            _ => "in_progress",
        };

    private static double ToSeconds(long valueMs)
        => Math.Round(valueMs / 1000.0, 3, MidpointRounding.ToEven);

    private static DateTimeOffset FromUnix(long valueMs) => DateTimeOffset.FromUnixTimeMilliseconds(valueMs);

    private static string ToIso(long valueMs)
        => FromUnix(valueMs).UtcDateTime.ToString(IsoFormat, CultureInfo.InvariantCulture);
}
