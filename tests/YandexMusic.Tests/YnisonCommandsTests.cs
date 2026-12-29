using System.Text.Json;
using YandexMusic.Exceptions;
using YandexMusic.Tests.Infrastructure;
using YandexMusic.Ynison;
using Xunit;

namespace YandexMusic.Tests;

/// <summary>
/// Verifies the protocol-independent Ynison layer: raw-to-public decoding, queue editing helpers,
/// command request shapes, optimistic state updates, unknown-frame tolerance and unknown-field
/// preservation.
/// </summary>
public sealed class YnisonCommandsTests
{
    private const string RedirectFrame =
        """{"host":"ynison-fallback.music.yandex.ru","redirect_ticket":"ticket-1","session_id":"42"}""";

    private const string StateFrame =
        """
        {
          "player_state": {
            "status": {"progress_ms": "42000", "duration_ms": "180000", "paused": false, "playback_speed": 1,
                       "version": {"device_id": "device-a", "version": "77", "timestamp_ms": "1700000000000"}},
            "player_queue": {
              "entity_id": "playlist:1000:123", "entity_type": "PLAYLIST", "current_playable_index": 1,
              "playable_list": [
                {"playable_id": "100", "playable_type": "TRACK", "from": "mysmart", "title": "First"},
                {"playable_id": "200", "album_id_optional": "300", "playable_type": "TRACK", "from": "mysmart", "title": "Second"},
                {"playable_id": "400", "playable_type": "TRACK", "from": "mysmart", "title": "Third"}
              ],
              "options": {"repeat_mode": "NONE"},
              "version": {"device_id": "device-a", "version": "99", "timestamp_ms": "5"},
              "entity_context": "USER_TRACKS"}
          },
          "devices": [
            {"info": {"device_id": "device-a", "title": "Web", "type": "WEB", "app_name": "Web Player"},
             "capabilities": {"can_be_player": true, "can_be_remote_controller": false, "volume_granularity": 100},
             "session": {"id": "777"}, "volume_info": {"volume": 0.6}}
          ],
          "active_device_id_optional": "device-a", "timestamp_ms": "1700000001000", "rid": "abc"
        }
        """;

    [Fact]
    public void DecodeState_BuildsPublicPlaybackModels()
    {
        var raw = JsonSerializer.Deserialize(StateFrame, YnisonJson.TypeInfo<PutYnisonStateResponse>())!;

        var state = YnisonStateMapper.DecodeState(raw, 1_700_000_001_000);

        Assert.Equal(1, state.Queue.CurrentIndex);
        Assert.Equal(3, state.Queue.Items.Count);
        Assert.Equal(SourceType.Playlist, state.Queue.Source!.Type);
        Assert.Equal("playlist:1000:123", state.Queue.Source.Id);
        Assert.Equal(SourceContext.UserTracks, state.Queue.Source.Context);
        Assert.Equal(180_000, state.Status.DurationMs);
        Assert.InRange(state.Status.PositionMs, 42_999, 43_001);
        Assert.Equal("device-a", state.ActiveDevice!.Id);
        Assert.True(state.ActiveDevice.CanBeVolumeControlled);
        Assert.Equal(0.6, state.ActiveDevice.Volume, precision: 4);
        Assert.Equal("200", state.CurrentItem!.Id);
        Assert.Equal("300", state.CurrentItem.AlbumId);
    }

