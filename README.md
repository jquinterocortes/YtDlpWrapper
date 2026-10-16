# YtDlpWrapper

An interactive console wrapper around [yt-dlp](https://github.com/yt-dlp/yt-dlp).
Instead of remembering yt-dlp flags, pick options from a menu: search by name,
download with presets, queue URLs, inspect a video before downloading, and update
yt-dlp itself. UI available in Spanish and English.

> **Disclaimer:** this tool is not affiliated with, endorsed by, or sponsored by
> YouTube, Google, or the yt-dlp project. yt-dlp and ffmpeg are not included with
> this repository. You are responsible for complying with the terms of service of
> the sites you download from and with applicable copyright law. Download only
> content you own or that is licensed for that purpose.
>
> **Aviso:** esta herramienta no está afiliada, respaldada ni patrocinada por
> YouTube, Google ni el proyecto yt-dlp. yt-dlp y ffmpeg no se incluyen en este
> repositorio. Eres responsable de cumplir los términos de servicio de los sitios
> de los que descargues y la ley de copyright aplicable. Descarga solo contenido
> propio o con licencia que lo permita.

## Features

- **Search by name** — type a song or video name and pick from the top results
  (yt-dlp `ytsearchN:` with `--flat-playlist`, YouTube). Select one or several
  results, then inspect, download immediately, or push to the queue as resolved
  watch URLs. Every download lands in its own folder under the output directory,
  named after the query you typed (queued results keep that folder).
- **Search from iTunes** — reads the tracks you selected in iTunes (one or many)
  through the same late-bound COM protocol as iTunesMatchTagger (no interop
  assembly needed) and runs a name search for each one.
- **Search from files** — paste music file paths (drag & drop pastes quoted
  paths; wildcards and folders are accepted), and the song name and artist are
  read from each file's tags (TagLib#), falling back to "Artist - Title"
  filename parsing.
- **Search from a text file** — reads a `.txt` with one song per line and runs a
  name search per line.
- **Bulk download flow** — the three sources above share one flow: it always
  asks for the format (preset), then for every song searches and downloads all
  the returned sources (top-N results, 10 by default and configurable in
  Settings), with a downloaded/failed summary at the end. Each search groups
  its sources into their own folder under the output directory, named after
  the search text (queued bulk items keep their folder). Downloading all
  sources can also be replaced by pushing them to the queue as resolved watch
  URLs.
- **Download URL(s)** — paste one or more URLs, pick a preset, optionally inspect each
  URL first, then download immediately or push to the queue. Live progress bar.
  Each URL is saved in its own folder under the output directory, named after the
  video id (or host + path for non-YouTube links).
- **Download queue** — persistent (survives restarts), processed one by one, with
  retry for failed items. Queued items keep the folder chosen when they were
  added; only items queued before folders were introduced still land directly in
  the output directory.
- **URL info** — title, channel, duration and available formats via `--dump-single-json`.
- **Open downloads folder** — opens the destination folder in Windows Explorer.
- **Keyboard navigation** — every menu works with ↑/↓ to move, → or Enter to
  select, and Esc or ← to go back. In multi-select: Space marks, A toggles all.
  Pressing Esc on the main menu exits the app.
- **Settings** — output folder, tool paths, UI language (Spanish/English), results
  per search (1–20, default 10), and user-defined presets, stored as JSON
  at `%AppData%\YtDlpWrapper\settings.json`.
- **Update yt-dlp** — runs `yt-dlp -U` in place.

## Bundled presets

| Preset | yt-dlp args |
|---|---|
| Video 1080p MP4 | `-f "bv*[height<=1080]+ba/b[height<=1080]" --merge-output-format mp4` |
| Video mejor calidad | `-f "bv*+ba/b"` |
| Audio MP3 320 | `-f ba/b -x --audio-format mp3 --audio-quality 320K --embed-metadata --embed-thumbnail` |
| Audio M4A (AAC) | `-f ba/b -x --audio-format m4a --embed-metadata --embed-thumbnail` |

Audio presets embed metadata and cover art as part of the yt-dlp run — the wrapper
does not do its own tagging. They require ffmpeg.

## Requirements

- Windows
- [.NET 10 SDK](https://dotnet.microsoft.com/download) to build (runtime to run)
- `yt-dlp.exe` in `tools/` (or on `PATH`, or set in settings)
- `ffmpeg.exe` + `ffprobe.exe` in `tools/` for audio extraction and thumbnail
  embedding — see `docs/setup-tools.md`

On first run the app offers to copy `yt-dlp.exe` from its legacy location
(`D:\Work\Tools\yt-dlp.exe`) into `tools/`.

## Build and run

```pwsh
dotnet build YtDlpWrapper.slnx
dotnet test  YtDlpWrapper.slnx
dotnet run --project src/YtDlpWrapper
```

Non-interactive tool diagnostics:

```pwsh
dotnet run --project src/YtDlpWrapper -- --check-tools
```

## Data locations

| Data | Path |
|---|---|
| Settings | `%AppData%\YtDlpWrapper\settings.json` |
| Download queue | `%AppData%\YtDlpWrapper\queue.json` |
| Default output | `<repo>\downloads` (gitignored) |
| Binaries | `<repo>\tools` (gitignored) |

## Project layout

```
src/YtDlpWrapper/
  Models/       Preset, PresetDefaults, QueueItem
  Settings/     AppSettings + JSON store
  Services/     ToolLocator, FirstRun, YtDlpArgs, YtDlpProgressParser,
                CommandLineTokenizer, YtDlpClient (process wrapper),
                MediaQuery + SearchParser (name-based search),
                ITunesClient (late-bound iTunes COM, SongInput sources),
                AudioFileReader (TagLib# tags) + FilePathsParser + SongLineParser,
                DownloadQueue + QueueStore
  Localization/ S (user-facing strings, Spanish/English)
  Ui/           ConsoleApp (Spectre.Console menu), InfoView, KeyNav
                (arrow/Esc menu navigation)
tests/          xUnit tests for the pure logic (args, parsing, stores, queue)
```

Tool path resolution order for every binary: settings override → repo `tools/`
folder → alongside the other binary → `PATH`.

## License

GPL-3.0 — see `LICENSE`.
