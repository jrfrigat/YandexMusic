using System.Text.Json.Serialization;
using YandexMusic.Authentication;
using YandexMusic.Http;
using YandexMusic.Models;
using YandexMusic.Models.Account;
using YandexMusic.Models.Albums;
using YandexMusic.Models.Artists;
using YandexMusic.Models.Catalogue;
using YandexMusic.Models.Clips;
using YandexMusic.Models.Concerts;
using YandexMusic.Models.Credits;
using YandexMusic.Models.Disclaimers;
using YandexMusic.Models.DynamicPages;
using YandexMusic.Models.Informers;
using YandexMusic.Models.Labels;
using YandexMusic.Models.Landing;
using YandexMusic.Models.Library;
using YandexMusic.Models.Metatags;
using YandexMusic.Models.Pins;
using YandexMusic.Models.Playlists;
using YandexMusic.Models.Presaves;
using YandexMusic.Models.Promo;
using YandexMusic.Models.Queue;
using YandexMusic.Models.Radio;
using YandexMusic.Models.RadioRegions;
using YandexMusic.Models.Recap;
using YandexMusic.Models.Search;
using YandexMusic.Models.StreamProgress;
using YandexMusic.Models.TrackFilters;
using YandexMusic.Models.Ugc;
using YandexMusic.Models.WaveRooms;
using YandexMusic.Models.Wheel;
using YandexMusic.Models.Words;
using YandexMusic.Models.Tracks;

namespace YandexMusic.Serialization;

