using System.Globalization;
using System.Text.Json;
using YandexMusic.Http;
using YandexMusic.Models.Radio;

namespace YandexMusic.Endpoints;

/// <summary>The default <see cref="IWaveClient"/> implementation.</summary>
internal sealed class WaveClient : IWaveClient
{
    private readonly IYandexMusicConnection _connection;

    /// <summary>Initializes a new wave endpoint over the shared connection.</summary>
    /// <param name="connection">The request engine.</param>
    public WaveClient(IYandexMusicConnection connection)
    {
        _connection = connection;
    }

    /// <inheritdoc />
    public Task<CollectionWaves?> CollectionWavesAsync(
        string? filter = null,
        int? size = null,
        string? pageToken = null,
        CancellationToken cancellationToken = default)
    {
        var query = new List<string>();
        if (filter is not null)
        {
            query.Add($"filter={Uri.EscapeDataString(filter)}");
        }

        if (size is { } count)
        {
            query.Add($"size={count.ToString(CultureInfo.InvariantCulture)}");
        }

        if (pageToken is not null)
        {
            query.Add($"pageToken={Uri.EscapeDataString(pageToken)}");
        }

        var url = query.Count == 0
            ? "/collection/v1/waves"
            : "/collection/v1/waves?" + string.Join("&", query);

        return _connection.GetAsync<CollectionWaves>(url, cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> LikeCollectionWaveAsync(
        IEnumerable<IEnumerable<string>> waves,
        string? timestamp = null,
        CancellationToken cancellationToken = default)
        => ChangeWaveLikeAsync("/collection/v1/waves/like", waves, timestamp, cancellationToken);

    /// <inheritdoc />
    public Task<bool> UnlikeCollectionWaveAsync(
        IEnumerable<IEnumerable<string>> waves,
        string? timestamp = null,
        CancellationToken cancellationToken = default)
        => ChangeWaveLikeAsync("/collection/v1/waves/unlike", waves, timestamp, cancellationToken);

    /// <inheritdoc />
    public async Task<WaveBatch?> GetWavesBatchAsync(
        IEnumerable<IEnumerable<string>> waves,
        CancellationToken cancellationToken = default)
    {
        var materialized = MaterializeWaves(waves);

        using var content = JsonBody.FromObject(writer =>
        {
            writer.WriteStartArray("waves");
            foreach (var seeds in materialized)
            {
                writer.WriteStartObject();
                writer.WriteStartObject("waveId");
                WriteSeeds(writer, "seeds", seeds);
                writer.WriteEndObject();
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        });

        return await _connection
            .PutAsync<WaveBatch>("/wave/v1/waves/get-batch", content, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<WaveShareLink?> CreateWaveShareAsync(string seed, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(seed);
        return PutShareAsync([seed], cancellationToken);
    }

    /// <inheritdoc />
    public Task<WaveShareLink?> CreateWaveShareAsync(IEnumerable<string> seeds, CancellationToken cancellationToken = default)
        => PutShareAsync(MaterializeSeeds(seeds, nameof(seeds)), cancellationToken);

    /// <inheritdoc />
    public Task<WaveShare?> GetWaveShareAsync(string shareId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(shareId);
        return _connection.GetAsync<WaveShare>($"/wave/v1/shares/{Uri.EscapeDataString(shareId)}", cancellationToken);
    }

    /// <inheritdoc />
    public Task<WaveAnimations?> GetWaveAnimationsAsync(CancellationToken cancellationToken = default)
        => _connection.GetAsync<WaveAnimations>("/custom-wave/animations", cancellationToken);

    /// <inheritdoc />
    public Task<WaveButton?> GetWaveButtonAsync(CancellationToken cancellationToken = default)
        => _connection.GetAsync<WaveButton>("/custom-wave/wave-button/personal-collection", cancellationToken);

    private async Task<bool> ChangeWaveLikeAsync(
        string url,
        IEnumerable<IEnumerable<string>> waves,
        string? timestamp,
        CancellationToken cancellationToken)
    {
        var materialized = MaterializeWaves(waves);

        using var content = JsonBody.FromObject(writer =>
        {
            writer.WriteStartArray("waves");
            foreach (var seeds in materialized)
            {
                writer.WriteStartObject();
                WriteSeeds(writer, "seeds", seeds);
                if (timestamp is not null)
                {
                    writer.WriteString("timestamp", timestamp);
                }

                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        });

        _ = await _connection
            .PostAsync<JsonElement>(url, content, cancellationToken)
            .ConfigureAwait(false);

        return true;
    }

    private async Task<WaveShareLink?> PutShareAsync(IReadOnlyList<string> seeds, CancellationToken cancellationToken)
    {
        using var content = JsonBody.FromObject(writer => WriteSeeds(writer, "seeds", seeds));

        return await _connection
            .PutAsync<WaveShareLink>("/wave/v1/shares", content, cancellationToken)
            .ConfigureAwait(false);
    }

    private static List<List<string>> MaterializeWaves(IEnumerable<IEnumerable<string>> waves)
    {
        ArgumentNullException.ThrowIfNull(waves);

        var result = new List<List<string>>();
        foreach (var wave in waves)
        {
            result.Add(MaterializeSeeds(wave, nameof(waves)));
        }

        return result;
    }

    private static List<string> MaterializeSeeds(IEnumerable<string> seeds, string parameterName)
    {
        if (seeds is null)
        {
            throw new ArgumentNullException(parameterName);
        }

        var result = seeds.ToList();
        foreach (var seed in result)
        {
            if (string.IsNullOrWhiteSpace(seed))
            {
                throw new ArgumentException("A wave seed cannot be empty.", parameterName);
            }
        }

        return result;
    }

    private static void WriteSeeds(Utf8JsonWriter writer, string name, IEnumerable<string> seeds)
    {
        writer.WriteStartArray(name);
        foreach (var seed in seeds)
        {
            writer.WriteStringValue(seed);
        }

        writer.WriteEndArray();
    }
}
