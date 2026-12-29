using Spectre.Console;
using Spectre.Console.Rendering;
using YandexMusicTerminal.Catalog;
using YandexMusicTerminal.Diagnostics;
using YandexMusicTerminal.Playback;
using YandexMusicTerminal.Ui;

namespace YandexMusicTerminal.Screens;

/// <summary>The action chosen from the main menu.</summary>
public enum MainMenuAction
{
    /// <summary>Open the track search.</summary>
    Search,

    /// <summary>Open the user's albums.</summary>
    Albums,

    /// <summary>Open the user's playlists.</summary>
    Playlists,

    /// <summary>Open the user's liked tracks.</summary>
    Liked,

    /// <summary>Open "My Wave".</summary>
    MyWave,

    /// <summary>Pick a wave (My Wave or an activity) and its character, then play it.</summary>
    TuneWave,

    /// <summary>Open the now-playing view.</summary>
    NowPlaying,

    /// <summary>Open the Ynison remote control.</summary>
    Remote,

    /// <summary>Make this computer a Ynison playback device.</summary>
    DeviceMode,

    /// <summary>Switch streams between standard and lossless quality.</summary>
    Quality,

    /// <summary>Turn the request journal on or off.</summary>
    Logging,

    /// <summary>Open the "About" screen.</summary>
    About,

    /// <summary>Install the available update.</summary>
    Update,

    /// <summary>Sign out.</summary>
    SignOut,

    /// <summary>Quit the app.</summary>
    Quit,
}

/// <summary>
/// The main menu, rendered as a cursor-driven list with a persistent hotkey bar along the bottom.
/// Besides arrow-key navigation, every entry has a single-key shortcut matched by physical
/// <see cref="ConsoleKey"/> (so they work on non-Latin keyboard layouts too — pressing the key in the
/// "p" position opens the player regardless of layout). The currently-playing track is shown on top.
/// </summary>
public sealed class MainMenuScreen
{
    private static readonly (MainMenuAction Action, ConsoleKey Key, char Hint)[] BaseItems =
    [
        (MainMenuAction.Search, ConsoleKey.S, 's'),
        (MainMenuAction.Albums, ConsoleKey.A, 'a'),
        (MainMenuAction.Playlists, ConsoleKey.L, 'l'),
        (MainMenuAction.Liked, ConsoleKey.F, 'f'),
        (MainMenuAction.MyWave, ConsoleKey.W, 'w'),
        (MainMenuAction.TuneWave, ConsoleKey.T, 't'),
        (MainMenuAction.NowPlaying, ConsoleKey.P, 'p'),
        (MainMenuAction.Remote, ConsoleKey.R, 'r'),
        (MainMenuAction.DeviceMode, ConsoleKey.D, 'd'),
        (MainMenuAction.Quality, ConsoleKey.H, 'h'),
        (MainMenuAction.Logging, ConsoleKey.G, 'g'),
        (MainMenuAction.About, ConsoleKey.I, 'i'),
        (MainMenuAction.SignOut, ConsoleKey.O, 'o'),
        (MainMenuAction.Quit, ConsoleKey.Q, 'q'),
    ];

    private readonly PlaybackController _controller;
    private readonly NoticeBoard _notices;
    private readonly RequestLog _log;
    private readonly IMusicCatalog _catalog;
    private readonly UpdateChecker _updates;

    // The selection is an action, not an index, because the entry list grows the moment the update
    // check finds something. Tracking the index would silently move the cursor under the user.
    private MainMenuAction _selected = MainMenuAction.Search;

    /// <summary>Creates the main menu.</summary>
    /// <param name="controller">The playback controller, for the now-playing status line.</param>
    /// <param name="notices">The board carrying what the screen the user just left had to say.</param>
    /// <param name="log">The request journal, whose menu entry shows and flips its state.</param>
    /// <param name="updates">The update checker, whose finding is shown above the menu.</param>
    /// <param name="catalog">The catalog, whose stream quality the menu shows and flips.</param>
    public MainMenuScreen(PlaybackController controller, NoticeBoard notices, RequestLog log, UpdateChecker updates, IMusicCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        _catalog = catalog;
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(notices);
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(updates);
        _controller = controller;
        _notices = notices;
        _log = log;
        _updates = updates;
    }

    /// <summary>Runs the menu until the user makes a choice.</summary>
    /// <param name="cancellationToken">A token to cancel.</param>
    /// <returns>The chosen action.</returns>
    public async Task<MainMenuAction> RunAsync(CancellationToken cancellationToken = default)
    {
        var result = MainMenuAction.Quit;
        var chosen = false;

        await AnsiConsole.Live(Build())
            .AutoClear(true)
            .StartAsync(async live =>
            {
                while (!chosen && !cancellationToken.IsCancellationRequested)
                {
                    live.UpdateTarget(Build());

                    while (TryReadKey(out var key))
                    {
                        var items = CurrentItems();
                        var index = IndexOf(items, _selected);
                        switch (key)
                        {
                            case ConsoleKey.UpArrow or ConsoleKey.K:
                                _selected = items[(index - 1 + items.Length) % items.Length].Action;
                                break;
                            case ConsoleKey.DownArrow or ConsoleKey.J:
                                _selected = items[(index + 1) % items.Length].Action;
                                break;
                            case ConsoleKey.Enter:
                                result = _selected;
                                chosen = true;
                                break;
                            case ConsoleKey.Escape:
                                result = MainMenuAction.Quit;
                                chosen = true;
                                break;
                            default:
                                var shortcut = Array.FindIndex(items, item => item.Key == key);
                                if (shortcut >= 0)
                                {
                                    _selected = items[shortcut].Action;
                                    result = _selected;
                                    chosen = true;
                                }

                                break;
                        }

                        if (chosen)
                        {
                            break;
                        }
                    }

                    await Task.Delay(60, cancellationToken).ConfigureAwait(false);
                }
            }).ConfigureAwait(false);

        return result;
    }

