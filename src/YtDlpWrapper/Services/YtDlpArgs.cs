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
}
