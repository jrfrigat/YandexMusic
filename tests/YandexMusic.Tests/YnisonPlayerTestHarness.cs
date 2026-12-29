using System.Globalization;
using System.Text.Json.Nodes;
using YandexMusic.Ynison;

namespace YandexMusic.Tests;

internal sealed record TestItem(string Id, string? AlbumId = null, string? BatchId = null, string? Title = null);

internal static class YnisonTestFrames
{
    internal const string Redirect =
        """{"host":"ynison-fallback.music.yandex.ru","redirect_ticket":"ticket-1","session_id":"42"}""";

    internal static string State(
        string activeDeviceId = "player-1",
        bool paused = false,
        long progressMs = 0,
        long durationMs = 10_000,
        double speed = 1.0,
        double playerVolume = 0.5,
        string repeatMode = "NONE",
        IReadOnlyList<TestItem>? items = null,
        int currentIndex = 0,
        string? waveSessionId = null,
        string? waveSeed = "user:onyourwave",
        IReadOnlyList<TestItem>? recommended = null,
        long? timestampMs = null,
        string playableFrom = "test")
    {
        var ts = timestampMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var itemList = items ?? new TestItem[] { new("101"), new("102") };
        var status = new JsonObject
        {
            ["progress_ms"] = progressMs.ToString(CultureInfo.InvariantCulture),
            ["duration_ms"] = durationMs.ToString(CultureInfo.InvariantCulture),
            ["paused"] = paused,
            ["playback_speed"] = speed,
            ["version"] = new JsonObject
            {
                ["device_id"] = "srv",
                ["version"] = "1",
                ["timestamp_ms"] = ts.ToString(CultureInfo.InvariantCulture),
            },
        };

        var playables = new JsonArray();
        foreach (var item in itemList)
        {
            playables.Add(BuildPlayable(item, playableFrom));
        }

        var queue = new JsonObject
        {
            ["entity_id"] = "100:1",
            ["entity_type"] = "PLAYLIST",
            ["current_playable_index"] = currentIndex,
            ["playable_list"] = playables,
            ["options"] = new JsonObject { ["repeat_mode"] = repeatMode },
            ["version"] = new JsonObject
            {
                ["device_id"] = "srv",
                ["version"] = "1",
                ["timestamp_ms"] = ts.ToString(CultureInfo.InvariantCulture),
            },
            ["entity_context"] = "USER_TRACKS",
        };
        if (waveSessionId is not null)
        {
            var recommendedArray = new JsonArray();
            foreach (var item in recommended ?? Array.Empty<TestItem>())
            {
                recommendedArray.Add(BuildPlayable(item, playableFrom));
            }

            var seeds = new JsonArray();
            if (!string.IsNullOrEmpty(waveSeed))
            {
                seeds.Add(waveSeed);
            }

            queue["queue"] = new JsonObject
            {
                ["wave_queue"] = new JsonObject
                {
                    ["live_playable_index"] = currentIndex,
                    ["recommended_playable_list"] = recommendedArray,
                    ["entity_options"] = new JsonObject
                    {
                        ["wave_entity_optional"] = new JsonObject
                        {
                            ["session_id"] = waveSessionId,
                            ["seeds"] = seeds,
                        },
                    },
                },
            };
        }

        var devices = new JsonArray
        {
            new JsonObject
            {
                ["info"] = new JsonObject
                {
                    ["device_id"] = "player-1",
                    ["title"] = "Kitchen",
                    ["type"] = "WEB",
                    ["app_name"] = "test-app",
                },
                ["capabilities"] = new JsonObject
                {
                    ["can_be_player"] = true,
                    ["can_be_remote_controller"] = true,
                    ["volume_granularity"] = 100,
                },
                ["volume_info"] = new JsonObject
                {
                    ["volume"] = playerVolume,
                    ["version"] = new JsonObject
                    {
                        ["device_id"] = "player-1",
                        ["version"] = "2",
                        ["timestamp_ms"] = ts.ToString(CultureInfo.InvariantCulture),
                    },
                },
            },
        };
        if (!string.IsNullOrEmpty(activeDeviceId) && activeDeviceId != "player-1")
        {
            devices.Add(new JsonObject
            {
                ["info"] = new JsonObject
                {
                    ["device_id"] = activeDeviceId,
                    ["title"] = "Phone",
                    ["type"] = "ANDROID",
                    ["app_name"] = "yandex-music",
                },
                ["capabilities"] = new JsonObject
                {
                    ["can_be_player"] = true,
                    ["can_be_remote_controller"] = true,
                    ["volume_granularity"] = 100,
                },
                ["volume_info"] = new JsonObject { ["volume"] = 0.5 },
            });
        }

        var root = new JsonObject
        {
            ["player_state"] = new JsonObject
            {
                ["status"] = status,
                ["player_queue"] = queue,
            },
            ["devices"] = devices,
            ["active_device_id_optional"] = activeDeviceId,
            ["timestamp_ms"] = ts.ToString(CultureInfo.InvariantCulture),
            ["rid"] = "r",
        };
        return root.ToJsonString();
    }

    private static JsonObject BuildPlayable(TestItem item, string playableFrom)
    {
        var playable = new JsonObject
        {
            ["playable_id"] = item.Id,
            ["playable_type"] = "TRACK",
            ["from"] = playableFrom,
            ["title"] = item.Title ?? ("Track " + item.Id),
        };
        if (item.AlbumId is not null)
        {
            playable["album_id_optional"] = item.AlbumId;
        }

        if (item.BatchId is not null)
        {
            playable["track_info"] = new JsonObject
            {
                ["track_source_key"] = 1,
                ["batch_id_optional"] = item.BatchId,
            };
        }

        return playable;
    }
}

