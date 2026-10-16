using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using Spectre.Console;
using YtDlpWrapper.Localization;
using YtDlpWrapper.Models;
using YtDlpWrapper.Services;
using YtDlpWrapper.Settings;

namespace YtDlpWrapper.Ui;

/// <summary>The interactive menu. All user-facing text comes from the
/// localization dictionary (<see cref="S"/>), Spanish by default.</summary>
internal sealed class ConsoleApp
{
    private static string OptSearch => S.T("menu.search");
    private static string OptSearchItunes => S.T("menu.searchItunes");
    private static string OptSearchFiles => S.T("menu.searchFiles");
    private static string OptSearchText => S.T("menu.searchText");
    private static string OptDownload => S.T("menu.download");
    private static string OptQueue => S.T("menu.queue");
    private static string OptInfo => S.T("menu.info");
    private static string OptSettings => S.T("menu.settings");
    private static string OptOpenDownloads => S.T("menu.openDownloads");
    private static string OptUpdate => S.T("menu.update");
    private static string OptExit => S.T("menu.exit");

    private static string ActDownloadNow => S.T("action.downloadNow");
    private static string ActEnqueue => S.T("action.enqueue");
    private static string ActCancel => S.T("action.cancel");

    private readonly YtDlpClient _client;
    private readonly AppSettings _settings;
    private readonly ToolPaths _tools;
    private readonly DownloadQueue _queue;

    public ConsoleApp(YtDlpClient client, AppSettings settings, ToolPaths tools, DownloadQueue queue)
    {
        _client = client;
        _settings = settings;
        _tools = tools;
        _queue = queue;
    }

    public async Task RunAsync()
    {
        await ShowHeaderAsync().ConfigureAwait(true);

        while (true)
        {
            var idx = KeyNav.Select(
                S.T("menu.title"),
                [
                    OptSearch,
                    OptSearchItunes,
                    OptSearchFiles,
                    OptSearchText,
                    OptDownload,
                    OptQueue,
                    OptInfo,
                    OptSettings,
                    OptOpenDownloads,
                    OptUpdate,
                    OptExit,
                ]);

            // Esc/Left on the main menu exits the app; the queue stays persisted.
            if (idx < 0)
            {
                return;
            }

            switch (idx)
            {
                case 0:
                    await SearchFlowAsync().ConfigureAwait(true);
                    break;
                case 1:
                    await SearchFromItunesFlowAsync().ConfigureAwait(true);
                    break;
                case 2:
                    await SearchFromFilesFlowAsync().ConfigureAwait(true);
                    break;
                case 3:
                    await SearchFromTextFileFlowAsync().ConfigureAwait(true);
                    break;
                case 4:
                    await DownloadFlowAsync().ConfigureAwait(true);
                    break;
                case 5:
                    await QueueFlowAsync().ConfigureAwait(true);
                    break;
                case 6:
                    await InfoFlowAsync().ConfigureAwait(true);
                    break;
                case 7:
                    SettingsFlow();
                    break;
                case 8:
                    OpenDownloadsFolder();
                    break;
                case 9:
                    await UpdateFlowAsync().ConfigureAwait(true);
                    break;
                default:
                    return;
            }
        }
    }

    private async Task ShowHeaderAsync()
    {
        AnsiConsole.Write(new Rule("[bold yellow]YtDlpWrapper[/]").RuleStyle("grey").LeftJustified());

        if (_tools.HasYtDlp)
        {
            try
            {
                var version = await _client.GetVersionAsync().ConfigureAwait(true);
                AnsiConsole.MarkupLineInterpolated($"[grey]yt-dlp:[/] {Markup.Escape(_tools.YtDlpPath!)} [grey](v{version})[/]");
            }
            catch
            {
                AnsiConsole.MarkupLine(
                    $"[grey]yt-dlp:[/] {Markup.Escape(_tools.YtDlpPath!)} [red]{S.T("header.notResponding")}[/]");
            }
        }
        else
        {
            AnsiConsole.MarkupLine(S.T("header.notFound"));
        }

        AnsiConsole.MarkupLine(
            _tools.HasFfmpeg
                ? $"[grey]ffmpeg:[/] {Markup.Escape(_tools.FfmpegPath!)}"
                : S.T("header.ffmpegMissing"));
        AnsiConsole.MarkupLine(string.Format(S.T("header.destination"), Markup.Escape(ResolveOutputDirectory())));
        AnsiConsole.MarkupLine(string.Format(S.T("header.config"), Markup.Escape(SettingsStore.DefaultFilePath)));
        AnsiConsole.WriteLine();
    }

    // ---- Download flow -------------------------------------------------------

