using System.Diagnostics;
using System.Net.WebSockets;
using System.Text.Json;
using YandexMusic.Exceptions;

namespace YandexMusic.Ynison;

/// <summary>
/// The Ynison client: a long-lived websocket subscription to the account's playback state and a
/// channel for remote-control commands. Ynison is what synchronizes the web player, the phone apps
/// and smart speakers, so this client can observe what is playing anywhere and control it.
///
/// The usage pattern mirrors the reference implementations: start <see cref="RunAsync"/> in a
/// background task (it performs the redirect handshake, connects the state socket and keeps
/// reconnecting with a capped exponential backoff), await the first frame with
/// <see cref="WaitForStateAsync"/>, then either react to <see cref="StateReceived"/> or send
/// commands via <see cref="SendAsync"/> and the convenience methods. Dispose the client to stop.
/// </summary>
public partial class YnisonClient : IYnisonClient
{
    private const string RedirectService = "redirector.YnisonRedirectService/GetRedirectToYnison";
    private const string StateService = "ynison_state.YnisonStateService/PutYnisonState";
    private static readonly TimeSpan DefaultKeepAlive = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan CloseHandshakeTimeout = TimeSpan.FromSeconds(2);

    private string _token;
    private readonly YnisonClientOptions _options;
    private readonly IYnisonSocketFactory _socketFactory;
    private readonly object _sendQueueGate = new();
    private Task _sendQueue = Task.CompletedTask;

    private readonly TaskCompletionSource _firstState = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private IYnisonSocket? _redirectSocket;
    private IYnisonSocket? _stateSocket;
    private PutYnisonStateResponse? _latestState;
    private long _framesReceived;
    private long _latestStateAt;
    private int _stopping;

    /// <summary>Creates a client with a generated device id and default options.</summary>
    /// <param name="token">The OAuth token of the account.</param>
    public YnisonClient(string token)
        : this(token, null, null)
    {
    }

    /// <summary>Creates a client with an explicit device id and options.</summary>
    /// <param name="token">The OAuth token of the account.</param>
    /// <param name="deviceId">
    /// This client's identifier in the Ynison session; fix it across runs, or every run registers
    /// as a new device. Generated when <see langword="null"/>.
    /// </param>
    /// <param name="options">The client options, or <see langword="null"/> for defaults.</param>
    /// <exception cref="ArgumentException"><paramref name="token"/> is null or whitespace.</exception>
    public YnisonClient(string token, string? deviceId, YnisonClientOptions? options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        _token = token;
        DeviceId = string.IsNullOrWhiteSpace(deviceId)
            ? YnisonRequests.GenerateDeviceId("yandex-music-ynison:" + token)
            : deviceId;
        _options = options ?? new YnisonClientOptions();
        if (_options.Protocol is not (YnisonProtocol.V1 or YnisonProtocol.V2 or YnisonProtocol.Auto))
        {
            throw new ArgumentOutOfRangeException(nameof(options), _options.Protocol, "Unknown Ynison protocol.");
        }

        InitializeProtocol();
        _socketFactory = new ClientWebSocketYnisonSocketFactory();
    }

    internal YnisonClient(string token, string? deviceId, YnisonClientOptions? options, IYnisonSocketFactory socketFactory)
        : this(token, deviceId, options)
    {
        _socketFactory = socketFactory;
    }

    /// <summary>
    /// Raised for every v1 state frame received from Ynison, after <see cref="LatestState"/> was
    /// updated. Not raised while protocol v2 is active.
    /// </summary>
    public event EventHandler<PutYnisonStateResponse>? StateReceived;

    /// <summary>
    /// Raised when a <see cref="StateReceived"/> handler throws. Handler failures are isolated so
    /// they cannot break the receive loop; when no handler is attached the failure is ignored.
    /// </summary>
    public event EventHandler<Exception>? ListenerError;

    /// <inheritdoc />
    public event EventHandler<Exception>? ConnectionError;

    /// <inheritdoc />
    public event EventHandler<string>? FrameReceived;

    /// <inheritdoc />
    public event EventHandler<string>? FrameSent;

    /// <summary>This client's identifier in the Ynison session.</summary>
    public string DeviceId { get; }

    /// <summary>
    /// The most recent v1 state frame, or <see langword="null"/> before the first one arrives and
    /// while protocol v2 is active.
    /// </summary>
    public PutYnisonStateResponse? LatestState => Volatile.Read(ref _latestState);

