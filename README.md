# TruffleBites

A Windows desktop app for keeping track of the movies you've watched, built on your own [TMDB](https://www.themoviedb.org) account. Rate with a knob, tag and favorite, track how much of an actor's or director's work you've seen, and compare your taste with a friend's.

[![build](https://github.com/KrisLich/TruffleBites/actions/workflows/build.yml/badge.svg)](https://github.com/KrisLich/TruffleBites/actions/workflows/build.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![Windows](https://img.shields.io/badge/platform-Windows-0078D4)
![License](https://img.shields.io/badge/license-MIT-green)

![Watched list](docs/images/watched.png)

## Features

- **Your TMDB library, one app.** Sign in through TMDB (no password handled by the app) and see your rated movies with posters, genres, director, runtime, tags, and favorites.
- **Rating knob.** Rate in tenths (4.6) by turning a knob. TMDB only stores half points, so the exact score is kept on your PC and the nearest half point goes to TMDB.
- **Watchlist, favorites, and tags.** Rate straight from the watchlist and the movie moves to Watched. Tags are real TMDB lists with colours you choose.
- **Actors and Directors.** Open any actor or director and see what percentage of their films you've seen, which ones you haven't, and add the rest to your watchlist. Pin the ones you follow.
- **Compare with a friend.** Export your ratings to a file, import a friend's, and see where you agree, where you differ the most, and what only one of you has seen.
- **Details.** Synopsis, tagline, cast, and a gallery of every poster TMDB has, opening in full resolution.
- **Extras.** Total watch time, animated/live-action filter, accent-insensitive search ("amelie" finds "Amélie"), drag-and-drop import.

| Compare | Rating knob |
|---|---|
| ![Compare](docs/images/compare.png) | ![Knob](docs/images/knob.png) |

## Getting started

### Download

Get the latest zip from [Releases](https://github.com/KrisLich/TruffleBites/releases), unzip it, and run `TruffleBites.UI.exe`. The build is self-contained, so you don't need to install .NET. Windows may show a "protected your PC" notice because the app isn't code-signed: choose **More info**, then **Run anyway**.

### Build from source

Requires the .NET 10 SDK on Windows.

```bash
git clone https://github.com/KrisLich/TruffleBites.git
cd TruffleBites
dotnet run --project TruffleBites.UI
```

### First run

TruffleBites needs your own free TMDB API key (themoviedb.org, then Settings, then API). The app asks for it on first launch, checks that it works, and stores it encrypted on your PC. Then you sign in with your TMDB account in the browser.

## How it's built

```mermaid
flowchart TB
    UI["TruffleBites.UI (WPF)<br/>views, view models"]
    INF["TruffleBites.Infrastructure<br/>TMDbLib adapters, file storage"]
    CORE["TruffleBites.Core<br/>domain, interfaces, services<br/>(no WPF, no TMDbLib)"]
    TESTS["TruffleBites.Core.Tests"]
    UI --> CORE
    UI --> INF
    INF --> CORE
    TESTS --> CORE
```

- **MVVM** with the CommunityToolkit source generators. Windows and pages contain no logic; view models never touch WPF types or TMDbLib.
- **Core owns the rules and the interfaces.** Rating rounding, the export file format and its validation, comparison, filmography statistics, the tag and favorites stores: all plain C# with no UI or network dependency, and covered by unit tests with hand-written fakes.
- **TMDbLib stays behind interfaces.** Only the adapters in `Infrastructure/` know about it; everything else sees Core's own types.
- **Dependency injection** with the generic host. Each login gets its own scope, so one account's data can never appear under another after signing out.
- **Shared in-memory stores** (tags, favorites, ratings catalog) keep every page consistent without extra requests, and tell each other about changes through a messenger.
- **Defensive by default.** Imported files are treated as untrusted (size limits, schema checks, scale checks), writes to disk are atomic, and a global handler logs crashes with the API key redacted.

```
TruffleBites/
├─ TruffleBites.Core/            domain, interfaces, services (pure logic)
├─ TruffleBites.Infrastructure/  TMDbLib adapters, JSON/DPAPI storage
├─ TruffleBites.UI/              WPF app: Features/, Services/, Shared/, Controls/
├─ TruffleBites.Core.Tests/      xUnit tests, mirroring Core's folders
├─ docs/images/
└─ .github/workflows/            build + release
```

Run the tests with `dotnet test`.

## Decisions worth explaining

- **Comparison uses export files.** As far as I can find, TMDB's API only exposes ratings for the account that is signed in, so a friend's ratings can't be read directly. Exchanging a small, validated JSON file works offline and needs no extra login.
- **Tags are TMDB lists.** This gives tags a real home on your account with no extra storage, but lists created through this version of the API are public, so tag names may be visible on your TMDB profile.
- **Exact ratings live locally.** TMDB accepts half points only, so the tenths are stored in a small file per account, and ignored automatically if the rating is later changed elsewhere.

## Your data

Everything is stored under `%LOCALAPPDATA%\TruffleBites`: your API key and TMDB session (encrypted with Windows DPAPI), the movie-details cache, imported lists, tag colours, exact ratings, pinned people, and a crash log. Nothing is sent anywhere except TMDB (and Gravatar, to check for a profile picture if TMDB has none).

## Known limitations

- Windows only (WPF).
- Exact ratings, tag colours, and pinned people are stored on one PC and don't sync.
- Tag lists are public on TMDB; TMDB has no custom ordering for lists.
- Movies only (no TV shows).

## Credits

Built with [WPF-UI](https://github.com/lepoco/wpfui), [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet), and [TMDbLib](https://github.com/jellyfin/TMDbLib).

<img src="docs/images/tmdb-logo.png" alt="TMDB" height="20">

This product uses the TMDB API but is not endorsed or certified by TMDB.

## License

[MIT](LICENSE)

## Contributing: 

commit messages follow [Conventional Commits](https://www.conventionalcommits.org/).
