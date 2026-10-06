using Spectre.Console;
using YtDlpWrapper.Settings;

namespace YtDlpWrapper.Services;

/// <summary>First-run experience: locate the tools, offer to copy yt-dlp.exe from its
/// legacy location, and default the output folder to &lt;repo&gt;\downloads.</summary>
public static class FirstRun
{
    public static ToolPaths EnsureTools(AppSettings settings)
    {
        var tools = ToolLocator.Locate(settings);

        if (!tools.HasYtDlp && File.Exists(ToolLocator.LegacyYtDlpPath))
        {
            var copy = AnsiConsole.Confirm(
                $"yt-dlp no está en [cyan]{tools.ToolsDirectory}[/]. ¿Copiarlo desde [cyan]{ToolLocator.LegacyYtDlpPath}[/]?",
                defaultValue: true);
            if (copy)
            {
                Directory.CreateDirectory(tools.ToolsDirectory!);
                File.Copy(ToolLocator.LegacyYtDlpPath, Path.Combine(tools.ToolsDirectory!, "yt-dlp.exe"), overwrite: true);
                tools = ToolLocator.Locate(settings);
                AnsiConsole.MarkupLine($"[green]Copiado a {Markup.Escape(Path.Combine(tools.ToolsDirectory!, "yt-dlp.exe"))}.[/]");
            }
        }

        if (settings.OutputDirectory is null)
        {
            var defaultOutput = tools.RepoRoot is not null
                ? Path.Combine(tools.RepoRoot, "downloads")
                : Path.Combine(AppContext.BaseDirectory, "downloads");
            Directory.CreateDirectory(defaultOutput);
            settings.OutputDirectory = defaultOutput;
            SettingsStore.Save(settings);
        }

        return tools;
    }
}