    private async Task DownloadFlowAsync()
    {
        var urls = PromptUrls();
        if (urls.Count == 0)
        {
            return;
        }

        var preset = SelectPreset(S.T("download.presetPrompt"));
        if (preset is null || !EnsureFfmpegForAudio(preset))
        {
            return;
        }

        if (AnsiConsole.Confirm(S.T("download.confirmInfo"), false))
        {
            foreach (var url in urls)
            {
                if (!await TryShowInfoAsync(url).ConfigureAwait(true))
                {
                    return;
                }
            }

            if (!AnsiConsole.Confirm(S.T("download.confirmContinue")))
            {
                return;
            }
        }

        var actionIdx = KeyNav.Select(
            S.T("download.whatTodo"),
            [ActDownloadNow, ActEnqueue, ActCancel]);

        if (actionIdx == 0)
        {
            foreach (var url in urls)
            {
                // Cada URL baja a su propia carpeta (ID del video cuando es YouTube).
                var subDir = FolderOrNull(MediaQuery.ToUrlFolderName(url));
                ShowFolder(subDir);
                await DownloadWithProgressAsync(url, preset, subDir).ConfigureAwait(true);
            }
        }
        else if (actionIdx == 1)
        {
            foreach (var url in urls)
            {
                var subDir = FolderOrNull(MediaQuery.ToUrlFolderName(url));
                ShowFolder(subDir);
                _queue.Add(url, preset.Name, subDir);
            }

            QueueStore.Save(_queue);
            AnsiConsole.MarkupLine(string.Format(S.T("download.enqueued"), urls.Count));
        }
    }

    /// <summary>Downloads one URL with a live progress bar. Returns true on success
    /// (exit code 0) so bulk flows can build a summary. When <paramref name="subDir"/>
    /// is set, yt-dlp (-P temp:) puts the final file in outputDir/subDir, grouped
    /// per search or per URL; when null the file lands directly in the output
    /// directory (only for legacy queue items).</summary>
    private async Task<bool> DownloadWithProgressAsync(string url, Preset preset, string? subDir = null)
    {
        var outputDir = ResolveOutputDirectory();
        var label = PrettyUrl(url);
        var errors = new List<string>();

        var exitCode = await AnsiConsole.Progress()
            .Columns(new TaskDescriptionColumn(), new ProgressBarColumn(), new PercentageColumn(), new SpinnerColumn())
            .StartAsync(async ctx =>
            {
                var task = ctx.AddTask($"[cyan]{Markup.Escape(label)}[/]", maxValue: 100);
                var code = subDir is { Length: > 0 }
                    ? await _client.DownloadAsync(preset, url, outputDir, subDir, line =>
                    {
                        if (line.StartsWith("ERROR:", StringComparison.OrdinalIgnoreCase))
                        {
                            errors.Add(line);
                        }

                        var percent = YtDlpProgressParser.TryParsePercent(line);
                        if (percent is not null)
                        {
                            task.Value(Math.Min(percent.Value, 100));
                        }
                    })
                        .ConfigureAwait(true)
                    : await _client.DownloadAsync(preset, url, outputDir, line =>
                    {
                        if (line.StartsWith("ERROR:", StringComparison.OrdinalIgnoreCase))
                        {
                            errors.Add(line);
                        }

                        var percent = YtDlpProgressParser.TryParsePercent(line);
                        if (percent is not null)
                        {
                            task.Value(Math.Min(percent.Value, 100));
                        }
                    })
                        .ConfigureAwait(true);

                task.Value(100);
                task.StopTask();
                return code;
            })
            .ConfigureAwait(true);

        if (exitCode == 0)
        {
            AnsiConsole.MarkupLine(string.Format(S.T("download.ok"), Markup.Escape(label)));
            return true;
        }
        else
        {
            AnsiConsole.MarkupLine(string.Format(S.T("download.failed"), exitCode, Markup.Escape(label)));
            foreach (var error in errors.Take(3))
            {
                AnsiConsole.MarkupLine($"  [red]{Markup.Escape(error)}[/]");
            }

            if (errors.Count == 0)
            {
                AnsiConsole.MarkupLine(S.T("download.noDetails"));
            }

            return false;
        }
    }

    private static List<string> PromptUrls()
    {
        AnsiConsole.MarkupLine(S.T("download.urlsHint"));
        List<string> urls = [];
        while (true)
        {
            var line = PromptLine(S.T("download.urlPrompt"));
            if (line.Length == 0)
            {
                return urls;
            }

            if (!urls.Contains(line))
            {
                urls.Add(line);
            }
        }
    }

    /// <summary>Reads a line of free text with Console.ReadLine so Windows Terminal's
    /// Ctrl+V paste works. Spectre's readline swallows the paste shortcut in raw mode.</summary>
    private static string PromptLine(string markupPrompt)
    {
        AnsiConsole.Markup(markupPrompt);
        return Console.ReadLine()?.Trim() ?? string.Empty;
    }

