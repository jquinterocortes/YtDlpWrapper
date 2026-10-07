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

    /// <summary>How many results a name-based search (ytsearchN:) returns. Default 10.</summary>
    public int SearchResultCount { get; set; } = 10;

    /// <summary>UI language code: "es" (default) or "en".</summary>
    public string Language { get; set; } = "es";

    public List<Preset> Presets { get; set; } = PresetDefaults.Create();
}
