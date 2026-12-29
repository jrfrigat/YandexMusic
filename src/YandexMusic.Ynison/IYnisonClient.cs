namespace YandexMusic.Ynison;

/// <summary>
/// A Ynison session: a long-lived websocket subscription to the account's playback state across all
/// its devices, and a channel for remote-control commands. Ynison is what synchronizes the web
/// player, the phone apps and the smart speakers, so an implementation can observe what is playing
/// anywhere and control it.
///
/// The usage pattern is: start <see cref="RunAsync"/> in a background task, await the first frame
/// with <see cref="WaitForStateAsync"/>, then either react to <see cref="StateReceived"/> or send
/// commands. Dispose to stop.
/// </summary>
public interface IYnisonClient : IAsyncDisposable
{
    /// <summary>
    /// Raised for every v1 state frame received, after <see cref="LatestState"/> was updated. Not
    /// raised while protocol v2 is active; use <see cref="PlaybackChanged"/> instead.
    /// </summary>
    event EventHandler<PutYnisonStateResponse>? StateReceived;

    /// <summary>Raised when a <see cref="StateReceived"/> handler throws, so a broken listener cannot break the session.</summary>
    event EventHandler<Exception>? ListenerError;

    /// <summary>
    /// Raised for a failure the client recovers from, right before it reconnects: a dropped
    /// connection or an error the server reported (<see cref="Exceptions.YandexMusicYnisonServerException"/>).
    /// Failures that make reconnecting pointless (a rejected token, a displaced device, a server
    /// go-away) are not raised here; they end <see cref="RunAsync"/> with the exception instead.
    /// </summary>
    event EventHandler<Exception>? ConnectionError;

    /// <summary>
    /// Raised with the raw text of every frame the server sends, before it is parsed. A diagnostic
    /// hook: it is the only way to see what actually arrived when the parsed state looks wrong.
    /// The payload carries no credentials — the token travels in the connection headers.
    /// </summary>
    event EventHandler<string>? FrameReceived;

    /// <summary>Raised with the raw text of every frame this client sends. The diagnostic counterpart of <see cref="FrameReceived"/>.</summary>
    event EventHandler<string>? FrameSent;

    /// <summary>This client's identifier in the Ynison session.</summary>
    string DeviceId { get; }

    /// <summary>
    /// The most recent v1 state frame, or <see langword="null"/> before the first one arrives and
    /// while protocol v2 is active.
    /// </summary>
    PutYnisonStateResponse? LatestState { get; }

    /// <summary>
    /// How long ago <see cref="LatestState"/> arrived, or <see cref="TimeSpan.Zero"/> before the
    /// first frame. Ynison pushes a frame only when something changes, never a progress tick, so a
    /// caller showing or sending a playback position must add this to the frame's position.
    /// </summary>
    TimeSpan TimeSinceLatestState { get; }

    /// <summary>Runs the connection until the client is disposed, the token is cancelled, or the server closes the session.</summary>
    /// <param name="cancellationToken">A token to stop the client.</param>
    Task RunAsync(CancellationToken cancellationToken = default);

    /// <summary>Waits for the first state frame, so commands can be built from a known state.</summary>
    /// <remarks>
    /// Under protocol v2 this waits for the first decoded state update and returns an empty frame;
    /// use <see cref="PlaybackState"/> for the decoded snapshot.
    /// </remarks>
    /// <param name="timeout">How long to wait for the frame.</param>
    /// <param name="cancellationToken">A token to cancel the wait.</param>
    /// <returns>The first state frame, or an empty frame under protocol v2.</returns>
    /// <exception cref="Exceptions.YandexMusicYnisonException">No frame arrived in time, or the connection failed first.</exception>
    Task<PutYnisonStateResponse> WaitForStateAsync(TimeSpan timeout, CancellationToken cancellationToken = default);

    /// <summary>Sends an arbitrary state update, normally built by <see cref="YnisonRequests"/>.</summary>
    /// <param name="request">The request to send.</param>
    /// <param name="cancellationToken">A token to cancel the send.</param>
    /// <exception cref="Exceptions.YandexMusicYnisonException">The socket is not connected, or the send failed.</exception>
    /// <exception cref="Exceptions.YandexMusicYnisonUnsupportedException">Protocol v2 is active; raw v1 updates are not available.</exception>
    Task SendAsync(PutYnisonStateRequest request, CancellationToken cancellationToken = default);

