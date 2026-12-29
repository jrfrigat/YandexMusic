using YandexMusic.Models.Ugc;

namespace YandexMusic.Endpoints;

/// <summary>Endpoints for uploading and editing user-owned (UGC) tracks.</summary>
public interface IUgcClient
{
    /// <summary>Gets the upload target for a user-uploaded track in one of the user's playlists.</summary>
    /// <param name="userId">The owner's login or user identifier.</param>
    /// <param name="filename">The file name with its extension.</param>
    /// <param name="kind">The playlist kind to upload the track into.</param>
    /// <param name="visibility">The track visibility: <c>private</c> or <c>public</c>, when specified.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The upload target and identifiers.</returns>
    /// <exception cref="YandexMusicException">The API refused the upload with an error message.</exception>
    Task<UgcUpload?> GetUploadUrlAsync(
        string userId,
        string filename,
        string kind,
        string? visibility = null,
        CancellationToken cancellationToken = default);

    /// <summary>Uploads the audio file to the target returned by <see cref="GetUploadUrlAsync"/>.</summary>
    /// <param name="upload">The upload target returned by <see cref="GetUploadUrlAsync"/>.</param>
    /// <param name="file">The audio file content.</param>
    /// <param name="fileName">The file name with its extension.</param>
    /// <param name="cancellationToken">A token to cancel the transfer.</param>
    /// <returns><see langword="true"/> when the upload completed.</returns>
    /// <remarks>The upload target is external, so the token and client headers are not sent to it.</remarks>
    Task<bool> UploadFileAsync(
        UgcUpload upload,
        Stream file,
        string fileName,
        CancellationToken cancellationToken = default);

    /// <summary>Changes the artist and title of a user-uploaded track.</summary>
    /// <param name="trackId">The track identifier.</param>
    /// <param name="artist">The new artist name.</param>
    /// <param name="title">The new track title.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the request completed.</returns>
    Task<bool> ChangeTrackAsync(
        string trackId,
        string artist,
        string title,
        CancellationToken cancellationToken = default);
}
