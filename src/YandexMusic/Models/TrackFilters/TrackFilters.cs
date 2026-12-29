using System.Text.Json.Serialization;
using YandexMusic.Serialization;

namespace YandexMusic.Models.TrackFilters;

/// <summary>A named filter of tracks; the track list is populated only by the batch endpoint.</summary>
public sealed class TrackFilter
{
    /// <summary>The filter identifier.</summary>
    public string? Id { get; init; }

    /// <summary>The filter display name.</summary>
    public string? Name { get; init; }

    /// <summary>The identifiers of the tracks the filter applies to, when populated.</summary>
    public IReadOnlyList<string>? Tracks { get; init; }
}

/// <summary>The filters that apply to a set of tracks.</summary>
public sealed class TrackFilters
{
    /// <summary>The filters matching the requested tracks.</summary>
    public IReadOnlyList<TrackFilter>? Filters { get; init; }
}