    /// <summary>
    /// How long ago <see cref="LatestState"/> arrived, or <see cref="TimeSpan.Zero"/> before the
    /// first frame. Ynison pushes a frame only when something changes, never a progress tick, so a
    /// caller showing or sending a playback position has to add this to the frame's
    /// <see cref="PlayingStatus.ProgressMs"/> to know where the track actually is.
    /// </summary>
    public TimeSpan TimeSinceLatestState
    {
        get
        {
            var at = Volatile.Read(ref _latestStateAt);
            return at == 0 ? TimeSpan.Zero : Stopwatch.GetElapsedTime(at);
        }
    }

    /// <summary>Waits for the first state frame, so commands can be built from a known state.</summary>
    /// <remarks>
    /// Protocol v2 has no v1 state frame: this waits for the first v2 state update and returns an
    /// empty <see cref="PutYnisonStateResponse"/>; read the decoded state from
    /// <see cref="PlaybackState"/> instead. <see cref="LatestState"/> stays <see langword="null"/>
    /// and <see cref="StateReceived"/> is not raised while protocol v2 is active.
    /// </remarks>
    /// <param name="timeout">How long to wait for the frame.</param>
    /// <param name="cancellationToken">A token to cancel the wait.</param>
    /// <returns>The first state frame, or an empty frame under protocol v2.</returns>
    /// <exception cref="YandexMusicYnisonException">No frame arrived within <paramref name="timeout"/>.</exception>
    public async Task<PutYnisonStateResponse> WaitForStateAsync(TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        var latest = LatestState;
        if (latest is not null)
        {
            return latest;
        }

        if (IsV2Active && PlaybackState is not null)
        {
            return new PutYnisonStateResponse(null);
        }

        try
        {
            await _firstState.Task.WaitAsync(timeout, cancellationToken).ConfigureAwait(false);
        }
        catch (TimeoutException ex)
        {
            throw new YandexMusicYnisonException($"No Ynison state arrived within {timeout}.", ex);
        }
        catch (YandexMusicYnisonException)
        {
            // Why the session died, reported by RunAsync — far more useful than a timeout.
            throw;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new YandexMusicYnisonException("The Ynison connection failed before the first state frame.", ex);
        }

        var current = LatestState;
        if (current is not null)
        {
            return current;
        }

        if (IsV2Active)
        {
            return new PutYnisonStateResponse(null);
        }

        throw new YandexMusicYnisonException("The Ynison connection closed before the first state frame.");
    }

