using YandexMusic.Models.Radio;

namespace YandexMusic.Ynison;

/// <summary>
/// Reports what the user listens to: starts and ends of listens, wave feedback and podcast
/// positions. Only catalogue tracks are reported and only while the player's device is playing
/// sound.
/// </summary>
/// <remarks>
/// Reports are disabled until <see cref="Start"/> is called and are opt-in on purpose: they change
/// the account's listening history and recommendations. After a network failure a report is retried
/// for about five minutes; undelivered reports are kept in memory only, up to a hundred, newest
/// replacing the oldest. Stop delivers whatever is pending on a best-effort basis.
/// </remarks>
public sealed class PlayReporter : IDisposable, IAsyncDisposable
{
    private const double LoopIntervalSeconds = 5.0;
    private readonly IYandexMusicClient _client;
    private readonly YnisonPlayer _player;
    private readonly string _from;
    private readonly Func<long> _clockMs;
    private readonly Func<double> _monotonicSeconds;
    private readonly bool _runBackgroundLoop;
    private readonly object _lock = new();
    private readonly Dictionary<string, bool> _remembered = new(StringComparer.Ordinal);
    private readonly HashSet<string> _waveIds = new(StringComparer.Ordinal);

    private YnisonPlayTracker _tracker;
    private YnisonPlayOutbox _outbox = new();
    private double _retryAtSeconds;
    private TaskCompletionSource<bool>? _wake;
    private Task? _loopTask;
    private bool _isRunning;
    private bool _isStopping;

    /// <summary>Creates a disabled reporter.</summary>
    /// <param name="client">The Yandex Music client of the same account as the player.</param>
    /// <param name="player">The player whose playback is reported.</param>
    /// <param name="from">Where playback was started from when the queue does not say.</param>
    public PlayReporter(IYandexMusicClient client, YnisonPlayer player, string from = "dotnet-sdk")
        : this(client, player, from, DefaultClockMs, DefaultMonotonicSeconds, runBackgroundLoop: true)
    {
    }

    internal PlayReporter(
        IYandexMusicClient client,
        YnisonPlayer player,
        string from,
        Func<long> clockMs,
        Func<double> monotonicSeconds,
        bool runBackgroundLoop)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(player);
        ArgumentException.ThrowIfNullOrWhiteSpace(from);
        ArgumentNullException.ThrowIfNull(clockMs);
        ArgumentNullException.ThrowIfNull(monotonicSeconds);