    [Fact]
    public void DecodeQueue_DropsThePreviewRecommendationAndReadsNewSourceFields()
    {
        const string frame =
            """
            {
              "player_state": {
                "player_queue": {
                  "entity_type": "RADIO", "entity_id": "user:onyourwave", "current_playable_index": 0,
                  "playable_list": [
                    {"playable_id": "10", "playable_type": "TRACK", "from": "wave", "title": "Now",
                     "track_info": {"track_source_key": 1, "batch_id_optional": "b1"}},
                    {"playable_id": "20", "playable_type": "TRACK", "from": "wave", "title": "Preview",
                     "track_info": {"track_source_key": 1, "batch_id_optional": "b2"}}
                  ],
                  "queue": {"wave_queue": {
                    "live_playable_index": 0,
                    "recommended_playable_list": [
                      {"playable_id": "20", "playable_type": "TRACK", "from": "wave", "title": "Preview",
                       "track_info": {"track_source_key": 1, "batch_id_optional": "b2"}}
                    ],
                    "entity_options": {
                      "wave_entity_optional": {"session_id": "sess-1", "seeds": ["user:onyourwave", "genre:rock"]},
                      "track_sources": [
                        {"key": 1, "phonoteka_source": {
                          "entity_context": "SIMILAR_TRACKS",
                          "source_track": {"id": "5", "title": "Seed"},
                          "album_id": {"id": "9", "album_type": "ALBUM"}}}
                      ]
                    }
                  }}
                }
              }
            }
            """;
        var raw = JsonSerializer.Deserialize(frame, YnisonJson.TypeInfo<PutYnisonStateResponse>())!;

        var queue = YnisonStateMapper.DecodeQueue(raw.PlayerState!.PlayerQueue);

        Assert.Single(queue.Items);
        Assert.Equal("10", queue.Items[0].Id);
        var wave = queue.Wave!;
        Assert.Equal("sess-1", wave.SessionId);
        Assert.Equal(["user:onyourwave", "genre:rock"], wave.Seeds);
        Assert.Equal("20", Assert.Single(wave.Recommended).Id);

        var roundTrip = YnisonStateMapper.EncodeQueue(queue, "device-x");
        var request = new PutYnisonStateRequest(
            UpdatePlayerState: new UpdatePlayerState(new PlayerState(new PlayingStatus(0, 0, false, 1), roundTrip)));
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(request, YnisonJson.TypeInfo<PutYnisonStateRequest>()));
        var encodedQueue = document.RootElement.GetProperty("update_player_state").GetProperty("player_state").GetProperty("player_queue");
        Assert.Equal(2, encodedQueue.GetProperty("playable_list").GetArrayLength());
        var encodedWave = encodedQueue.GetProperty("queue").GetProperty("wave_queue");
        Assert.Equal(1, encodedWave.GetProperty("recommended_playable_list").GetArrayLength());
        Assert.Equal(
            ["user:onyourwave", "genre:rock"],
            encodedWave.GetProperty("entity_options").GetProperty("wave_entity_optional").GetProperty("seeds")
                .EnumerateArray().Select(e => e.GetString()!).ToArray());
    }

    [Fact]
    public void UnknownFields_SurviveDecodeAndEncode()
    {
        const string frame =
            """
            {"player_state":{"player_queue":{
              "entity_id":"e","entity_type":"PLAYLIST","current_playable_index":0,"future_queue_field":123,
              "playable_list":[{"playable_id":"1","playable_type":"TRACK","from":"f","title":"T","future_playable_field":true}]}}}
            """;
        var raw = JsonSerializer.Deserialize(frame, YnisonJson.TypeInfo<PutYnisonStateResponse>())!;
        var queue = YnisonStateMapper.DecodeQueue(raw.PlayerState!.PlayerQueue);

        var encoded = YnisonStateMapper.EncodeQueue(queue, "me");
        var request = new PutYnisonStateRequest(
            UpdatePlayerState: new UpdatePlayerState(new PlayerState(new PlayingStatus(0, 0, false, 1), encoded)));
        var json = JsonSerializer.Serialize(request, YnisonJson.TypeInfo<PutYnisonStateRequest>());

        Assert.Contains("future_queue_field", json);
        Assert.Contains("future_playable_field", json);
    }

    [Fact]
    public void QueueOps_EditAndShuffle()
    {
        var items = new[]
        {
            new QueueItem { Id = "a" },
            new QueueItem { Id = "b" },
            new QueueItem { Id = "c" },
        };
        var queue = Queue.FromItems(items, currentIndex: 1);

        var shuffled = YnisonQueueOps.SetShuffle(queue, true, new Random(7));
        Assert.Equal(1, shuffled.Shuffle![0]);
        Assert.Equal([0, 1, 2], YnisonQueueOps.GetPlayOrder(shuffled).OrderBy(i => i));

        var inserted = YnisonQueueOps.Insert(queue, [new QueueItem { Id = "x" }], at: 1);
        Assert.Equal(["a", "x", "b", "c"], inserted.Items.Select(i => i.Id));
        Assert.Equal(2, inserted.CurrentIndex);

        var removed = YnisonQueueOps.Remove(inserted, [2]);
        Assert.Equal(["a", "x", "c"], removed.Items.Select(i => i.Id));
        Assert.Equal(2, removed.CurrentIndex);

        var moved = YnisonQueueOps.Move(queue, 0, 2);
        Assert.Equal(["b", "c", "a"], moved.Items.Select(i => i.Id));
        Assert.Equal(0, moved.CurrentIndex);

        Assert.Throws<YandexMusicYnisonQueueBoundaryException>(() => YnisonQueueOps.Remove(queue, [5]));
        Assert.Throws<YandexMusicYnisonUnsupportedException>(() => YnisonQueueOps.Insert(queue with { Type = QueueType.Generative }, []));
    }

    [Fact]
    public void Helpers_ExtrapolateProgressAndFollowShuffle()
    {
        var status = new PlaybackStatus { PositionMs = 1_000, DurationMs = 10_000, Paused = false, TimestampMs = 1_000, Speed = 2.0 };
        Assert.Equal(3_000, YnisonHelpers.GetCurrentProgressMs(status, 2_000));

        var queue = new Queue
        {
            Type = QueueType.Tracks,
            Items = [new QueueItem { Id = "a" }, new QueueItem { Id = "b" }, new QueueItem { Id = "c" }],
            CurrentIndex = 2,
            Shuffle = [2, 0, 1],
            RepeatMode = RepeatMode.None,
        };
        Assert.Equal(0, YnisonQueueNavigation.GetNeighbourIndex(queue, 1)!.Value);
        Assert.Null(YnisonQueueNavigation.GetNeighbourIndex(queue, -1));
    }

    [Fact]
    public async Task SeekAndSpeed_UpdatePlayingStatusOptimistically()
    {
        var stateSocket = new FakeSocket([StateFrame]);
        await using var client = new YnisonClient("token-1", "device-x", null, new FakeSocketFactory([new FakeSocket([RedirectFrame]), stateSocket]));
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var run = Task.Run(() => client.RunAsync(cts.Token));
        _ = await client.WaitForStateAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(ConnectionState.Passive, client.ConnectionState);
        Assert.Contains(Capability.Playback, client.Capabilities);
        Assert.Equal("device-a", client.ActiveDevice!.Id);
        Assert.Equal("200", client.CurrentItem!.Id);

        await client.SeekAsync(5_000);
        using (var seek = JsonDocument.Parse(stateSocket.Sent[^1]))
        {
            var status = seek.RootElement.GetProperty("update_playing_status").GetProperty("playing_status");
            Assert.Equal(5_000, status.GetProperty("progress_ms").GetInt64());
        }

        Assert.InRange(client.PlaybackState!.Status.PositionMs, 5_000, 5_100);

        await client.SetSpeedAsync(1.5);
        Assert.Equal(1.5, client.PlaybackState!.Status.Speed);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.SetSpeedAsync(0));

        await client.DisposeAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task QueueCommands_SendPlayerStateAndKeepOptimisticState()
    {
        var stateSocket = new FakeSocket([StateFrame]);
        await using var client = new YnisonClient("token-1", "device-x", null, new FakeSocketFactory([new FakeSocket([RedirectFrame]), stateSocket]));
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var run = Task.Run(() => client.RunAsync(cts.Token));
        _ = await client.WaitForStateAsync(TimeSpan.FromSeconds(10));

        await client.PlayIndexAsync(0);
        using (var play = JsonDocument.Parse(stateSocket.Sent[^1]))
        {
            var state = play.RootElement.GetProperty("update_player_state").GetProperty("player_state");
            Assert.Equal(0, state.GetProperty("player_queue").GetProperty("current_playable_index").GetInt32());
            Assert.Equal(0, state.GetProperty("status").GetProperty("progress_ms").GetInt64());
        }

        await client.SetRepeatAsync(RepeatMode.All);
        await client.SetShuffleAsync(true);
        Assert.Equal(RepeatMode.All, client.PlaybackState!.Queue.RepeatMode);
        Assert.True(client.PlaybackState.Queue.IsShuffled);

        await client.NextTrackAsync();
        await client.PreviousTrackAsync();
        Assert.Equal(0, client.PlaybackState!.Queue.CurrentIndex);

        await client.AddTracksAsync([new QueueItem { Id = "900", Title = "Added" }]);
        Assert.Equal(4, client.PlaybackState!.Queue.Items.Count);

        await client.RemoveItemsAsync([3]);
        Assert.Equal(3, client.PlaybackState!.Queue.Items.Count);

        await client.MoveItemAsync(0, 2);
        Assert.Equal("100", client.PlaybackState!.Queue.Items[2].Id);

        await client.DisposeAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task PreviousWithoutForce_RewindsALongTrackInsteadOfSwitching()
    {
        var stateSocket = new FakeSocket([StateFrame]);
        await using var client = new YnisonClient("token-1", "device-x", null, new FakeSocketFactory([new FakeSocket([RedirectFrame]), stateSocket]));
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var run = Task.Run(() => client.RunAsync(cts.Token));
        _ = await client.WaitForStateAsync(TimeSpan.FromSeconds(10));

        await client.PreviousTrackAsync(force: false);

        using var command = JsonDocument.Parse(stateSocket.Sent[^1]);
        var status = command.RootElement.GetProperty("update_playing_status").GetProperty("playing_status");
        Assert.Equal(0, status.GetProperty("progress_ms").GetInt64());
        Assert.Equal(1, client.PlaybackState!.Queue.CurrentIndex);

        await client.DisposeAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task StartAsync_UsesQueueProviderAndSendsBuiltQueue()
    {
        var stateSocket = new FakeSocket([StateFrame]);
        var provider = new FakeQueueProvider(Queue.FromItems([new QueueItem { Id = "t1", Title = "T" }]));
        var options = new YnisonClientOptions { QueueProvider = provider };
        await using var client = new YnisonClient("token-1", "device-x", options, new FakeSocketFactory([new FakeSocket([RedirectFrame]), stateSocket]));
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var run = Task.Run(() => client.RunAsync(cts.Token));
        _ = await client.WaitForStateAsync(TimeSpan.FromSeconds(10));

        await client.StartAsync(Source.Album("42"));

        Assert.Equal(SourceType.Album, provider.Source!.Type);
        using var command = JsonDocument.Parse(stateSocket.Sent[^1]);
        var queue = command.RootElement.GetProperty("update_player_state").GetProperty("player_state").GetProperty("player_queue");
        Assert.Equal(0, queue.GetProperty("current_playable_index").GetInt32());
        Assert.Equal("ALBUM", queue.GetProperty("entity_type").GetString());
        Assert.Equal("42", queue.GetProperty("entity_id").GetString());
        Assert.Equal("t1", queue.GetProperty("playable_list")[0].GetProperty("playable_id").GetString());

        await client.DisposeAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task MalformedFrame_IsSkippedAndReported_ThenValidStateArrives()
    {
        var stateSocket = new FakeSocket(["{not valid json", StateFrame]);
        await using var client = new YnisonClient("token-1", "device-x", null, new FakeSocketFactory([new FakeSocket([RedirectFrame]), stateSocket]));
        var errors = new List<Exception>();
        client.Error += (_, error) => errors.Add(error);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var run = Task.Run(() => client.RunAsync(cts.Token));

        var state = await client.WaitForStateAsync(TimeSpan.FromSeconds(10));

        Assert.Equal("abc", state.Rid);
        Assert.Single(errors);
        Assert.NotNull(client.PlaybackState);

        await client.DisposeAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task UpdateToken_IsUsedOnReconnect()
    {
        const string error = """{"error": {"message": "try again", "details": {"ynison-backoff-millis": "0"}}}""";
        var secondRedirect = new FakeSocket([RedirectFrame]);
        var factory = new FakeSocketFactory(
        [
            new FakeSocket([RedirectFrame]), new FakeSocket([error]),
            secondRedirect, new FakeSocket([StateFrame]),
        ]);
        await using var client = new YnisonClient("token-1", "device-x", null, factory);
        client.ConnectionError += (_, _) => client.UpdateToken("token-2");
        var run = Task.Run(() => client.RunAsync(CancellationToken.None));

        _ = await client.WaitForStateAsync(TimeSpan.FromSeconds(10));

        Assert.Equal("OAuth token-2", secondRedirect.Headers!["Authorization"]);

        await client.DisposeAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task FrameRecorder_WritesRedactedFramesWithoutCredentials()
    {
        var path = Path.Combine(Path.GetTempPath(), $"ynison-record-{Guid.NewGuid():N}.jsonl");
        try
        {
            using (var recorder = new YnisonFrameRecorder(path))
            {
                await using (var client = new YnisonClient(
                    "token-1", "device-x", null, new FakeSocketFactory([new FakeSocket([RedirectFrame]), new FakeSocket([StateFrame])])))
                {
                    client.RecordFrames(recorder);
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                    var run = Task.Run(() => client.RunAsync(cts.Token));
                    _ = await client.WaitForStateAsync(TimeSpan.FromSeconds(10));
                    await client.DisposeAsync();
                    await run.WaitAsync(TimeSpan.FromSeconds(10));
                }
            }

            var text = await File.ReadAllTextAsync(path);
            Assert.Contains("\"direction\":\"received\"", text);
            Assert.Contains("\"direction\":\"sent\"", text);
            Assert.DoesNotContain("Second", text);
            Assert.DoesNotContain("device-a", text);
            Assert.DoesNotContain("token-1", text);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private sealed class FakeQueueProvider(Queue queue) : IYnisonQueueProvider
    {
        public Source? Source { get; private set; }

        public Task<Queue> BuildAsync(Source source, StartOptions options, CancellationToken cancellationToken = default)
        {
            Source = source;
            return Task.FromResult(queue);
        }

        public Task<IReadOnlyList<QueueItem>> ExtendAsync(Queue queue, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<QueueItem>>([]);
    }
}
