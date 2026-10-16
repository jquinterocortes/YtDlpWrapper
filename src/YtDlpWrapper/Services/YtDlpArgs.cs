using YtDlpWrapper.Models;

namespace YtDlpWrapper.Services;

/// <summary>Builds yt-dlp argument tokens. Tokens are never joined into one string:
/// they go through ProcessStartInfo.ArgumentList so paths with spaces stay intact.</summary>
public static class YtDlpArgs
{
    public static IReadOnlyList<string> BuildVersionArgs() => ["--version"];

    public static IReadOnlyList<string> BuildUpdateArgs() => ["-U"];

    public static IReadOnlyList<string> BuildJsonArgs(string url) =>
    [
        "--no-warnings",
        "--color", "never",
        "--dump-single-json",
        "--", url,
    ];

    /// <summary>Builds "flat" search args: <c>ytsearchN:</c> with <c>--flat-playlist</c>
    /// returns one JSON entry per result (title/url/etc.) without resolving each video,
    /// which keeps the search fast.</summary>
    public static IReadOnlyList<string> BuildFlatSearchArgs(string searchTerm) =>
    [
        "--no-warnings",
        "--color", "never",
        "--flat-playlist",
        "--dump-single-json",
        "--", searchTerm,
    ];

    public static IReadOnlyList<string> BuildDownloadArgs(Preset preset, string url, string outputDir)
    {
        List<string> args =
        [
            "--color", "never",
            "--newline",
            "--progress",
            "--no-warnings",
        ];
        args.AddRange(preset.Args);
        args.Add("-P");
        args.Add(outputDir);
        args.Add("--");
        args.Add(url);
        return args;
    }

    /// <summary>Same as <see cref="BuildDownloadArgs(Preset,string,string)"/> but downloading the file into
    /// <c>outputDir/subDir</c> so every download lands in its own folder (a search
    /// text, or a video id for direct URLs). Note: the subDir must be the "home"
    /// path (-P) because yt-dlp moves the finished file there; temp: is where
    /// partial files land before the move, so it points to the same subfolder.</summary>
    public static IReadOnlyList<string> BuildDownloadArgs(Preset preset, string url, string outputDir, string subDir)
    {
        var subFolderPath = Path.Combine(outputDir, subDir);
        List<string> args =
        [
            "--color", "never",
            "--newline",
            "--progress",
            "--no-warnings",
        ];
        args.AddRange(preset.Args);
        args.Add("-P");
        args.Add(subFolderPath);
        args.Add("-P");
        args.Add($"temp:{subFolderPath}");
        args.Add("--");
        args.Add(url);
        return args;
    }
}