        _client = client;
        _player = player;
        _from = from;
        _clockMs = clockMs;
        _monotonicSeconds = monotonicSeconds;
        _runBackgroundLoop = runBackgroundLoop;
        _tracker = new YnisonPlayTracker(NewPlayId, clockMs());
    }

    /// <summary>Whether the reporter is enabled.</summary>
    public bool IsRunning
    {
        get
        {
            lock (_lock)
            {
                return _isRunning;
            }
        }
    }

    /// <summary>Number of reports waiting for delivery.</summary>
    internal int PendingCount
    {
        get
        {
            lock (_lock)
            {
                return _outbox.Count;
            }
        }
    }

    /// <summary>Enables reporting. A repeated call does nothing.</summary>
    public void Start()
    {
        lock (_lock)
        {
            if (_isRunning)
            {
                return;
            }

            _isRunning = true;
            _isStopping = false;
            _tracker = new YnisonPlayTracker(NewPlayId, _clockMs());
            _outbox = new YnisonPlayOutbox();
            _retryAtSeconds = 0;
            Volatile.Write(ref _wake, new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously));
            _player.PlaybackChanged += OnPlayerPlaybackChanged;
            _player.ActiveDeviceChanged += OnPlayerActiveDeviceChanged;
            _player.Finished += OnPlayerFinished;
            _player.Measured += OnPlayerMeasured;
            if (_runBackgroundLoop)
            {
                _loopTask = Task.Run(RunLoopAsync, CancellationToken.None);
            }
        }
    }

    /// <summary>
    /// Disables reporting. The current listening ends, pending reports are delivered best-effort
    /// and pending wave/position state is dropped.
    /// </summary>
    public void Stop()
    {
        Task? loopTask;
        lock (_lock)
        {
            if (!_isRunning)
            {
                return;
            }

            _isRunning = false;
            _isStopping = true;
            _player.PlaybackChanged -= OnPlayerPlaybackChanged;
            _player.ActiveDeviceChanged -= OnPlayerActiveDeviceChanged;
            _player.Finished -= OnPlayerFinished;
            _player.Measured -= OnPlayerMeasured;
            loopTask = _loopTask;
            _loopTask = null;
        }

        Wake();
        if (loopTask is not null)
        {
            try
            {
                loopTask.GetAwaiter().GetResult();
            }
            catch (OperationCanceledException)
            {
            }

            Volatile.Write(ref _wake, null);
            return;
        }

        PollState();
        Interrupt();
        DeliverAllAsync(CancellationToken.None).GetAwaiter().GetResult();
        Volatile.Write(ref _wake, null);
    }

    /// <summary>Enables reporting and keeps it running until the token is cancelled.</summary>
    /// <param name="cancellationToken">A token that stops reporting.</param>
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        Start();
        try
        {
            await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        finally
        {
            Stop();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Stop();
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }

    internal void PollForTest() => PollState();

    internal void InterruptForTest() => Interrupt();

    internal Task DeliverForTestAsync(bool resetRetry = false)
    {
        if (resetRetry)
        {
            lock (_lock)
            {
                _retryAtSeconds = 0;
            }
        }

        return DeliverAllAsync(CancellationToken.None);
    }

    private void OnPlayerPlaybackChanged(object? sender, PlaybackState state)
    {
        var timestampMs = state.Status.TimestampMs;
        var atMs = timestampMs > 0 ? timestampMs : _clockMs();
        var isActive = string.Equals(state.ActiveDeviceId, _player.DeviceId, StringComparison.Ordinal);
        Record(() => _tracker.Observe(state, isActive, atMs));
        Wake();
    }

    private void OnPlayerActiveDeviceChanged(object? sender, PlaybackDevice? device)
    {
        if (device is null || !string.Equals(device.Id, _player.DeviceId, StringComparison.Ordinal))
        {
            Interrupt();
        }

        Wake();
    }

    private void OnPlayerFinished(object? sender, PlaybackState state)
    {
        Record(() => _tracker.Finish(state, _clockMs()));
        Wake();
    }

    private void OnPlayerMeasured(object? sender, PlaybackMeasuredEventArgs args)
    {
        Record(() => _tracker.Measure(args.Previous, args.Current, _clockMs()));
    }

    private void PollState()
    {
        var state = _player.PlaybackState ?? new PlaybackState();
        var isActive = _player.IsActive;
        Record(() => _tracker.Poll(state, isActive, _clockMs()));
    }

    private void Interrupt() => Record(() => _tracker.Interrupt(_clockMs()));

    private void Record(Func<List<YnisonPlayEvent>> getEvents)
    {
        try
        {
            lock (_lock)
            {
                Store(getEvents());
            }
        }
        catch (Exception)
        {
            // A tracker failure must not break playback; the listening is simply not reported.
        }
    }

    private void Store(List<YnisonPlayEvent> events)
    {
        foreach (var playEvent in events)
        {
            var wave = playEvent.Play.Queue.Wave;
            var isWaveStarted = wave is not null && _waveIds.Contains(wave.SessionId);
            _outbox.Extend(YnisonPlayReports.MakeDeliveries(playEvent, _from, isWaveStarted));
            if (wave is not null && playEvent.Play.Item.BatchId is not null)
            {
                _waveIds.Add(wave.SessionId);
            }
        }
    }

    private async Task RunLoopAsync()
    {
        while (!Volatile.Read(ref _isStopping))
        {
            PollState();
            if (GetRetryDelay() <= 0)
            {
                await DeliverAllAsync(CancellationToken.None).ConfigureAwait(false);
            }

            if (Volatile.Read(ref _isStopping))
            {
                break;
            }

            await WaitForWakeAsync().ConfigureAwait(false);
        }

        PollState();
        Interrupt();
        await DeliverAllAsync(CancellationToken.None).ConfigureAwait(false);
    }

    private async Task DeliverAllAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            var delivery = Peek();
            if (delivery is null)
            {
                return;
            }

            try
            {
                await DeliverAsync(delivery, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                if (!Fail(delivery, ex))
                {
                    return;
                }

                continue;
            }

            Complete(delivery);
        }
    }

    private async Task DeliverAsync(YnisonPlayDelivery delivery, CancellationToken cancellationToken)
    {
        if (delivery is YnisonPlayDeliveryReport playReport)
        {
            _ = await _client.Tracks
                .SendPlaysAsync(playReport.Play, clientNow: null, cancellationToken)
                .ConfigureAwait(false);
        }
        else if (delivery is YnisonFeedbackDelivery feedback)
        {
            _ = await _client.RadioSessions
                .SendFeedbackAsync(
                    feedback.SessionId,
                    new SessionFeedback
                    {
                        Event = feedback.Event,
                        BatchId = feedback.BatchId,
                        From = feedback.From,
                    },
                    cancellationToken)
                .ConfigureAwait(false);
        }
        else if (delivery is YnisonProgressDelivery progress)
        {
            await SaveProgressAsync(progress, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task SaveProgressAsync(YnisonProgressDelivery progress, CancellationToken cancellationToken)
    {
        var remembered = GetRemembered(progress.TrackId);
        if (remembered is null)
        {
            var tracks = await _client.Tracks
                .GetManyAsync(new[] { progress.TrackId }, cancellationToken)
                .ConfigureAwait(false);
            remembered = tracks.Any(track => track.RememberPosition);
            lock (_lock)
            {
                _remembered[progress.TrackId] = remembered.Value;
            }
        }

        if (!remembered.Value)
        {
            return;
        }

        _ = await _client.StreamsProgress
            .SaveCurrentAsync(
                progress.TrackId,
                progress.PositionSec,
                progress.DurationSec,
                finished: progress.IsFinished,
                timestamp: progress.Timestamp,
                cancellationToken)
            .ConfigureAwait(false);
    }

    private bool? GetRemembered(string trackId)
    {
        lock (_lock)
        {
            return _remembered.TryGetValue(trackId, out var remembered) ? remembered : null;
        }
    }

    private YnisonPlayDelivery? Peek()
    {
        lock (_lock)
        {
            return _outbox.Peek();
        }
    }

    private void Complete(YnisonPlayDelivery delivery)
    {
        lock (_lock)
        {
            _outbox.Complete(delivery);
        }
    }

    private bool Fail(YnisonPlayDelivery delivery, Exception error)
    {
        var now = _monotonicSeconds();
        lock (_lock)
        {
            var dropped = _outbox.Fail(delivery, error, now);
            if (!dropped)
            {
                _retryAtSeconds = now + LoopIntervalSeconds;
            }

            return dropped;
        }
    }

    private double GetRetryDelay()
    {
        lock (_lock)
        {
            return Math.Max(0, _retryAtSeconds - _monotonicSeconds());
        }
    }

    private double GetWaitSeconds()
    {
        var delay = GetRetryDelay();
        return delay > 0 ? Math.Min(delay, LoopIntervalSeconds) : LoopIntervalSeconds;
    }

    private async Task WaitForWakeAsync()
    {
        var wake = Volatile.Read(ref _wake);
        if (wake is null)
        {
            return;
        }

        var delay = Task.Delay(TimeSpan.FromSeconds(GetWaitSeconds()));
        _ = await Task.WhenAny(wake.Task, delay).ConfigureAwait(false);
        if (ReferenceEquals(Volatile.Read(ref _wake), wake))
        {
            Volatile.Write(
                ref _wake,
                new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously));
        }
    }

    private void Wake() => _ = Volatile.Read(ref _wake)?.TrySetResult(true);

    private static string NewPlayId() => Guid.NewGuid().ToString();

    private static long DefaultClockMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    private static double DefaultMonotonicSeconds()
        => (double)System.Diagnostics.Stopwatch.GetTimestamp() / System.Diagnostics.Stopwatch.Frequency;
}
