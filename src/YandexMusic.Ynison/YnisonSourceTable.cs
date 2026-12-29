namespace YandexMusic.Ynison;

/// <summary>
/// The queue's track-source table: maps a source to its protocol key, reusing entries received
/// from the server unchanged so their unknown fields survive a round trip.
/// </summary>
internal sealed class YnisonSourceTable
{
    private readonly List<TrackSourceWithKey> _entries;
    private readonly Dictionary<int, Source> _sources = new();
    private readonly Dictionary<string, int> _keys = new(StringComparer.Ordinal);

    public YnisonSourceTable(IReadOnlyList<TrackSourceWithKey>? existing)
    {
        _entries = existing?.ToList() ?? [];
        foreach (var entry in _entries)
        {
            var source = DecodeSource(entry);
            _sources[entry.Key] = source;
            _keys[KeyOf(source.Normalize())] = entry.Key;
        }
    }

    public IReadOnlyList<TrackSourceWithKey> Entries => _entries;

    public Source? GetSource(int key)
        => _sources.TryGetValue(key, out var source) ? source : null;

    public int GetKey(Source? source)
    {
        if (source is null || source.Type == SourceType.Unspecified)
        {
            return 0;
        }

        var normalized = source.Normalize();
        var key = KeyOf(normalized);
        if (_keys.TryGetValue(key, out var existing))
        {
            return existing;
        }

        var newKey = _sources.Count > 0 ? _sources.Keys.Max() + 1 : 1;
        var entry = EncodeSource(normalized, newKey);
        _entries.Add(entry);
        _sources[newKey] = normalized;
        _keys[key] = newKey;
        return newKey;
    }

    private static string KeyOf(Source source)
        => $"{(int)source.Type}\u001f{source.Id}\u001f{source.Title}\u001f{source.FilterId ?? string.Empty}\u001f{(int)source.Context}\u001f{(source.IsOffline ? "1" : "0")}";

    private static Source DecodeSource(TrackSourceWithKey entry)
    {
        if (entry.WaveSource is not null)
        {
            return new Source
            {
                Type = SourceType.Wave,
                IsOffline = entry.WaveSource.SourceType == WaveSourceSourceType.Offline,
            };
        }

        if (entry.PhonotekaSource is { } phonoteka)
        {
            var context = (SourceContext)(int)phonoteka.EntityContext;
            if (phonoteka.AlbumId is not null)
            {
                return new Source { Type = SourceType.Album, Id = phonoteka.AlbumId.Id, Context = context };
            }

            if (phonoteka.ArtistId is not null)
            {
                return new Source { Type = SourceType.Artist, Id = phonoteka.ArtistId.Id, Context = context };
            }

            if (phonoteka.PlaylistId is not null)
            {
                return new Source
                {
                    Type = SourceType.Playlist,
                    Id = phonoteka.PlaylistId.Id,
                    FilterId = phonoteka.PlaylistId.FilterOptional,
                    Context = context,
                };
            }

            if (phonoteka.SourceTrack is not null)
            {
                return new Source
                {
                    Type = SourceType.SimilarTracks,
                    Id = phonoteka.SourceTrack.Id,
                    Title = phonoteka.SourceTrack.Title ?? string.Empty,
                    Context = context,
                };
            }

            return new Source { Type = SourceType.Unspecified, Context = context };
        }

        return new Source();
    }

    private static TrackSourceWithKey EncodeSource(Source source, int key)
    {
        if (source.Type == SourceType.Wave)
        {
            return new TrackSourceWithKey(
                key,
                WaveSource: new WaveSource(source.IsOffline ? WaveSourceSourceType.Offline : WaveSourceSourceType.OnlineByDefault));
        }

        var context = (QueueEntityContext)(int)source.Context;
        var phonoteka = source.Type switch
        {
            SourceType.Album => new PhonotekaSource(context, AlbumId: new PhonotekaAlbumId(source.Id)),
            SourceType.Artist => new PhonotekaSource(context, ArtistId: new PhonotekaArtistId(source.Id)),
            SourceType.Playlist => new PhonotekaSource(context, PlaylistId: new PhonotekaPlaylistId(source.Id, source.FilterId)),
            SourceType.SimilarTracks => new PhonotekaSource(
                context,
                SourceTrack: new PhonotekaSourceTrack(source.Id, source.Title)),
            _ => new PhonotekaSource(context),
        };
        return new TrackSourceWithKey(key, PhonotekaSource: phonoteka);
    }
}
