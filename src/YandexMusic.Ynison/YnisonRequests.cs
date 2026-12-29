using System.Security.Cryptography;
using System.Text;
using YandexMusic.Exceptions;

namespace YandexMusic.Ynison;

/// <summary>
/// Builders for typical <see cref="PutYnisonStateRequest"/> payloads: device registration, pause and
/// resume, track switching, and volume control. They clone the server's current state and re-stamp
/// the affected versions, exactly like the reference implementations do.
/// </summary>
public static class YnisonRequests
{
    /// <summary>Generates a random device identifier, the same shape the web client uses.</summary>
    /// <returns>A random hex string without the <c>0x</c> prefix.</returns>
    public static string GenerateDeviceId() => Random.Shared.NextInt64(10_000_000_000_000_000L).ToString("x", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Generates a stable device identifier from a seed, so repeated runs reuse one device.</summary>
    /// <param name="seed">The seed, for example a token.</param>
    /// <returns>A 12-character lowercase hex identifier.</returns>
    public static string GenerateDeviceId(string seed)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(seed);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(seed));
        return Convert.ToHexString(hash.AsSpan(0, 6)).ToLowerInvariant();
    }

    /// <summary>Builds the registration request that announces this device as a remote controller.</summary>
    /// <param name="deviceId">This device's identifier.</param>
    /// <param name="appName">The application name reported to other session participants.</param>
    /// <returns>The <c>UpdateFullState</c> request to send right after the state socket connects.</returns>
    public static PutYnisonStateRequest CreateUpdateFullStateRequest(string deviceId, string appName = "YandexMusic .NET")
    {
        var state = new PlayerState(
            Status: new PlayingStatus(0, 0, Paused: true, PlaybackSpeed: 1, Version: new UpdateVersion(deviceId, 0, 0)),
            PlayerQueue: new PlayerQueue(
                EntityId: "",
                EntityType: QueueEntityType.Various,
                CurrentPlayableIndex: -1,
                Options: new PlayerStateOptions(RepeatMode.None),
                Version: new UpdateVersion(deviceId, 0, 0)));

        var fullState = new UpdateFullState(
            PlayerState: state,
            IsCurrentlyActive: false,
            Device: new UpdateDevice(
                Info: new DeviceInfo(deviceId, appName, DeviceType.Web, appName),
                Capabilities: new DeviceCapabilities(CanBePlayer: false, CanBeRemoteController: true, VolumeGranularity: 0),
                VolumeInfo: new DeviceVolume(0)));

        return new PutYnisonStateRequest(
            UpdateFullState: fullState,
            PlayerActionTimestampMs: 0,
            Rid: NewRequestId());
    }

    /// <summary>Builds a pause or resume request, cloning the current playback status.</summary>
    /// <param name="deviceId">This device's identifier.</param>
    /// <param name="currentStatus">The playback status from the latest server frame.</param>
    /// <param name="paused"><see langword="true"/> to pause, <see langword="false"/> to resume.</param>
    /// <returns>The <c>UpdatePlayingStatus</c> request with the flipped pause flag.</returns>
    public static PutYnisonStateRequest CreateSetPausedRequest(string deviceId, PlayingStatus currentStatus, bool paused)
    {
        ArgumentNullException.ThrowIfNull(currentStatus);

        var status = currentStatus with
        {
            Paused = paused,
            PlaybackSpeed = currentStatus.PlaybackSpeed is 0 ? 1 : currentStatus.PlaybackSpeed,
            Version = NewVersion(deviceId),
        };

        return Stamp(new PutYnisonStateRequest(UpdatePlayingStatus: new UpdatePlayingStatus(status)));
    }

    /// <summary>Builds a request switching to an adjacent track of the queue.</summary>
    /// <param name="deviceId">This device's identifier.</param>
    /// <param name="currentState">The player state from the latest server frame.</param>
    /// <param name="delta">The shift in playback order (shuffle-aware): 1 for the next track, -1 for the previous one.</param>
    /// <returns>The <c>UpdatePlayerState</c> request with the moved index and a reset progress.</returns>
    /// <exception cref="YandexMusicYnisonException">The shift leaves the queue and repeat-all is off.</exception>
    public static PutYnisonStateRequest CreateChangeTrackRequest(string deviceId, PlayerState currentState, int delta)
    {
        ArgumentNullException.ThrowIfNull(currentState);
        var queue = currentState.PlayerQueue ?? throw new ArgumentException(
            "The player state has no queue to switch tracks in.", nameof(currentState));

        // The shift follows playback order, so with shuffle on "next" is the next shuffled track, not
        // the next list entry. Leaving the queue is reported instead of clamped: a clamped index
        // would silently restart the current track from zero.
        var newIndex = YnisonQueueNavigation.GetNeighbourIndex(queue, delta)
            ?? throw new YandexMusicYnisonException(
                $"Cannot move {delta:+0;-0} from track {queue.CurrentPlayableIndex} in a queue of {queue.PlayableList.Count} tracks.");

        var paused = currentState.Status?.Paused ?? true;
        var speed = currentState.Status?.PlaybackSpeed ?? 0;
        if (speed == 0)
        {
            speed = 1;
        }
        var newState = new PlayerState(
            Status: new PlayingStatus(0, 0, paused, speed, NewVersion(deviceId)),
            PlayerQueue: queue with { CurrentPlayableIndex = newIndex, Version = NewVersion(deviceId) });

        return Stamp(new PutYnisonStateRequest(UpdatePlayerState: new UpdatePlayerState(newState)));
    }

    /// <summary>Builds a request switching to the next track of the queue.</summary>
    /// <param name="deviceId">This device's identifier.</param>
    /// <param name="currentState">The player state from the latest server frame.</param>
    /// <returns>The <c>UpdatePlayerState</c> request moving to the next track in playback order.</returns>
    public static PutYnisonStateRequest CreateNextTrackRequest(string deviceId, PlayerState currentState)
        => CreateChangeTrackRequest(deviceId, currentState, 1);

    /// <summary>Builds a request switching to the previous track of the queue.</summary>
    /// <param name="deviceId">This device's identifier.</param>
    /// <param name="currentState">The player state from the latest server frame.</param>
    /// <returns>The <c>UpdatePlayerState</c> request moving to the previous track in playback order.</returns>
    public static PutYnisonStateRequest CreatePreviousTrackRequest(string deviceId, PlayerState currentState)
        => CreateChangeTrackRequest(deviceId, currentState, -1);

    /// <summary>Builds a request making another device the active (sound-playing) one.</summary>
    /// <param name="targetDeviceId">The device that should take over playback.</param>
    /// <returns>The <c>UpdateActiveDevice</c> request.</returns>
    public static PutYnisonStateRequest CreateSetActiveDeviceRequest(string targetDeviceId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetDeviceId);
        return Stamp(new PutYnisonStateRequest(UpdateActiveDevice: new UpdateActiveDevice(targetDeviceId)));
    }

    /// <summary>Builds a volume change request for a target device.</summary>
    /// <param name="deviceId">This device's identifier.</param>
    /// <param name="targetDeviceId">The device whose volume changes.</param>
    /// <param name="volume">The new volume in [0.0; 1.0]; clamped when out of range.</param>
    /// <returns>The <c>UpdateVolumeInfo</c> request.</returns>
    public static PutYnisonStateRequest CreateSetVolumeRequest(string deviceId, string targetDeviceId, double volume)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetDeviceId);

        var volumeInfo = new DeviceVolume(Math.Clamp(volume, 0.0, 1.0), NewVersion(deviceId));
        return Stamp(new PutYnisonStateRequest(UpdateVolumeInfo: new UpdateVolumeInfo(targetDeviceId, volumeInfo)));
    }

    /// <summary>Stamps a request with a fresh request id and action timestamp.</summary>
    /// <param name="request">The request to stamp.</param>
    /// <returns>The stamped request.</returns>
    internal static PutYnisonStateRequest StampRequest(PutYnisonStateRequest request) => Stamp(request);

    private static PutYnisonStateRequest Stamp(PutYnisonStateRequest request)
        => request with
        {
            Rid = NewRequestId(),
            PlayerActionTimestampMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
        };

    private static string NewRequestId() => Guid.NewGuid().ToString();

    private static UpdateVersion NewVersion(string deviceId)
        => new(deviceId, Random.Shared.NextInt64(1_000_000_000_000_000_000L), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
}
