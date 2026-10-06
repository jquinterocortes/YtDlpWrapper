# tools/

External binaries used by the wrapper live here. Nothing in this folder is
versioned except this file (see `.gitignore`).

| File | Purpose | How to get it |
|---|---|---|
| `yt-dlp.exe` | The downloader itself | Move from `D:\Work\Tools` on first run, or `winget install yt-dlp.yt-dlp` — see `docs/setup-tools.md` |
| `ffmpeg.exe` | Audio extraction (`-x`), metadata and thumbnail embedding | `winget install Gyan.FFmpeg` — see `docs/setup-tools.md` |
| `ffprobe.exe` | Media inspection, used internally by yt-dlp | Ships in the ffmpeg build |
