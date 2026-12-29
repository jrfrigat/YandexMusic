# Contributing

🌐 **English** · [Русский](CONTRIBUTING.ru.md)

Thanks for your interest in the project! Here is a short guide.

## Environment

- .NET SDK **11** (it can build the `net8.0`/`net9.0`/`net10.0`/`net11.0` targets).
- To run the tests for every target, the .NET 8, 9, 10 and 11 runtimes are recommended.

## Build and test

```bash
dotnet restore
dotnet build -c Release
dotnet test  -c Release
```

Run tests for a specific target:

```bash
dotnet test -c Release -f net11.0
```

### Integration tests

`tests/YandexMusic.Tests/Integration` contains tests that hit the real API. They require a Yandex
Music OAuth token and are **skipped automatically when no token is set**.

1. Copy `.env.example` to `.env` and put your token in it:
   ```dotenv
   YANDEX_MUSIC_TOKEN=your_token
   ```
   (`.env` is in `.gitignore` — never commit the token. You can also set the `YANDEX_MUSIC_TOKEN` environment variable instead of `.env`.)
2. Run only the integration tests:
   ```bash
   dotnet test -c Release --filter FullyQualifiedName~Integration
   ```
   Or only the unit tests (no network):
   ```bash
   dotnet test -c Release --filter FullyQualifiedName!~Integration
   ```

## Structure

- `src/YandexMusic` — the core client library.
- `src/YandexMusic.Ynison` — Ynison: real-time playback state and remote control (optional package).
- `src/YandexMusic.Quasar` — Quasar: smart speakers on the local network (optional package).
- `src/YandexMusic.DependencyInjection` — the `AddYandexMusic()` DI integration.
- `samples/YandexMusicTerminal` — an interactive terminal music player (TUI) example.
- `tests/YandexMusic.Tests` — unit and integration tests (xUnit; integration tests use the `[IntegrationFact]` attribute and run only when `YANDEX_MUSIC_TOKEN` is set).
- `docs/` — documentation (DocFX).

## Conventions

- Follow the style from `.editorconfig` (`dotnet format` helps).
- Public methods are asynchronous and accept a `CancellationToken`; use `ConfigureAwait(false)` in library code.
- Throw typed exceptions derived from `YandexMusicException` (in the `YandexMusic` namespace), not `System.Exception`.
- NuGet package versions are managed centrally in `Directory.Packages.props`.
- Accompany new functionality with tests and, when needed, documentation in `docs/`.

## Pull request

1. Create a branch off `main`.
2. Make sure `dotnet build` and `dotnet test` pass without errors.
3. Describe your change in the PR and add an entry to `CHANGELOG.md` and `CHANGELOG.ru.md` (the `Unreleased` sections).

## License

By contributing, you agree that your contribution will be distributed under the [MIT](LICENSE) license.
