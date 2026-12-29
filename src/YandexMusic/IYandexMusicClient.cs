using YandexMusic.Authentication;
using YandexMusic.Endpoints;

namespace YandexMusic;

/// <summary>
/// The entry point to the Yandex Music API. Exposes authentication and, as they are implemented,
/// the typed endpoint groups (for example <c>Tracks</c>, <c>Search</c> and <c>Playlists</c>).
/// Create one directly with <see cref="YandexMusicClient"/> or resolve it from dependency injection.
/// </summary>
public interface IYandexMusicClient : IDisposable, IAsyncDisposable
{
    /// <summary>Manages authentication for this client (sign-in, sign-out and session state).</summary>
    IAuthenticationClient Authentication { get; }

    /// <summary>Endpoints for retrieving tracks from the catalogue.</summary>
    ITracksClient Tracks { get; }

    /// <summary>Endpoints for searching the catalogue.</summary>
    ISearchClient Search { get; }

    /// <summary>Endpoints for retrieving albums from the catalogue.</summary>
    IAlbumsClient Albums { get; }

    /// <summary>Endpoints for retrieving artists from the catalogue.</summary>
    IArtistsClient Artists { get; }

    /// <summary>Endpoints for retrieving playlists.</summary>
    IPlaylistsClient Playlists { get; }

    /// <summary>Endpoints for the signed-in account.</summary>
    IAccountClient Account { get; }

    /// <summary>Endpoints for a user's library (likes).</summary>
    ILibraryClient Library { get; }

    /// <summary>Endpoints for the catalogue's genre tree.</summary>
    IGenresClient Genres { get; }

    /// <summary>Endpoints for retrieving music clips.</summary>
    IClipsClient Clips { get; }

    /// <summary>Endpoints for retrieving the production credits of tracks and clips.</summary>
    ICreditsClient Credits { get; }

    /// <summary>Endpoints for retrieving the legal disclaimers attached to catalogue entities.</summary>
    IDisclaimersClient Disclaimers { get; }

    /// <summary>Endpoints for retrieving record labels and their catalogue.</summary>
    ILabelsClient Labels { get; }

    /// <summary>Endpoints for the personalized landing page and feed.</summary>
    ILandingClient Landing { get; }

    /// <summary>Endpoints for radio (rotor) stations.</summary>
    IRadioClient Radio { get; }

    /// <summary>Endpoints for radio sessions, the session-based way to play radio and report feedback.</summary>
    IRadioSessionsClient RadioSessions { get; }

    /// <summary>Endpoints for concerts and events.</summary>
    IConcertsClient Concerts { get; }

    /// <summary>Endpoints for meta-tag (curated collection) pages.</summary>
    IMetatagsClient Metatags { get; }

    /// <summary>Endpoints for cross-device playback queues.</summary>
    IQueueClient Queue { get; }

    /// <summary>Endpoints for the user's pinned entities.</summary>
    IPinsClient Pins { get; }

    /// <summary>Endpoints for the user's pre-saved (upcoming) releases.</summary>
    IPresavesClient Presaves { get; }

    /// <summary>Endpoints for the user's listening history.</summary>
    IMusicHistoryClient MusicHistory { get; }

    /// <summary>Endpoints for the wave collection, batches, shares and animations.</summary>
    IWaveClient Wave { get; }

    /// <summary>Endpoints for FM radio regions.</summary>
    IRadioRegionsClient RadioRegions { get; }

    /// <summary>Endpoints for collective wave rooms.</summary>
    IWaveRoomsClient WaveRooms { get; }

    /// <summary>Endpoints for dynamic pages, triggers and splash screens.</summary>
    IDynamicPagesClient DynamicPages { get; }

    /// <summary>Endpoints for player informers.</summary>
    IInformersClient Informers { get; }

    /// <summary>Endpoints for promo albums, cards and feedback.</summary>
    IPromoClient Promo { get; }

    /// <summary>Endpoints for yearly recap slides.</summary>
    IRecapClient Recap { get; }

    /// <summary>Endpoints for the discovery wheel.</summary>
    IWheelClient Wheel { get; }

    /// <summary>Endpoints for the favorite artists wizard.</summary>
    IWizardClient Wizard { get; }

    /// <summary>Endpoints for track word cards.</summary>
    IWordsClient Words { get; }

    /// <summary>Endpoints for track filters.</summary>
    ITrackFiltersClient TrackFilters { get; }

    /// <summary>Endpoints for podcast and audiobook listening positions.</summary>
    IStreamsProgressClient StreamsProgress { get; }

    /// <summary>Endpoints for uploading the user's own tracks.</summary>
    IUgcClient Ugc { get; }

    /// <summary>Endpoints for podcasts, audiobooks and other non-music catalogue sections.</summary>
    INonMusicClient NonMusic { get; }

    /// <summary>Endpoints for the children's catalogue section.</summary>
    IChildrenLandingClient ChildrenLanding { get; }
}
