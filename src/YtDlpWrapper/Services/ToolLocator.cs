namespace YtDlpWrapper.Services;

using YtDlpWrapper.Settings;

/// <summary>Result of locating the external binaries the wrapper drives.</summary>
public sealed record ToolPaths
{
    public string? RepoRoot { get; init; }

    public string? ToolsDirectory { get; init; }

    public string? YtDlpPath { get; init; }

    public string? FfmpegPath { get; init; }

    public string? FfprobePath { get; init; }

    public bool HasYtDlp => YtDlpPath is not null;

    public bool HasFfmpeg => FfmpegPath is not null;
}

public static class ToolLocator
{
    /// <summary>Where yt-dlp.exe lived before the wrapper got its own tools/ folder.</summary>
    public const string LegacyYtDlpPath = @"D:\Work\Tools\yt-dlp.exe";

    /// <summary>Walks up from the executable directory until the repo root is found
    /// (the folder containing tools/ or the solution file).</summary>
    public static string? FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "tools")) ||
                File.Exists(Path.Combine(dir.FullName, "YtDlpWrapper.slnx")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        return null;
    }

    public static string GetToolsDirectory(string? repoRoot) =>
        repoRoot is not null
            ? Path.Combine(repoRoot, "tools")
            : Path.Combine(AppContext.BaseDirectory, "tools");

    /// <summary>Resolution order for every tool: settings override, then the repo's
    /// tools/ folder, then alongside the other binary, then PATH.</summary>
    public static ToolPaths Locate(AppSettings settings)
    {
        var repoRoot = FindRepoRoot();
        var toolsDir = GetToolsDirectory(repoRoot);

        var ytdlp = FirstExisting(settings.YtDlpPath, Path.Combine(toolsDir, "yt-dlp.exe"))
                    ?? FindOnPath("yt-dlp.exe");

        var ffmpeg = FirstExisting(settings.FfmpegPath, Path.Combine(toolsDir, "ffmpeg.exe"));
        if (ffmpeg is null && ytdlp is not null)
        {
            ffmpeg = FirstExisting(Path.Combine(Path.GetDirectoryName(ytdlp)!, "ffmpeg.exe"));
        }

        if (ffmpeg is null)
        {
            ffmpeg = FindOnPath("ffmpeg.exe");
        }

        var ffprobe = FirstExisting(Path.Combine(toolsDir, "ffprobe.exe"));
        if (ffprobe is null && ffmpeg is not null)
        {
            ffprobe = FirstExisting(Path.Combine(Path.GetDirectoryName(ffmpeg)!, "ffprobe.exe"));
        }

        if (ffprobe is null)
        {
            ffprobe = FindOnPath("ffprobe.exe");
        }

        return new ToolPaths
        {
            RepoRoot = repoRoot,
            ToolsDirectory = toolsDir,
            YtDlpPath = ytdlp,
            FfmpegPath = ffmpeg,
            FfprobePath = ffprobe,
        };
    }

    private static string? FirstExisting(params string?[] candidates) =>
        candidates.FirstOrDefault(c => !string.IsNullOrWhiteSpace(c) && File.Exists(c));

    private static string? FindOnPath(string fileName)
    {
        var path = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        return path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                   .Select(dir => Path.Combine(dir, fileName))
                   .FirstOrDefault(File.Exists);
    }
}
