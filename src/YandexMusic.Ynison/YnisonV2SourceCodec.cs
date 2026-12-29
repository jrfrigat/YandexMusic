using System.Globalization;
using System.Text.Json;

namespace YandexMusic.Ynison;

/// <summary>Analytics, track sources and source tables of protocol v2.</summary>
internal static class YnisonV2SourceCodec
{
    private static readonly string[] ContextNames =
    [
        "BASED_ON_ENTITY_BY_DEFAULT",
        "USER_TRACKS",
        "DOWNLOADED_TRACKS",
        "SEARCH",
        "MUSIC_HISTORY",
        "MUSIC_HISTORY_SEARCH",
        "ARTIST_MY_COLLECTION",
        "ARTIST_FAMILIAR_FROM_WAVE",
        "SIMILAR_TRACKS",
    ];

    public static Analytics DecodeAnalytics(V2AnalyticsContext? message)
        => message is null
            ? new Analytics()
            : new Analytics(message.From ?? string.Empty, message.NavigationId, message.PlaybackActionId);

    public static V2AnalyticsContext EncodeAnalytics(Analytics analytics, V2AnalyticsContext? baseMessage = null)
        => new()
        {
            From = analytics.From ?? string.Empty,
            NavigationId = analytics.NavigationId,
            PlaybackActionId = analytics.PlaybackActionId,
            UnknownFields = baseMessage?.UnknownFields,
        };

    public static Source DecodeSource(V2TrackSource? message)
    {
        if (message is null)
        {
            return new Source();
        }

        Source source;
        if (message.WaveSource is not null)
        {
            source = new Source
            {
                Type = SourceType.Wave,
                Seeds = [.. message.WaveSource.Seeds],
                IsOffline = IsOfflineSourceType(message.WaveSource.SourceType),
            };
        }
        else if (message.PhonotekaSource is not null)
        {
            source = DecodePhonoteka(message.PhonotekaSource);
        }
        else
        {
            source = new Source();
        }

        return source with
        {
            Analytics = DecodeAnalytics(message.AnalyticsContext),
            RawV2Source = message,
        };
    }

    public static Source? DecodeItemSource(Source source)
    {
        var isEmpty = source.Type == SourceType.Unspecified && source.Context == SourceContext.Default;
        if (isEmpty && !IsUnknown(GetRaw(source)))
        {
            return null;
        }

        return source with { Analytics = new Analytics() };
    }

    public static V2TrackSource EncodeSource(Source source)
    {
        var raw = GetRaw(source);
        if (raw is not null)
        {
            if (DecodeAnalytics(raw.AnalyticsContext) == source.Analytics)
            {
                return raw;
            }

            return raw with { AnalyticsContext = EncodeAnalytics(source.Analytics, raw.AnalyticsContext) };
        }

        var analytics = EncodeAnalytics(source.Analytics);
        if (source.Type == SourceType.Wave)
        {
            return new V2TrackSource
            {
                WaveSource = new V2WaveSource
                {
                    SourceType = source.IsOffline ? "OFFLINE" : "ONLINE_BY_DEFAULT",
                    Seeds = [.. source.Seeds],
                },
                AnalyticsContext = analytics,
            };
        }

        return new V2TrackSource
        {
            PhonotekaSource = EncodePhonoteka(source),
            AnalyticsContext = analytics,
        };
    }

    public static V2PhonotekaSource EncodePhonoteka(Source source)
    {
        var raw = GetRaw(source);
        if (raw?.PhonotekaSource is not null)
        {
            return raw.PhonotekaSource;
        }

        var message = new V2PhonotekaSource
        {
            EntityContext = source.Context switch
            {
                SourceContext.UserTracks => "USER_TRACKS",
                SourceContext.DownloadedTracks => "DOWNLOADED_TRACKS",
                SourceContext.Search => "SEARCH",
                SourceContext.MusicHistory => "MUSIC_HISTORY",
                SourceContext.MusicHistorySearch => "MUSIC_HISTORY_SEARCH",
                SourceContext.ArtistMyCollection => "ARTIST_MY_COLLECTION",
                SourceContext.ArtistFamiliarFromWave => "ARTIST_FAMILIAR_FROM_WAVE",
                SourceContext.SimilarTracks => "SIMILAR_TRACKS",
                _ => "BASED_ON_ENTITY_BY_DEFAULT",
            },
        };

        return source.Type switch
        {
            SourceType.Album => message with { Album = new V2Album { Id = source.Id } },
            SourceType.Artist => message with { Artist = new V2Artist { Id = source.Id } },
            SourceType.Playlist => message with { Playlist = new V2Playlist { Id = source.Id, Filter = source.FilterId } },
            SourceType.SimilarTracks => message with
            {
                SourceTrack = new V2SourceTrack { Id = source.Id, Title = source.Title },
            },
            _ => message,
        };
    }

