using YandexMusic.Exceptions;

namespace YandexMusic.Ynison;

/// <summary>
/// Holds listening reports until they are delivered. The oldest are displaced when too many
/// accumulate; a new position replaces the pending position of the same track.
/// </summary>
internal sealed class YnisonPlayOutbox
{
    private const int MaxSize = 100;
    internal const double RetryPeriodSeconds = 300.0;
    private readonly List<YnisonPlayDelivery> _deliveries = [];
    private double? _firstFailureSeconds;

    internal int Count => _deliveries.Count;

    internal void Extend(List<YnisonPlayDelivery> deliveries)
    {
        foreach (var delivery in deliveries)
        {
            if (delivery is YnisonProgressDelivery progress)
            {
                DropProgress(progress.TrackId);
            }

            _deliveries.Add(delivery);
        }

        var displaced = _deliveries.Count - MaxSize;
        for (var i = 0; i < displaced; i++)
        {
            Complete(_deliveries[0]);
        }
    }

    internal YnisonPlayDelivery? Peek() => _deliveries.Count > 0 ? _deliveries[0] : null;

    internal void Complete(YnisonPlayDelivery delivery)
    {
        if (ReferenceEquals(Peek(), delivery))
        {
            _firstFailureSeconds = null;
        }

        for (var i = 0; i < _deliveries.Count; i++)
        {
            if (ReferenceEquals(_deliveries[i], delivery))
            {
                _deliveries.RemoveAt(i);
                break;
            }
        }
    }

    internal bool Fail(YnisonPlayDelivery delivery, Exception error, double nowSeconds)
    {
        if (_firstFailureSeconds is null || !ReferenceEquals(Peek(), delivery))
        {
            _firstFailureSeconds = nowSeconds;
        }

        if (IsRetryable(error) && nowSeconds - _firstFailureSeconds.Value < RetryPeriodSeconds)
        {
            return false;
        }

        Complete(delivery);
        return true;
    }

    internal static bool IsRetryable(Exception error)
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
            or System.Net.Sockets.SocketException;
    }

    private void DropProgress(string trackId)
    {
        for (var i = _deliveries.Count - 1; i >= 0; i--)
        {
            if (_deliveries[i] is YnisonProgressDelivery progress
                && string.Equals(progress.TrackId, trackId, StringComparison.Ordinal))
            {
                Complete(_deliveries[i]);
            }
        }
    }
}