/// <summary>
/// The System.Text.Json source-generation context for the library. Every type that crosses the
/// wire is registered here so that serialization uses compile-time metadata instead of runtime
/// reflection, keeping the hot path allocation-friendly and trim/AOT-safe.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ErrorEnvelope))]
[JsonSerializable(typeof(ApiResponse<List<Track>>))]
[JsonSerializable(typeof(ApiResponse<List<DownloadInfo>>))]
[JsonSerializable(typeof(ApiResponse<TrackSupplement>))]
[JsonSerializable(typeof(ApiResponse<SimilarTracks>))]
[JsonSerializable(typeof(ApiResponse<SearchResult>))]
[JsonSerializable(typeof(ApiResponse<SearchSuggestions>))]
[JsonSerializable(typeof(ApiResponse<Album>))]
[JsonSerializable(typeof(ApiResponse<List<Album>>))]
[JsonSerializable(typeof(ApiResponse<ArtistBriefInfo>))]
[JsonSerializable(typeof(ApiResponse<ArtistTracksPage>))]
[JsonSerializable(typeof(ApiResponse<ArtistAlbumsPage>))]
[JsonSerializable(typeof(ApiResponse<Playlist>))]
[JsonSerializable(typeof(ApiResponse<List<Playlist>>))]
[JsonSerializable(typeof(ApiResponse<AccountStatus>))]
[JsonSerializable(typeof(ApiResponse<LikedTracksEnvelope>))]
[JsonSerializable(typeof(ApiResponse<List<LikedAlbum>>))]
[JsonSerializable(typeof(ApiResponse<List<Artist>>))]
[JsonSerializable(typeof(ApiResponse<List<Genre>>))]
[JsonSerializable(typeof(ApiResponse<TrackLyrics>))]
[JsonSerializable(typeof(ApiResponse<TrackFileInfo>))]
[JsonSerializable(typeof(ApiResponse<TrackFullInfo>))]
[JsonSerializable(typeof(ApiResponse<TrackTrailer>))]
[JsonSerializable(typeof(ApiResponse<AfterTrackResponse>))]
[JsonSerializable(typeof(ApiResponse<string>))]
[JsonSerializable(typeof(ApiResponse<Label>))]
[JsonSerializable(typeof(ApiResponse<LabelAlbums>))]
[JsonSerializable(typeof(ApiResponse<LabelArtists>))]
[JsonSerializable(typeof(ApiResponse<Disclaimer>))]
[JsonSerializable(typeof(ApiResponse<Credits>))]
[JsonSerializable(typeof(ApiResponse<List<Clip>>))]
[JsonSerializable(typeof(ApiResponse<ClipsWillLike>))]
[JsonSerializable(typeof(ApiResponse<List<string>>))]
// Landing.
[JsonSerializable(typeof(ApiResponse<Feed>))]
[JsonSerializable(typeof(ApiResponse<WizardStatus>))]
[JsonSerializable(typeof(ApiResponse<Landing>))]
[JsonSerializable(typeof(ApiResponse<ChartInfo>))]
[JsonSerializable(typeof(ApiResponse<LandingList>))]
[JsonSerializable(typeof(ApiResponse<TagResult>))]
// Radio (rotor).
[JsonSerializable(typeof(ApiResponse<Dashboard>))]
[JsonSerializable(typeof(ApiResponse<List<StationResult>>))]
[JsonSerializable(typeof(ApiResponse<StationTracksResult>))]
[JsonSerializable(typeof(ApiResponse<GenerativeStream>))]
[JsonSerializable(typeof(ApiResponse<GenerativeStreamFeedback>))]
[JsonSerializable(typeof(ApiResponse<Wave>))]
[JsonSerializable(typeof(ApiResponse<WaveSettings>))]
[JsonSerializable(typeof(ApiResponse<RotorSession>))]
[JsonSerializable(typeof(ApiResponse<RotorSessionTracks>))]
[JsonSerializable(typeof(ApiResponse<CombinedSession>))]
[JsonSerializable(typeof(ApiResponse<CombinedSessionLanding>))]
[JsonSerializable(typeof(ApiResponse<RotorSessionInfo>))]
[JsonSerializable(typeof(ApiResponse<RotorCacheRecommendation>))]
[JsonSerializable(typeof(ApiResponse<RotorOfflineRecommender>))]
[JsonSerializable(typeof(ApiResponse<CollectionWaves>))]
[JsonSerializable(typeof(ApiResponse<WaveBatch>))]
[JsonSerializable(typeof(ApiResponse<WaveShareLink>))]
[JsonSerializable(typeof(ApiResponse<WaveShare>))]
[JsonSerializable(typeof(ApiResponse<WaveAnimations>))]
[JsonSerializable(typeof(ApiResponse<WaveButton>))]
[JsonSerializable(typeof(ApiResponse<RadioRegions>))]
[JsonSerializable(typeof(ApiResponse<RadioRegion>))]
[JsonSerializable(typeof(ApiResponse<RadioUserRegion>))]
[JsonSerializable(typeof(ApiResponse<List<WaveRoom>>))]
[JsonSerializable(typeof(ApiResponse<WaveRoom>))]
[JsonSerializable(typeof(ApiResponse<WaveRoomReference>))]
// Concerts.
[JsonSerializable(typeof(ApiResponse<ArtistConcerts>))]
[JsonSerializable(typeof(ApiResponse<ConcertInfo>))]
[JsonSerializable(typeof(ApiResponse<ConcertSkeleton>))]
[JsonSerializable(typeof(ApiResponse<ConcertFeed>))]
[JsonSerializable(typeof(ApiResponse<ConcertLocations>))]
[JsonSerializable(typeof(ApiResponse<ConcertTabConfig>))]
// Metatags.
[JsonSerializable(typeof(ApiResponse<Metatags>))]
[JsonSerializable(typeof(ApiResponse<Metatag>))]
[JsonSerializable(typeof(ApiResponse<MetatagAlbums>))]
[JsonSerializable(typeof(ApiResponse<MetatagArtists>))]
[JsonSerializable(typeof(ApiResponse<MetatagPlaylists>))]
// Artists (extended).
[JsonSerializable(typeof(ApiResponse<ArtistSimilar>))]
[JsonSerializable(typeof(ApiResponse<ArtistLinks>))]
[JsonSerializable(typeof(ApiResponse<ArtistAbout>))]
[JsonSerializable(typeof(ApiResponse<ArtistClips>))]
[JsonSerializable(typeof(ApiResponse<ArtistDonations>))]
[JsonSerializable(typeof(ApiResponse<ArtistInfo>))]
[JsonSerializable(typeof(ApiResponse<ArtistSkeleton>))]
[JsonSerializable(typeof(ApiResponse<ArtistTrailer>))]
// Albums (extended).
[JsonSerializable(typeof(ApiResponse<AlbumSimilarEntities>))]
[JsonSerializable(typeof(ApiResponse<AlbumTrailer>))]
// Account (extended).
[JsonSerializable(typeof(ApiResponse<UserSettings>))]
[JsonSerializable(typeof(ApiResponse<Settings>))]
[JsonSerializable(typeof(ApiResponse<PermissionAlerts>))]
[JsonSerializable(typeof(ApiResponse<Dictionary<string, string>>))]
[JsonSerializable(typeof(ApiResponse<Dictionary<string, ExperimentDetail>>))]
[JsonSerializable(typeof(ApiResponse<PromoCodeStatus>))]
// Playlists (extended).
[JsonSerializable(typeof(ApiResponse<UserSettingsResponse>))]
[JsonSerializable(typeof(ApiResponse<PlaylistRecommendations>))]
[JsonSerializable(typeof(ApiResponse<PlaylistSimilarEntities>))]
[JsonSerializable(typeof(ApiResponse<PlaylistsList>))]
[JsonSerializable(typeof(ApiResponse<GeneratedPlaylist>))]
[JsonSerializable(typeof(ApiResponse<PlaylistTrailer>))]
[JsonSerializable(typeof(List<PlaylistDiffOperation>))]
// Library (likes/dislikes).
[JsonSerializable(typeof(ApiResponse<List<Like>>))]
[JsonSerializable(typeof(ApiResponse<LibraryRevisionResult>))]
[JsonSerializable(typeof(ApiResponse<System.Text.Json.JsonElement>))]
// Queue.
[JsonSerializable(typeof(ApiResponse<QueuesListResult>))]
[JsonSerializable(typeof(ApiResponse<YandexMusic.Models.Queue.Queue>))]
[JsonSerializable(typeof(ApiResponse<QueueUpdateResult>))]
[JsonSerializable(typeof(ApiResponse<QueueCreateResult>))]
[JsonSerializable(typeof(YandexMusic.Models.Queue.Queue))]
// Pins.
[JsonSerializable(typeof(ApiResponse<PinsList>))]
[JsonSerializable(typeof(ApiResponse<Pin>))]
// Presaves.
[JsonSerializable(typeof(ApiResponse<Presaves>))]
// MusicHistory.
[JsonSerializable(typeof(ApiResponse<YandexMusic.Models.MusicHistory.MusicHistory>))]
[JsonSerializable(typeof(ApiResponse<YandexMusic.Models.MusicHistory.MusicHistoryItems>))]
// Catalogue (non-music and children).
[JsonSerializable(typeof(ApiResponse<Catalogue>))]
[JsonSerializable(typeof(ApiResponse<CategoryAlbums>))]
[JsonSerializable(typeof(ApiResponse<EditorialAlbums>))]
[JsonSerializable(typeof(ApiResponse<EditorialPlaylists>))]
[JsonSerializable(typeof(ApiResponse<Bookshelf>))]
[JsonSerializable(typeof(ApiResponse<NewEpisodes>))]
[JsonSerializable(typeof(ApiResponse<AlbumChart>))]
[JsonSerializable(typeof(ApiResponse<BookshelfOverview>))]
[JsonSerializable(typeof(ApiResponse<ContinueListen>))]
[JsonSerializable(typeof(ApiResponse<NonMusicAbout>))]
[JsonSerializable(typeof(ApiResponse<NonMusicEpisodeAbout>))]
[JsonSerializable(typeof(ApiResponse<LandingItems>))]
[JsonSerializable(typeof(Cover))]
// Dynamic pages.
[JsonSerializable(typeof(ApiResponse<MainPageCommunication>))]
[JsonSerializable(typeof(ApiResponse<SplashScreen>))]
[JsonSerializable(typeof(ApiResponse<DynamicPageScreen>))]
[JsonSerializable(typeof(ApiResponse<DynamicPageTriggers>))]
[JsonSerializable(typeof(ApiResponse<PromoCodeActivation>))]
// Informers.
[JsonSerializable(typeof(ApiResponse<PlayerInformers>))]
// Promo.
[JsonSerializable(typeof(ApiResponse<PromoAlbum>))]
[JsonSerializable(typeof(ApiResponse<PromoBanners>))]
[JsonSerializable(typeof(ApiResponse<PromoCards>))]
// Recap.
[JsonSerializable(typeof(ApiResponse<RecapSlides>))]
// Wheel.
[JsonSerializable(typeof(ApiResponse<YandexMusic.Models.Wheel.Wheel>))]
// Wizard.
[JsonSerializable(typeof(ApiResponse<YandexMusic.Models.Wizard.WizardV3Status>))]
[JsonSerializable(typeof(ApiResponse<YandexMusic.Models.Wizard.WizardInitialArtists>))]
[JsonSerializable(typeof(ApiResponse<YandexMusic.Models.Wizard.WizardSimilarArtists>))]
[JsonSerializable(typeof(ApiResponse<YandexMusic.Models.Wizard.WizardLikes>))]
// Words.
[JsonSerializable(typeof(ApiResponse<List<TrackWordsCards>>))]
[JsonSerializable(typeof(ApiResponse<List<WordsBigCard>>))]
// Landing skeleton and extended landing endpoints.
[JsonSerializable(typeof(ApiResponse<Skeleton>))]
[JsonSerializable(typeof(ApiResponse<SpecialHeader>))]
[JsonSerializable(typeof(ApiResponse<InfiniteFeed>))]
[JsonSerializable(typeof(ApiResponse<TopByGenre>))]
[JsonSerializable(typeof(ApiResponse<FeedPromotion>))]
[JsonSerializable(typeof(ApiResponse<FeedWizardGenres>))]
[JsonSerializable(typeof(ApiResponse<FeedWizardArtists>))]
[JsonSerializable(typeof(ApiResponse<PersonalTopArtists>))]
[JsonSerializable(typeof(ApiResponse<PromotionPreview>))]
[JsonSerializable(typeof(ApiResponse<FeedWizardEntryBlock>))]
[JsonSerializable(typeof(ApiResponse<AccountAbout>))]
[JsonSerializable(typeof(ApiResponse<FamilyInviteInfo>))]
[JsonSerializable(typeof(ApiResponse<AlbumRelatedContent>))]
[JsonSerializable(typeof(ApiResponse<ExternalStreamingLinks>))]
[JsonSerializable(typeof(ApiResponse<ArtistFamiliarYou>))]
[JsonSerializable(typeof(ApiResponse<SimilarArtistsBlock>))]
[JsonSerializable(typeof(ApiResponse<ArtistsPlayerInfo>))]
[JsonSerializable(typeof(ApiResponse<ConcertDetails>))]
[JsonSerializable(typeof(ApiResponse<ArtistsWithConcerts>))]
[JsonSerializable(typeof(ApiResponse<List<DisclaimerInfo>>))]
// Bare models deserialized directly by skeleton block parsing and converters.
[JsonSerializable(typeof(LandingItems))]
[JsonSerializable(typeof(List<DisclaimerInfo>))]
[JsonSerializable(typeof(SkeletonNewReleases))]
[JsonSerializable(typeof(SkeletonArtistRelease))]
[JsonSerializable(typeof(SkeletonConcerts))]
[JsonSerializable(typeof(SkeletonPromotions))]
[JsonSerializable(typeof(ArtistDonations))]
[JsonSerializable(typeof(SkeletonWavesTabs))]
[JsonSerializable(typeof(SkeletonInStyle))]
[JsonSerializable(typeof(SkeletonContentTabs))]
[JsonSerializable(typeof(SkeletonLikesAndHistory))]
[JsonSerializable(typeof(SkeletonCollection))]
[JsonSerializable(typeof(SkeletonArtistLink))]
[JsonSerializable(typeof(SkeletonConcertPlace))]
[JsonSerializable(typeof(SkeletonArtistPick))]
[JsonSerializable(typeof(SkeletonOpenPlaylist))]
[JsonSerializable(typeof(SkeletonBanner))]
[JsonSerializable(typeof(SkeletonSpecial))]
[JsonSerializable(typeof(SkeletonWaves))]
[JsonSerializable(typeof(FeedWizardEntryBlock))]
[JsonSerializable(typeof(PersonalTopArtists))]
[JsonSerializable(typeof(ArtistFamiliarYou))]
[JsonSerializable(typeof(ArtistTracksPage))]
[JsonSerializable(typeof(ChartInfo))]
[JsonSerializable(typeof(ContinueListen))]
[JsonSerializable(typeof(CollectionWaveData))]
[JsonSerializable(typeof(DynamicPageScreen))]
[JsonSerializable(typeof(PromoBanners))]
[JsonSerializable(typeof(Q2vSuggestions))]
// Tracks (extended), library sync, playlists and search additions.
[JsonSerializable(typeof(ApiResponse<FileInfoBatch>))]
[JsonSerializable(typeof(ApiResponse<TrackFileDownloadInfo>))]
[JsonSerializable(typeof(ApiResponse<TracksAvailability>))]
[JsonSerializable(typeof(ApiResponse<LyricViewsStatus>))]
[JsonSerializable(typeof(ApiResponse<TrackV2>))]
[JsonSerializable(typeof(ApiResponse<TracksV2>))]
[JsonSerializable(typeof(ApiResponse<TrackSimilarEntities>))]
[JsonSerializable(typeof(Play))]
[JsonSerializable(typeof(LyricView))]
[JsonSerializable(typeof(ApiResponse<LibraryIds>))]
[JsonSerializable(typeof(ApiResponse<CollectionSync>))]
[JsonSerializable(typeof(ApiResponse<LikedAlbumsPage>))]
[JsonSerializable(typeof(ApiResponse<LikedArtistsPage>))]
[JsonSerializable(typeof(ApiResponse<SearchMixed>))]
[JsonSerializable(typeof(ApiResponse<List<SearchMixedItem>>))]
[JsonSerializable(typeof(List<SearchMixedItem>))]
[JsonSerializable(typeof(ApiResponse<PlaylistSearchTracks>))]
[JsonSerializable(typeof(ApiResponse<Q2vSuggestions>))]
[JsonSerializable(typeof(SearchFeedback))]
[JsonSerializable(typeof(Q2vSuggestionFeedback))]
[JsonSerializable(typeof(ApiResponse<StreamsProgress>))]
[JsonSerializable(typeof(TrackStream))]
[JsonSerializable(typeof(ApiResponse<TrackFilter>))]
[JsonSerializable(typeof(ApiResponse<TrackFilters>))]
[JsonSerializable(typeof(ApiResponse<UgcUpload>))]
[JsonSerializable(typeof(UgcUpload))]
[JsonSerializable(typeof(Track))]
[JsonSerializable(typeof(Album))]
[JsonSerializable(typeof(Artist))]
[JsonSerializable(typeof(Playlist))]
// Authentication (bare OAuth JSON, not enveloped).
[JsonSerializable(typeof(DeviceCode))]
[JsonSerializable(typeof(OAuthToken))]
[JsonSerializable(typeof(OAuthErrorResponse))]
internal sealed partial class YandexMusicJsonContext : JsonSerializerContext;
