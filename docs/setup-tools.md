# Setting up the tools folder

The wrapper drives `yt-dlp.exe` and (for audio presets) `ffmpeg.exe`/`ffprobe.exe`.
These binaries are not versioned; they live in `tools/` at the repo root.
`yt-dlp` self-updates in place (`-U` from the main menu), and since `tools/` is
gitignored that never dirties the repo.

## yt-dlp

Option 1 — move/copy your existing binary:

```pwsh
Copy-Item 'D:\Work\Tools\yt-dlp.exe' 'tools\yt-dlp.exe'
```

(On first run the app also offers to do this copy for you.)

Option 2 — install fresh:

```pwsh
winget install yt-dlp.yt-dlp
Copy-Item "$env:LOCALAPPDATA\Microsoft\WinGet\Packages\yt-dlp.yt-dlp*\yt-dlp.exe" 'tools\yt-dlp.exe'
```

## ffmpeg + ffprobe

ffmpeg is required for audio extraction (`-x`), metadata embedding and cover-art
embedding. Without it, audio presets are blocked and video-only presets still work.

```pwsh
winget install Gyan.FFmpeg
# Find the extracted package folder and copy the three binaries:
$src = Get-ChildItem "$env:LOCALAPPDATA\Microsoft\WinGet\Packages\Gyan.FFmpeg*" -Recurse -Filter ffmpeg.exe |
    Select-Object -First 1 -ExpandProperty FullName
$dir = Split-Path $src
Copy-Item "$dir\ffmpeg.exe", "$dir\ffprobe.exe" 'tools\'
```

A full build also ships `ffmpeg_LICENSE.txt` next to the binaries — copying it into
`tools/` is good practice.

## Verify

```pwsh
dotnet run --project src/YtDlpWrapper -- --check-tools
```

Every tool is resolved in this order: explicit path in settings → `tools/` →
next to the other binary → `PATH`. You can override any of them from the
**Configuración** menu, which writes to `%AppData%\YtDlpWrapper\settings.json`.