    private Preset? SelectPreset(string title)
    {
        if (_settings.Presets.Count == 0)
        {
            AnsiConsole.MarkupLine(S.T("presets.none"));
            return null;
        }

        var names = _settings.Presets.Select(p => p.Name).ToList();
        var idx = KeyNav.Select(title, names, pageSize: _settings.Presets.Count + 1);
        return idx < 0 ? null : _settings.Presets[idx];
    }

    private bool EnsureFfmpegForAudio(Preset preset)
    {
        if (!preset.AudioOnly || _tools.HasFfmpeg)
        {
            return true;
        }

        AnsiConsole.MarkupLine(S.T("download.ffmpegMissing"));
        AnsiConsole.MarkupLine(string.Format(S.T("download.ffmpegHint"), Markup.Escape(_tools.ToolsDirectory ?? "")));
        return false;
    }

    // ---- Search flow ---------------------------------------------------------

    /// <summary>Searches YouTube by name (yt-dlp <c>ytsearchN:</c>), lets the user pick
    /// one or more results, then reuses the normal info/download flows with the resolved
    /// watch URLs.</summary>
    private async Task SearchFlowAsync()
    {
        var text = PromptLine(S.T("search.prompt"));
        if (text.Length == 0)
        {
            return;
        }

        var searchTerm = MediaQuery.ToYtSearchTerm(text, _settings.SearchResultCount);
        IReadOnlyList<SearchResult> results = [];
        try
        {
            await AnsiConsole.Status()
                .StartAsync(S.T("search.searching"), async _ =>
                {
                    results = await _client.SearchAsync(searchTerm).ConfigureAwait(true);
                })
                .ConfigureAwait(true);
        }
        catch (InvalidOperationException ex)
        {
            AnsiConsole.MarkupLine(string.Format(S.T("search.failed"), Markup.Escape(ex.Message)));
            return;
        }

        if (results.Count == 0)
        {
            AnsiConsole.MarkupLine(S.T("search.noResults"));
            return;
        }

        var labels = results
            .Select((r, i) => (Label: $"{i + 1}. {FormatSearchChoice(r)}", Result: r))
            .ToList();
        var selectedIdxs = KeyNav.SelectMany(
            string.Format(S.T("search.resultsTitle"), results.Count),
            labels.Select(l => l.Label).ToList());

        if (selectedIdxs is null || selectedIdxs.Count == 0)
        {
            return;
        }

        var selected = selectedIdxs.Select(i => labels[i].Result).ToList();
        AnsiConsole.MarkupLine(string.Format(S.T("search.selected"), selected.Count));

        // Como en el flujo masivo: cada búsqueda agrupa sus fuentes en su propia
        // carpeta, con el nombre de la consulta escrita por el usuario (o el ID del
        // video si la línea era en realidad una URL).
        var subDir = FolderOrNull(MediaQuery.IsUrl(text)
            ? MediaQuery.ToUrlFolderName(text)
            : MediaQuery.ToFolderName(text));

        var actionIdx = KeyNav.Select(
            S.T("search.whatTodo"),
            [ActDownloadNow, ActEnqueue, ActCancel]);
        if (actionIdx == 0)
        {
            var preset = SelectPreset(S.T("download.presetPrompt"));
            if (preset is null || !EnsureFfmpegForAudio(preset))
            {
                return;
            }

            ShowFolder(subDir);
            foreach (var result in selected)
            {
                AnsiConsole.MarkupLine($"[grey]▶[/] {Markup.Escape(Truncate(result.Title, 60))}");
                await DownloadWithProgressAsync(result.Url, preset, subDir).ConfigureAwait(true);
            }
        }
        else if (actionIdx == 1)
        {
            var preset = SelectPreset(S.T("search.presetForItems"));
            if (preset is null)
            {
                return;
            }

            ShowFolder(subDir);
            foreach (var result in selected)
            {
                // Se encola la URL resuelta (no el término de búsqueda) para que la
                // cola sea estable aunque el top de la búsqueda cambie después.
                _queue.Add(result.Url, preset.Name, subDir);
            }

            QueueStore.Save(_queue);
            AnsiConsole.MarkupLine(string.Format(S.T("search.enqueued"), selected.Count));
        }
    }

    private static string FormatSearchChoice(SearchResult result)
    {
        var duration = result.Duration is { } d
            ? d.TotalHours >= 1 ? d.ToString(@"h\:mm\:ss") : d.ToString(@"m\:ss")
            : "--:--";
        var channel = result.Channel.Length > 0 ? result.Channel : S.T("search.unknownChannel");
        return $"{Markup.Escape(Truncate(result.Title, 60))} [grey]· {Markup.Escape(Truncate(channel, 30))} · {duration}[/]";
    }

