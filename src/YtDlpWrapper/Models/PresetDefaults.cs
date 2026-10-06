namespace YtDlpWrapper.Models;

/// <summary>The presets the app ships with. Restorable from the settings menu.</summary>
public static class PresetDefaults
{
    public static List<Preset> Create() =>
    [
        new Preset
        {
            Name = "Video 1080p MP4",
            Description = "Best video up to 1080p + best audio, merged into MP4",
            Args = ["-f", "bv*[height<=1080]+ba/b[height<=1080]", "--merge-output-format", "mp4"],
        },
        new Preset
        {
            Name = "Video mejor calidad",
            Description = "Best available video+audio combination",
            Args = ["-f", "bv*+ba/b"],
        },
        new Preset
        {
            Name = "Audio MP3 320",
            Description = "Extracts to MP3 320 kbps with embedded metadata and thumbnail (needs ffmpeg)",
            AudioOnly = true,
            Args =
            [
                "-f", "ba/b",
                "-x", "--audio-format", "mp3", "--audio-quality", "320K",
                "--embed-metadata", "--embed-thumbnail",
            ],
        },
        new Preset
        {
            Name = "Audio M4A (AAC)",
            Description = "Extracts to M4A with embedded metadata and thumbnail (needs ffmpeg)",
            AudioOnly = true,
            Args =
            [
                "-f", "ba/b",
                "-x", "--audio-format", "m4a",
                "--embed-metadata", "--embed-thumbnail",
            ],
        },
    ];
}
