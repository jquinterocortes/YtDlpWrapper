using Spectre.Console;
using YtDlpWrapper.Localization;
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
                string.Format(S.T("firstrun.copyPrompt"), Markup.Escape(tools.ToolsDirectory ?? ""), Markup.Escape(ToolLocator.LegacyYtDlpPath)),
                defaultValue: true);
            if (copy)
            {
                Directory.CreateDirectory(tools.ToolsDirectory!);
                File.Copy(ToolLocator.LegacyYtDlpPath, Path.Combine(tools.ToolsDirectory!, "yt-dlp.exe"), overwrite: true);
                tools = ToolLocator.Locate(settings);
                AnsiConsole.MarkupLine(
                    string.Format(S.T("firstrun.copied"), Markup.Escape(Path.Combine(tools.ToolsDirectory!, "yt-dlp.exe"))));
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
