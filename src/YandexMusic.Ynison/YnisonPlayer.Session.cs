using YandexMusic.Exceptions;

namespace YandexMusic.Ynison;

/// <summary>Per-connection session parameters of the player.</summary>
public partial class YnisonPlayer
{
    /// <inheritdoc />
    protected override Task OnStateSocketConnectedAsync(CancellationToken cancellationToken)
        => SendMuteEventsIfPassiveAsync(cancellationToken);

    private Task SendMuteEventsIfPassiveAsync(CancellationToken cancellationToken)
    {
        if (!_settings.MuteEventsIfPassive || IsActive || !IsStateSocketConnected)
        {
            return Task.CompletedTask;
        }

        return SendMuteEventsBestEffortAsync(cancellationToken);
    }

    private void ScheduleMuteEventsOnPassive()
    {
        if (!_settings.MuteEventsIfPassive || !IsStateSocketConnected)
        {
            return;
        }

        Forget(SendMuteEventsBestEffortAsync(CancellationToken.None));
    }

    private async Task SendMuteEventsBestEffortAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (IsV2Active)
            {
                var request = YnisonV2Protocol.CreateRequest(new V2PutYnisonStateRequest
                {
                    SessionParamsCommand = new V2SessionParamsCommand
                    {
                        MuteEventsIfPassive = true,
                        ConnectionType = YnisonV2Protocol.ConnectionTypeName(_device.ConnectionType),
                    },
                });
                await SendV2RequestAsync(request, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                var request = YnisonRequests.StampRequest(
                    new PutYnisonStateRequest(UpdateSessionParams: new UpdateSessionParams(true)));
                await SendRequestRawAsync(request, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (YandexMusicYnisonException)
        {
            // The flag is best-effort: an unavailable socket or a disconnect just drops it; the
            // next connection sends it again.
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
        }
    }
}
