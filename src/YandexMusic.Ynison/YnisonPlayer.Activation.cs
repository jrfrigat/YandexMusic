using YandexMusic.Exceptions;

namespace YandexMusic.Ynison;

/// <summary>Taking and releasing the active (sound-playing) role of the session.</summary>
public partial class YnisonPlayer
{
    /// <summary>
    /// Asks the server to make this device active. When the server confirms the change, the current
    /// item is loaded through <see cref="PlayerHandler.Load"/>. The wait is bounded to five seconds;
    /// on timeout a <see cref="YandexMusicYnisonTimeoutException"/> is raised through
    /// <see cref="YnisonClient.Error"/> and the device remains passive.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the wait.</param>
    /// <exception cref="YandexMusicYnisonUnsupportedException">The device is configured as a remote control only.</exception>
    /// <exception cref="YandexMusicYnisonConnectionClosedException">The state socket is not connected.</exception>
    public async Task ActivateAsync(CancellationToken cancellationToken = default)
    {
        if (!_device.CanBePlayer || _device.ConnectionType == ConnectionType.Spectator)
        {
            throw new YandexMusicYnisonUnsupportedException(
                "This device is connected as a remote control and cannot play sound.");
        }

        TaskCompletionSource<bool> waiter;
        lock (_sync)
        {
            if (_isActive)
            {
                return;
            }

            if (!IsStateSocketConnected)
            {
                throw new YandexMusicYnisonConnectionClosedException(
                    "There is no Ynison connection to activate this device.");
            }

            var created = _activationWaiter
                ?? new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            _activationWaiter = created;
            waiter = created;
        }

        var request = YnisonRequests.StampRequest(
            new PutYnisonStateRequest(UpdateActiveDevice: new UpdateActiveDevice(DeviceId)));
        try
        {
            if (IsV2Active)
            {
                await SendV2ActiveDeviceAsync(DeviceId, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                await SendRequestRawAsync(request, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (YandexMusicYnisonException ex)
        {
            ClearActivationWaiter(waiter);
            waiter.TrySetResult(false);
            throw new YandexMusicYnisonConnectionClosedException(
                "Sending the activation request failed; the connection dropped.",
                ex);
        }
        catch
        {
            ClearActivationWaiter(waiter);
            throw;
        }

        try
        {
            _ = await waiter.Task.WaitAsync(_activationTimeout, cancellationToken).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            ClearActivationWaiter(waiter);
            RaiseError(new YandexMusicYnisonTimeoutException(
                "The Ynison server did not confirm activation within 5 seconds."));
        }
        catch (OperationCanceledException)
        {
            ClearActivationWaiter(waiter);
            throw;
        }
    }

    /// <summary>
    /// Pauses playback and gives up the active role. When the server confirms that another device
    /// (or none) is active, <see cref="PlayerHandler.Stop"/> is called and the device becomes passive.
    /// If the server does not answer within five seconds a <see cref="YandexMusicYnisonTimeoutException"/>
    /// is raised through <see cref="YnisonClient.Error"/> and the device stays active and paused; a
    /// repeated call sends the request again. Calling it on a passive or disconnected device does nothing.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the wait.</param>
    /// <exception cref="YandexMusicYnisonConnectionClosedException">The state socket is not connected while active.</exception>
    public async Task ReleaseAsync(CancellationToken cancellationToken = default)
    {
        TaskCompletionSource<bool> waiter;
        lock (_sync)
        {
            if (!_isActive)
            {
                if (_activationWaiter is { } pendingActivation)
                {
                    _activationWaiter = null;
                    pendingActivation.TrySetResult(false);
                }

                return;
            }

            if (_releaseWaiter is not null)
            {
                return;
            }

            if (!IsStateSocketConnected)
            {
                throw new YandexMusicYnisonConnectionClosedException(
                    "There is no Ynison connection to release this device.");
            }

            var created = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            _releaseWaiter = created;
            waiter = created;
        }

        var state = PlaybackState;
        if (state is { CurrentItem: not null, Status.Paused: false })
        {
            var now = NowMs();
            var status = state.Status with
            {
                PositionMs = state.Status.GetPositionMs(now),
                TimestampMs = now,
                Paused = true,
            };
            try
            {
                if (IsV2Active)
                {
                    var v2Status = PrepareV2StatusReport(status, publish: true);
                    await SendV2ReportBestEffortAsync(v2Status, cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    await SendAsync(BuildStatusRequest(status), cancellationToken).ConfigureAwait(false);
                }
            }
            catch (YandexMusicYnisonException)
            {
                // The best-effort send of the active device is handled below.
            }
        }

        var releaseRequest = YnisonRequests.StampRequest(
            new PutYnisonStateRequest(UpdateActiveDevice: new UpdateActiveDevice(null)));
        try
        {
            if (IsV2Active)
            {
                await SendV2ActiveDeviceAsync(null, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                await SendRequestRawAsync(releaseRequest, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (YandexMusicYnisonException)
        {
            // On reconnect the connect request claims the device as inactive while a release is
            // pending, so the server confirms it then.
        }

        try
        {
            _ = await waiter.Task.WaitAsync(_activationTimeout, cancellationToken).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            ClearReleaseWaiter(waiter);
            RaiseError(new YandexMusicYnisonTimeoutException(
                "The Ynison server did not confirm release within 5 seconds."));
        }
        catch (OperationCanceledException)
        {
            ClearReleaseWaiter(waiter);
            throw;
        }
    }

    private void ClearActivationWaiter(TaskCompletionSource<bool> waiter)
    {
        lock (_sync)
        {
            if (ReferenceEquals(_activationWaiter, waiter))
            {
                _activationWaiter = null;
            }
        }
    }

    private void ClearReleaseWaiter(TaskCompletionSource<bool> waiter)
    {
        lock (_sync)
        {
            if (ReferenceEquals(_releaseWaiter, waiter))
            {
                _releaseWaiter = null;
            }
        }
    }
}
