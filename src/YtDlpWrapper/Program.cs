using System.Text;
using Spectre.Console;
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
                AnsiConsole.MarkupLine("[red]yt-dlp.exe no se encontró. Revisa docs/setup-tools.md y vuelve a intentarlo.[/]");
                return 1;
            }

            var client = new YtDlpClient(tools.YtDlpPath!);
            var queue = QueueStore.Load();
            var app = new ConsoleApp(client, settings, tools, queue);
            await app.RunAsync().ConfigureAwait(true);
        }
        catch (InvalidOperationException ex)
        {
            AnsiConsole.MarkupLine($"[red]Error:[/] {Markup.Escape(ex.Message)}");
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
