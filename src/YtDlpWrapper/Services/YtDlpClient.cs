using System.Diagnostics;
using System.Text;
using YtDlpWrapper.Models;

namespace YtDlpWrapper.Services;

/// <summary>One row of a yt-dlp flat search ("ytsearchN:…" with --flat-playlist).</summary>
public sealed record SearchResult
{
    public string Title { get; init; } = string.Empty;

    public string Channel { get; init; } = string.Empty;

    public TimeSpan? Duration { get; init; }

    /// <summary>The watch URL yt-dlp resolved for this entry.</summary>
    public string Url { get; init; } = string.Empty;
}

/// <summary>Thin async wrapper around the yt-dlp.exe process. Output is pumped line by
/// line so the UI can render progress while yt-dlp works.</summary>
public sealed class YtDlpClient
{
    private readonly string _exePath;

    public YtDlpClient(string exePath) => _exePath = exePath;

    public async Task<string> GetVersionAsync(CancellationToken ct = default)
    {
        var output = await CaptureAsync(YtDlpArgs.BuildVersionArgs(), ct).ConfigureAwait(false);
        return output.Trim();
    }

    /// <summary>Runs --dump-single-json and returns the raw JSON text.</summary>
    public async Task<string> DumpJsonAsync(string url, CancellationToken ct = default) =>
        await CaptureAsync(YtDlpArgs.BuildJsonArgs(url), ct).ConfigureAwait(false);

    /// <summary>Runs a flat yt-dlp search (<c>ytsearchN:…</c>) and parses the entries
    /// into <see cref="SearchResult"/> rows.</summary>
    public async Task<IReadOnlyList<SearchResult>> SearchAsync(string searchTerm, CancellationToken ct = default)
    {
        var json = await CaptureAsync(YtDlpArgs.BuildFlatSearchArgs(searchTerm), ct).ConfigureAwait(false);
        return SearchParser.Parse(json);
    }

    /// <summary>Runs a download, forwarding yt-dlp's stdout lines to <paramref name="onOutputLine"/>.
    /// Returns the process exit code (0 on success).</summary>
    public Task<int> DownloadAsync(
        Preset preset,
        string url,
        string outputDir,
        Action<string>? onOutputLine = null,
        CancellationToken ct = default) =>
        RunCoreAsync(YtDlpArgs.BuildDownloadArgs(preset, url, outputDir), onOutputLine, onOutputLine, ct);

    /// <summary>Same as <see cref="DownloadAsync(Preset,string,string,Action{string},CancellationToken)"/>
    /// but the output lands inside <paramref name="outputDir"/>/<subDir> so every
    /// download is grouped in its own folder (a search text, or a video id for URLs).</summary>
    public Task<int> DownloadAsync(
        Preset preset,
        string url,
        string outputDir,
        string subDir,
        Action<string>? onOutputLine = null,
        CancellationToken ct = default) =>
        RunCoreAsync(YtDlpArgs.BuildDownloadArgs(preset, url, outputDir, subDir), onOutputLine, onOutputLine, ct);

    /// <summary>Runs the self-update (-U), forwarding output lines.</summary>
    public Task<int> UpdateAsync(Action<string>? onOutputLine = null, CancellationToken ct = default) =>
        RunCoreAsync(YtDlpArgs.BuildUpdateArgs(), onOutputLine, onOutputLine, ct);

    private async Task<string> CaptureAsync(IReadOnlyList<string> arguments, CancellationToken ct)
    {
        var stdout = new StringBuilder();
        var stderr = new StringBuilder();
        var exitCode = await RunCoreAsync(arguments, l => stdout.AppendLine(l), l => stderr.AppendLine(l), ct)
            .ConfigureAwait(false);
        if (exitCode != 0)
        {
            var message = stderr.ToString().Trim();
            throw new InvalidOperationException(
                $"yt-dlp salió con código {exitCode}." + (message.Length > 0 ? $" {message}" : string.Empty));
        }

        return stdout.ToString();
    }

    private async Task<int> RunCoreAsync(
        IReadOnlyList<string> arguments,
        Action<string>? onStdout,
        Action<string>? onStderr,
        CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = _exePath,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var argument in arguments)
        {
            psi.ArgumentList.Add(argument);
        }

        using var process = new Process { StartInfo = psi };
        if (!process.Start())
        {
            throw new InvalidOperationException("No se pudo iniciar yt-dlp.exe.");
        }

        using var registration = ct.Register(() =>
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch
            {
                // The process may have exited between the check and the kill.
            }
        });

        var pumpOut = PumpAsync(process.StandardOutput, onStdout);
        var pumpErr = PumpAsync(process.StandardError, onStderr);
        await Task.WhenAll(pumpOut, pumpErr).ConfigureAwait(false);
        await process.WaitForExitAsync(ct).ConfigureAwait(false);
        return process.ExitCode;
    }

    private static async Task PumpAsync(StreamReader reader, Action<string>? onLine)
    {
        while (await reader.ReadLineAsync().ConfigureAwait(false) is { } line)
        {
            onLine?.Invoke(line);
        }
    }
}