    /// <summary>Pauses or resumes playback on the active device.</summary>
    /// <param name="paused"><see langword="true"/> to pause, <see langword="false"/> to resume.</param>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    Task SetPausedAsync(bool paused, CancellationToken cancellationToken = default);

    /// <summary>Switches the active device to the next track of its queue.</summary>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    Task NextTrackAsync(CancellationToken cancellationToken = default);

    /// <summary>Switches the active device to the previous track of its queue.</summary>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    Task PreviousTrackAsync(CancellationToken cancellationToken = default);

    /// <summary>Changes the volume of a device of the session.</summary>
    /// <param name="targetDeviceId">The device whose volume changes.</param>
    /// <param name="volume">The new volume in [0.0; 1.0].</param>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    Task SetVolumeAsync(string targetDeviceId, double volume, CancellationToken cancellationToken = default);

    /// <summary>Makes another device the active one; it takes over the session's playback.</summary>
    /// <param name="targetDeviceId">The device that should play the sound.</param>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    Task SetActiveDeviceAsync(string targetDeviceId, CancellationToken cancellationToken = default);

    /// <summary>Starts playback of the current track on a device: makes it active and resumes.</summary>
    /// <param name="targetDeviceId">The device to start playback on.</param>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    Task PlayOnDeviceAsync(string targetDeviceId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Raised when the protocol-independent playback snapshot changes, either from a server frame
    /// or from an accepted command.
    /// </summary>
    event EventHandler<PlaybackState>? PlaybackChanged;

    /// <summary>Raised when the playback queue changes.</summary>
    event EventHandler<Queue>? QueueChanged;

    /// <summary>Raised when the session's device list changes.</summary>
    event EventHandler<IReadOnlyList<PlaybackDevice>>? DevicesChanged;

    /// <summary>Raised when the active (sound-playing) device changes, including to <see langword="null"/>.</summary>
    event EventHandler<PlaybackDevice?>? ActiveDeviceChanged;

    /// <summary>Raised when the client's connection state changes.</summary>
    event EventHandler<ConnectionState>? ConnectionChanged;

    /// <summary>
    /// Raised for a non-fatal failure of the session: a malformed frame that was skipped, a provider
    /// failure, or an error reported by a command that does not fail the connection.
    /// </summary>
    event EventHandler<Exception>? Error;

    /// <summary>The latest protocol-independent playback snapshot, or <see langword="null"/> before the first state.</summary>
    PlaybackState? PlaybackState { get; }

    /// <summary>Whether the connection is disconnected, connecting, passive or active.</summary>
    ConnectionState ConnectionState { get; }

    /// <summary>The actions the connected protocol version supports.</summary>
    IReadOnlySet<Capability> Capabilities { get; }

    /// <summary>The active (sound-playing) device, or <see langword="null"/> when none is active.</summary>
    PlaybackDevice? ActiveDevice { get; }

    /// <summary>The item currently selected in the queue, or <see langword="null"/> when the queue is empty.</summary>
    QueueItem? CurrentItem { get; }

    /// <summary>Resumes playback on the active device.</summary>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    /// <exception cref="Exceptions.YandexMusicYnisonNoActiveDeviceException">No device is active.</exception>
    Task PlayAsync(CancellationToken cancellationToken = default);

    /// <summary>Pauses playback on the active device.</summary>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    /// <exception cref="Exceptions.YandexMusicYnisonNoActiveDeviceException">No device is active.</exception>
    Task PauseAsync(CancellationToken cancellationToken = default);

    /// <summary>Resumes playback on the active device.</summary>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    /// <exception cref="Exceptions.YandexMusicYnisonNoActiveDeviceException">No device is active.</exception>
    Task ResumeAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Switches to the previous track. When <paramref name="force"/> is <see langword="false"/> a
    /// track played for longer than the configured threshold, or the first track of the queue, is
    /// rewound to the start instead of switching.
    /// </summary>
    /// <param name="force">Whether to always switch to the previous track.</param>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    Task PreviousTrackAsync(bool force, CancellationToken cancellationToken = default);

    /// <summary>Seeks the current item of the queue.</summary>
    /// <param name="positionMs">The new position in milliseconds, clamped to the track.</param>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    Task SeekAsync(long positionMs, CancellationToken cancellationToken = default);

