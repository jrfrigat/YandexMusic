using System.Globalization;
using System.Resources;

namespace YandexMusicTerminal.Ui;

/// <summary>
/// Strongly-typed access to the player's localized strings. The text itself lives in the
/// <c>Resources/Strings.resx</c> (English, neutral) and <c>Strings.ru.resx</c> (Russian) resource
/// files; the .NET SDK embeds them and builds a satellite assembly per culture. The right language is
/// chosen by <see cref="CultureInfo.CurrentUICulture"/> (the OS UI language), which
/// <see cref="Program"/> may override from the <c>YM_PLAYER_LANG</c> environment variable.
/// </summary>
public static class Strings
{
    private static readonly ResourceManager Manager = new("YandexMusicTerminal.Resources.Strings", typeof(Strings).Assembly);

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture) ?? key;

    private static string Fmt(string key, params object[] args) => string.Format(CultureInfo.CurrentCulture, Get(key), args);

    // Application shell.
    public static string Subtitle => Get(nameof(Subtitle));
    public static string UpdateAvailable(string version) => Fmt(nameof(UpdateAvailable), version);
    public static string UpdateAvailableManual(string version) => Fmt(nameof(UpdateAvailableManual), version);
    public static string UpdateStarted => Get(nameof(UpdateStarted));
    public static string UpdateInstalled => Get(nameof(UpdateInstalled));
    public static string UpdateFailed(string command) => Fmt(nameof(UpdateFailed), command);
    public static string Bye => Get(nameof(Bye));
    public static string NeedsInteractive => Get(nameof(NeedsInteractive));

    // Main menu.
    public static string Menu => Get(nameof(Menu));
    public static string MenuSearch => Get(nameof(MenuSearch));
    public static string MenuAlbums => Get(nameof(MenuAlbums));
    public static string MenuPlaylists => Get(nameof(MenuPlaylists));
    public static string MenuLiked => Get(nameof(MenuLiked));
    public static string MenuMyWave => Get(nameof(MenuMyWave));
    public static string MenuOpenPlayer => Get(nameof(MenuOpenPlayer));
    public static string MenuSignOut => Get(nameof(MenuSignOut));
    public static string MenuQuit => Get(nameof(MenuQuit));
    public static string MenuAbout => Get(nameof(MenuAbout));
    public static string MenuUpdate(string version) => Fmt(nameof(MenuUpdate), version);
    public static string NothingPlaying => Get(nameof(NothingPlaying));
    public static string MenuHotkeys => Get(nameof(MenuHotkeys));
    public static string MenuHotkeyUpdate => Get(nameof(MenuHotkeyUpdate));

    // About.
    public static string About => Get(nameof(About));
    public static string AboutDataDirectory(string path) => Fmt(nameof(AboutDataDirectory), path);
    public static string AboutJournalOn(string path) => Fmt(nameof(AboutJournalOn), path);
    public static string AboutJournalOff => Get(nameof(AboutJournalOff));
    public static string AboutChecking => Get(nameof(AboutChecking));
    public static string AboutNotChecked => Get(nameof(AboutNotChecked));
    public static string AboutUpToDate(string version) => Fmt(nameof(AboutUpToDate), version);
    public static string AboutUpdateFound(string version) => Fmt(nameof(AboutUpdateFound), version);
    public static string AboutCheckFailed => Get(nameof(AboutCheckFailed));
    public static string AboutHotkeys => Get(nameof(AboutHotkeys));
    public static string AboutHotkeyUpdate => Get(nameof(AboutHotkeyUpdate));

    // Remote: speakers on this network.
    public static string RemoteTargetSession => Get(nameof(RemoteTargetSession));
    public static string RemoteTargetSpeaker(string name) => Fmt(nameof(RemoteTargetSpeaker), name);
    public static string RemoteLocalSection => Get(nameof(RemoteLocalSection));
    public static string RemoteLocalScanning => Get(nameof(RemoteLocalScanning));
    public static string RemoteLocalNone => Get(nameof(RemoteLocalNone));
    public static string RemoteLocalDriving => Get(nameof(RemoteLocalDriving));
    public static string SpeakerConnected(string name) => Fmt(nameof(SpeakerConnected), name);
    public static string SpeakerFailed(string message) => Fmt(nameof(SpeakerFailed), message);
    public static string SpeakerBackToSession => Get(nameof(SpeakerBackToSession));
    public static string SpeakerNotOnAccount => Get(nameof(SpeakerNotOnAccount));
    public static string HandOverNeedsSpeaker => Get(nameof(HandOverNeedsSpeaker));
    public static string HandOverNothingPlaying => Get(nameof(HandOverNothingPlaying));
    public static string HandOverSent(string track, string speaker) => Fmt(nameof(HandOverSent), track, speaker);
    public static string SendToDeviceTitle(string track) => Fmt(nameof(SendToDeviceTitle), track);
    public static string HandOverUnconfirmed(string speaker) => Fmt(nameof(HandOverUnconfirmed), speaker);

    // Shared list controls.
    public static string ListHotkeys => Get(nameof(ListHotkeys));

    // Authentication.
    public static string HowToSignIn => Get(nameof(HowToSignIn));
    public static string SignedIn => Get(nameof(SignedIn));
    public static string SignInIncomplete => Get(nameof(SignInIncomplete));
    public static string SignInFailed(string message) => Fmt(nameof(SignInFailed), message);

    public static string FlowToken => Get(nameof(FlowToken));
    public static string FlowQr => Get(nameof(FlowQr));
    public static string FlowDevice => Get(nameof(FlowDevice));
    public static string FlowPassword => Get(nameof(FlowPassword));

    public static string PromptToken => Get(nameof(PromptToken));
    public static string ScanWithApp => Get(nameof(ScanWithApp));
    public static string OrOpen(string url) => Fmt(nameof(OrOpen), url);
    public static string EnterCode(string code) => Fmt(nameof(EnterCode), code);
    public static string WaitingConfirmation => Get(nameof(WaitingConfirmation));
    public static string OpenAndEnterCode(string url, string code) => Fmt(nameof(OpenAndEnterCode), url, code);
    public static string DeviceSignInFailed(string message) => Fmt(nameof(DeviceSignInFailed), message);
    public static string PromptLogin => Get(nameof(PromptLogin));
    public static string PromptPassword => Get(nameof(PromptPassword));
    public static string PasswordSignInFailed(string message) => Fmt(nameof(PasswordSignInFailed), message);
    public static string PasswordHint => Get(nameof(PasswordHint));

    // Search.
    public static string SearchPrompt => Get(nameof(SearchPrompt));
    public static string NothingFound => Get(nameof(NothingFound));

    // Albums.
    public static string LoadingAlbums => Get(nameof(LoadingAlbums));
    public static string NoAlbums => Get(nameof(NoAlbums));
    public static string YourAlbums(int count) => Fmt(nameof(YourAlbums), count);
    public static string LoadingAlbum => Get(nameof(LoadingAlbum));
    public static string AlbumNoTracks => Get(nameof(AlbumNoTracks));

    // Artists.
    public static string LoadingArtist => Get(nameof(LoadingArtist));
    public static string ArtistNoTracks => Get(nameof(ArtistNoTracks));

    // Liked tracks and My Wave.
    public static string LoadingLiked => Get(nameof(LoadingLiked));
    public static string NoLiked => Get(nameof(NoLiked));
    public static string LikedTitle(int count) => Fmt(nameof(LikedTitle), count);
    public static string LoadingWave => Get(nameof(LoadingWave));
    public static string NoWave => Get(nameof(NoWave));
    public static string WaveTitle(int count) => Fmt(nameof(WaveTitle), count);
    public static string MenuTuneWave => Get(nameof(MenuTuneWave));
    public static string LoadingWaveSettings => Get(nameof(LoadingWaveSettings));
    public static string PickWave => Get(nameof(PickWave));
    public static string PickWaveCharacter => Get(nameof(PickWaveCharacter));

    // Stream quality.
    public static string MenuQualityStandard => Get(nameof(MenuQualityStandard));
    public static string MenuQualityLossless => Get(nameof(MenuQualityLossless));
    public static string QualityStandardOn => Get(nameof(QualityStandardOn));
    public static string QualityLosslessOn => Get(nameof(QualityLosslessOn));

    // Playlists.
    public static string LoadingPlaylists => Get(nameof(LoadingPlaylists));
    public static string NoPlaylists => Get(nameof(NoPlaylists));
    public static string YourPlaylists(int count) => Fmt(nameof(YourPlaylists), count);
    public static string TracksSuffix(int count) => Fmt(nameof(TracksSuffix), count);
    public static string LoadingPlaylist => Get(nameof(LoadingPlaylist));
    public static string PlaylistNoTracks => Get(nameof(PlaylistNoTracks));

    // Now playing.
    public static string NowPlayingHeader => Get(nameof(NowPlayingHeader));
    public static string NothingPlayingYet => Get(nameof(NothingPlayingYet));
    public static string StatePlaying => Get(nameof(StatePlaying));
    public static string StatePaused => Get(nameof(StatePaused));
    public static string StateBuffering => Get(nameof(StateBuffering));
    public static string StateStopped => Get(nameof(StateStopped));
    public static string StateEnded => Get(nameof(StateEnded));
    public static string StateError => Get(nameof(StateError));
    public static string StateIdle => Get(nameof(StateIdle));
    public static string VolumeLabel => Get(nameof(VolumeLabel));
    public static string SimulatedSuffix => Get(nameof(SimulatedSuffix));
    public static string TrackCounter(int position, int length) => Fmt(nameof(TrackCounter), position, length);
    public static string NowPlayingKeys => Get(nameof(NowPlayingKeys));
    public static string PlaybackFailed(string reason) => Fmt(nameof(PlaybackFailed), reason);

    // Ynison remote control.
    public static string MenuRemote => Get(nameof(MenuRemote));
    public static string MenuDevice => Get(nameof(MenuDevice));
    public static string MenuLoggingOn => Get(nameof(MenuLoggingOn));
    public static string MenuLoggingOff => Get(nameof(MenuLoggingOff));
    public static string LoggingOn(string path) => Fmt(nameof(LoggingOn), path);
    public static string LoggingOff => Get(nameof(LoggingOff));
    public static string RemoteHeader => Get(nameof(RemoteHeader));
    public static string RemoteFailed(string reason) => Fmt(nameof(RemoteFailed), reason);
    public static string RemoteDevices => Get(nameof(RemoteDevices));
    public static string RemoteNoDevices => Get(nameof(RemoteNoDevices));
    public static string RemoteNothing => Get(nameof(RemoteNothing));
    public static string RemoteActive => Get(nameof(RemoteActive));
    public static string RemoteOffline => Get(nameof(RemoteOffline));
    public static string RemoteUnknownDevice => Get(nameof(RemoteUnknownDevice));
    public static string RemoteStartedOn(string device) => Fmt(nameof(RemoteStartedOn), device);
    public static string RemoteCommandFailed(string reason) => Fmt(nameof(RemoteCommandFailed), reason);
    public static string RemoteKeys => Get(nameof(RemoteKeys));
    public static string RemoteReconnecting(string reason) => Fmt(nameof(RemoteReconnecting), reason);
    public static string RemoteSessionClosed => Get(nameof(RemoteSessionClosed));
    public static string RemoteQueueEnd => Get(nameof(RemoteQueueEnd));
    public static string RemoteQueueStart => Get(nameof(RemoteQueueStart));
    public static string RemoteShuffleOn => Get(nameof(RemoteShuffleOn));
    public static string RemoteShuffleOff => Get(nameof(RemoteShuffleOff));
    public static string RemoteRepeatNone => Get(nameof(RemoteRepeatNone));
    public static string RemoteRepeatAll => Get(nameof(RemoteRepeatAll));
    public static string RemoteRepeatOne => Get(nameof(RemoteRepeatOne));
    public static string RemoteSessionOnly => Get(nameof(RemoteSessionOnly));
    public static string DeviceHeader => Get(nameof(DeviceHeader));
    public static string DeviceStateActive => Get(nameof(DeviceStateActive));
    public static string DeviceStatePassive => Get(nameof(DeviceStatePassive));
    public static string DeviceStateConnecting => Get(nameof(DeviceStateConnecting));
    public static string DeviceStateDisconnected => Get(nameof(DeviceStateDisconnected));
    public static string DeviceNothing => Get(nameof(DeviceNothing));
    public static string DeviceKeys => Get(nameof(DeviceKeys));
    public static string DeviceFailed(string reason) => Fmt(nameof(DeviceFailed), reason);
    public static string DeviceNoToken => Get(nameof(DeviceNoToken));

    // Per-track actions (now playing).
    public static string LikeMarker => Get(nameof(LikeMarker));
    public static string NotLikedMarker => Get(nameof(NotLikedMarker));
    public static string LikeAdded => Get(nameof(LikeAdded));
    public static string LikeRemoved => Get(nameof(LikeRemoved));
    public static string DislikeDone => Get(nameof(DislikeDone));
    public static string ActionFailed => Get(nameof(ActionFailed));
    public static string SimilarStarting => Get(nameof(SimilarStarting));

    // Lyrics.
    public static string LyricsLoading => Get(nameof(LyricsLoading));
    public static string LyricsUnavailable => Get(nameof(LyricsUnavailable));
    public static string LyricsHeader => Get(nameof(LyricsHeader));
    public static string LyricsKeys => Get(nameof(LyricsKeys));

    // Search tabs.
    public static string SearchTabTracks => Get(nameof(SearchTabTracks));
    public static string SearchTabArtists => Get(nameof(SearchTabArtists));
    public static string SearchTabAlbums => Get(nameof(SearchTabAlbums));
    public static string SearchTabPlaylists => Get(nameof(SearchTabPlaylists));
    public static string LoadMore => Get(nameof(LoadMore));
    public static string LoadingMore => Get(nameof(LoadingMore));
    public static string RetryHint => Get(nameof(RetryHint));
    public static string SearchTabsKeys => Get(nameof(SearchTabsKeys));
    public static string ScreenFailed(string reason) => Fmt(nameof(ScreenFailed), reason);
}
