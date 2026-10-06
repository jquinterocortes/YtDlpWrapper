namespace YtDlpWrapper.Models;

/// <summary>A named bundle of yt-dlp arguments, selectable from the main menu.</summary>
public sealed class Preset
{
    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    /// <summary>Audio-only presets need ffmpeg for extraction (-x).</summary>
    public bool AudioOnly { get; set; }

    /// <summary>Raw yt-dlp argument tokens, e.g. ["-f", "bv*+ba/b", "--merge-output-format", "mp4"].</summary>
    public List<string> Args { get; set; } = [];
}
