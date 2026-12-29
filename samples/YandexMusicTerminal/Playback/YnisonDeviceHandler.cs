using YandexMusicTerminal.Catalog;
using YandexMusic.Ynison;

namespace YandexMusicTerminal.Playback;

/// <summary>
/// Plays the sound of a <see cref="YnisonPlayer"/> through the sample's audio backend. The player
/// calls these methods when the session's queue changes; the screen reports progress and natural
/// finishes back to the player.
/// </summary>
public sealed class YnisonDeviceHandler : PlayerHandler, IAsyncDisposable
{
    private readonly IMusicCatalog _catalog;
    private readonly IAudioPlayer _player;
    private readonly Lock _gate = new();
    private QueueItem? _current;
    private bool _finishedReported;

    /// <summary>Creates a handler over a dedicated audio backend.</summary>
    /// <param name="catalog">Resolves stream URLs for the tracks of the session queue.</param>
    /// <param name="player">The audio backend that produces the sound.</param>
    public YnisonDeviceHandler(IMusicCatalog catalog, IAudioPlayer player)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(player);
        _catalog = catalog;
        _player = player;
    }

    /// <summary>The queue item currently loaded into the audio backend, if any.</summary>
    public QueueItem? CurrentItem
    {
        get
        {
            lock (_gate)
            {
                return _current;
            }
        }
    }

    /// <summary>The current state of the audio backend.</summary>
    public PlaybackState AudioState => _player.State;

    /// <summary>The current playback position reported by the audio backend.</summary>
    public TimeSpan Position => _player.Position;

    /// <summary>The duration of the loaded track, when the backend knows it.</summary>
    public TimeSpan Duration => _player.Duration;

    /// <inheritdoc />
    public override void Load(QueueItem item, long positionMs, bool paused)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.Type is not ItemType.Track)
        {
            throw new NotSupportedException($"The terminal player cannot play {item.Type} items from the session.");
        }

        var playback = new PlaybackItem(
            item.Id,
            string.IsNullOrEmpty(item.Title) ? item.Id : item.Title,
            string.Empty,
            TimeSpan.FromMilliseconds(item.DurationMs),
            ct => _catalog.ResolveStreamUrlAsync(item.Id, ct),
            new PlaybackOrigin(item.Source?.Analytics.From is { Length: > 0 } from ? from : "ynison", item.AlbumId),
            ct => _catalog.ResolveFallbackStreamUrlAsync(item.Id, ct));

        lock (_gate)
        {
            _current = null;
            _finishedReported = true;
        }

        // The handler contract is synchronous; LoadAsync finishes before the first block is decoded
        // and the UI loop keeps running on its own thread.
        _player.LoadAsync(playback, CancellationToken.None).GetAwaiter().GetResult();
        lock (_gate)
        {
            _current = item;
            _finishedReported = false;
        }

        _player.Play();
        if (positionMs > 0)
        {
            _player.Seek(TimeSpan.FromMilliseconds(positionMs));
        }

        if (paused)
        {
            _player.Pause();
        }
    }

    /// <inheritdoc />
    public override void Play()
    {
        if (_player.State == PlaybackState.Paused)
        {
            _player.Resume();
        }
        else
        {
            _player.Play();
        }
    }

    /// <inheritdoc />
    public override void Pause() => _player.Pause();

    /// <inheritdoc />
    public override void Seek(long positionMs) => _player.Seek(TimeSpan.FromMilliseconds(positionMs));

    /// <inheritdoc />
    public override void Stop()
    {
        lock (_gate)
        {
            _current = null;
            _finishedReported = true;
        }

        _player.Stop();
    }

    /// <inheritdoc />
    public override void SetVolume(double volume) => _player.Volume = (int)Math.Round(Math.Clamp(volume, 0, 1) * 100);

    /// <inheritdoc />
    public override void SetSpeed(double speed)
    {
        // Media Foundation plays at 1x; the player keeps its own speed state in sync regardless.
    }

    /// <summary>
    /// Returns the item that reached its natural end once, so the screen can tell the player that
    /// the track finished without reporting the same finish twice.
    /// </summary>
    /// <returns>The finished item, or <see langword="null"/> while nothing new has finished.</returns>
    public QueueItem? TakeFinished()
    {
        lock (_gate)
        {
            if (_current is null || _finishedReported || _player.State != PlaybackState.Ended)
            {
                return null;
            }

            _finishedReported = true;
            return _current;
        }
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _player.DisposeAsync();
}