    /// <summary>
    /// Runs the connection until the client is disposed, the token is cancelled, or the server
    /// closes the state socket gracefully. Transport failures reconnect with a capped exponential
    /// backoff; malformed frames are skipped and reported through <see cref="Error"/> without
    /// stopping the session.
    /// </summary>
    /// <param name="cancellationToken">A token to stop the client.</param>
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        ResetSessionState();
        SetConnectionState(YandexMusic.Ynison.ConnectionState.Connecting);
        try
        {
            var protocol = (YnisonProtocol)Volatile.Read(ref _activeProtocol);
            if (!IsProtocolSupported(protocol))
            {
                throw new YandexMusicYnisonProtocolException(
                    $"The client profile is not supported by Ynison protocol {protocol}.");
            }

            await RunLoopAsync(cancellationToken).ConfigureAwait(false);

            // The loop ended without ever producing a frame: release WaitForStateAsync now instead of
            // making it sit out its whole timeout for a connection that is already gone.
            FailFirstState(new YandexMusicYnisonException("The Ynison connection closed before the first state frame."));
        }
        catch (Exception ex)
        {
            FailFirstState(ex);
            throw;
        }
        finally
        {
            SetConnectionState(YandexMusic.Ynison.ConnectionState.Disconnected);
            OnConnectionEnded();
        }
    }

    /// <summary>Whether the state socket of the current connection is open.</summary>
    protected bool IsStateSocketConnected => Volatile.Read(ref _stateSocket) is not null;

    /// <summary>
    /// Builds the registration request sent right after the state socket connects. The default
    /// registers a remote controller; a player overrides it to announce itself as a playable device
    /// and restore its queue and status.
    /// </summary>
    /// <returns>The full-state request for a fresh connection.</returns>
    protected virtual PutYnisonStateRequest CreateConnectRequest()
        => YnisonRequests.CreateUpdateFullStateRequest(DeviceId, _options.AppName);

    /// <summary>
    /// Sends an arbitrary state update, normally built by <see cref="YnisonRequests"/>.
    /// </summary>
    /// <param name="request">The request to send.</param>
    /// <param name="cancellationToken">A token to cancel the send.</param>
    /// <exception cref="YandexMusicYnisonException">The state socket is not connected.</exception>
    public virtual async Task SendAsync(PutYnisonStateRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (IsV2Active)
        {
            throw new YandexMusicYnisonUnsupportedException(
                "Raw Ynison v1 state updates are not available under protocol v2.");
        }

        await SendRequestRawAsync(request, cancellationToken).ConfigureAwait(false);
        ApplyOptimistic(request);
    }

    /// <summary>
    /// Serializes and writes a request to the state socket without applying it to the local
    /// snapshot. Derived players use it for commands whose local effect is applied separately or
    /// best-effort.
    /// </summary>
    /// <param name="request">The request to send.</param>
    /// <param name="cancellationToken">A token to cancel the send.</param>
    /// <exception cref="YandexMusicYnisonException">The state socket is not connected or the send failed.</exception>
    protected async Task SendRequestRawAsync(PutYnisonStateRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (IsV2Active)
        {
            throw new YandexMusicYnisonUnsupportedException(
                "Raw Ynison v1 state updates are not available under protocol v2.");
        }

        Task previous;
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_sendQueueGate)
        {
            previous = _sendQueue;
            _sendQueue = completion.Task;
        }

        try
        {
            await previous.WaitAsync(cancellationToken).ConfigureAwait(false);
            var socket = Volatile.Read(ref _stateSocket)
                ?? throw new YandexMusicYnisonException("The Ynison state socket is not connected; start RunAsync first.");
            var json = JsonSerializer.Serialize(request, YnisonJson.TypeInfo<PutYnisonStateRequest>());
            RecordFrame("sent", json);
            Raise(FrameSent, json);
            try
            {
                await socket.SendAsync(json, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is WebSocketException or IOException or ObjectDisposedException or InvalidOperationException)
            {
                // The socket died under the command. Callers get one exception type to handle, and the
                // run loop reconnects on its own.
                throw new YandexMusicYnisonException("Sending the Ynison command failed; the connection dropped.", ex);
            }
        }
        finally
        {
            _ = completion.TrySetResult(true);
        }
    }

    /// <summary>Pauses or resumes playback on the active device.</summary>
    /// <param name="paused"><see langword="true"/> to pause, <see langword="false"/> to resume.</param>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    public Task SetPausedAsync(bool paused, CancellationToken cancellationToken = default)
    {
        if (IsV2Active)
        {
            return SendV2PlayerCommandAsync(
                paused ? YnisonV2CommandCodec.CreatePause() : YnisonV2CommandCodec.CreatePlay(),
                null,
                cancellationToken);
        }

        var state = RequireState();
        return SendAsync(
            YnisonRequests.CreateSetPausedRequest(DeviceId, CurrentStatus(RequireStatus(state)), paused),
            cancellationToken);
    }

    /// <summary>Switches the active device to the next track of its queue.</summary>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    public Task NextTrackAsync(CancellationToken cancellationToken = default)
        => StepTrackAsync(delta: 1, cancellationToken);

    /// <summary>Switches the active device to the previous track of its queue.</summary>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    public Task PreviousTrackAsync(CancellationToken cancellationToken = default)
        => PreviousTrackAsync(force: true, cancellationToken);

    /// <summary>Changes the volume of a device of the session.</summary>
    /// <param name="targetDeviceId">The device whose volume changes.</param>
    /// <param name="volume">The new volume in [0.0; 1.0].</param>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    public Task SetVolumeAsync(string targetDeviceId, double volume, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetDeviceId);
        if (IsV2Active)
        {
            return SendV2VolumeAsync(targetDeviceId, volume, cancellationToken);
        }

        return SendAsync(YnisonRequests.CreateSetVolumeRequest(DeviceId, targetDeviceId, volume), cancellationToken);
    }

    /// <summary>Makes another device the active one; it takes over the session's playback.</summary>
    /// <param name="targetDeviceId">The device that should play the sound.</param>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    public Task SetActiveDeviceAsync(string targetDeviceId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetDeviceId);
        if (IsV2Active)
        {
            return SendV2ActiveDeviceAsync(targetDeviceId, cancellationToken);
        }

        return SendAsync(YnisonRequests.CreateSetActiveDeviceRequest(targetDeviceId), cancellationToken);
    }

    /// <summary>
    /// Starts playback of the current track on a device: makes it the active one and resumes. The
    /// new device continues from the session's current progress.
    /// </summary>
    /// <param name="targetDeviceId">The device to start playback on.</param>
    /// <param name="cancellationToken">A token to cancel the command.</param>
    public async Task PlayOnDeviceAsync(string targetDeviceId, CancellationToken cancellationToken = default)
    {
        await SetActiveDeviceAsync(targetDeviceId, cancellationToken).ConfigureAwait(false);

        // Only resume what is actually paused. Sending a redundant resume republishes the playback
        // status, and the device that was already playing answers by flapping its own pause flag.
        var paused = IsV2Active
            ? PlaybackState?.Status.Paused
            : LatestState?.PlayerState?.Status?.Paused;
        if (paused != false)
        {
            await SetPausedAsync(paused: false, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public virtual async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _stopping, 1) == 1)
        {
            return;
        }

        GC.SuppressFinalize(this);
        SetConnectionState(YandexMusic.Ynison.ConnectionState.Disconnected);
        _firstState.TrySetCanceled();

        var sockets = new[] { Volatile.Read(ref _redirectSocket), Volatile.Read(ref _stateSocket) };
        foreach (var socket in sockets)
        {
            if (socket is not null)
            {
                await socket.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    /// <summary>Delivers a diagnostic frame, isolating a failing listener exactly like the state event does.</summary>
    private void Raise(EventHandler<string>? handler, string frame)
    {
        if (handler is null)
        {
            return;
        }

        try
        {
            handler(this, frame);
        }
        catch (Exception ex)
        {
            ListenerError?.Invoke(this, ex);
        }
    }

    private void RaiseConnectionError(Exception error)
    {
        var handler = ConnectionError;
        if (handler is null)
        {
            return;
        }

        try
        {
            handler(this, error);
        }
        catch (Exception ex)
        {
            ListenerError?.Invoke(this, ex);
        }
    }

    private void RaiseStateReceived(PutYnisonStateResponse response)
    {
        var handler = StateReceived;
        if (handler is null)
        {
            return;
        }

        try
        {
            handler(this, response);
        }
        catch (Exception ex)
        {
            ListenerError?.Invoke(this, ex);
        }
    }

    private PutYnisonStateResponse RequireState()
        => LatestState ?? throw new YandexMusicYnisonException(
            "No Ynison state has been received yet; await WaitForStateAsync before sending commands.");

    private static PlayingStatus RequireStatus(PutYnisonStateResponse state)
        => state.PlayerState?.Status
            ?? throw new YandexMusicYnisonException("The Ynison player state carries no playing status.");

    /// <summary>
    /// Brings a frame's playback status up to now. Ynison never pushes progress ticks, so the
    /// position in the latest frame is as old as the frame is; sending it back verbatim publishes a
    /// rewind to the whole session. A playing track has advanced by exactly the time since the frame
    /// arrived, and a paused one has not moved at all.
    /// </summary>
    private PlayingStatus CurrentStatus(PlayingStatus status)
    {
        if (status.Paused)
        {
            return status;
        }

        var elapsed = (long)(TimeSinceLatestState.TotalMilliseconds * (status.PlaybackSpeed is 0 ? 1 : status.PlaybackSpeed));
        var progress = status.ProgressMs + elapsed;
        if (status.DurationMs > 0)
        {
            progress = Math.Min(progress, status.DurationMs);
        }

        return status with { ProgressMs = Math.Max(0, progress) };
    }

    /// <summary>
    /// Faults the first-state promise, and observes the fault: nobody may ever call
    /// <see cref="WaitForStateAsync"/>, and an unobserved promise would surface much later as a
    /// stray <see cref="TaskScheduler.UnobservedTaskException"/>.
    /// </summary>
    private void FailFirstState(Exception exception)
    {
        if (_firstState.TrySetException(exception))
        {
            _ = _firstState.Task.Exception;
        }
    }

}
