using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Spectre.Console;
using YtDlpWrapper.Models;
using YtDlpWrapper.Services;
using YtDlpWrapper.Settings;

namespace YtDlpWrapper.Ui;

/// <summary>The interactive menu. All user-facing text is in Spanish.</summary>
internal sealed class ConsoleApp
{
    private const string OptDownload = "Descargar URL(s)";
    private const string OptSearch = "Buscar por nombre";
    private const string OptQueue = "Cola de descargas";
    private const string OptInfo = "Ver info de una URL";
    private const string OptSettings = "Configuración";
    private const string OptOpenDownloads = "Abrir carpeta de descargas";
    private const string OptUpdate = "Actualizar yt-dlp";
    private const string OptExit = "Salir";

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
                    .Title("[yellow]Menú principal[/]")
                    .PageSize(8)
                    .AddChoices(OptSearch, OptDownload, OptQueue, OptInfo, OptSettings, OptOpenDownloads, OptUpdate, OptExit));

            switch (choice)
            {
                case OptDownload:
                    await DownloadFlowAsync().ConfigureAwait(true);
                    break;
                case OptSearch:
                    await SearchFlowAsync().ConfigureAwait(true);
                    break;
                case OptQueue:
                    await QueueFlowAsync().ConfigureAwait(true);
                    break;
                case OptInfo:
                    await InfoFlowAsync().ConfigureAwait(true);
                    break;
                case OptSettings:
                    SettingsFlow();
                    break;
                case OptOpenDownloads:
                    OpenDownloadsFolder();
                    break;
                case OptUpdate:
                    await UpdateFlowAsync().ConfigureAwait(true);
                    break;
                case OptExit:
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
                AnsiConsole.MarkupLine($"[grey]yt-dlp:[/] {Markup.Escape(_tools.YtDlpPath!)} [red](no responde)[/]");
            }
        }
        else
        {
            AnsiConsole.MarkupLine("[grey]yt-dlp:[/] [red]no encontrado[/]");
        }

        AnsiConsole.MarkupLine(
            _tools.HasFfmpeg
                ? $"[grey]ffmpeg:[/] {Markup.Escape(_tools.FfmpegPath!)}"
                : "[grey]ffmpeg:[/] [red]no encontrado[/] [grey](necesario para extraer audio y portadas)[/]");
        AnsiConsole.MarkupLine($"[grey]Destino:[/] {Markup.Escape(ResolveOutputDirectory())}");
        AnsiConsole.MarkupLine($"[grey]Config:  {Markup.Escape(SettingsStore.DefaultFilePath)}[/]");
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

        var preset = SelectPreset("Preset para esta descarga");
        if (preset is null || !EnsureFfmpegForAudio(preset))
        {
            return;
        }

        if (AnsiConsole.Confirm("¿Ver info de cada URL antes de continuar?", false))
        {
            foreach (var url in urls)
            {
                if (!await TryShowInfoAsync(url).ConfigureAwait(true))
                {
                    return;
                }
            }

            if (!AnsiConsole.Confirm("¿Continuar con la descarga?"))
            {
                return;
            }
        }

        var action = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("¿Qué hacemos con las URLs?")
                .AddChoices("Descargar ahora", "Enviar a la cola", "Cancelar"));

        switch (action)
        {
            case "Descargar ahora":
                foreach (var url in urls)
                {
                    await DownloadWithProgressAsync(url, preset).ConfigureAwait(true);
                }

                break;
            case "Enviar a la cola":
                foreach (var url in urls)
                {
                    _queue.Add(url, preset.Name);
                }

                QueueStore.Save(_queue);
                AnsiConsole.MarkupLineInterpolated($"[green]{urls.Count} URL(s) añadidas a la cola.[/]");
                break;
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
                    AnsiConsole.MarkupLine($"[green]✔ Descargado:[/] {Markup.Escape(label)}");
                }
                else
                {
                    AnsiConsole.MarkupLine($"[red]✘ Falló (código {exitCode}):[/] {Markup.Escape(label)}");
                    foreach (var error in errors.Take(3))
                    {
                        AnsiConsole.MarkupLine($"  [red]{Markup.Escape(error)}[/]");
                    }

                    if (errors.Count == 0)
                    {
                        AnsiConsole.MarkupLine("  [grey](yt-dlp no reportó detalles; reintenta o revisa la URL)[/]");
                    }
                }
            })
            .ConfigureAwait(true);
    }

    private static List<string> PromptUrls()
    {
        AnsiConsole.MarkupLine("[grey]Escribe o pega las URLs, una por línea. Deja una línea vacía para terminar.[/]");
        List<string> urls = [];
        while (true)
        {
            var line = PromptLine("URL [grey](vacío para terminar)[/]:");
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
            AnsiConsole.MarkupLine("[red]No hay presets definidos. Créalos en Configuración.[/]");
            return null;
        }

        var name = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title(title)
                .AddChoices(_settings.Presets.Select(p => p.Name).Concat(["Cancelar"])));
        return name == "Cancelar" ? null : _settings.Presets.First(p => p.Name == name);
    }

    private bool EnsureFfmpegForAudio(Preset preset)
    {
        if (!preset.AudioOnly || _tools.HasFfmpeg)
        {
            return true;
        }

        AnsiConsole.MarkupLine("[red]Este preset extrae audio y necesita ffmpeg.exe, que no se encontró.[/]");
        AnsiConsole.MarkupLine(
            $"[grey]Colócalo en [cyan]{Markup.Escape(_tools.ToolsDirectory ?? "")}[/] o define su ruta en Configuración. Ver docs/setup-tools.md.[/]");
        return false;
    }

    // ---- Search flow ---------------------------------------------------------

    /// <summary>Searches YouTube by name (yt-dlp <c>ytsearchN:</c>), lets the user pick
    /// one or more results, then reuses the normal info/download flows with the resolved
    /// watch URLs.</summary>
    private async Task SearchFlowAsync()
    {
        var text = PromptLine("¿Qué buscas? [grey](nombre de video o canción)[/]:");
        if (text.Length == 0)
        {
            return;
        }

        var searchTerm = MediaQuery.ToYtSearchTerm(text, _settings.SearchResultCount);
        IReadOnlyList<SearchResult> results = [];
        try
        {
            await AnsiConsole.Status()
                .StartAsync("Buscando…", async _ =>
                {
                    results = await _client.SearchAsync(searchTerm).ConfigureAwait(true);
                })
                .ConfigureAwait(true);
        }
        catch (InvalidOperationException ex)
        {
            AnsiConsole.MarkupLine($"[red]La búsqueda falló:[/] {Markup.Escape(ex.Message)}");
            return;
        }

        if (results.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]Sin resultados. Prueba con otras palabras.[/]");
            return;
        }

        var labels = results
            .Select((r, i) => (Label: $"{i + 1}. {FormatSearchChoice(r)}", Result: r))
            .ToList();
        var selectedLabels = AnsiConsole.Prompt(
            new MultiSelectionPrompt<string>()
                .Title($"[yellow]{results.Count} resultado(s)[/] — marca con [cyan]espacio[/], confirma con [cyan]enter[/]")
                .Required()
                .PageSize(10)
                .InstructionsText("[grey](espacio = marcar, enter = confirmar, a = alternar todo)[/]")
                .AddChoices(new[] { "Cancelar" }.Concat(labels.Select(l => l.Label))));

        if (selectedLabels.Count == 0 || selectedLabels.Contains("Cancelar"))
        {
            return;
        }

        var selected = labels
            .Where(l => selectedLabels.Contains(l.Label))
            .Select(l => l.Result)
            .ToList();
        AnsiConsole.MarkupLineInterpolated($"[grey]{selected.Count} resultado(s) seleccionado(s).[/]");

        var action = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("¿Qué hacemos con los resultados?")
                .AddChoices("Descargar ahora", "Enviar a la cola", "Cancelar"));
        switch (action)
        {
            case "Descargar ahora":
            {
                var preset = SelectPreset("Preset para esta descarga");
                if (preset is null || !EnsureFfmpegForAudio(preset))
                {
                    return;
                }

                foreach (var result in selected)
                {
                    AnsiConsole.MarkupLine($"[grey]▶[/] {Markup.Escape(Truncate(result.Title, 60))}");
                    await DownloadWithProgressAsync(result.Url, preset).ConfigureAwait(true);
                }

                break;
            }
            case "Enviar a la cola":
            {
                var preset = SelectPreset("Preset para estos ítems");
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
                AnsiConsole.MarkupLineInterpolated($"[green]{selected.Count} ítem(s) añadidos a la cola.[/]");
                break;
            }
        }
    }

    private static string FormatSearchChoice(SearchResult result)
    {
        var duration = result.Duration is { } d
            ? d.TotalHours >= 1 ? d.ToString(@"h\:mm\:ss") : d.ToString(@"m\:ss")
            : "--:--";
        var channel = result.Channel.Length > 0 ? result.Channel : "(canal desconocido)";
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
                    .Title("[yellow]Cola[/]")
                    .AddChoices(
                        "Procesar pendientes",
                        "Reintentar fallados",
                        "Añadir URL",
                        "Quitar ítem",
                        "Limpiar completados",
                        "Vaciar cola",
                        "Volver"));

            switch (action)
            {
                case "Procesar pendientes":
                    await ProcessQueueAsync().ConfigureAwait(true);
                    break;
                case "Reintentar fallados":
                    _queue.RetryFailed();
                    QueueStore.Save(_queue);
                    break;
                case "Añadir URL":
                    AddToQueueFlow();
                    break;
                case "Quitar ítem":
                    RemoveQueueItem();
                    break;
                case "Limpiar completados":
                    _queue.ClearFinished();
                    QueueStore.Save(_queue);
                    break;
                case "Vaciar cola":
                    _queue.Clear();
                    QueueStore.Save(_queue);
                    break;
                case "Volver":
                    return;
            }
        }
    }

    private void RenderQueue()
    {
        AnsiConsole.Write(new Rule("[yellow]Cola de descargas[/]").RuleStyle("grey").LeftJustified());
        if (_queue.Items.Count == 0)
        {
            AnsiConsole.MarkupLine("[grey]La cola está vacía.[/]");
            return;
        }

        var table = new Table().Border(TableBorder.Rounded);
        table.AddColumn("#").AddColumn("Estado").AddColumn("Preset").AddColumn("URL").AddColumn("Intentos").AddColumn("Error");
        for (var i = 0; i < _queue.Items.Count; i++)
        {
            var item = _queue.Items[i];
            var state = item.State switch
            {
                QueueState.Pending => "[grey]Pendiente[/]",
                QueueState.Downloading => "[yellow]Descargando[/]",
                QueueState.Done => "[green]Completado[/]",
                QueueState.Failed => "[red]Fallado[/]",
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
            AnsiConsole.MarkupLine("[grey]No hay ítems pendientes.[/]");
            return;
        }

        foreach (var item in pending)
        {
            var preset = _settings.Presets.FirstOrDefault(p => p.Name == item.PresetName);
            if (preset is null)
            {
                item.State = QueueState.Failed;
                item.Error = $"El preset '{item.PresetName}' ya no existe.";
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
                    : $"yt-dlp salió con código {exitCode}";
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
        var preset = SelectPreset("Preset para los ítems añadidos");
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
        AnsiConsole.MarkupLineInterpolated($"[green]{urls.Count} URL(s) añadidas a la cola.[/]");
    }

    private void RemoveQueueItem()
    {
        if (_queue.Items.Count == 0)
        {
            return;
        }

        var label = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("Ítem a quitar")
                .AddChoices(_queue.Items.Select((item, i) => $"{i + 1}. {PrettyUrl(item.Url)}").Concat(["Cancelar"])));
        if (label == "Cancelar")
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
        var url = PromptLine("URL:");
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
                .StartAsync("Consultando info…", async _ =>
                {
                    var json = await _client.DumpJsonAsync(url).ConfigureAwait(true);
                    InfoView.Show(json);
                })
                .ConfigureAwait(true);
            return true;
        }
        catch (InvalidOperationException ex)
        {
            AnsiConsole.MarkupLine($"[red]No se pudo obtener info:[/] {Markup.Escape(ex.Message)}");
            return false;
        }
        catch (JsonException ex)
        {
            AnsiConsole.MarkupLine($"[red]Respuesta inesperada de yt-dlp:[/] {Markup.Escape(ex.Message)}");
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
                    .Title("[yellow]Configuración[/]")
                    .AddChoices(
                        "Cambiar carpeta de destino",
                        "Cambiar resultados de búsqueda",
                        "Cambiar ruta de yt-dlp",
                        "Cambiar ruta de ffmpeg",
                        "Ver presets",
                        "Añadir preset",
                        "Eliminar preset",
                        "Restaurar presets por defecto",
                        "Volver"));

            switch (action)
            {
                case "Cambiar carpeta de destino":
                    _settings.OutputDirectory = AnsiConsole.Ask<string>("Carpeta de destino:", _settings.OutputDirectory ?? string.Empty).Trim();
                    if (_settings.OutputDirectory.Length > 0)
                    {
                        Directory.CreateDirectory(_settings.OutputDirectory);
                        SettingsStore.Save(_settings);
                    }

                    break;
                case "Cambiar resultados de búsqueda":
                    _settings.SearchResultCount = AnsiConsole.Ask(
                        "Resultados por búsqueda [grey](1-20)[/]:",
                        _settings.SearchResultCount);
                    _settings.SearchResultCount = Math.Clamp(_settings.SearchResultCount, 1, 20);
                    SettingsStore.Save(_settings);
                    break;
                case "Cambiar ruta de yt-dlp":
                    _settings.YtDlpPath = AskOptionalPath("Ruta de yt-dlp.exe (vacío = auto):", _settings.YtDlpPath);
                    SettingsStore.Save(_settings);
                    break;
                case "Cambiar ruta de ffmpeg":
                    _settings.FfmpegPath = AskOptionalPath("Ruta de ffmpeg.exe (vacío = auto):", _settings.FfmpegPath);
                    SettingsStore.Save(_settings);
                    break;
                case "Ver presets":
                    RenderPresets();
                    break;
                case "Añadir preset":
                    AddPreset();
                    break;
                case "Eliminar preset":
                    RemovePreset();
                    break;
                case "Restaurar presets por defecto":
                    if (AnsiConsole.Confirm("¿Restaurar los presets por defecto? Se pierden los personalizados.", false))
                    {
                        _settings.Presets = PresetDefaults.Create();
                        SettingsStore.Save(_settings);
                        AnsiConsole.MarkupLine("[green]Presets restaurados.[/]");
                    }

                    break;
                case "Volver":
                    return;
            }
        }
    }

    private void RenderSettings()
    {
        var table = new Table().Border(TableBorder.Rounded).HideHeaders();
        table.AddColumn("").AddColumn("");
        table.AddRow("yt-dlp", Markup.Escape(_settings.YtDlpPath ?? "(auto)"));
        table.AddRow("ffmpeg", Markup.Escape(_settings.FfmpegPath ?? "(auto)"));
        table.AddRow("Carpeta de destino", Markup.Escape(_settings.OutputDirectory ?? "(no definida)"));
        table.AddRow("Resultados por búsqueda", _settings.SearchResultCount.ToString());
        table.AddRow("Presets", $"{_settings.Presets.Count} definidos");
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
            AnsiConsole.MarkupLine("[grey]No hay presets definidos.[/]");
            return;
        }

        var table = new Table().Border(TableBorder.Rounded);
        table.AddColumn("Nombre").AddColumn("Solo audio").AddColumn("Argumentos");
        foreach (var preset in _settings.Presets)
        {
            table.AddRow(
                Markup.Escape(preset.Name),
                preset.AudioOnly ? "sí" : "no",
                Markup.Escape(string.Join(' ', preset.Args)));
        }

        AnsiConsole.Write(table);
    }

    private void AddPreset()
    {
        var name = AnsiConsole.Ask<string>("Nombre del preset:").Trim();
        if (name.Length == 0)
        {
            return;
        }

        if (_settings.Presets.Any(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            AnsiConsole.MarkupLine("[red]Ya existe un preset con ese nombre.[/]");
            return;
        }

        var description = AnsiConsole.Ask<string>("Descripción [grey](opcional)[/]:", string.Empty).Trim();
        var audioOnly = AnsiConsole.Confirm("¿Es un preset de solo audio (necesita ffmpeg)?", false);
        var argsText = AnsiConsole.Ask<string>("Argumentos de yt-dlp [grey](p. ej. -f \"bv*+ba/b\")[/]:");
        _settings.Presets.Add(new Preset
        {
            Name = name,
            Description = description,
            AudioOnly = audioOnly,
            Args = [.. CommandLineTokenizer.Split(argsText)],
        });
        SettingsStore.Save(_settings);
        AnsiConsole.MarkupLine("[green]Preset añadido.[/]");
    }

    private void RemovePreset()
    {
        if (_settings.Presets.Count == 0)
        {
            return;
        }

        var name = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("Preset a eliminar")
                .AddChoices(_settings.Presets.Select(p => p.Name).Concat(["Cancelar"])));
        if (name == "Cancelar")
        {
            return;
        }

        _settings.Presets.Remove(_settings.Presets.First(p => p.Name == name));
        SettingsStore.Save(_settings);
        AnsiConsole.MarkupLine("[green]Preset eliminado.[/]");
    }

    // ---- Update flow ---------------------------------------------------------

    private async Task UpdateFlowAsync()
    {
        if (!_tools.HasYtDlp)
        {
            AnsiConsole.MarkupLine("[red]yt-dlp no está disponible, no se puede actualizar.[/]");
            return;
        }

        AnsiConsole.MarkupLine($"[grey]Ejecutando[/] yt-dlp -U [grey]en[/] {Markup.Escape(_tools.YtDlpPath!)} …");
        var exitCode = await _client.UpdateAsync(line => AnsiConsole.MarkupLine($"[grey]{Markup.Escape(line)}[/]"))
            .ConfigureAwait(true);

        if (exitCode == 0)
        {
            AnsiConsole.MarkupLine("[green]Actualización finalizada.[/]");
        }
        else
        {
            AnsiConsole.MarkupLineInterpolated($"[red]yt-dlp -U terminó con código {exitCode}.[/]");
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
            AnsiConsole.MarkupLine($"[red]No se pudo abrir la carpeta:[/] {Markup.Escape(dir)}");
        }
    }

    private static string PrettyUrl(string url)
    {
        const int maxLength = 48;
        return url.Length <= maxLength ? url : url[..(maxLength - 3)] + "...";
    }
}