internal sealed class PushSocket : IYnisonSocket
{
    private readonly Queue<string?> _incoming = new();
    private readonly object _lock = new();
    private TaskCompletionSource<string?>? _waiting;

    public Uri? Uri { get; private set; }

    public List<string>? Subprotocols { get; private set; }

    public Dictionary<string, string>? Headers { get; private set; }

    public TimeSpan KeepAliveInterval { get; private set; }

    public List<string> Sent { get; } = [];

    public Exception? SendFailure { get; set; }

    public int Closes { get; private set; }

    public PushSocket Push(string? frame)
    {
        lock (_lock)
        {
            if (_waiting is { } waiting)
            {
                _waiting = null;
                waiting.TrySetResult(frame);
            }
            else
            {
                _incoming.Enqueue(frame);
            }
        }

        return this;
    }

    public Task ConnectAsync(
        Uri uri,
        IReadOnlyList<string> subprotocols,
        IReadOnlyDictionary<string, string> headers,
        TimeSpan keepAliveInterval,
        CancellationToken cancellationToken)
    {
        Uri = uri;
        Subprotocols = [.. subprotocols];
        Headers = new Dictionary<string, string>(headers);
        KeepAliveInterval = keepAliveInterval;
        return Task.CompletedTask;
    }

    public Task<string?> ReceiveTextAsync(CancellationToken cancellationToken)
    {
        Task<string?> task;
        lock (_lock)
        {
            if (_incoming.Count > 0)
            {
                task = Task.FromResult(_incoming.Dequeue());
            }
            else
            {
                _waiting = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
                task = _waiting.Task;
            }
        }

        return task.WaitAsync(cancellationToken);
    }

    public Task SendAsync(string message, CancellationToken cancellationToken)
    {
        var failure = SendFailure;
        if (failure is not null)
        {
            throw failure;
        }

        lock (_lock)
        {
            Sent.Add(message);
        }

        return Task.CompletedTask;
    }

    public Task CloseAsync(CancellationToken cancellationToken)
    {
        Closes++;
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        TaskCompletionSource<string?>? waiting;
        lock (_lock)
        {
            waiting = _waiting;
            _waiting = null;
            if (waiting is null)
            {
                _incoming.Enqueue(null);
            }
        }

        waiting?.TrySetResult(null);
        return ValueTask.CompletedTask;
    }
}

internal sealed class PushSocketFactory : IYnisonSocketFactory
{
    private readonly Queue<PushSocket> _sockets;

    internal PushSocketFactory(params PushSocket[] sockets)
    {
        _sockets = new Queue<PushSocket>(sockets);
    }

    public IYnisonSocket Create()
        => _sockets.Count > 0 ? _sockets.Dequeue() : throw new InvalidOperationException("No scripted socket left.");

    public static PushSocket[] Connection(params string?[] frames)
    {
        var redirect = new PushSocket().Push(YnisonTestFrames.Redirect);
        var state = new PushSocket();
        foreach (var frame in frames)
        {
            state.Push(frame);
        }

        return [redirect, state];
    }
}

internal sealed class RecordingHandler : PlayerHandler
{
    private readonly object _lock = new();
    private readonly List<string> _calls = [];
    private readonly List<(QueueItem Item, long PositionMs, bool Paused)> _loads = [];

    public Exception? LoadFailure { get; set; }

    public HashSet<string> FailLoadIds { get; } = new(StringComparer.Ordinal);

    public double LastVolume { get; private set; }

    public double LastSpeed { get; private set; } = 1.0;

    public long LastSeek { get; private set; }

    public List<string> Calls
    {
        get
        {
            lock (_lock)
            {
                return [.. _calls];
            }
        }
    }

    public List<(QueueItem Item, long PositionMs, bool Paused)> Loads
    {
        get
        {
            lock (_lock)
            {
                return [.. _loads];
            }
        }
    }

    public override void Load(QueueItem item, long positionMs, bool paused)
    {
        lock (_lock)
        {
            _calls.Add($"load:{item.Id}:{positionMs}:{paused}");
            _loads.Add((item, positionMs, paused));
        }

        if (LoadFailure is not null)
        {
            throw LoadFailure;
        }

        if (FailLoadIds.Contains(item.Id))
        {
            throw new InvalidOperationException("Cannot load " + item.Id);
        }
    }

    public override void Play()
    {
        lock (_lock)
        {
            _calls.Add("play");
        }
    }

    public override void Pause()
    {
        lock (_lock)
        {
            _calls.Add("pause");
        }
    }

    public override void Seek(long positionMs)
    {
        LastSeek = positionMs;
        lock (_lock)
        {
            _calls.Add($"seek:{positionMs}");
        }
    }

    public override void Stop()
    {
        lock (_lock)
        {
            _calls.Add("stop");
        }
    }

    public override void SetVolume(double volume)
    {
        LastVolume = volume;
        lock (_lock)
        {
            _calls.Add($"volume:{volume}");
        }
    }

    public override void SetSpeed(double speed)
    {
        LastSpeed = speed;
        lock (_lock)
        {
            _calls.Add($"speed:{speed}");
        }
    }
}

internal static class YnisonTestWait
{
    public static async Task UntilAsync(Func<bool> condition, int timeoutMs = 5000)
    {
        var deadline = Environment.TickCount64 + timeoutMs;
        while (!condition())
        {
            if (Environment.TickCount64 >= deadline)
            {
                throw new TimeoutException("The condition was not met in time.");
            }

            await Task.Delay(10).ConfigureAwait(false);
        }
    }
}