    private static string Truncate(string text, int maxLength) =>
        text.Length <= maxLength ? text : text[..(maxLength - 3)] + "...";

    // ---- Extended search flows (iTunes / audio files / text file) ------------

    /// <summary>Reads the tracks selected in iTunes (one or many) through the same
    /// late-bound COM protocol as iTunesMatchTagger, then runs the bulk flow.</summary>
    private async Task SearchFromItunesFlowAsync()
    {
        AnsiConsole.MarkupLine(S.T("itunes.hint"));

        IReadOnlyList<SongRequest> songs;
        try
        {
            using var itunes = new ITunesClient();
            songs = AnsiConsole.Status().Start(S.T("itunes.connecting"), _ => itunes.GetSelectedSongs());
        }
        catch (COMException ex)
        {
            AnsiConsole.MarkupLine(string.Format(S.T("itunes.failed"), Markup.Escape(ex.Message)));
            return;
        }

        if (songs.Count == 0)
        {
            AnsiConsole.MarkupLine(S.T("itunes.noSelection"));
            return;
        }

        AnsiConsole.MarkupLine(string.Format(S.T("itunes.selected"), songs.Count));
        foreach (var song in songs)
        {
            AnsiConsole.MarkupLine($"  [grey]·[/] {Markup.Escape(Truncate(song.DisplayLabel, 70))}");
        }

        await BulkDownloadFlowAsync(songs).ConfigureAwait(true);
    }

    /// <summary>Prompts for music file paths (quoted drag &amp; drop, wildcards or a
    /// folder), reads each file's song name and artist tags, then runs the bulk flow.</summary>
    private async Task SearchFromFilesFlowAsync()
    {
        AnsiConsole.MarkupLine(S.T("files.hint"));
        List<string> tokens = [];
        while (true)
        {
            var line = PromptLine(S.T("files.prompt"));
            if (line.Length == 0)
            {
                break;
            }

            tokens.AddRange(FilePathsParser.SplitPaths(line));
        }

        var files = FilePathsParser.Expand(tokens);
        if (files.Count == 0)
        {
            AnsiConsole.MarkupLine(S.T("files.noFiles"));
            return;
        }

        List<SongRequest> songs = [];
        var unreadable = 0;
        foreach (var file in files)
        {
            var song = AudioFileReader.Read(file);
            if (song is null)
            {
                unreadable++;
            }
            else
            {
                songs.Add(song);
            }
        }

        if (songs.Count == 0)
        {
            AnsiConsole.MarkupLine(S.T("files.noFiles"));
            return;
        }

        AnsiConsole.MarkupLine(string.Format(S.T("files.read"), songs.Count));
        foreach (var song in songs)
        {
            AnsiConsole.MarkupLine($"  [grey]·[/] {Markup.Escape(Truncate(song.DisplayLabel, 70))}");
        }

        if (unreadable > 0)
        {
            AnsiConsole.MarkupLine(string.Format(S.T("files.readFailed"), unreadable));
        }

        await BulkDownloadFlowAsync(songs).ConfigureAwait(true);
    }

    /// <summary>Reads a .txt file (one song per line) and runs the bulk flow over
    /// every non-empty, non-duplicated line.</summary>
    private async Task SearchFromTextFileFlowAsync()
    {
        var path = PromptLine(S.T("text.prompt")).Trim('"');
        if (path.Length == 0)
        {
            return;
        }

        string[] lines;
        try
        {
            lines = await File.ReadAllLinesAsync(path).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            AnsiConsole.MarkupLine(string.Format(S.T("text.readFailed"), Markup.Escape(ex.Message)));
            return;
        }

        var songs = SongLineParser.Parse(lines);
        if (songs.Count == 0)
        {
            AnsiConsole.MarkupLine(S.T("text.noLines"));
            return;
        }

        AnsiConsole.MarkupLine(string.Format(S.T("files.read"), songs.Count));
        foreach (var song in songs)
        {
            AnsiConsole.MarkupLine($"  [grey]·[/] {Markup.Escape(Truncate(song.DisplayLabel, 70))}");
        }

        await BulkDownloadFlowAsync(songs).ConfigureAwait(true);
    }