    public static bool IsUnknown(V2TrackSource? message)
    {
        if (message is null)
        {
            return false;
        }

        if (message.WaveSource is not null)
        {
            return !IsKnownSourceType(message.WaveSource.SourceType);
        }

        var phonoteka = message.PhonotekaSource;
        if (phonoteka is null)
        {
            return message.UnknownFields is { Count: > 0 };
        }

        var hasEntity = phonoteka.Album is not null
            || phonoteka.Artist is not null
            || phonoteka.Playlist is not null
            || phonoteka.SourceTrack is not null;
        return !TryDecodeContext(phonoteka.EntityContext, out _)
            || (!hasEntity && phonoteka.UnknownFields is { Count: > 0 });
    }

    public static bool IsUnknownSource(Source source) => IsUnknown(GetRaw(source));

    public static string KeyOf(Source? source)
    {
        if (source is null)
        {
            return "<null>";
        }

        var analytics = source.Analytics;
        var seeds = string.Join('\u001e', source.Seeds);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{(int)source.Type}\u001f{source.Id ?? string.Empty}\u001f{source.Title ?? string.Empty}\u001f{source.FilterId ?? string.Empty}\u001f{(int)source.Context}\u001f{(source.IsOffline ? 1 : 0)}\u001f{seeds}\u001f{analytics.From ?? string.Empty}\u001f{analytics.NavigationId ?? string.Empty}\u001f{analytics.PlaybackActionId ?? string.Empty}");
    }

    public static bool SameTrackSourceMessage(V2TrackSource? left, V2TrackSource? right)
    {
        if (ReferenceEquals(left, right))
        {
            return true;
        }

        if (left is null || right is null)
        {
            return false;
        }

        return SameAnalyticsContext(left.AnalyticsContext, right.AnalyticsContext)
            && SameWaveSource(left.WaveSource, right.WaveSource)
            && SamePhonotekaSource(left.PhonotekaSource, right.PhonotekaSource)
            && SameUnknown(left.UnknownFields, right.UnknownFields);
    }

    private static bool SameAnalyticsContext(V2AnalyticsContext? left, V2AnalyticsContext? right)
    {
        if (ReferenceEquals(left, right))
        {
            return true;
        }

        return left is not null && right is not null
            && string.Equals(left.From, right.From, StringComparison.Ordinal)
            && string.Equals(left.NavigationId, right.NavigationId, StringComparison.Ordinal)
            && string.Equals(left.PlaybackActionId, right.PlaybackActionId, StringComparison.Ordinal)
            && SameUnknown(left.UnknownFields, right.UnknownFields);
    }

    private static bool SameWaveSource(V2WaveSource? left, V2WaveSource? right)
    {
        if (ReferenceEquals(left, right))
        {
            return true;
        }

        return left is not null && right is not null
            && string.Equals(left.SourceType, right.SourceType, StringComparison.Ordinal)
            && left.Seeds.SequenceEqual(right.Seeds, StringComparer.Ordinal)
            && SameUnknown(left.UnknownFields, right.UnknownFields);
    }

    private static bool SamePhonotekaSource(V2PhonotekaSource? left, V2PhonotekaSource? right)
    {
        if (ReferenceEquals(left, right))
        {
            return true;
        }

        if (left is null || right is null)
        {
            return false;
        }

        return SameArtist(left.Artist, right.Artist)
            && SamePlaylist(left.Playlist, right.Playlist)
            && SameAlbum(left.Album, right.Album)
            && SameSourceTrack(left.SourceTrack, right.SourceTrack)
            && string.Equals(left.EntityContext, right.EntityContext, StringComparison.Ordinal)
            && SameUnknown(left.UnknownFields, right.UnknownFields);
    }

    private static bool SameArtist(V2Artist? left, V2Artist? right)
        => ReferenceEquals(left, right)
            || (left is not null && right is not null
                && string.Equals(left.Id, right.Id, StringComparison.Ordinal)
                && SameUnknown(left.UnknownFields, right.UnknownFields));

