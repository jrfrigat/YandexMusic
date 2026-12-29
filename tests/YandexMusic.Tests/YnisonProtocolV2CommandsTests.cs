using System.Text.Json;
using YandexMusic.Exceptions;
using YandexMusic.Tests.Infrastructure;
using YandexMusic.Ynison;
using Xunit;

namespace YandexMusic.Tests;

/// <summary>
/// Verifies protocol v2 command wire shapes, start requests, unsupported actions and server-driven
/// fallback from v2 to v1.
/// </summary>
public sealed class YnisonProtocolV2CommandsTests
{
    private static readonly int[] RemovedIndices = [2, 0, 2];
    private static readonly int[] ExpectedRemainingIndices = [0, 2];

    [Fact]
    public async Task RemoteCommands_EncodeV2PlayerCommandsWithExpectedRevision()
    {
        var redirect = new FakeSocket([YnisonProtocolV2TestData.Redirect]);
        var state = new FakeSocket([YnisonProtocolV2TestData.FullStateFrame]);
        await using var client = CreateClient(new FakeSocketFactory([redirect, state]));
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var run = Task.Run(() => client.RunAsync(cts.Token));
        _ = await client.WaitForStateAsync(TimeSpan.FromSeconds(10));

        await client.PauseAsync();
        var pause = PlayerCommand(state);
        Assert.True(pause.TryGetProperty("pause", out var pauseValue));
        Assert.Empty(pauseValue.EnumerateObject());
        Assert.Equal("rev-1", pause.GetProperty("expected_revision").GetString());

        await client.PlayAsync();
        Assert.True(PlayerCommand(state).TryGetProperty("play", out _));

        await client.NextTrackAsync();
        Assert.True(PlayerCommand(state).TryGetProperty("next", out _));

        await client.PreviousTrackAsync(force: false);
        var prevNoForce = PlayerCommand(state);
        Assert.False(prevNoForce.GetProperty("prev").GetProperty("force").GetBoolean());
        Assert.Equal("rev-1", prevNoForce.GetProperty("expected_revision").GetString());

        await client.PreviousTrackAsync(force: true);
        Assert.True(PlayerCommand(state).GetProperty("prev").GetProperty("force").GetBoolean());

        await client.SeekAsync(42_000);
        var seek = PlayerCommand(state);
        Assert.Equal("42000", seek.GetProperty("seek").GetProperty("position_ms").GetString());

        await client.SetRepeatAsync(RepeatMode.One);
        Assert.Equal(
            "REPEAT_MODE_ONE",
            PlayerCommand(state).GetProperty("set_repeat_mode").GetProperty("repeat_mode").GetString());

        await client.SetShuffleAsync(true);
        Assert.Equal(
            "SHUFFLE_MODE_ON",
            PlayerCommand(state).GetProperty("set_shuffle_mode").GetProperty("shuffle_mode").GetString());

        await client.SetShuffleAsync(false);
        Assert.Equal(
            "SHUFFLE_MODE_OFF_BY_DEFAULT",
            PlayerCommand(state).GetProperty("set_shuffle_mode").GetProperty("shuffle_mode").GetString());

        await client.SetSpeedAsync(1.5);
        Assert.Equal(
            1.5,
            PlayerCommand(state).GetProperty("set_playback_speed").GetProperty("speed").GetDouble(),
            precision: 5);

        await client.PlayIndexAsync(2);
        Assert.Equal(2, PlayerCommand(state).GetProperty("play_item").GetProperty("index").GetInt32());

        await client.AddTracksAsync(new[] { new QueueItem { Id = "7", AlbumId = "8" } }, at: 1);
        var add = PlayerCommand(state).GetProperty("add_tracks_to_queue");
        var track = Assert.Single(add.GetProperty("tracks").EnumerateArray());
        Assert.Equal("7", track.GetProperty("id").GetString());
        Assert.Equal("8", track.GetProperty("album_id").GetString());
        Assert.Equal(1, add.GetProperty("insert_index").GetInt32());
        Assert.Equal(
            "ONLINE_BY_DEFAULT",
            add.GetProperty("track_source").GetProperty("wave_source").GetProperty("source_type").GetString());

        await client.RemoveItemsAsync(RemovedIndices);
        Assert.Equal(
            ExpectedRemainingIndices,
            PlayerCommand(state).GetProperty("remove_from_queue").GetProperty("indices")
                .EnumerateArray().Select(item => item.GetInt32()).ToArray());

        await client.MoveItemAsync(1, 3);
        var move = PlayerCommand(state).GetProperty("move_in_queue");
        Assert.Equal(1, move.GetProperty("source_index").GetInt32());
        Assert.Equal(3, move.GetProperty("destination_index").GetInt32());

        await client.StartAsync(Source.Album("77"), new StartOptions
        {
            Index = 1,
            PositionMs = 5000,
            RepeatMode = RepeatMode.All,
            Shuffle = true,
        });
        var perform = PlayerCommand(state).GetProperty("perform_playback_request");
        var album = perform.GetProperty("play_album");
        Assert.Equal("77", album.GetProperty("album").GetProperty("id").GetString());
        Assert.Equal("ALBUM_TYPE_UNKNOWN", album.GetProperty("album").GetProperty("type").GetString());
        var options = album.GetProperty("start_options");
        Assert.Equal(1, options.GetProperty("initial_index").GetInt32());
        Assert.Equal("5000", options.GetProperty("initial_position_ms").GetString());
        Assert.Equal("REPEAT_MODE_ALL", options.GetProperty("repeat_mode").GetString());
        Assert.Equal("SHUFFLE_MODE_ON", options.GetProperty("shuffle_mode").GetString());

        await client.SetVolumeAsync("device-a", 0.25);
        using (var volume = JsonDocument.Parse(state.Sent[^1]))
        {
            var command = volume.RootElement.GetProperty("volume_command");
            Assert.Equal("device-a", command.GetProperty("device_id").GetString());
            Assert.Equal(0.25, command.GetProperty("volume_info").GetProperty("volume").GetDouble(), precision: 5);
        }

        await client.SetActiveDeviceAsync("device-b");
        using (var active = JsonDocument.Parse(state.Sent[^1]))
        {
            Assert.Equal(
                "device-b",
                active.RootElement.GetProperty("active_device_command").GetProperty("device_id").GetString());
        }

        await client.DisposeAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task V2UnsupportedActions_FailWithoutSending()
    {
        var redirect = new FakeSocket([YnisonProtocolV2TestData.Redirect]);
        var state = new FakeSocket([YnisonProtocolV2TestData.FullStateFrame]);
        await using var client = CreateClient(new FakeSocketFactory([redirect, state]));
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var run = Task.Run(() => client.RunAsync(cts.Token));
        _ = await client.WaitForStateAsync(TimeSpan.FromSeconds(10));
        var sentBefore = state.Sent.Count;

        await Assert.ThrowsAsync<YandexMusicYnisonUnsupportedException>(
            () => client.PlayQueueAsync(Queue.FromItems(new[] { new QueueItem { Id = "x" } })));
        await Assert.ThrowsAsync<YandexMusicYnisonUnsupportedException>(
            () => client.StartAsync(Source.SimilarTracks("1")));
        await Assert.ThrowsAsync<YandexMusicYnisonUnsupportedException>(
            () => client.AddTracksAsync(new[]
            {
                new QueueItem { Id = "1", Source = Source.Album("1") },
                new QueueItem { Id = "2", Source = Source.Album("2") },
            }));

        Assert.Equal(sentBefore, state.Sent.Count);
        await client.DisposeAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public void StartCodec_EncodesWaveVideoClipsAndStreams()
    {
        var waveDefault = YnisonV2CommandCodec.CreateStart(Source.Wave(["seed"])).PerformPlaybackRequest!.PlayWave!;
        Assert.NotNull(waveDefault.StartFromRecommendedTrack);
        Assert.Null(waveDefault.StartFromIndex);

        var waveIndex = YnisonV2CommandCodec.CreateStart(
            Source.Wave(["seed"]),
            new StartOptions
            {
                Index = 1,
                LiveIndex = 2,
                PositionMs = 100,
                Items = [new QueueItem { Id = "1" }, new QueueItem { Id = "2" }],
            }).PerformPlaybackRequest!.PlayWave!;
        var startFromIndex = waveIndex.StartFromIndex!;
        Assert.Equal(1, startFromIndex.InitialIndex);
        Assert.Equal(2, startFromIndex.LiveIndex);
        Assert.Equal(100L, startFromIndex.InitialPositionMs.GetValueOrDefault());

        var waveLast = YnisonV2CommandCodec.CreateStart(
            Source.Wave(["seed"]),
            new StartOptions { Items = [new QueueItem { Id = "1" }, new QueueItem { Id = "2" }] })
            .PerformPlaybackRequest!.PlayWave!;
        Assert.NotNull(waveLast.StartFromLastPlayable);
        Assert.Equal(2, waveLast.PlayableList.Count);

        var clips = YnisonV2CommandCodec.CreateStart(
            Source.VideoClips("other"),
            new StartOptions
            {
                Index = 1,
                Items = [new QueueItem { Id = "c1", Type = ItemType.VideoClip }],
            }).PerformPlaybackRequest!.PlayVideoClips!;
        Assert.Equal("other", clips.QueueKind);
        Assert.Equal(["c1"], clips.VideoClipIds);
        Assert.Equal(1, clips.InitialIndex.GetValueOrDefault());

        Assert.Equal(
            "stream",
            YnisonV2CommandCodec.CreateStart(Source.Generative("stream"))
                .PerformPlaybackRequest!.PlayGenerative!.StreamName);
        Assert.Equal(
            "radio",
            YnisonV2CommandCodec.CreateStart(Source.FmRadio("radio"))
                .PerformPlaybackRequest!.PlayFmRadio!.StreamSlug);

        var playlist = YnisonV2CommandCodec.CreateStart(Source.Playlist("uid:1", "filter"))
            .PerformPlaybackRequest!.PlayPlaylist!;
        Assert.Equal("filter", playlist.Playlist!.Filter);

        Assert.Throws<YandexMusicYnisonUnsupportedException>(
            () => YnisonV2CommandCodec.CreateStart(Source.SimilarTracks("1")));
    }

    [Theory]
    [InlineData(YnisonProtocolV2TestData.UnsupportedProtocolFrame)]
    [InlineData(YnisonProtocolV2TestData.FallbackFrame)]
    public async Task AutoProtocol_FallsBackToV1OnServerRequirement(string errorFrame)
    {
        var firstRedirect = new FakeSocket([YnisonProtocolV2TestData.Redirect]);
        var firstState = new FakeSocket([errorFrame]);
        var secondRedirect = new FakeSocket([YnisonProtocolV2TestData.Redirect]);
        var secondState = new FakeSocket([YnisonProtocolV2TestData.V1StateFrame]);
        await using var client = new YnisonClient(
            "token-1",
            "device-x",
            new YnisonClientOptions { Protocol = YnisonProtocol.Auto },
            new FakeSocketFactory([firstRedirect, firstState, secondRedirect, secondState]));
        var connectionErrors = new List<Exception>();
        client.ConnectionError += (_, error) => connectionErrors.Add(error);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var run = Task.Run(() => client.RunAsync(cts.Token));

        var state = await client.WaitForStateAsync(TimeSpan.FromSeconds(10));

        Assert.NotNull(client.LatestState);
        Assert.Equal("1", state.PlayerState!.PlayerQueue!.PlayableList[0].PlayableId);
        Assert.Equal(
            "wss://ynison-fallback.music.yandex.ru/ynison_state.YnisonStateService/PutYnisonState",
            secondState.Uri!.ToString());
        Assert.Contains(Capability.PlayQueue, client.Capabilities);
        Assert.Empty(connectionErrors);
        await client.DisposeAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task ExplicitV2Protocol_FailsWithProtocolExceptionOnServerFallback()
    {
        var factory = new FakeSocketFactory(
        [
            new FakeSocket([YnisonProtocolV2TestData.Redirect]),
            new FakeSocket([YnisonProtocolV2TestData.UnsupportedProtocolFrame]),
        ]);
        await using var client = new YnisonClient(
            "token-1",
            "device-x",
            new YnisonClientOptions { Protocol = YnisonProtocol.V2 },
            factory);

        var failure = await Assert.ThrowsAsync<YandexMusicYnisonProtocolException>(
                () => client.RunAsync(CancellationToken.None))
            .WaitAsync(TimeSpan.FromSeconds(10));

        Assert.IsType<YandexMusicYnisonServerException>(failure.InnerException);
        Assert.Equal(2, factory.Created);
    }

    [Fact]
    public async Task ExplicitV2Protocol_FailsWithProtocolExceptionOnFallbackFrame()
    {
        var factory = new FakeSocketFactory(
        [
            new FakeSocket([YnisonProtocolV2TestData.Redirect]),
            new FakeSocket([YnisonProtocolV2TestData.FallbackFrame]),
        ]);
        await using var client = new YnisonClient(
            "token-1",
            "device-x",
            new YnisonClientOptions { Protocol = YnisonProtocol.V2 },
            factory);

        var failure = await Assert.ThrowsAsync<YandexMusicYnisonProtocolException>(
                () => client.RunAsync(CancellationToken.None))
            .WaitAsync(TimeSpan.FromSeconds(10));

        Assert.IsType<YandexMusicYnisonServerException>(failure.InnerException);
    }

    private static YnisonClient CreateClient(FakeSocketFactory factory)
        => new(
            "token-1",
            "device-x",
            new YnisonClientOptions { Protocol = YnisonProtocol.V2 },
            factory);

    private static JsonElement PlayerCommand(FakeSocket state)
    {
        using var document = JsonDocument.Parse(state.Sent[^1]);
        return document.RootElement.GetProperty("player_command").Clone();
    }
}
