using System.Diagnostics;
using System.Globalization;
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
    private static string ActBack => S.T("action.back");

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
            var choice = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title(S.T("menu.title"))
                    .PageSize(8)
                    .AddChoices(OptSearch, OptDownload, OptQueue, OptInfo, OptSettings, OptOpenDownloads, OptUpdate, OptExit));

            if (choice == OptDownload)
            {
                await DownloadFlowAsync().ConfigureAwait(true);
            }
            else if (choice == OptSearch)
            {
                await SearchFlowAsync().ConfigureAwait(true);
            }
            else if (choice == OptQueue)
            {
                await QueueFlowAsync().ConfigureAwait(true);
            }
            else if (choice == OptInfo)
            {
                await InfoFlowAsync().ConfigureAwait(true);
            }
            else if (choice == OptSettings)
            {
                SettingsFlow();
            }
            else if (choice == OptOpenDownloads)
            {
                OpenDownloadsFolder();
            }
            else if (choice == OptUpdate)
            {
                await UpdateFlowAsync().ConfigureAwait(true);
            }
            else if (choice == OptExit)
            {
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
        AnsiConsole.MarkupLineInterpolated($"{S.T("header.destination")} {Markup.Escape(ResolveOutputDirectory())}");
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

        var action = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title(S.T("download.whatTodo"))
                .AddChoices(ActDownloadNow, ActEnqueue, ActCancel));

        if (action == ActDownloadNow)
        {
            foreach (var url in urls)
            {
                await DownloadWithProgressAsync(url, preset).ConfigureAwait(true);
            }
        }
        else if (action == ActEnqueue)
        {
            foreach (var url in urls)
            {
                _queue.Add(url, preset.Name);
            }

            QueueStore.Save(_queue);
            AnsiConsole.MarkupLine(string.Format(S.T("download.enqueued"), urls.Count));
        }
    }

    private async Task DownloadWithProgressAsync(string url, Preset preset)
    {
        var outputDir = ResolveOutputDirectory();
        var label = PrettyUrl(url);

        await AnsiConsole.Progress()
            .Columns(new TaskDescriptionColumn(), new ProgressBarColumn(), new PercentageColumn(), new SpinnerColumn())
            .StartAsync(async ctx =>
            {
                var task = ctx.AddTask($"[cyan]{Markup.Escape(label)}[/]", maxValue: 100);
                var errors = new List<string>();
                var exitCode = await _client
                    .DownloadAsync(preset, url, outputDir, line =>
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

                if (exitCode == 0)
                {
                    AnsiConsole.MarkupLine(string.Format(S.T("download.ok"), Markup.Escape(label)));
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
                }
            })
            .ConfigureAwait(true);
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

        var name = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title(title)
                .AddChoices(_settings.Presets.Select(p => p.Name).Concat([ActCancel])));
        return name == ActCancel ? null : _settings.Presets.First(p => p.Name == name);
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
        var selectedLabels = AnsiConsole.Prompt(
            new MultiSelectionPrompt<string>()
                .Title(string.Format(S.T("search.resultsTitle"), results.Count))
                .Required()
                .PageSize(10)
                .InstructionsText(S.T("search.instructions"))
                .AddChoices(new[] { ActCancel }.Concat(labels.Select(l => l.Label))));

        if (selectedLabels.Count == 0 || selectedLabels.Contains(ActCancel))
        {
            return;
        }

        var selected = labels
            .Where(l => selectedLabels.Contains(l.Label))
            .Select(l => l.Result)
            .ToList();
        AnsiConsole.MarkupLine(string.Format(S.T("search.selected"), selected.Count));

        var action = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title(S.T("search.whatTodo"))
                .AddChoices(ActDownloadNow, ActEnqueue, ActCancel));
        if (action == ActDownloadNow)
        {
            var preset = SelectPreset(S.T("download.presetPrompt"));
            if (preset is null || !EnsureFfmpegForAudio(preset))
            {
                return;
            }

            foreach (var result in selected)
            {
                AnsiConsole.MarkupLine($"[grey]▶[/] {Markup.Escape(Truncate(result.Title, 60))}");
                await DownloadWithProgressAsync(result.Url, preset).ConfigureAwait(true);
            }
        }
        else if (action == ActEnqueue)
        {
            var preset = SelectPreset(S.T("search.presetForItems"));
            if (preset is null)
            {
                return;
            }

            foreach (var result in selected)
            {
                // Se encola la URL resuelta (no el término de búsqueda) para que la
                // cola sea estable aunque el top de la búsqueda cambie después.
                _queue.Add(result.Url, preset.Name);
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

    // ---- Queue flow ----------------------------------------------------------

    private async Task QueueFlowAsync()
    {
        while (true)
        {
            RenderQueue();
            var action = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title(S.T("queue.title"))
                    .AddChoices(
                        S.T("queue.optProcess"),
                        S.T("queue.optRetry"),
                        S.T("queue.optAdd"),
                        S.T("queue.optRemove"),
                        S.T("queue.optClearDone"),
                        S.T("queue.optClearAll"),
                        ActBack));

            switch (action)
            {
                case var _ when action == S.T("queue.optProcess"):
                    await ProcessQueueAsync().ConfigureAwait(true);
                    break;
                case var _ when action == S.T("queue.optRetry"):
                    _queue.RetryFailed();
                    QueueStore.Save(_queue);
                    break;
                case var _ when action == S.T("queue.optAdd"):
                    AddToQueueFlow();
                    break;
                case var _ when action == S.T("queue.optRemove"):
                    RemoveQueueItem();
                    break;
                case var _ when action == S.T("queue.optClearDone"):
                    _queue.ClearFinished();
                    QueueStore.Save(_queue);
                    break;
                case var _ when action == S.T("queue.optClearAll"):
                    _queue.Clear();
                    QueueStore.Save(_queue);
                    break;
                case var _ when action == ActBack:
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
            var exitCode = await _client
                .DownloadAsync(preset, item.Url, outputDir, line =>
                {
                    if (line.StartsWith("ERROR:", StringComparison.OrdinalIgnoreCase))
                    {
                        errors.Add(line);
                    }

                    ShowQueueProgress(item, line);
                })
                .ConfigureAwait(true);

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
            _queue.Add(url, preset.Name);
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

        var label = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title(S.T("queue.itemToRemove"))
                .AddChoices(_queue.Items.Select((item, i) => $"{i + 1}. {PrettyUrl(item.Url)}").Concat([ActCancel])));
        if (label == ActCancel)
        {
            return;
        }

        var index = int.Parse(label[..label.IndexOf('.')], CultureInfo.InvariantCulture) - 1;
        _queue.Remove(_queue.Items[index]);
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
            var action = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title(S.T("settings.title"))
                    .AddChoices(
                        S.T("settings.optOutput"),
                        S.T("settings.optSearchResults"),
                        S.T("settings.optLanguage"),
                        S.T("settings.optYtDlpPath"),
                        S.T("settings.optFfmpegPath"),
                        S.T("settings.optViewPresets"),
                        S.T("settings.optAddPreset"),
                        S.T("settings.optRemovePreset"),
                        S.T("settings.optResetPresets"),
                        ActBack));

            switch (action)
            {
                case var _ when action == S.T("settings.optOutput"):
                    _settings.OutputDirectory = AnsiConsole.Ask<string>(S.T("settings.outputPrompt"), _settings.OutputDirectory ?? string.Empty).Trim();
                    if (_settings.OutputDirectory.Length > 0)
                    {
                        Directory.CreateDirectory(_settings.OutputDirectory);
                        SettingsStore.Save(_settings);
                    }

                    break;
                case var _ when action == S.T("settings.optSearchResults"):
                    _settings.SearchResultCount = AnsiConsole.Ask(
                        S.T("settings.searchResultsPrompt"),
                        _settings.SearchResultCount);
                    _settings.SearchResultCount = Math.Clamp(_settings.SearchResultCount, 1, 20);
                    SettingsStore.Save(_settings);
                    break;
                case var _ when action == S.T("settings.optLanguage"):
                    ChangeLanguage();
                    break;
                case var _ when action == S.T("settings.optYtDlpPath"):
                    _settings.YtDlpPath = AskOptionalPath(S.T("settings.ytDlpPathPrompt"), _settings.YtDlpPath);
                    SettingsStore.Save(_settings);
                    break;
                case var _ when action == S.T("settings.optFfmpegPath"):
                    _settings.FfmpegPath = AskOptionalPath(S.T("settings.ffmpegPathPrompt"), _settings.FfmpegPath);
                    SettingsStore.Save(_settings);
                    break;
                case var _ when action == S.T("settings.optViewPresets"):
                    RenderPresets();
                    break;
                case var _ when action == S.T("settings.optAddPreset"):
                    AddPreset();
                    break;
                case var _ when action == S.T("settings.optRemovePreset"):
                    RemovePreset();
                    break;
                case var _ when action == S.T("settings.optResetPresets"):
                    if (AnsiConsole.Confirm(S.T("settings.resetConfirm"), false))
                    {
                        _settings.Presets = PresetDefaults.Create();
                        SettingsStore.Save(_settings);
                        AnsiConsole.MarkupLine(S.T("settings.presetsRestored"));
                    }

                    break;
                case var _ when action == ActBack:
                    return;
            }
        }
    }

    /// <summary>Switches the UI language live (S.Current) and persists it.</summary>
    private void ChangeLanguage()
    {
        var languages = new[] { (Code: "es", Name: "Español"), (Code: "en", Name: "English") };
        var selected = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title(S.T("settings.languagePrompt"))
                .AddChoices(languages.Select(l => l.Name)));

        var code = languages.First(l => l.Name == selected).Code;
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

        var name = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title(S.T("presets.removePrompt"))
                .AddChoices(_settings.Presets.Select(p => p.Name).Concat([ActCancel])));
        if (name == ActCancel)
        {
            return;
        }

        _settings.Presets.Remove(_settings.Presets.First(p => p.Name == name));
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
