namespace YandexMusic.Ynison;

/// <summary>Describes this device to the other clients and the server.</summary>
/// <param name="Title">The name other clients see.</param>
/// <param name="Type">The device type.</param>
/// <param name="AppName">The application name.</param>
/// <param name="AppVersion">The application version.</param>
/// <param name="Volume">The initial volume in [0.0; 1.0].</param>
/// <param name="VolumeSteps">The number of volume steps in [0; 1000]; 0 disables remote volume control.</param>
/// <param name="CanBePlayer">Whether the device can play sound.</param>
/// <param name="CanBeRemoteController">Whether the device can act as a remote.</param>
/// <param name="ConnectionType">How the device joins the session.</param>
public sealed record DeviceProfile(
    string Title,
    DeviceType Type = DeviceType.Web,
    string AppName = "yandex-music",
    string AppVersion = "",
    double Volume = 1.0,
    int VolumeSteps = 100,
    bool CanBePlayer = true,
    bool CanBeRemoteController = true,
    ConnectionType ConnectionType = ConnectionType.Standard);

/// <summary>Behaviour settings of the Ynison player.</summary>
/// <param name="PreviousThresholdMs">A non-forced previous seeks to the start once past this position.</param>
/// <param name="MaxConsecutiveErrors">How many track load errors in a row stop playback.</param>
/// <param name="MuteEventsIfPassive">Whether to ask the server not to send events while passive.</param>
public sealed record PlayerSettings(
    long PreviousThresholdMs = 3500,
    int MaxConsecutiveErrors = 5,
    bool MuteEventsIfPassive = false);

/// <summary>
/// The seam through which a Ynison player controls the application's sound. Methods are called one
/// at a time; commands superseded by a newer <see cref="Load"/> or <see cref="Stop"/> are skipped.
/// </summary>
public abstract class PlayerHandler
{
    /// <summary>Loads an item into the player, replacing the current one.</summary>
    /// <param name="item">The item to load.</param>
    /// <param name="positionMs">The starting position in milliseconds.</param>
    /// <param name="paused">Whether to start paused.</param>
    public virtual void Load(QueueItem item, long positionMs, bool paused)
    {
    }

    /// <summary>Resumes playback.</summary>
    public virtual void Play()
    {
    }

    /// <summary>Pauses playback.</summary>
    public virtual void Pause()
    {
    }

    /// <summary>Seeks the current item.</summary>
    /// <param name="positionMs">The new position in milliseconds.</param>
    public virtual void Seek(long positionMs)
    {
    }

    /// <summary>Stops playback: another device took over or the queue became empty.</summary>
    public virtual void Stop()
    {
    }

    /// <summary>Changes the device volume.</summary>
    /// <param name="volume">The volume in [0.0; 1.0].</param>
    public virtual void SetVolume(double volume)
    {
    }

    /// <summary>Changes the playback speed; 1.0 is normal.</summary>
    /// <param name="speed">The new speed.</param>
    public virtual void SetSpeed(double speed)
    {
    }
}

/// <summary>
/// Supplies queues for <see cref="IYnisonClient.StartAsync"/> and continues a wave when its
/// recommendations run out.
/// </summary>
public interface IYnisonQueueProvider
{
    /// <summary>Builds a queue from a source.</summary>
    /// <param name="source">The source to build the queue from.</param>
    /// <param name="options">The start options.</param>
    /// <param name="cancellationToken">A token to cancel the build.</param>
    /// <returns>The ready queue.</returns>
    Task<Queue> BuildAsync(Source source, StartOptions options, CancellationToken cancellationToken = default);

    /// <summary>Gets the next recommendations that continue a wave queue.</summary>
    /// <param name="queue">The current queue with a wave session.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The new recommendations, or an empty list when the wave has ended.</returns>
    Task<IReadOnlyList<QueueItem>> ExtendAsync(Queue queue, CancellationToken cancellationToken = default);
}
