using System.Text.Json;
using YandexMusic.Models.Tracks;
using YandexMusic.Serialization;

namespace YandexMusic.Models.Playlists;

/// <summary>
/// Builds the JSON <c>diff</c> used to change a playlist. Insert operations added for the same index
/// are merged into one operation in insertion order, because the API rejects duplicate inserts at
/// the same index.
/// </summary>
public sealed class PlaylistDiffBuilder
{
    private readonly List<PlaylistDiffOperation> _operations = [];

    /// <summary>Adds an insert operation for a track given as <c>trackId:albumId</c>.</summary>
    /// <param name="at">The zero-based index to insert at.</param>
    /// <param name="track">The track reference in <c>trackId:albumId</c> form.</param>
    /// <returns>This builder, for chaining.</returns>
    /// <exception cref="ArgumentException">Both the track and album parts must be non-empty.</exception>
    public PlaylistDiffBuilder AddInsert(int at, string track)
        => AddInsertContributions(at, [ToDiffTrack(track)]);

    /// <summary>Adds an insert operation for tracks given as <c>trackId:albumId</c> strings.</summary>
    /// <param name="at">The zero-based index to insert at.</param>
    /// <param name="tracks">The track references in <c>trackId:albumId</c> form.</param>
    /// <returns>This builder, for chaining.</returns>
    public PlaylistDiffBuilder AddInsert(int at, IEnumerable<string> tracks)
    {
        ArgumentNullException.ThrowIfNull(tracks);
        return AddInsertContributions(at, tracks.Select(ToDiffTrack).ToList());
    }

    /// <summary>Adds an insert operation for a <see cref="TrackId"/> reference.</summary>
    /// <param name="at">The zero-based index to insert at.</param>
    /// <param name="track">The track reference with both track and album identifiers.</param>
    /// <returns>This builder, for chaining.</returns>
    public PlaylistDiffBuilder AddInsert(int at, TrackId track)
        => AddInsertContributions(at, [ToDiffTrack(track)]);

    /// <summary>Adds an insert operation for <see cref="TrackId"/> references.</summary>
    /// <param name="at">The zero-based index to insert at.</param>
    /// <param name="tracks">The track references with both track and album identifiers.</param>
    /// <returns>This builder, for chaining.</returns>
    public PlaylistDiffBuilder AddInsert(int at, IEnumerable<TrackId> tracks)
    {
        ArgumentNullException.ThrowIfNull(tracks);
        return AddInsertContributions(at, tracks.Select(ToDiffTrack).ToList());
    }

    /// <summary>Adds an insert operation for a <see cref="TrackShort"/>.</summary>
    /// <param name="at">The zero-based index to insert at.</param>
    /// <param name="track">The short track reference; the album is taken from its album id or embedded track.</param>
    /// <returns>This builder, for chaining.</returns>
    public PlaylistDiffBuilder AddInsert(int at, TrackShort track)
        => AddInsertContributions(at, [ToDiffTrack(track)]);

    /// <summary>Adds an insert operation for <see cref="TrackShort"/> references.</summary>
    /// <param name="at">The zero-based index to insert at.</param>
    /// <param name="tracks">The short track references.</param>
    /// <returns>This builder, for chaining.</returns>
    public PlaylistDiffBuilder AddInsert(int at, IEnumerable<TrackShort> tracks)
    {
        ArgumentNullException.ThrowIfNull(tracks);
        return AddInsertContributions(at, tracks.Select(ToDiffTrack).ToList());
    }

    /// <summary>Adds a delete operation removing the inclusive index range.</summary>
    /// <param name="from">The zero-based first index to remove.</param>
    /// <param name="to">The zero-based last index to remove, inclusive.</param>
    /// <returns>This builder, for chaining.</returns>
    public PlaylistDiffBuilder AddDelete(int from, int to)
    {
        _operations.Add(new PlaylistDiffOperation { Op = "delete", From = from, To = to });
        return this;
    }

    /// <summary>Serializes the collected operations to the JSON diff string.</summary>
    /// <returns>The JSON array of operations.</returns>
    public string ToJson()
        => JsonSerializer.Serialize(_operations, YandexMusicJson.TypeInfo<List<PlaylistDiffOperation>>());

    private PlaylistDiffBuilder AddInsertContributions(int at, List<PlaylistDiffTrack> tracks)
    {
        // Repeated inserts at the same index extend the existing operation instead of creating a
        // second one: the API rejects two insert operations with the same "at".
        for (var i = 0; i < _operations.Count; i++)
        {
            var existing = _operations[i];
            if (existing.Op == "insert" && existing.At == at && existing.Tracks is not null)
            {
                var merged = new List<PlaylistDiffTrack>(existing.Tracks);
                merged.AddRange(tracks);
                _operations[i] = new PlaylistDiffOperation { Op = "insert", At = at, Tracks = merged };
                return this;
            }
        }

        _operations.Add(new PlaylistDiffOperation { Op = "insert", At = at, Tracks = tracks });
        return this;
    }

    private static PlaylistDiffTrack ToDiffTrack(string track)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(track);
        var separator = track.IndexOf(':', StringComparison.Ordinal);
        if (separator <= 0 || separator == track.Length - 1)
        {
            throw new ArgumentException($"Expected a track reference in 'trackId:albumId' form, got '{track}'.", nameof(track));
        }

        return new PlaylistDiffTrack
        {
            Id = track[..separator],
            AlbumId = track[(separator + 1)..],
        };
    }

    private static PlaylistDiffTrack ToDiffTrack(TrackId track)
    {
        ArgumentNullException.ThrowIfNull(track);
        var number = !string.IsNullOrEmpty(track.TrackNumber) && track.TrackNumber != "0"
            ? track.TrackNumber
            : track.Id;
        if (string.IsNullOrEmpty(number) || string.IsNullOrEmpty(track.AlbumId))
        {
            throw new ArgumentException("Both the track identifier and the album identifier are required.", nameof(track));
        }

        return new PlaylistDiffTrack { Id = number, AlbumId = track.AlbumId };
    }

    private static PlaylistDiffTrack ToDiffTrack(TrackShort track)
    {
        ArgumentNullException.ThrowIfNull(track);
        var albumId = track.AlbumId;
        if (string.IsNullOrEmpty(albumId))
        {
            albumId = track.Track?.Albums.FirstOrDefault(a => !string.IsNullOrEmpty(a.Id))?.Id;
        }

        if (string.IsNullOrEmpty(track.Id) || string.IsNullOrEmpty(albumId))
        {
            throw new ArgumentException("Both the track identifier and the album identifier are required.", nameof(track));
        }

        return new PlaylistDiffTrack { Id = track.Id, AlbumId = albumId };
    }
}
