namespace YandexMusic.Models.Ugc;

/// <summary>The upload target and identifiers returned for a user-uploaded track.</summary>
public sealed class UgcUpload
{
    /// <summary>The URL the audio file has to be uploaded to, when present.</summary>
    public string? PostTarget { get; init; }

    /// <summary>The polling result or status, when present.</summary>
    public string? PollResult { get; init; }

    /// <summary>The identifier of the uploaded track, when present.</summary>
    public string? UgcTrackId { get; init; }
}
