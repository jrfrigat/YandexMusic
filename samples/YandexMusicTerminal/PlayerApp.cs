using Spectre.Console;
using YandexMusic;
using YandexMusicTerminal.Auth;
using YandexMusicTerminal.Catalog;
using YandexMusicTerminal.Diagnostics;
using YandexMusicTerminal.Playback;
using YandexMusicTerminal.Screens;
using YandexMusicTerminal.Ui;

namespace YandexMusicTerminal;

/// <summary>
/// The top-level application: shows the banner, ensures the user is signed in, then runs the main
/// menu, dispatching to the feature screens and the now-playing view. It owns no UI details itself —
/// it just wires screens, auth and playback together.
/// </summary>
public sealed class PlayerApp
{
    private readonly IYandexMusicClient _client;
    private readonly AuthService _auth;
    private readonly PlaybackController _controller;
    private readonly IMusicCatalog _catalog;
    private readonly MainMenuScreen _menu;
    private readonly SearchScreen _search;
    private readonly AlbumsScreen _albums;
    private readonly PlaylistsScreen _playlists;
    private readonly TrackListScreen _trackList;
    private readonly NowPlayingScreen _nowPlaying;
    private readonly RemoteScreen _remote;
    private readonly DeviceModeScreen _deviceMode;
    private readonly AboutScreen _about;
    private readonly NoticeBoard _notices;
    private readonly RequestLog _log;

    /// <summary>Creates the application.</summary>
    public PlayerApp(
        IYandexMusicClient client,
        AuthService auth,
        PlaybackController controller,
        IMusicCatalog catalog,
        MainMenuScreen menu,
        SearchScreen search,
        AlbumsScreen albums,
        PlaylistsScreen playlists,
        TrackListScreen trackList,
        NowPlayingScreen nowPlaying,
        RemoteScreen remote,
        DeviceModeScreen deviceMode,
        AboutScreen about,
        NoticeBoard notices,
        RequestLog log)
    {
        _client = client;
        _auth = auth;
        _controller = controller;
        _catalog = catalog;
        _menu = menu;
        _search = search;
        _albums = albums;
        _playlists = playlists;
        _trackList = trackList;
        _nowPlaying = nowPlaying;
        _remote = remote;
        _deviceMode = deviceMode;
        _about = about;
        _notices = notices;
        _log = log;

        // The same failure, for when the user is not on the now-playing screen to see its toast.
        _controller.Failed += ex => _notices.Post(Strings.PlaybackFailed(ex.Message));
    }

    /// <summary>Runs the app until the user quits.</summary>
    /// <param name="cancellationToken">A token to cancel.</param>
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        AnsiConsole.Write(new FigletText("Yandex Music").Color(Color.Yellow));
        AnsiConsole.MarkupLine($"[grey]{Strings.Subtitle}[/] [yellow]{Markup.Escape(UpdateChecker.CurrentVersion)}[/]\n");

        if (!await _auth.EnsureSignedInAsync(_client, cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        while (!cancellationToken.IsCancellationRequested)
        {
            var action = await _menu.RunAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                switch (action)
                {
                    case MainMenuAction.Search:
                        await PlayAndShowAsync(await _search.RunAsync(cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);
                        break;
                    case MainMenuAction.Albums:
                        await PlayAndShowAsync(await _albums.RunAsync(cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);
                        break;
                    case MainMenuAction.Playlists:
                        await PlayAndShowAsync(await _playlists.RunAsync(cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);
                        break;
                    case MainMenuAction.Liked:
                        await PlayAndShowAsync(await _trackList.RunLikedAsync(cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);
                        break;
                    case MainMenuAction.MyWave:
                        await PlayAndShowAsync(await _trackList.RunWaveAsync(cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);
                        break;
                    case MainMenuAction.TuneWave:
                        await PlayAndShowAsync(await _trackList.RunTunedWaveAsync(cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);
                        break;
                    case MainMenuAction.Quality:
                        _catalog.PreferLossless = !_catalog.PreferLossless;
                        _notices.Post(_catalog.PreferLossless ? Strings.QualityLosslessOn : Strings.QualityStandardOn);
                        break;
                    case MainMenuAction.NowPlaying:
                        await _nowPlaying.RunAsync(cancellationToken).ConfigureAwait(false);
                        break;
                    case MainMenuAction.Remote:
                        await _remote.RunAsync(cancellationToken).ConfigureAwait(false);
                        break;
                    case MainMenuAction.DeviceMode:
                        await _deviceMode.RunAsync(cancellationToken).ConfigureAwait(false);
                        break;
                    case MainMenuAction.Logging:
                        _notices.Post(_log.Toggle()
                            ? Strings.LoggingOn(_log.FilePath)
                            : Strings.LoggingOff);
                        break;
                    case MainMenuAction.About:
                        if (await _about.RunAsync(cancellationToken).ConfigureAwait(false) &&
                            await ApplyUpdateAsync(cancellationToken).ConfigureAwait(false))
                        {
                            return;
                        }

                        break;
                    case MainMenuAction.Update:
                        if (await ApplyUpdateAsync(cancellationToken).ConfigureAwait(false))
                        {
                            return;
                        }

                        break;
                    case MainMenuAction.SignOut:
                        _auth.SignOut(_client);
                        if (!await _auth.EnsureSignedInAsync(_client, cancellationToken).ConfigureAwait(false))
                        {
                            return;
                        }

                        break;
                    case MainMenuAction.Quit:
                        return;
                }
            }
            catch (Exception ex)
            {
                // A failing screen (network drop, API error, protocol quirk) must never exit the
                // app: hand the error to the menu, which shows it briefly and lets it expire.
                _notices.Post(Strings.ScreenFailed(ex.Message));
            }
        }
    }

    /// <summary>
    /// Hands the update to the installer and reports whether the app has to end for it to take
    /// effect. It always does when the installer actually ran: on Windows the installer is waiting
    /// for this process to release its own executable, and on Linux it has already replaced the
    /// build this process is still running.
    /// </summary>
    private async Task<bool> ApplyUpdateAsync(CancellationToken cancellationToken)
    {
        switch (await Updater.StartAsync(cancellationToken).ConfigureAwait(false))
        {
            case UpdateLaunch.QuitToApply:
                AnsiConsole.MarkupLine($"\n[yellow]{Markup.Escape(Strings.UpdateStarted)}[/]");
                return true;
            case UpdateLaunch.RestartToApply:
                AnsiConsole.MarkupLine($"\n[green]{Markup.Escape(Strings.UpdateInstalled)}[/]");
                return true;
            default:
                _notices.Post(Strings.UpdateFailed(Updater.Command));
                return false;
        }
    }

    private async Task PlayAndShowAsync(PlayRequest? request, CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return;
        }

        var origin = request.Origin ?? new PlaybackOrigin("app");
        var items = request.Tracks.Select(t => TrackList.ToPlaybackItem(t, origin, _catalog)).ToList();
        Func<CancellationToken, Task<IReadOnlyList<PlaybackItem>>>? continuation = null;
        if (request.Origin?.RadioKey is { Length: > 0 } radioKey)
        {
            continuation = TrackList.RadioContinuation(request.Origin.From, radioKey, _catalog);
        }

        await _controller.PlayAsync(items, request.StartIndex, continuation, cancellationToken).ConfigureAwait(false);
        await _nowPlaying.RunAsync(cancellationToken).ConfigureAwait(false);
    }
}
