using System.Text.Json;
using YandexMusic.Http;
using YandexMusic.Models.Wizard;

namespace YandexMusic.Endpoints;

/// <summary>The default <see cref="IWizardClient"/> implementation.</summary>
internal sealed class WizardClient : IWizardClient
{
    private readonly IYandexMusicConnection _connection;

    /// <summary>Initializes a new wizard endpoint over the shared connection.</summary>
    /// <param name="connection">The request engine.</param>
    public WizardClient(IYandexMusicConnection connection)
    {
        _connection = connection;
    }

    /// <inheritdoc />
    public Task<WizardV3Status?> GetStatusAsync(string? entryPoint = null, CancellationToken cancellationToken = default)
    {
        var url = "/wizard3/is-need-to-pass";
        if (entryPoint is not null)
        {
            url += $"?entryPoint={Uri.EscapeDataString(entryPoint)}";
        }

        return _connection.GetAsync<WizardV3Status>(url, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<WizardInitialArtists?> GetInitialArtistsAsync(
        string genre = "all",
        int matrixWidth = 9,
        int matrixHeight = 9,
        string wizardType = "VERTICAL",
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(genre);
        ArgumentException.ThrowIfNullOrWhiteSpace(wizardType);

        using var content = JsonBody.FromObject(writer =>
        {
            writer.WriteString("genre", genre);
            writer.WriteNumber("matrixWidth", matrixWidth);
            writer.WriteNumber("matrixHeight", matrixHeight);
            writer.WriteString("wizardType", wizardType);
        });

        return await _connection
            .PostAsync<WizardInitialArtists>("/wizard3/initial-artists", content, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<WizardSimilarArtists?> GetSimilarArtistsAsync(
        IReadOnlyList<WizardSelectedArtist> currentArtists,
        string genre = "all",
        string wizardType = "VERTICAL",
        CancellationToken cancellationToken = default)
    {
        ValidateSelectedArtists(currentArtists, nameof(currentArtists));
        ArgumentException.ThrowIfNullOrWhiteSpace(genre);
        ArgumentException.ThrowIfNullOrWhiteSpace(wizardType);

        using var content = JsonBody.FromObject(writer =>
        {
            writer.WriteString("genre", genre);
            WriteSelectedArtistsArray(writer, "currentArtists", currentArtists);
            writer.WriteString("wizardType", wizardType);
        });

        return await _connection
            .PostAsync<WizardSimilarArtists>("/wizard3/similar-artists", content, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<WizardSimilarArtists?> GetSimilarArtistsByTapAsync(
        WizardSelectedArtist selectedArtist,
        IReadOnlyList<WizardSelectedArtist> currentArtists,
        string genre = "all",
        string wizardType = "VERTICAL",
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(selectedArtist);
        ValidateSelectedArtist(selectedArtist, nameof(selectedArtist));
        ValidateSelectedArtists(currentArtists, nameof(currentArtists));
        ArgumentException.ThrowIfNullOrWhiteSpace(genre);
        ArgumentException.ThrowIfNullOrWhiteSpace(wizardType);

        using var content = JsonBody.FromObject(writer =>
        {
            writer.WriteString("genre", genre);
            WriteSelectedArtist(writer, "selectedArtist", selectedArtist);
            WriteSelectedArtistsArray(writer, "currentArtists", currentArtists);
            writer.WriteString("wizardType", wizardType);
        });

        return await _connection
            .PostAsync<WizardSimilarArtists>("/wizard3/similar-artists-by-tap", content, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<WizardLikes?> LikeAsync(string artistId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(artistId);

        using var content = JsonBody.FromObject(writer => writer.WriteString("selectedArtist", artistId));
        return await _connection
            .PostAsync<WizardLikes>("/wizard3/like", content, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<WizardLikes?> UnlikeAsync(string artistId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(artistId);

        using var content = JsonBody.FromObject(writer => writer.WriteString("selectedArtist", artistId));
        return await _connection
            .PostAsync<WizardLikes>("/wizard3/unlike", content, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<bool> CloseAsync(CancellationToken cancellationToken = default)
    {
        _ = await _connection
            .PutAsync<JsonElement>("/wizard3/close", null, cancellationToken)
            .ConfigureAwait(false);

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> FinishAsync(CancellationToken cancellationToken = default)
    {
        _ = await _connection
            .GetAsync<JsonElement>("/wizard3/finish", cancellationToken)
            .ConfigureAwait(false);

        return true;
    }

    private static void ValidateSelectedArtists(IReadOnlyList<WizardSelectedArtist> artists, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(artists, parameterName);
        foreach (var artist in artists)
        {
            if (artist is null)
            {
                throw new ArgumentException("Artist entries must not be null.", parameterName);
            }

            ValidateSelectedArtist(artist, parameterName);
        }
    }

    private static void ValidateSelectedArtist(WizardSelectedArtist artist, string parameterName)
    {
        if (artist.Coordinate is null)
        {
            throw new ArgumentException("A selected artist must have a grid coordinate.", parameterName);
        }
    }

    private static void WriteSelectedArtistsArray(Utf8JsonWriter writer, string name, IReadOnlyList<WizardSelectedArtist> artists)
    {
        writer.WriteStartArray(name);
        foreach (var artist in artists)
        {
            WriteSelectedArtistObject(writer, artist);
        }

        writer.WriteEndArray();
    }

    private static void WriteSelectedArtist(Utf8JsonWriter writer, string name, WizardSelectedArtist artist)
    {
        writer.WriteStartObject(name);
        WriteSelectedArtistMembers(writer, artist);
        writer.WriteEndObject();
    }

    private static void WriteSelectedArtistObject(Utf8JsonWriter writer, WizardSelectedArtist artist)
    {
        writer.WriteStartObject();
        WriteSelectedArtistMembers(writer, artist);
        writer.WriteEndObject();
    }

    private static void WriteSelectedArtistMembers(Utf8JsonWriter writer, WizardSelectedArtist artist)
    {
        writer.WriteString("id", artist.Id);
        writer.WriteStartObject("coordinate");
        if (artist.Coordinate.X is { } x)
        {
            writer.WriteNumber("x", x);
        }

        if (artist.Coordinate.Y is { } y)
        {
            writer.WriteNumber("y", y);
        }

        writer.WriteEndObject();
    }
}