    private static bool SamePlaylist(V2Playlist? left, V2Playlist? right)
        => ReferenceEquals(left, right)
            || (left is not null && right is not null
                && string.Equals(left.Id, right.Id, StringComparison.Ordinal)
                && string.Equals(left.Filter, right.Filter, StringComparison.Ordinal)
                && SameUnknown(left.UnknownFields, right.UnknownFields));

    private static bool SameAlbum(V2Album? left, V2Album? right)
        => ReferenceEquals(left, right)
            || (left is not null && right is not null
                && string.Equals(left.Id, right.Id, StringComparison.Ordinal)
                && string.Equals(left.Type, right.Type, StringComparison.Ordinal)
                && SameUnknown(left.UnknownFields, right.UnknownFields));

    private static bool SameSourceTrack(V2SourceTrack? left, V2SourceTrack? right)
        => ReferenceEquals(left, right)
            || (left is not null && right is not null
                && string.Equals(left.Id, right.Id, StringComparison.Ordinal)
                && string.Equals(left.Title, right.Title, StringComparison.Ordinal)
                && SameUnknown(left.UnknownFields, right.UnknownFields));

    private static bool SameUnknown(Dictionary<string, JsonElement>? left, Dictionary<string, JsonElement>? right)
    {
        var leftCount = left?.Count ?? 0;
        var rightCount = right?.Count ?? 0;
        if (leftCount != rightCount)
        {
            return false;
        }

        if (leftCount == 0)
        {
            return true;
        }

        foreach (var pair in left!)
        {
            if (!right!.TryGetValue(pair.Key, out var value)
                || !string.Equals(pair.Value.GetRawText(), value.GetRawText(), StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private static V2TrackSource? GetRaw(Source source)
    {
        var raw = source.RawV2Source;
        if (raw is null)
        {
            return null;
        }

        var decoded = DecodeSource(raw) with { Analytics = source.Analytics };
        return SameSource(decoded, source) ? raw : null;
    }

    private static bool SameSource(Source left, Source right)
        => left.Type == right.Type
            && string.Equals(left.Id, right.Id, StringComparison.Ordinal)
            && string.Equals(left.Title, right.Title, StringComparison.Ordinal)
            && string.Equals(left.FilterId, right.FilterId, StringComparison.Ordinal)
            && left.Context == right.Context
            && left.IsOffline == right.IsOffline
            && left.Seeds.SequenceEqual(right.Seeds)
            && left.Analytics == right.Analytics;

    private static Source DecodePhonoteka(V2PhonotekaSource message)
    {
        var context = TryDecodeContext(message.EntityContext, out var decoded)
            ? decoded
            : SourceContext.Default;

        if (message.Album is not null)
        {
            return new Source { Type = SourceType.Album, Id = message.Album.Id, Context = context };
        }

        if (message.Artist is not null)
        {
            return new Source { Type = SourceType.Artist, Id = message.Artist.Id, Context = context };
        }

        if (message.Playlist is not null)
        {
            return new Source
            {
                Type = SourceType.Playlist,
                Id = message.Playlist.Id,
                FilterId = message.Playlist.Filter,
                Context = context,
            };
        }

        if (message.SourceTrack is not null)
        {
            return new Source
            {
                Type = SourceType.SimilarTracks,
                Id = message.SourceTrack.Id,
                Title = message.SourceTrack.Title,
                Context = context,
            };
        }

        return new Source { Context = context };
    }

    private static bool IsKnownSourceType(string? value)
    {
        if (string.Equals(value, "ONLINE_BY_DEFAULT", StringComparison.Ordinal)
            || string.Equals(value, "OFFLINE", StringComparison.Ordinal))
        {
            return true;
        }

        return YnisonV2Wire.TryEnumNumber(value, out var number) && number is 0 or 1;
    }

    private static bool IsOfflineSourceType(string? value)
    {
        if (string.Equals(value, "OFFLINE", StringComparison.Ordinal))
        {
            return true;
        }

        return YnisonV2Wire.TryEnumNumber(value, out var number) && number == 1;
    }

    private static bool TryDecodeContext(string? value, out SourceContext context)
    {
        context = SourceContext.Default;
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        for (var i = 0; i < ContextNames.Length; i++)
        {
            if (string.Equals(ContextNames[i], value, StringComparison.Ordinal))
            {
                context = (SourceContext)i;
                return true;
            }
        }

        if (YnisonV2Wire.TryEnumNumber(value, out var number) && number >= 0 && number < ContextNames.Length)
        {
            context = (SourceContext)number;
            return true;
        }

        return false;
    }

}
