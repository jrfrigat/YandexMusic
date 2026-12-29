namespace YandexMusic.Models;

/// <summary>The entities similar to a track: wave-agent recommendations, artists and so on.</summary>
public sealed class TrackSimilarEntities
{
    /// <summary>The similar entities, when present.</summary>
    public IReadOnlyList<SimilarEntityItem>? Items { get; init; }
}
