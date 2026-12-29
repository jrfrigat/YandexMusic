namespace YandexMusic.Ynison;

/// <summary>The source table of a v2 wave queue.</summary>
internal sealed class YnisonV2TrackSourceTable
{
    private readonly List<V2TrackSourceWithKey> _entries;
    private readonly Dictionary<int, Source> _sources = new();
    private readonly Dictionary<int, V2TrackSource?> _rawByKey = new();
    private readonly Dictionary<string, int> _keys = new(StringComparer.Ordinal);

    public YnisonV2TrackSourceTable(IReadOnlyList<V2TrackSourceWithKey>? existing)
    {
        _entries = existing?.ToList() ?? new List<V2TrackSourceWithKey>();
        foreach (var entry in _entries)
        {
            var source = YnisonV2SourceCodec.DecodeSource(entry.TrackSource);
            _sources[entry.Key] = source;
            _rawByKey[entry.Key] = entry.TrackSource;
            if (!YnisonV2SourceCodec.IsUnknown(entry.TrackSource))
            {
                _keys[YnisonV2SourceCodec.KeyOf(source)] = entry.Key;
            }
        }
    }

    public bool HasKey(int key) => _rawByKey.ContainsKey(key);

    public Source GetSource(int key)
        => _sources.TryGetValue(key, out var source) ? source : new Source();

    public int GetKey(Source source)
    {
        var isUnknown = YnisonV2SourceCodec.IsUnknownSource(source);
        if (isUnknown)
        {
            var encoded = YnisonV2SourceCodec.EncodeSource(source);
            foreach (var entry in _entries)
            {
                if (entry.TrackSource is not null
                    && YnisonV2SourceCodec.SameTrackSourceMessage(entry.TrackSource, encoded))
                {
                    return entry.Key;
                }
            }
        }
        else if (_keys.TryGetValue(YnisonV2SourceCodec.KeyOf(source), out var existing))
        {
            return existing;
        }

        var key = _entries.Count == 0 ? 1 : _entries.Max(entry => entry.Key) + 1;
        var encodedSource = YnisonV2SourceCodec.EncodeSource(source);
        _entries.Add(new V2TrackSourceWithKey { Key = key, TrackSource = encodedSource });
        _sources[key] = source;
        _rawByKey[key] = encodedSource;
        if (!isUnknown)
        {
            _keys[YnisonV2SourceCodec.KeyOf(source)] = key;
        }

        return key;
    }

    public List<V2TrackSourceWithKey> GetEntries(IReadOnlySet<int> usedKeys)
        => _entries.Where(entry => usedKeys.Contains(entry.Key)).ToList();
}

/// <summary>The source table of a v2 video clip queue.</summary>
internal sealed class YnisonV2ClipSourceTable
{
    private readonly List<V2VideoClipSourceWithKey> _entries;
    private readonly Dictionary<int, Analytics> _analytics = new();
    private readonly Dictionary<Analytics, int> _keys = new();

    public YnisonV2ClipSourceTable(IReadOnlyList<V2VideoClipSourceWithKey>? existing)
    {
        _entries = existing?.ToList() ?? new List<V2VideoClipSourceWithKey>();
        foreach (var entry in _entries)
        {
            var analytics = entry.VideoClipSource is { AnalyticsContext: { } context }
                ? YnisonV2SourceCodec.DecodeAnalytics(context)
                : new Analytics();
            _analytics[entry.Key] = analytics;
            _keys[analytics] = entry.Key;
        }
    }

    public bool HasKey(int key) => _analytics.ContainsKey(key);

    public Analytics GetAnalytics(int key)
        => _analytics.TryGetValue(key, out var analytics) ? analytics : new Analytics();

    public int GetKey(Analytics analytics)
    {
        if (_keys.TryGetValue(analytics, out var existing))
        {
            return existing;
        }

        var key = _entries.Count == 0 ? 1 : _entries.Max(entry => entry.Key) + 1;
        _entries.Add(new V2VideoClipSourceWithKey
        {
            Key = key,
            VideoClipSource = new V2VideoClipSource
            {
                AnalyticsContext = YnisonV2SourceCodec.EncodeAnalytics(analytics),
            },
        });
        _analytics[key] = analytics;
        _keys[analytics] = key;
        return key;
    }

    public List<V2VideoClipSourceWithKey> GetEntries(IReadOnlySet<int> usedKeys)
        => _entries.Where(entry => usedKeys.Contains(entry.Key)).ToList();
}
