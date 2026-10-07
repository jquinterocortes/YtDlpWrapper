# YtDlpWrapper

An interactive Spanish-language console wrapper around [yt-dlp](https://github.com/yt-dlp/yt-dlp).
Instead of remembering yt-dlp flags, pick options from a menu: download with presets,
queue URLs, inspect a video before downloading, and update yt-dlp itself.

## Features

- **Download URL(s)** — paste one or more URLs, pick a preset, optionally inspect each
  URL first, then download immediately or push to the queue. Live progress bar.
- **Search by name** — type a song or video name and pick from the top results
  (yt-dlp `ytsearchN:` with `--flat-playlist`, YouTube). The chosen result can be
  inspected, downloaded immediately, or pushed to the queue as its resolved watch URL.
- **Download queue** — persistent (survives restarts), processed one by one, with
  retry for failed items.
- **URL info** — title, channel, duration and available formats via `--dump-single-json`.
- **Settings** — output folder, tool paths, results per search (1–20, default 10), and
  user-defined presets, stored as JSON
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
                DownloadQueue + QueueStore
  Ui/           ConsoleApp (Spectre.Console menu), InfoView
tests/          xUnit tests for the pure logic (args, parsing, stores, queue)
```

Tool path resolution order for every binary: settings override → repo `tools/`
folder → alongside the other binary → `PATH`.

## License

GPL-3.0 — see `LICENSE`.
