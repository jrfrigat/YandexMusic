using YandexMusic.Exceptions;

namespace YandexMusic.Ynison;

/// <summary>Wave continuation: requesting recommendations and applying them to the queue.</summary>
public partial class YnisonPlayer
{
    private void MaybeStartPrefetchExtension()
    {
        Queue? queue = null;
        lock (_sync)
        {
            if (!_isActive)
            {
                return;
            }

            var state = PlaybackState;
            if (state?.Queue is not { Wave: not null } current
                || _playerOptions.QueueProvider is null
                || current.Wave.Recommended.Count > 0
                || YnisonQueueOps.FindNeighbour(current, 1) is not null)
            {
                return;
            }

            if (_extendingQueue is not null && SameQueueIdentity(_extendingQueue, current))
            {
                return;
            }

            queue = current;
        }

        EnsureExtension(queue);
    }

    private void EnsureExtension(Queue queue)
    {
        var provider = _playerOptions.QueueProvider;
        if (provider is null || queue.Wave is null)
        {
            return;
        }

        lock (_sync)
        {
            if (!_isActive)
            {
                return;
            }

            if (_extendingQueue is not null && SameQueueIdentity(_extendingQueue, queue))
            {
                return;
            }

            CancelExtensionLocked(clearWaiting: false);
            var cts = new CancellationTokenSource();
            _extensionCts = cts;
            _extendingQueue = queue;
            _extensionTask = Task.Run(
                async () =>
                {
                    try
                    {
                        await RunExtensionAsync(queue, provider, cts.Token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (cts.IsCancellationRequested)
                    {
                    }
                    catch (Exception ex)
                    {
                        RaiseError(ex);
                    }
                },
                CancellationToken.None);
        }
    }

    private async Task RunExtensionAsync(Queue requested, IYnisonQueueProvider provider, CancellationToken cancellationToken)
    {
        var failures = 0;
        while (!cancellationToken.IsCancellationRequested)
        {
            if (failures > 0)
            {
                var seconds = Math.Min(Math.Pow(2, failures - 1), MaxExtensionDelaySeconds);
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(seconds), cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }

            lock (_sync)
            {
                if (!IsExtensionCurrentLocked(requested))
                {
                    return;
                }
            }

            IReadOnlyList<QueueItem> items;
            try
            {
                items = await provider.ExtendAsync(requested, cancellationToken).ConfigureAwait(false) ?? Array.Empty<QueueItem>();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return;
                }

                RaiseError(new YandexMusicYnisonException(
                    $"Extending the wave queue failed: {ex.Message}",
                    ex));

                if (!IsRetryableExtensionError(ex))
                {
                    await ApplyExtensionAsync(requested, []).ConfigureAwait(false);
                    return;
                }

                var finishStarved = false;
                var shouldRetry = false;
                lock (_sync)
                {
                    if (!IsExtensionCurrentLocked(requested))
                    {
                        return;
                    }

                    if (_pendingAdvance != PendingAdvance.None)
                    {
                        _pendingAdvance = PendingAdvance.None;
                        finishStarved = true;
                    }

                    var starvedAt = _starvedAtMs;
                    var isPaused = !finishStarved && PlaybackState?.Status.Paused == true && starvedAt is null;
                    var isExpired = starvedAt is long moment && NowMs() - moment >= ExtensionTimeoutMs;
                    if (isPaused || isExpired)
                    {
                        _extendingQueue = null;
                    }
                    else
                    {
                        shouldRetry = true;
                    }
                }

                if (finishStarved)
                {
                    FinishQueue(isStarved: true);
                }

                if (!shouldRetry)
                {
                    return;
                }

                failures++;
                continue;
            }

            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            await ApplyExtensionAsync(requested, items).ConfigureAwait(false);
            return;
        }
    }

    private async Task ApplyExtensionAsync(Queue requested, IReadOnlyList<QueueItem> items)
    {
        Queue? withRecommendations = null;
        PlaybackState? state = null;
        var pending = PendingAdvance.None;
        var starved = false;
        lock (_sync)
        {
            if (_extendingQueue is null || !SameQueueIdentity(_extendingQueue, requested))
            {
                return;
            }

            _extendingQueue = null;
            pending = _pendingAdvance;
            _pendingAdvance = PendingAdvance.None;
            starved = _starvedAtMs is not null;
            if (!_isActive)
            {
                _starvedAtMs = null;
                return;
            }

            var current = PlaybackState;
            if (current is null)
            {
                return;
            }

            state = current;
            _starvedAtMs = null;
            if (SameQueueIdentity(current.Queue, requested))
            {
                var isFinished = pending != PendingAdvance.None || starved;
                withRecommendations = YnisonQueueOps.AddRecommendations(current.Queue, items, isFinished);
            }
        }

        if (state is null)
        {
            return;
        }

        if (withRecommendations is not null && !ReferenceEquals(withRecommendations, state.Queue))
        {
            var status = FreezeStatus(state.Status, NowMs());
            await CommitQueueStateAsync(withRecommendations, status, reload: false, suppressHandler: true, CancellationToken.None)
                .ConfigureAwait(false);
        }

        if (pending == PendingAdvance.None && !starved)
        {
            return;
        }

        var queueNow = withRecommendations ?? state.Queue;
        var hasNext = YnisonQueueOps.HasRecommendation(queueNow)
            || YnisonQueueOps.FindNeighbour(queueNow, 1, wrap: queueNow.RepeatMode == RepeatMode.All) is not null;
        if (!hasNext)
        {
            FinishQueue(isStarved: true);
            return;
        }

        var natural = starved || pending == PendingAdvance.Natural;
        await AdvanceAsync(natural, CancellationToken.None).ConfigureAwait(false);
    }

    private bool IsExtensionCurrentLocked(Queue requested)
    {
        if (!_isActive
            || _extendingQueue is null
            || !SameQueueIdentity(_extendingQueue, requested))
        {
            return false;
        }

        var current = PlaybackState;
        return current is not null && SameQueueIdentity(current.Queue, requested);
    }

    private static bool SameQueueIdentity(Queue first, Queue second)
    {
        if (!string.Equals(first.Wave?.SessionId, second.Wave?.SessionId, StringComparison.Ordinal)
            || first.Source?.Type != second.Source?.Type
            || !string.Equals(first.Source?.Id, second.Source?.Id, StringComparison.Ordinal)
            || first.CurrentIndex != second.CurrentIndex
            || first.Items.Count != second.Items.Count)
        {
            return false;
        }

        for (var i = 0; i < first.Items.Count; i++)
        {
            if (!first.Items[i].SameItem(second.Items[i]))
            {
                return false;
            }
        }

        return true;
    }

    private void CancelExtension(bool clearWaiting)
    {
        lock (_sync)
        {
            CancelExtensionLocked(clearWaiting);
        }
    }

    private void CancelExtensionLocked(bool clearWaiting)
    {
        var cts = _extensionCts;
        _extensionCts = null;
        _extendingQueue = null;
        cts?.Cancel();
        if (clearWaiting)
        {
            _pendingAdvance = PendingAdvance.None;
            _starvedAtMs = null;
        }
    }

    private static bool IsRetryableExtensionError(Exception error)
    {
        if (error is YandexMusicApiException api)
        {
            var status = (int)api.StatusCode;
            return status is not (400 or 401 or 403 or 404);
        }

        if (error is YandexMusicAuthenticationException or YandexMusicSerializationException)
        {
            return false;
        }

        return error is HttpRequestException
            or IOException
            or TimeoutException
            or OperationCanceledException
            or System.Net.Sockets.SocketException
            or YandexMusicYnisonException;
    }
}
