using System.Text.Json;
using Spectre.Console;
using YtDlpWrapper.Localization;

namespace YtDlpWrapper.Ui;

/// <summary>Renders the metadata returned by --dump-single-json as a table.
/// User-facing text comes from the localization dictionary (<see cref="S"/>).</summary>
public static class InfoView
{
    public static void Show(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        // Playlists come back as a wrapper object with an "entries" array.
        if (root.TryGetProperty("entries", out var entries) && entries.ValueKind == JsonValueKind.Array)
        {
            ShowPlaylist(entries);
            return;
        }

        var title = GetString(root, "title");
        AnsiConsole.MarkupLine($"[bold cyan]{Markup.Escape(title)}[/]");

        var table = new Table().Border(TableBorder.Rounded).HideHeaders();
        table.AddColumn(S.T("info.colField")).AddColumn(S.T("info.colValue"));
        table.AddRow(S.T("info.rowChannel"), Markup.Escape(GetString(root, "uploader")));
        table.AddRow(S.T("info.rowDuration"), FormatDuration(root));
        table.AddRow(S.T("info.rowOrigin"), Markup.Escape(GetString(root, "extractor_key")));
        table.AddRow(S.T("info.rowUrl"), Markup.Escape(GetString(root, "webpage_url")));
        AnsiConsole.Write(table);

        if (root.TryGetProperty("formats", out var formats) && formats.ValueKind == JsonValueKind.Array)
        {
            ShowFormats(formats);
        }
    }

    private static void ShowPlaylist(JsonElement entries)
    {
        var list = entries.EnumerateArray().ToList();
        AnsiConsole.MarkupLine(string.Format(S.T("info.playlist"), list.Count));
        foreach (var entry in list.Take(10))
        {
            var title = entry.TryGetProperty("title", out var t) && t.ValueKind == JsonValueKind.String
                ? t.GetString() ?? S.T("info.noTitle")
                : S.T("info.noTitle");
            AnsiConsole.MarkupLine($" • {Markup.Escape(title)}");
        }

        if (list.Count > 10)
        {
            AnsiConsole.MarkupLineInterpolated($"[grey]… +{list.Count - 10}[/]");
        }
    }

    private static void ShowFormats(JsonElement formats)
    {
        var table = new Table().Border(TableBorder.Rounded);
        table.Title(S.T("info.formatsTitle"));
        table.AddColumn("ID").AddColumn("Ext").AddColumn(S.T("info.colResolution")).AddColumn("FPS").AddColumn("Audio").AddColumn(S.T("info.colSize"));

        var shown = 0;
        foreach (var format in formats.EnumerateArray().Reverse())
        {
            if (shown >= 12)
            {
                break;
            }

            var resolution = GetString(format, "resolution");
            if (resolution is "-" or "audio only" && GetString(format, "ext") != "m4a" && shown > 0)
            {
                continue;
            }

            var size = GetString(format, "filesize");
            if (size == "-")
            {
                size = GetString(format, "filesize_approx");
            }

            if (size == "-")
            {
                var tbr = GetString(format, "tbr");
                size = tbr == "-" ? "-" : $"~{tbr} kbps";
            }

            table.AddRow(
                Markup.Escape(GetString(format, "format_id")),
                Markup.Escape(GetString(format, "ext")),
                Markup.Escape(resolution),
                Markup.Escape(GetString(format, "fps")),
                Markup.Escape(GetString(format, "acodec")),
                Markup.Escape(size));
            shown++;
        }

        AnsiConsole.Write(table);
    }

    private static string GetString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined)
            ? value.ValueKind == JsonValueKind.Number && name == "fps"
                ? value.GetDouble().ToString("0.##")
                : value.ToString()
            : "-";

    private static string FormatDuration(JsonElement root)
    {
        if (!root.TryGetProperty("duration", out var duration) || duration.ValueKind != JsonValueKind.Number)
        {
            return "-";
        }

        var span = TimeSpan.FromSeconds(duration.GetDouble());
        return span.TotalHours >= 1 ? span.ToString(@"h\:mm\:ss") : span.ToString(@"m\:ss");
    }
}