    private static bool TryReadKey(out ConsoleKey key)
    {
        key = default;
        try
        {
            if (!Console.KeyAvailable)
            {
                return false;
            }

            key = Console.ReadKey(intercept: true).Key;
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>
    /// The entries as they stand right now. "Update" only exists while there is one to install and
    /// this platform has an installer to run; everywhere else the notice line carries the manual
    /// command instead of offering a key that would do nothing.
    /// </summary>
    private (MainMenuAction Action, ConsoleKey Key, char Hint)[] CurrentItems()
        => _updates.Available is not null && Updater.IsSupported
            ? [(MainMenuAction.Update, ConsoleKey.U, 'u'), .. BaseItems]
            : BaseItems;

    private static int IndexOf((MainMenuAction Action, ConsoleKey Key, char Hint)[] items, MainMenuAction action)
        => Math.Max(0, Array.FindIndex(items, item => item.Action == action));

    private Rows Build()
    {
        var rows = new List<IRenderable> { new Markup(NowPlayingLine()), new Text(string.Empty) };

        // Not a toast: an available update stays on the menu until the user acts on it, but it never
        // interrupts anything either.
        if (_updates.Available is { } update)
        {
            var line = Updater.IsSupported
                ? Strings.UpdateAvailable(update.Version)
                : Strings.UpdateAvailableManual(update.Version);
            rows.Add(new Markup($"[yellow]{Markup.Escape(line)}[/]"));
            rows.Add(new Text(string.Empty));
        }

        if (_notices.Peek() is { } notice)
        {
            rows.Add(new Markup($"[grey]{Markup.Escape(notice)}[/]"));
            rows.Add(new Text(string.Empty));
        }

        var items = CurrentItems();
        var index = IndexOf(items, _selected);
        for (var i = 0; i < items.Length; i++)
        {
            var (action, _, hint) = items[i];
            var label = LabelFor(action);
            rows.Add(new Markup(i == index
                ? $"[green]▶[/] [white]{label}[/] [grey]({hint})[/]"
                : $"  [grey]{label} ({hint})[/]"));
        }

        var panel = new Panel(new Rows(rows))
            .Header(Strings.Menu)
            .Border(BoxBorder.Rounded)
            .BorderColor(Color.Grey)
            .Padding(2, 1);

        var hotkeys = items.Length > BaseItems.Length
            ? Strings.MenuHotkeys + Strings.MenuHotkeyUpdate
            : Strings.MenuHotkeys;
        return new Rows(panel, new Markup(hotkeys));
    }

    private string LabelFor(MainMenuAction action) => action switch
    {
        MainMenuAction.Search => Strings.MenuSearch,
        MainMenuAction.Albums => Strings.MenuAlbums,
        MainMenuAction.Playlists => Strings.MenuPlaylists,
        MainMenuAction.Liked => Strings.MenuLiked,
        MainMenuAction.MyWave => Strings.MenuMyWave,
        MainMenuAction.TuneWave => Strings.MenuTuneWave,
        MainMenuAction.NowPlaying => Strings.MenuOpenPlayer,
        MainMenuAction.Remote => Strings.MenuRemote,
        MainMenuAction.DeviceMode => Strings.MenuDevice,
        MainMenuAction.Quality => _catalog.PreferLossless ? Strings.MenuQualityLossless : Strings.MenuQualityStandard,
        MainMenuAction.Logging => _log.IsEnabled ? Strings.MenuLoggingOn : Strings.MenuLoggingOff,
        MainMenuAction.About => Strings.MenuAbout,
        MainMenuAction.Update => Strings.MenuUpdate(_updates.Available?.Version ?? string.Empty),
        MainMenuAction.SignOut => Strings.MenuSignOut,
        MainMenuAction.Quit => Strings.MenuQuit,
        _ => action.ToString(),
    };

    private string NowPlayingLine()
    {
        if (_controller.Current is not { } item)
        {
            return Strings.NothingPlaying;
        }

        var state = _controller.State switch
        {
            PlaybackState.Playing => "[green]▶[/]",
            PlaybackState.Paused => "[yellow]⏸[/]",
            PlaybackState.Buffering => "[blue]…[/]",
            _ => "[grey]■[/]",
        };

        return $"{state} [white]{Markup.Escape(Format.Truncate(item.Title, 40))}[/] [grey]— {Markup.Escape(Format.Truncate(item.Artist, 30))}[/]";
    }
}
