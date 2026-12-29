using System.Text.Json.Serialization;

namespace YandexMusic.Models.Tracks;

/// <summary>
/// A listening event sent to the <c>plays</c> endpoint. Fields that were not set are omitted from
/// the request. Send one event with zero positions at the start of a listening, an intermediate
/// event about 30 seconds in, and a final event at the end, sharing the same <see cref="PlayId"/>.
/// </summary>
public sealed class Play
{
    /// <summary>Where in the application playback was started from.</summary>
    [JsonPropertyName("from")]
    public string From { get; init; } = string.Empty;

    /// <summary>The unique listening identifier shared by the start, progress and end events.</summary>
    public string PlayId { get; init; } = string.Empty;

    /// <summary>The track identifier, when the event concerns a catalogue track.</summary>
    public string? TrackId { get; init; }

    /// <summary>The album identifier the track belongs to, when known.</summary>
    public string? AlbumId { get; init; }

    /// <summary>The playlist identifier in <c>uid:kind</c> form, when the track was played from a playlist.</summary>
    public string? PlaylistId { get; init; }

    /// <summary>The event time in ISO 8601 form. When omitted the request uses the client time.</summary>
    public string? Timestamp { get; init; }

    /// <summary>The listening start time in ISO 8601 form, when known.</summary>
    public string? StartTimestamp { get; init; }

    /// <summary>How many seconds of the track were played.</summary>
    public double? TotalPlayedSeconds { get; init; }

    /// <summary>The playback start position in seconds.</summary>
    public double? StartPositionSeconds { get; init; }

    /// <summary>The playback end position in seconds.</summary>
    public double? EndPositionSeconds { get; init; }

    /// <summary>The track duration in seconds.</summary>
    public double? TrackLengthSeconds { get; init; }

    /// <summary>The duration the players expected for the track, in seconds.</summary>
    public double? ExpectedTrackLengthSeconds { get; init; }

    /// <summary>The mark of when the tracks were added to the player.</summary>
    public string? AddTracksToPlayerTime { get; init; }

    /// <summary>Why playback ended. Known values: <c>finish</c>, <c>skip</c>, <c>dislike</c>, <c>back_skip</c>, <c>other_track</c>, <c>in_progress</c>.</summary>
    public string? ChangeReason { get; init; }

    /// <summary>The playback source type.</summary>
    public string? Context { get; init; }

    /// <summary>The unique identifier of the playback source.</summary>
    public string? ContextItem { get; init; }

    /// <summary>The radio session identifier, when the track came from a radio session.</summary>
    public string? RadioSessionId { get; init; }

    /// <summary>The radio batch identifier, when the track came from a radio batch.</summary>
    public string? BatchId { get; init; }

    /// <summary>The generative stream identifier, when the track came from a generative station.</summary>
    public string? GenerativeStreamId { get; init; }

    /// <summary>The navigation identifier of the in-app transition that started playback.</summary>
    public string? NavigationId { get; init; }

    /// <summary>The identifier of the action that started playback.</summary>
    public string? PlaybackActionId { get; init; }

    /// <summary>The identifier of the feed event, when playback originated from the feed.</summary>
    public string? EventId { get; init; }

    /// <summary>The identifier of the landing block, when playback originated from a landing.</summary>
    public string? BlockId { get; init; }

    /// <summary>The identifier of the block entity, when playback originated from a landing block.</summary>
    public string? EntityId { get; init; }

    /// <summary>The Alice session identifier, when playback was started by Alice.</summary>
    public string? AliceSessionId { get; init; }

    /// <summary>The listening activity label.</summary>
    public string? ListenActivity { get; init; }

    /// <summary>The audio output type.</summary>
    public string? AudioOutputType { get; init; }

    /// <summary>The audio output name.</summary>
    public string? AudioOutputName { get; init; }

    /// <summary>Whether the client is connected to a car audio system.</summary>
    public string? AudioAuto { get; init; }

    /// <summary>The maximum player expansion stage reached during listening.</summary>
    public string? MaxPlayerStage { get; init; }

    /// <summary>The crossfade mode between tracks.</summary>
    public string? FadeMode { get; init; }

    /// <summary>The lowest track volume during listening.</summary>
    public double? MinTrackVolume { get; init; }

    /// <summary>The highest track volume during listening.</summary>
    public double? MaxTrackVolume { get; init; }

    /// <summary>Additional arbitrary metadata.</summary>
    public string? Meta { get; init; }

    /// <summary>Whether the track was played from the local cache.</summary>
    public bool? FromCache { get; init; }

    /// <summary>Whether the event reports a seek.</summary>
    public bool? Seek { get; init; }

    /// <summary>Whether the event reports a pause.</summary>
    public bool? Pause { get; init; }

    /// <summary>Whether a smart preview of the track was played.</summary>
    public bool? SmartPreview { get; init; }

    /// <summary>Whether the track was repeated.</summary>
    public bool? IsRepeated { get; init; }

    /// <summary>Whether playback was restored after a restart.</summary>
    public bool? IsRestored { get; init; }

    /// <summary>Whether the last position of the live queue is being played.</summary>
    public bool? IsLivePlayableIndex { get; init; }

    /// <summary>Whether the track came from the fallback "pumpkin" selection.</summary>
    public bool? IsFromPumpkin { get; init; }

    /// <summary>Whether the track came from automatic queue continuation.</summary>
    public bool? IsFromAutoflow { get; init; }

    /// <summary>Whether the track came from an offline wave.</summary>
    public bool? IsFromOfflineWave { get; init; }

    /// <summary>The campaign mark of an advertisement.</summary>
    public string? UtmCampaign { get; init; }

    /// <summary>The traffic type mark of an advertisement.</summary>
    public string? UtmMedium { get; init; }

    /// <summary>The traffic source mark of an advertisement.</summary>
    public string? UtmSource { get; init; }

    /// <summary>The keyword mark of an advertisement.</summary>
    public string? UtmTerm { get; init; }

    /// <summary>The click mark of an advertisement.</summary>
    public string? Yclid { get; init; }
}