    /// <summary>Shared massive-download flow for the extended search sources: always
    /// asks for the format (preset) first, then for every song runs the name search
    /// and downloads (or enqueues) all the returned sources (results per search,
    /// 10 by default and configurable in Settings).</summary>
    private async Task BulkDownloadFlowAsync(IReadOnlyList<SongRequest> items)
    {
        AnsiConsole.MarkupLine(string.Format(S.T("bulk.items"), items.Count));

        var preset = SelectPreset(S.T("bulk.presetPrompt"));
        if (preset is null || !EnsureFfmpegForAudio(preset))
        {
            return;
        }

        var actionIdx = KeyNav.Select(
            S.T("bulk.whatTodo"),
            [ActDownloadNow, ActEnqueue, ActCancel]);
        if (actionIdx < 0)
        {
            return;
        }

        var enqueued = 0;
        var downloaded = 0;
        var failed = 0;
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            AnsiConsole.MarkupLineInterpolated($"[grey]▶ ({i + 1}/{items.Count})[/] [cyan]{Markup.Escape(Truncate(item.DisplayLabel, 60))}[/]");

            var results = await SearchForSongAsync(item).ConfigureAwait(true);
            if (results.Count == 0)
            {
                AnsiConsole.MarkupLine(string.Format(S.T("bulk.noResults"), Markup.Escape(Truncate(item.DisplayLabel, 60))));
                continue;
            }

            AnsiConsole.MarkupLine(string.Format(S.T("bulk.found"), results.Count));

            // Cada búsqueda agrupa sus fuentes en su propia carpeta, con el
            // nombre de lo que se está buscando.
            var subDir = FolderOrNull(MediaQuery.ToFolderName(item.ToSearchText()));
            ShowFolder(subDir);

            if (actionIdx == 0)
            {
                foreach (var result in results)
                {
                    if (await DownloadWithProgressAsync(result.Url, preset, subDir).ConfigureAwait(true))
                    {
                        downloaded++;
                    }
                    else
                    {
                        failed++;
                    }
                }
            }
            else
            {
                // Se encola la URL resuelta (no el término de búsqueda) para que la
                // cola sea estable aunque el top de la búsqueda cambie después.
                foreach (var result in results)
                {
                    _queue.Add(result.Url, preset.Name, subDir);
                }

                enqueued += results.Count;
            }
        }

        if (enqueued > 0)
        {
            QueueStore.Save(_queue);
            AnsiConsole.MarkupLine(string.Format(S.T("download.enqueued"), enqueued));
        }

