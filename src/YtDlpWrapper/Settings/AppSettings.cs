using YtDlpWrapper.Models;

namespace YtDlpWrapper.Settings;

public sealed class AppSettings
{
    /// <summary>Explicit override for yt-dlp.exe; null means auto-locate.</summary>
    public string? YtDlpPath { get; set; }

    /// <summary>Explicit override for ffmpeg.exe; null means auto-locate.</summary>
    public string? FfmpegPath { get; set; }

    /// <summary>Where downloads are written; null means "&lt;repo&gt;\downloads".</summary>
    public string? OutputDirectory { get; set; }

    public List<Preset> Presets { get; set; } = PresetDefaults.Create();
}
