# YandexMusicTerminal

An interactive terminal music player built on the **YandexMusic** library — a sample that doubles as a
reference for structuring a real TUI app around the client.

Download ready-to-run Windows and Linux builds from the
[Releases](https://github.com/jrfrigat/YandexMusic/releases) page
(`ymt-<version>-win-x64.zip` / `ymt-<version>-linux-x64.tar.gz`,
self-contained), or run it from source:

```bash
dotnet run --project samples/YandexMusicTerminal
```

## Features

- **Sign in** four ways — OAuth token, device-code flow, QR code, or login + password — with the
  session cached to disk so subsequent runs start already authenticated. (To get a token, see
  [Getting an OAuth token](../../README.md#getting-an-oauth-token); the QR and device-code methods
  need no token at all.) The cache is plain JSON — token and cookies — at
  `%APPDATA%\yandexmusic-player\session.json` on Windows or `~/.config/yandexmusic-player/session.json`
  on Linux/macOS, readable only by your user account.
- **Search tracks** and start playback from any result (the whole result set becomes the queue).
- **Browse your albums** and **your playlists**, and drill into either's tracklist.
- **Liked** — your "liked" tracks; **My Wave** — your personal radio, played as a radio session that
  keeps fetching new batches and learns from what you play or skip. **Tune My Wave** (`t`) picks an
  activity wave and a character first; the character is passed as a session seed, so the radio
  starts already tuned.
- **Quality** (`h`) switches streams between standard MP3 and lossless FLAC. If Windows cannot open
  the lossless stream, the track falls back to MP3 instead of going silent.
- **Remote control** (`r`) — the Ynison screen: live playback state of every device on the account,
  pause/tracks/volume commands, shuffle and repeat modes, 10-second seeking, and "play on this device"
  via keys `1-9`.
- **Listen from other devices** (`d`) — makes this computer a Ynison playback device: start music in
  the Yandex Music app on your phone or the web and it plays here. The session queue is built from the
  catalogue, and what you listen to is reported back so recommendations keep learning.
- **Now playing** — a live view with an animated equalizer, a real-time progress bar, a volume meter,
  and auto-advance through the queue. Listening activity is reported through the `plays` endpoint.

### Keyboard controls

Every list (the menu and all selection screens) is cursor-driven with a hotkey bar along the bottom.
**`Esc` always goes back**, and the menu's single-key shortcuts are matched by physical key, so they
work on non-Latin keyboard layouts too (the key in the `p` position opens the player whatever your
layout types).

The **main menu**:

| Key | Action |
| --- | --- |
| `↑` / `↓` · `enter` | move · select |
| `s` · `a` · `l` | search · my albums · my playlists |
| `f` · `w` · `t` | liked · my wave · tune my wave |
| `p` | open player (now playing) |
| `r` | Ynison remote control |
| `d` | listen from other devices (be a Ynison device) |
| `h` | stream quality: standard / lossless |
| `o` · `q` | sign out · quit |

Any **selection screen**: `↑`/`↓` move · `enter` select · `Esc` back.

The **search screen** picks a category first (tracks, albums, playlists), pages through results with
a "More…" row, and drills into a picked album's or playlist's tracklist; `Esc` returns to the tabs.

In the **now-playing view**:

| Key | Action |
| --- | --- |
| `space` / `p` | play / pause |
| `→` / `n` | next track |
| `←` / `b` | previous track |
| `,` / `.` | seek 10 seconds back / forward |
| `↑` / `↓` | volume up / down |
| `m` | toggle shuffle |
| `e` | cycle repeat (off / queue / track) |
| `l` | like / unlike the current track (shown as `♥`/`♡`) |
| `x` | dislike the track and skip it |
| `t` | lyrics (scroll with `↑`/`↓`, page with `PgUp`/`PgDn`) |
| `i` | endless radio of similar tracks |
| `s` | stop |
| `q` / `Esc` | back to menu |

In the **remote control** (`r`): `space` pauses, `←`/`→` switch tracks, `↑`/`↓` change volume,
`s` toggles shuffle, `e` cycles repeat (off / queue / track), `,` and `.` seek 10 seconds back and
forward, `1-9` pick a device, `0` returns keys to the session, `t` sends the current track to a
speaker, `r` rescans the network, `q` leaves.

In **device mode** (`d`): `a` takes playback to this computer, `space` pauses, `←`/`→` switch tracks
of the session, `,`/`.` seek, `↑`/`↓` change this device's volume, `s` toggles shuffle, `e` cycles
repeat, `r` hands playback back, `w` takes playback here and starts My Wave, and `q` leaves.

## Playback & platforms

Audio goes through a single seam, [`IAudioPlayer`](Playback/IAudioPlayer.cs):

- **`NAudioPlayer`** — real playback on **Windows** via NAudio (Media Foundation + WaveOut), with true
  volume control. Compiled only under the `WINDOWS` target.
- **`SimulatedAudioPlayer`** — a silent player that advances a position clock in real time, so the
  whole UI works without a subscription, a token, or any native dependency. This is the default on
  Linux/macOS and the universal fallback.
- **`ResilientAudioPlayer`** — composes the two: it prefers the real backend and transparently falls
  back to the simulation per track if a stream can't be opened.

The project targets a Windows TFM on Windows (so NAudio's Windows assemblies resolve) and plain
`net11.0` elsewhere, so it builds and runs everywhere. Swapping in a cross-platform backend (e.g.
LibVLC) means adding one `IAudioPlayer` and changing one line in [`Program.cs`](Program.cs).

## Architecture

Composition happens in [`Program.cs`](Program.cs); everything else is resolved through DI and depends
only on abstractions.

```
Program (composition root)
  └─ PlayerApp ............ banner, auth gate, main menu, screen dispatch
       ├─ AuthService ..... restore session ▸ pick an IAuthFlow ▸ persist
       │    └─ IAuthFlow .. Token · DeviceCode · Qr · Password
       ├─ Screens ......... MainMenu · Search · Albums · Album · Playlists · Playlist · TrackList
       │                    (Liked / My Wave) · NowPlaying — list screens share a SelectionView
       ├─ IMusicCatalog ... anti-corruption layer over IYandexMusicClient
       │                    (returns the UI's own view-models, not library models)
       └─ PlaybackController . queue + transport brain over IAudioPlayer
            └─ IAudioPlayer .. Resilient ▸ { NAudio | Simulated }
```

| Layer | Responsibility | Key seam |
| --- | --- | --- |
| `Auth` | Sign-in methods + session persistence | `IAuthFlow`, `ISessionStore` |
| `Catalog` | Talks to the library, maps to view-models | `IMusicCatalog` |
| `Playback` | Queue, transport, audio output | `IAudioPlayer`, `PlaybackController` |
| `Screens` | Spectre.Console UI | (one class per screen) |

### Localization

The UI is localized via standard .NET resources. Strings live in
[`Resources/Strings.resx`](Resources/Strings.resx) (English, neutral) and
[`Resources/Strings.ru.resx`](Resources/Strings.ru.resx) (Russian); the SDK builds a satellite assembly per
culture and `Ui/Strings` reads them through a `ResourceManager`. The language follows the OS UI
language (`CultureInfo.CurrentUICulture`) — so it's Russian out of the box on a Russian system — and
`YM_PLAYER_LANG=ru|en` overrides it. **Add a language** by dropping in a new `Strings.<culture>.resx`;
no code changes. (The project sets `InvariantGlobalization=false` so cultures are available, since the
library defaults it to `true`.)

### Extending it

- **New audio backend** — implement `IAudioPlayer`, register it in `Program.cs`.
- **New sign-in method** — implement `IAuthFlow`, add one `AddSingleton<IAuthFlow, …>()`.
- **New screen** — add a screen class and a menu entry in `PlayerApp`.
- **New language** — add a `Strings.<culture>.resx`; everything else is automatic.
- **Playback features** (shuffle, repeat, gapless) live in `PlaybackController`; the UI is unaffected.

## Dependencies

[Spectre.Console](https://spectreconsole.net/) (TUI) · [QRCoder](https://github.com/codebude/QRCoder)
(QR rendering) · [NAudio](https://github.com/naudio/NAudio) (Windows audio) ·
`Microsoft.Extensions.DependencyInjection` (composition).