        if (actionIdx == 0)
        {
            AnsiConsole.MarkupLine(string.Format(S.T("bulk.summary"), items.Count, downloaded, failed));
        }
    }

    /// <summary>Runs the name search for one song; failures are reported per song
    /// so a bulk run continues with the next one.</summary>
    private async Task<IReadOnlyList<SearchResult>> SearchForSongAsync(SongRequest item)
    {
        var searchTerm = MediaQuery.ToYtSearchTerm(item.ToSearchText(), _settings.SearchResultCount);
        try
        {
            return await AnsiConsole.Status()
                .StartAsync(S.T("search.searching"), async _ => await _client.SearchAsync(searchTerm).ConfigureAwait(true))
                .ConfigureAwait(true);
        }
        catch (InvalidOperationException ex)
        {
            AnsiConsole.MarkupLine(string.Format(S.T("search.failed"), Markup.Escape(ex.Message)));
            return [];
        }
    }

    // ---- Queue flow ----------------------------------------------------------

    private async Task QueueFlowAsync()
    {
        while (true)
        {
            RenderQueue();
            var actionIdx = KeyNav.Select(
                S.T("queue.title"),
                [
                    S.T("queue.optProcess"),
                    S.T("queue.optRetry"),
                    S.T("queue.optAdd"),
                    S.T("queue.optRemove"),
                    S.T("queue.optClearDone"),
                    S.T("queue.optClearAll"),
                ]);

            if (actionIdx == 0)
            {
                await ProcessQueueAsync().ConfigureAwait(true);
            }
            else if (actionIdx == 1)
            {
                _queue.RetryFailed();
                QueueStore.Save(_queue);
            }
            else if (actionIdx == 2)
            {
                AddToQueueFlow();
            }
            else if (actionIdx == 3)
            {
                RemoveQueueItem();
            }
            else if (actionIdx == 4)
            {
                _queue.ClearFinished();
                QueueStore.Save(_queue);
            }
            else if (actionIdx == 5)
            {
                _queue.Clear();
                QueueStore.Save(_queue);
            }
            else
            {
                // Esc/Left goes back to the main menu.
                return;
            }
        }
    }

    private void RenderQueue()
    {
        AnsiConsole.Write(new Rule(S.T("queue.ruleTitle")).RuleStyle("grey").LeftJustified());
        if (_queue.Items.Count == 0)
        {
            AnsiConsole.MarkupLine(S.T("queue.empty"));
            return;
        }

        var table = new Table().Border(TableBorder.Rounded);
        table.AddColumn("#")
            .AddColumn(S.T("queue.colState"))
            .AddColumn("Preset")
            .AddColumn("URL")
            .AddColumn(S.T("queue.colAttempts"))
            .AddColumn(S.T("queue.colError"));
        for (var i = 0; i < _queue.Items.Count; i++)
        {
            var item = _queue.Items[i];
            var state = item.State switch
            {
                QueueState.Pending => S.T("queue.statePending"),
                QueueState.Downloading => S.T("queue.stateDownloading"),
                QueueState.Done => S.T("queue.stateDone"),
                QueueState.Failed => S.T("queue.stateFailed"),
                _ => item.State.ToString(),
            };
            table.AddRow(
                (i + 1).ToString(),
                state,
                Markup.Escape(item.PresetName),
                Markup.Escape(PrettyUrl(item.Url)),
                item.Attempts.ToString(),
                Markup.Escape(item.Error ?? "-"));
        }

        AnsiConsole.Write(table);
    }

    private async Task ProcessQueueAsync()
    {
        var pending = _queue.Pending;
        if (pending.Count == 0)
        {
            AnsiConsole.MarkupLine(S.T("queue.noPending"));
            return;
        }

        foreach (var item in pending)
        {
            var preset = _settings.Presets.FirstOrDefault(p => p.Name == item.PresetName);
            if (preset is null)
            {
                item.State = QueueState.Failed;
                item.Error = string.Format(S.T("queue.presetMissing"), item.PresetName);
                QueueStore.Save(_queue);
                continue;
            }

            if (!EnsureFfmpegForAudio(preset))
            {
                item.State = QueueState.Pending;
                return;
            }

            item.State = QueueState.Downloading;
            item.Error = null;
            QueueStore.Save(_queue);

            var outputDir = ResolveOutputDirectory();
            var errors = new List<string>();
            Action<string> onLine = line =>
            {
                if (line.StartsWith("ERROR:", StringComparison.OrdinalIgnoreCase))
                {
                    errors.Add(line);
                }

                ShowQueueProgress(item, line);
            };

            // Los ítems encolados desde el flujo masivo llevan su subcarpeta.
            var subDir = item.OutputSubDir;
            var exitCode = string.IsNullOrEmpty(subDir)
                ? await _client.DownloadAsync(preset, item.Url, outputDir, onLine).ConfigureAwait(true)
                : await _client.DownloadAsync(preset, item.Url, outputDir, subDir!, onLine).ConfigureAwait(true);

            item.Attempts++;
            item.State = exitCode == 0 ? QueueState.Done : QueueState.Failed;
            if (exitCode != 0)
            {
                item.Error = errors.Count > 0
                    ? string.Join(" | ", errors.Take(3))
                    : string.Format(S.T("queue.exitCodeError"), exitCode);
            }

            QueueStore.Save(_queue);
        }
    }

    private static void ShowQueueProgress(QueueItem item, string line)
    {
        var percent = YtDlpProgressParser.TryParsePercent(line);
        if (percent is null)
        {
            return;
        }

        AnsiConsole.MarkupLineInterpolated($"[grey]{Markup.Escape(PrettyUrl(item.Url))}[/] {Math.Min(percent.Value, 100):0.0}%");
    }

    private void AddToQueueFlow()
    {
        var preset = SelectPreset(S.T("queue.presetForAdded"));
        if (preset is null)
        {
            return;
        }

        var urls = PromptUrls();
        foreach (var url in urls)
        {
            // Igual que al descargar: cada URL queda en su propia carpeta.
            var subDir = FolderOrNull(MediaQuery.ToUrlFolderName(url));
            ShowFolder(subDir);
            _queue.Add(url, preset.Name, subDir);
        }

        QueueStore.Save(_queue);
        AnsiConsole.MarkupLine(string.Format(S.T("download.enqueued"), urls.Count));
    }

    private void RemoveQueueItem()
    {
        if (_queue.Items.Count == 0)
        {
            return;
        }

        var labels = _queue.Items.Select((item, i) => $"{i + 1}. {PrettyUrl(item.Url)}").ToList();
        var idx = KeyNav.Select(S.T("queue.itemToRemove"), labels, pageSize: 10);
        if (idx < 0)
        {
            return;
        }

        _queue.Remove(_queue.Items[idx]);
        QueueStore.Save(_queue);
    }

    // ---- Info flow -----------------------------------------------------------

    private async Task InfoFlowAsync()
    {
        var url = PromptLine(S.T("info.rowUrl") + ":");
        if (url.Length > 0)
        {
            await TryShowInfoAsync(url).ConfigureAwait(true);
        }
    }

    private async Task<bool> TryShowInfoAsync(string url)
    {
        try
        {
            await AnsiConsole.Status()
                .StartAsync(S.T("info.fetching"), async _ =>
                {
                    var json = await _client.DumpJsonAsync(url).ConfigureAwait(true);
                    InfoView.Show(json);
                })
                .ConfigureAwait(true);
            return true;
        }
        catch (InvalidOperationException ex)
        {
            AnsiConsole.MarkupLine(string.Format(S.T("info.failed"), Markup.Escape(ex.Message)));
            return false;
        }
        catch (JsonException ex)
        {
            AnsiConsole.MarkupLine(string.Format(S.T("info.unexpected"), Markup.Escape(ex.Message)));
            return false;
        }
    }

    // ---- Settings flow -------------------------------------------------------

    private void SettingsFlow()
    {
        while (true)
        {
            RenderSettings();
            var actionIdx = KeyNav.Select(
                S.T("settings.title"),
                [
                    S.T("settings.optOutput"),
                    S.T("settings.optSearchResults"),
                    S.T("settings.optLanguage"),
                    S.T("settings.optYtDlpPath"),
                    S.T("settings.optFfmpegPath"),
                    S.T("settings.optViewPresets"),
                    S.T("settings.optAddPreset"),
                    S.T("settings.optRemovePreset"),
                    S.T("settings.optResetPresets"),
                ]);

            if (actionIdx == 0)
            {
                _settings.OutputDirectory = AnsiConsole.Ask<string>(S.T("settings.outputPrompt"), _settings.OutputDirectory ?? string.Empty).Trim();
                if (_settings.OutputDirectory.Length > 0)
                {
                    Directory.CreateDirectory(_settings.OutputDirectory);
                    SettingsStore.Save(_settings);
                }
            }
            else if (actionIdx == 1)
            {
                _settings.SearchResultCount = AnsiConsole.Ask(
                    S.T("settings.searchResultsPrompt"),
                    _settings.SearchResultCount);
                _settings.SearchResultCount = Math.Clamp(_settings.SearchResultCount, 1, 20);
                SettingsStore.Save(_settings);
            }
            else if (actionIdx == 2)
            {
                ChangeLanguage();
            }
            else if (actionIdx == 3)
            {
                _settings.YtDlpPath = AskOptionalPath(S.T("settings.ytDlpPathPrompt"), _settings.YtDlpPath);
                SettingsStore.Save(_settings);
            }
            else if (actionIdx == 4)
            {
                _settings.FfmpegPath = AskOptionalPath(S.T("settings.ffmpegPathPrompt"), _settings.FfmpegPath);
                SettingsStore.Save(_settings);
            }
            else if (actionIdx == 5)
            {
                RenderPresets();
            }
            else if (actionIdx == 6)
            {
                AddPreset();
            }
            else if (actionIdx == 7)
            {
                RemovePreset();
            }
            else if (actionIdx == 8)
            {
                if (AnsiConsole.Confirm(S.T("settings.resetConfirm"), false))
                {
                    _settings.Presets = PresetDefaults.Create();
                    SettingsStore.Save(_settings);
                    AnsiConsole.MarkupLine(S.T("settings.presetsRestored"));
                }
            }
            else
            {
                // Esc/Left goes back to the main menu.
                return;
            }
        }
    }

    /// <summary>Switches the UI language live (S.Current) and persists it.</summary>
    private void ChangeLanguage()
    {
        var languages = new[] { (Code: "es", Name: "Español"), (Code: "en", Name: "English") };
        var idx = KeyNav.Select(S.T("settings.languagePrompt"), languages.Select(l => l.Name).ToList(), pageSize: 3);
        if (idx < 0)
        {
            return;
        }

        var code = languages[idx].Code;
        if (S.SupportedLanguages.Contains(code, StringComparer.OrdinalIgnoreCase))
        {
            S.Current = code;
            _settings.Language = code;
            SettingsStore.Save(_settings);
            AnsiConsole.MarkupLine(S.Current == "es" ? "[green]Idioma cambiado a Español.[/]" : "[green]Language changed to English.[/]");
        }
    }

    private void RenderSettings()
    {
        var table = new Table().Border(TableBorder.Rounded).HideHeaders();
        table.AddColumn("").AddColumn("");
        table.AddRow("yt-dlp", Markup.Escape(_settings.YtDlpPath ?? S.T("settings.auto")));
        table.AddRow("ffmpeg", Markup.Escape(_settings.FfmpegPath ?? S.T("settings.auto")));
        table.AddRow(S.T("settings.rowOutput"), Markup.Escape(_settings.OutputDirectory ?? S.T("settings.unset")));
        table.AddRow(S.T("settings.rowSearchResults"), _settings.SearchResultCount.ToString());
        table.AddRow(S.T("settings.rowLanguage"), S.Current);
        table.AddRow(S.T("settings.rowPresets"), string.Format(S.T("settings.defined"), _settings.Presets.Count));
        AnsiConsole.Write(table);
    }

    private static string? AskOptionalPath(string prompt, string? current)
    {
        var value = AnsiConsole.Ask<string>(prompt, current ?? string.Empty).Trim();
        return value.Length == 0 ? null : value;
    }

    private void RenderPresets()
    {
        if (_settings.Presets.Count == 0)
        {
            AnsiConsole.MarkupLine(S.T("presets.nonePlain"));
            return;
        }

        var table = new Table().Border(TableBorder.Rounded);
        table.AddColumn(S.T("presets.colName")).AddColumn(S.T("presets.colAudioOnly")).AddColumn(S.T("presets.colArgs"));
        foreach (var preset in _settings.Presets)
        {
            table.AddRow(
                Markup.Escape(preset.Name),
                preset.AudioOnly ? S.T("presets.yes") : S.T("presets.no"),
                Markup.Escape(string.Join(' ', preset.Args)));
        }

        AnsiConsole.Write(table);
    }

    private void AddPreset()
    {
        var name = AnsiConsole.Ask<string>(S.T("presets.namePrompt")).Trim();
        if (name.Length == 0)
        {
            return;
        }

        if (_settings.Presets.Any(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            AnsiConsole.MarkupLine(S.T("presets.duplicate"));
            return;
        }

        var description = AnsiConsole.Ask<string>(S.T("presets.descriptionPrompt"), string.Empty).Trim();
        var audioOnly = AnsiConsole.Confirm(S.T("presets.audioOnlyPrompt"), false);
        var argsText = AnsiConsole.Ask<string>(S.T("presets.argsPrompt"));
        _settings.Presets.Add(new Preset
        {
            Name = name,
            Description = description,
            AudioOnly = audioOnly,
            Args = [.. CommandLineTokenizer.Split(argsText)],
        });
        SettingsStore.Save(_settings);
        AnsiConsole.MarkupLine(S.T("presets.added"));
    }

    private void RemovePreset()
    {
        if (_settings.Presets.Count == 0)
        {
            return;
        }

        var names = _settings.Presets.Select(p => p.Name).ToList();
        var idx = KeyNav.Select(S.T("presets.removePrompt"), names, pageSize: names.Count + 1);
        if (idx < 0)
        {
            return;
        }

        _settings.Presets.RemoveAt(idx);
        SettingsStore.Save(_settings);
        AnsiConsole.MarkupLine(S.T("presets.removed"));
    }

    // ---- Update flow ---------------------------------------------------------

    private async Task UpdateFlowAsync()
    {
        if (!_tools.HasYtDlp)
        {
            AnsiConsole.MarkupLine(S.T("update.notAvailable"));
            return;
        }

        AnsiConsole.MarkupLine(string.Format(S.T("update.running"), Markup.Escape(_tools.YtDlpPath!)));
        var exitCode = await _client.UpdateAsync(line => AnsiConsole.MarkupLine($"[grey]{Markup.Escape(line)}[/]"))
            .ConfigureAwait(true);

        if (exitCode == 0)
        {
            AnsiConsole.MarkupLine(S.T("update.done"));
        }
        else
        {
            AnsiConsole.MarkupLine(string.Format(S.T("update.failed"), exitCode));
        }
    }

    // ---- Helpers ---------------------------------------------------------------

    /// <summary>Folder name for an output sub-folder, or null when the text yields no
    /// usable name (the download then lands directly in the output directory).</summary>
    private static string? FolderOrNull(string folder) => folder.Length > 0 ? folder : null;

    /// <summary>Shows the destination sub-folder, escaping it so queries or URLs with
    /// markup characters ([ … ]) don't break the rendering.</summary>
    private static void ShowFolder(string? subDir)
    {
        if (subDir is { Length: > 0 })
        {
            AnsiConsole.MarkupLine(string.Format(S.T("bulk.folder"), Markup.Escape(subDir)));
        }
    }

    private string ResolveOutputDirectory()
    {
        var dir = _settings.OutputDirectory
                  ?? (_tools.RepoRoot is not null
                      ? Path.Combine(_tools.RepoRoot, "downloads")
                      : Path.Combine(AppContext.BaseDirectory, "downloads"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private void OpenDownloadsFolder()
    {
        var dir = ResolveOutputDirectory();
        try
        {
            using var _ = Process.Start(new ProcessStartInfo
            {
                FileName = dir,
                UseShellExecute = true,
            });
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            AnsiConsole.MarkupLine(string.Format(S.T("folder.openFailed"), Markup.Escape(dir)));
        }
    }

    private static string PrettyUrl(string url)
    {
        const int maxLength = 48;
        return url.Length <= maxLength ? url : url[..(maxLength - 3)] + "...";
    }
}