    /// <summary>Changes the playback speed.</summary>
    /// <param name="speed">The speed multiplier, a finite number greater than zero; 1.0 is normal.</param>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="speed"/> is not finite or not positive.</exception>
    Task SetSpeedAsync(double speed, CancellationToken cancellationToken = default);

    /// <summary>Starts the queue item with the given original-order index.</summary>
    /// <param name="index">The item index in <see cref="Queue.Items"/>.</param>
    /// <param name="expected">The queue the index refers to; the command fails when it has changed.</param>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    Task PlayIndexAsync(int index, Queue? expected = null, CancellationToken cancellationToken = default);

    /// <summary>Changes the repeat mode.</summary>
    /// <param name="repeatMode">The new repeat mode.</param>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    Task SetRepeatAsync(RepeatMode repeatMode, CancellationToken cancellationToken = default);

    /// <summary>Turns shuffle on or off; the current item stays current.</summary>
    /// <param name="enabled">Whether to shuffle the queue.</param>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    Task SetShuffleAsync(bool enabled, CancellationToken cancellationToken = default);

    /// <summary>Adds tracks to the queue.</summary>
    /// <param name="tracks">The items to add.</param>
    /// <param name="at">The original-order index before which to insert; the end when <see langword="null"/>.</param>
    /// <param name="expected">The queue the insertion index refers to; the command fails when it has changed.</param>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    Task AddTracksAsync(
        IEnumerable<QueueItem> tracks,
        int? at = null,
        Queue? expected = null,
        CancellationToken cancellationToken = default);

    /// <summary>Removes items from the queue by their original-order indices in one edit.</summary>
    /// <param name="indices">The indices to remove.</param>
    /// <param name="expected">The queue the indices refer to; the command fails when it has changed.</param>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    Task RemoveItemsAsync(
        IEnumerable<int> indices,
        Queue? expected = null,
        CancellationToken cancellationToken = default);

    /// <summary>Moves an item inside the queue.</summary>
    /// <param name="fromIndex">The original index before the move.</param>
    /// <param name="toIndex">The index of the same item after the move.</param>
    /// <param name="expected">The queue the indices refer to; the command fails when it has changed.</param>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    Task MoveItemAsync(
        int fromIndex,
        int toIndex,
        Queue? expected = null,
        CancellationToken cancellationToken = default);

    /// <summary>Replaces the queue and starts it.</summary>
    /// <param name="queue">The new queue.</param>
    /// <param name="positionMs">The starting position in milliseconds.</param>
    /// <param name="paused">Whether to start paused.</param>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    Task PlayQueueAsync(
        Queue queue,
        long positionMs = 0,
        bool paused = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts playback of a source (album, playlist, artist, wave, similar tracks) by building its
    /// queue with the configured <see cref="YnisonClientOptions.QueueProvider"/>.
    /// </summary>
    /// <param name="source">The source to start.</param>
    /// <param name="options">The start options, or <see langword="null"/> for defaults.</param>
    /// <param name="cancellationToken">A token to cancel the build and the command.</param>
    /// <exception cref="Exceptions.YandexMusicYnisonUnsupportedException">No queue provider is configured or the source is not supported.</exception>
    /// <exception cref="Exceptions.YandexMusicYnisonConflictException">A newer start superseded this one while its queue was being built.</exception>
    Task StartAsync(Source source, StartOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>Transfers playback to another device of the session.</summary>
    /// <param name="deviceId">The identifier of the target device.</param>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    Task TransferToAsync(string deviceId, CancellationToken cancellationToken = default);

    /// <summary>Changes the volume of the active device.</summary>
    /// <param name="volume">The volume in [0.0, 1.0]; values outside the range are clamped.</param>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    /// <exception cref="Exceptions.YandexMusicYnisonNoActiveDeviceException">No device is active.</exception>
    Task SetVolumeAsync(double volume, CancellationToken cancellationToken = default);

    /// <summary>Replaces the access token used for the next connection attempt without recreating the client.</summary>
    /// <param name="token">The new OAuth token.</param>
    void UpdateToken(string token);

    /// <summary>
    /// Starts recording the exchanged frames into <paramref name="recorder"/>, or stops recording
    /// when it is <see langword="null"/>.
    /// </summary>
    /// <param name="recorder">The recorder, or <see langword="null"/> to stop.</param>
    void RecordFrames(YnisonFrameRecorder? recorder);
}
