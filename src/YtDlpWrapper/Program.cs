using System.Text;
using Spectre.Console;
using YtDlpWrapper.Localization;
using YtDlpWrapper.Services;
using YtDlpWrapper.Settings;
using YtDlpWrapper.Ui;

namespace YtDlpWrapper;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        var settings = SettingsStore.Load();
        S.Current = S.SupportedLanguages.Contains(settings.Language, StringComparer.OrdinalIgnoreCase)
            ? settings.Language.ToLowerInvariant()
            : "es";
        var tools = ToolLocator.Locate(settings);

        // Non-interactive diagnostics: YtDlpWrapper --check-tools
        if (args.Any(a => a.Equals("--check-tools", StringComparison.OrdinalIgnoreCase)))
        {
            return CheckTools(tools);
        }

        try
        {
            tools = FirstRun.EnsureTools(settings);

            if (!tools.HasYtDlp)
            {
                AnsiConsole.MarkupLine(S.T("program.ytDlpNotFound"));
                return 1;
            }

            var client = new YtDlpClient(tools.YtDlpPath!);
            var queue = QueueStore.Load();
            var app = new ConsoleApp(client, settings, tools, queue);
            await app.RunAsync().ConfigureAwait(true);
        }
        catch (InvalidOperationException ex)
        {
            AnsiConsole.MarkupLine(string.Format(S.T("program.error"), Markup.Escape(ex.Message)));
            return 1;
        }

        return 0;
    }

    private static int CheckTools(ToolPaths tools)
    {
        Console.WriteLine($"repo:       {tools.RepoRoot ?? "(no encontrado)"}");
        Console.WriteLine($"tools dir:  {tools.ToolsDirectory}");
        Console.WriteLine($"yt-dlp:     {tools.YtDlpPath ?? "NO ENCONTRADO"}");
        Console.WriteLine($"ffmpeg:     {tools.FfmpegPath ?? "NO ENCONTRADO"}");
        Console.WriteLine($"ffprobe:    {tools.FfprobePath ?? "NO ENCONTRADO"}");
        Console.WriteLine($"settings:   {SettingsStore.DefaultFilePath}");
        Console.WriteLine($"queue:      {QueueStore.DefaultFilePath}");
        return 0;
    }
}
