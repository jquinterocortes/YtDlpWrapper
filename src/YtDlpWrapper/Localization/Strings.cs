namespace YtDlpWrapper.Localization;

/// <summary>Minimal localization for user-facing strings: a static dictionary of
/// Spanish (default) and English text, keyed by stable keys. <see cref="Current"/>
/// is set at startup from the saved settings and can be changed live from the
/// settings menu. Format strings use {0}-style placeholders with string.Format.</summary>
public static class S
{
    /// <summary>Active language code: "es" (default) or "en".</summary>
    public static string Current { get; set; } = "es";

    public static readonly string[] SupportedLanguages = ["es", "en"];

    public static string T(string key) =>
        (Current == "en" ? En : Es).TryGetValue(key, out var value)
            ? value
            : Es.TryGetValue(key, out var fallback)
                ? fallback
                : key;

    /// <summary>Keys present in the reference language but missing from the given one.
    /// Used by tests to keep both dictionaries in sync.</summary>
    public static IEnumerable<string> MissingKeys(string language)
    {
        var reference = language == "en" ? Es : En;
        var target = language == "en" ? En : Es;
        return reference.Keys.Where(key => !target.ContainsKey(key));
    }

    private static readonly Dictionary<string, string> Es = new()
    {
        // Menu
        ["menu.title"] = "[yellow]Menú principal[/]",
        ["menu.search"] = "Buscar por nombre",
        ["menu.searchItunes"] = "Buscar desde iTunes",
        ["menu.searchFiles"] = "Buscar desde archivos",
        ["menu.searchText"] = "Buscar desde archivo de texto",
        ["menu.download"] = "Descargar URL(s)",
        ["menu.queue"] = "Cola de descargas",
        ["menu.info"] = "Ver info de una URL",
        ["menu.settings"] = "Configuración",
        ["menu.openDownloads"] = "Abrir carpeta de descargas",
        ["menu.update"] = "Actualizar yt-dlp",
        ["menu.exit"] = "Salir",

        // Header
        ["header.notResponding"] = "(no responde)",
        ["header.notFound"] = "[grey]yt-dlp:[/] [red]no encontrado[/]",
        ["header.ffmpegMissing"] = "[grey]ffmpeg:[/] [red]no encontrado[/] [grey](necesario para extraer audio y portadas)[/]",
        ["header.destination"] = "[grey]Destino:[/] {0}",
        ["header.config"] = "[grey]Config:  {0}[/]",

        // Actions (reused by several flows)
        ["action.downloadNow"] = "Descargar ahora",
        ["action.enqueue"] = "Enviar a la cola",
        ["action.viewInfo"] = "Ver info",
        ["action.cancel"] = "Cancelar",
        ["action.back"] = "Volver",

        // Download flow
        ["download.presetPrompt"] = "Preset para esta descarga",
        ["download.confirmInfo"] = "¿Ver info de cada URL antes de continuar?",
        ["download.confirmContinue"] = "¿Continuar con la descarga?",
        ["download.whatTodo"] = "¿Qué hacemos con las URLs?",
        ["download.enqueued"] = "[green]{0} URL(s) añadidas a la cola.[/]",
        ["download.ok"] = "[green]✔ Descargado:[/] {0}",
        ["download.failed"] = "[red]✘ Falló (código {0}):[/] {1}",
        ["download.noDetails"] = "  [grey](yt-dlp no reportó detalles; reintenta o revisa la URL)[/]",
        ["download.urlsHint"] = "[grey]Escribe o pega las URLs, una por línea. Deja una línea vacía para terminar.[/]",
        ["download.urlPrompt"] = "URL [grey](vacío para terminar)[/]:",
        ["download.ffmpegMissing"] = "[red]Este preset extrae audio y necesita ffmpeg.exe, que no se encontró.[/]",
        ["download.ffmpegHint"] = "[grey]Colócalo en [cyan]{0}[/] o define su ruta en Configuración. Ver docs/setup-tools.md.[/]",

        // Presets (shared with settings)
        ["presets.none"] = "[red]No hay presets definidos. Créalos en Configuración.[/]",
        ["presets.nonePlain"] = "[grey]No hay presets definidos.[/]",
        ["presets.namePrompt"] = "Nombre del preset:",
        ["presets.duplicate"] = "[red]Ya existe un preset con ese nombre.[/]",
        ["presets.descriptionPrompt"] = "Descripción [grey](opcional)[/]:",
        ["presets.audioOnlyPrompt"] = "¿Es un preset de solo audio (necesita ffmpeg)?",
        ["presets.argsPrompt"] = "Argumentos de yt-dlp [grey](p. ej. -f \"bv*+ba/b\")[/]:",
        ["presets.added"] = "[green]Preset añadido.[/]",
        ["presets.removePrompt"] = "Preset a eliminar",
        ["presets.removed"] = "[green]Preset eliminado.[/]",
        ["presets.colName"] = "Nombre",
        ["presets.colAudioOnly"] = "Solo audio",
        ["presets.colArgs"] = "Argumentos",
        ["presets.yes"] = "sí",
        ["presets.no"] = "no",

        // Search flow
        ["search.prompt"] = "¿Qué buscas? [grey](nombre de video o canción)[/]:",
        ["search.searching"] = "Buscando…",
        ["search.failed"] = "[red]La búsqueda falló:[/] {0}",
        ["search.noResults"] = "[yellow]Sin resultados. Prueba con otras palabras.[/]",
        ["search.resultsTitle"] = "[yellow]{0} resultado(s)[/] — marca con [cyan]espacio[/], confirma con [cyan]enter[/]",
        ["search.instructions"] = "[grey](espacio = marcar, enter = confirmar, a = alternar todo)[/]",
        ["search.selected"] = "[grey]{0} resultado(s) seleccionado(s).[/]",
        ["search.whatTodo"] = "¿Qué hacemos con los resultados?",
        ["search.presetForItems"] = "Preset para estos ítems",
        ["search.enqueued"] = "[green]{0} ítem(s) añadidos a la cola.[/]",
        ["search.unknownChannel"] = "(canal desconocido)",

        // iTunes search flow
        ["itunes.hint"] = "[grey]Selecciona una o varias canciones en iTunes antes de continuar.[/]",
        ["itunes.connecting"] = "Conectando con iTunes…",
        ["itunes.failed"] = "[red]No se pudo hablar con iTunes. Asegúrate de que iTunes para Windows esté instalado y abierto.[/] [grey]({0})[/]",
        ["itunes.noSelection"] = "[yellow]No hay canciones seleccionadas en iTunes.[/]",
        ["itunes.selected"] = "[grey]{0} canción(es) seleccionadas en iTunes:[/]",

        // Files search flow
        ["files.hint"] = "[grey]Pega las rutas de tus archivos de música (arrastrar varios archivos pega todas entre comillas). Acepta comodines (*, ?) y carpetas. Deja una línea vacía para terminar.[/]",
        ["files.prompt"] = "Ruta [grey](vacío para terminar)[/]:",
        ["files.noFiles"] = "[yellow]No se encontró ningún archivo de música en las rutas indicadas.[/]",
        ["files.read"] = "[grey]{0} archivo(s) leídos:[/]",
        ["files.readFailed"] = "[grey]{0} archivo(s) no se pudieron leer y se ignoraron.[/]",

        // Text file search flow
        ["text.prompt"] = "Archivo de texto [grey](.txt, una canción por línea)[/]:",
        ["text.readFailed"] = "[red]No se pudo leer el archivo:[/] {0}",
        ["text.noLines"] = "[yellow]El archivo no tiene líneas de búsqueda.[/]",

        // Bulk download flow (shared by the three extended search sources)
        ["bulk.items"] = "[grey]{0} canción(es) por buscar.[/]",
        ["bulk.presetPrompt"] = "Formato para toda la descarga masiva",
        ["bulk.whatTodo"] = "¿Qué hacemos con las fuentes de cada búsqueda?",
        ["bulk.noResults"] = "[yellow]Sin resultados para:[/] {0}",
        ["bulk.found"] = "[grey]{0} fuente(s) encontradas.[/]",
        ["bulk.folder"] = "[grey]Carpeta:[/] {0}",
        ["bulk.summary"] = "[yellow]Resumen:[/] {0} canción(es), {1} fuente(s) descargadas, {2} fallidas.",

        // Queue flow
        ["queue.title"] = "[yellow]Cola[/]",
        ["queue.optProcess"] = "Procesar pendientes",
        ["queue.optRetry"] = "Reintentar fallados",
        ["queue.optAdd"] = "Añadir URL",
        ["queue.optRemove"] = "Quitar ítem",
        ["queue.optClearDone"] = "Limpiar completados",
        ["queue.optClearAll"] = "Vaciar cola",
        ["queue.ruleTitle"] = "[yellow]Cola de descargas[/]",
        ["queue.empty"] = "[grey]La cola está vacía.[/]",
        ["queue.colState"] = "Estado",
        ["queue.colAttempts"] = "Intentos",
        ["queue.colError"] = "Error",
        ["queue.statePending"] = "[grey]Pendiente[/]",
        ["queue.stateDownloading"] = "[yellow]Descargando[/]",
        ["queue.stateDone"] = "[green]Completado[/]",
        ["queue.stateFailed"] = "[red]Fallado[/]",
        ["queue.noPending"] = "[grey]No hay ítems pendientes.[/]",
        ["queue.presetMissing"] = "El preset '{0}' ya no existe.",
        ["queue.exitCodeError"] = "yt-dlp salió con código {0}",
        ["queue.presetForAdded"] = "Preset para los ítems añadidos",
        ["queue.itemToRemove"] = "Ítem a quitar",

        // Info flow
        ["info.fetching"] = "Consultando info…",
        ["info.failed"] = "[red]No se pudo obtener info:[/] {0}",
        ["info.unexpected"] = "[red]Respuesta inesperada de yt-dlp:[/] {0}",
        ["info.playlist"] = "[bold cyan]Playlist[/] con [cyan]{0}[/] videos",
        ["info.noTitle"] = "(sin título)",
        ["info.colField"] = "Campo",
        ["info.colValue"] = "Valor",
        ["info.rowChannel"] = "Canal",
        ["info.rowDuration"] = "Duración",
        ["info.rowOrigin"] = "Origen",
        ["info.rowUrl"] = "URL",
        ["info.formatsTitle"] = "Formatos",
        ["info.colResolution"] = "Resolución",
        ["info.colSize"] = "Tamaño",

        // Settings flow
        ["settings.title"] = "[yellow]Configuración[/]",
        ["settings.optOutput"] = "Cambiar carpeta de destino",
        ["settings.optSearchResults"] = "Cambiar resultados de búsqueda",
        ["settings.optLanguage"] = "Cambiar idioma",
        ["settings.optYtDlpPath"] = "Cambiar ruta de yt-dlp",
        ["settings.optFfmpegPath"] = "Cambiar ruta de ffmpeg",
        ["settings.optViewPresets"] = "Ver presets",
        ["settings.optAddPreset"] = "Añadir preset",
        ["settings.optRemovePreset"] = "Eliminar preset",
        ["settings.optResetPresets"] = "Restaurar presets por defecto",
        ["settings.outputPrompt"] = "Carpeta de destino:",
        ["settings.searchResultsPrompt"] = "Resultados por búsqueda [grey](1-20)[/]:",
        ["settings.languagePrompt"] = "Idioma:",
        ["settings.ytDlpPathPrompt"] = "Ruta de yt-dlp.exe (vacío = auto):",
        ["settings.ffmpegPathPrompt"] = "Ruta de ffmpeg.exe (vacío = auto):",
        ["settings.resetConfirm"] = "¿Restaurar los presets por defecto? Se pierden los personalizados.",
        ["settings.presetsRestored"] = "[green]Presets restaurados.[/]",
        ["settings.rowOutput"] = "Carpeta de destino",
        ["settings.rowSearchResults"] = "Resultados por búsqueda",
        ["settings.rowLanguage"] = "Idioma",
        ["settings.rowPresets"] = "Presets",
        ["settings.defined"] = "{0} definidos",
        ["settings.auto"] = "(auto)",
        ["settings.unset"] = "(no definida)",

        // Update flow
        ["update.notAvailable"] = "[red]yt-dlp no está disponible, no se puede actualizar.[/]",
        ["update.running"] = "[grey]Ejecutando[/] yt-dlp -U [grey]en[/] {0} …",
        ["update.done"] = "[green]Actualización finalizada.[/]",
        ["update.failed"] = "[red]yt-dlp -U terminó con código {0}.[/]",

        // Open downloads folder
        ["folder.openFailed"] = "[red]No se pudo abrir la carpeta:[/] {0}",

        // Key navigation hints
        ["nav.hintSingle"] = "[grey](↑/↓ mover · → o enter elegir · esc o ← volver)[/]",
        ["nav.hintMulti"] = "[grey](↑/↓ mover · espacio marcar · a = alternar todo · enter confirmar · esc o ← cancelar)[/]",

        // First run
        ["firstrun.copyPrompt"] = "yt-dlp no está en [cyan]{0}[/]. ¿Copiarlo desde [cyan]{1}[/]?",
        ["firstrun.copied"] = "[green]Copiado a {0}.[/]",

        // Program
        ["program.error"] = "[red]Error:[/] {0}",
        ["program.ytDlpNotFound"] = "[red]yt-dlp.exe no se encontró. Revisa docs/setup-tools.md y vuelve a intentarlo.[/]",
    };

    private static readonly Dictionary<string, string> En = new()
    {
        // Menu
        ["menu.title"] = "[yellow]Main menu[/]",
        ["menu.search"] = "Search by name",
        ["menu.searchItunes"] = "Search from iTunes",
        ["menu.searchFiles"] = "Search from files",
        ["menu.searchText"] = "Search from text file",
        ["menu.download"] = "Download URL(s)",
        ["menu.queue"] = "Download queue",
        ["menu.info"] = "View URL info",
        ["menu.settings"] = "Settings",
        ["menu.openDownloads"] = "Open downloads folder",
        ["menu.update"] = "Update yt-dlp",
        ["menu.exit"] = "Exit",

        // Header
        ["header.notResponding"] = "(not responding)",
        ["header.notFound"] = "[grey]yt-dlp:[/] [red]not found[/]",
        ["header.ffmpegMissing"] = "[grey]ffmpeg:[/] [red]not found[/] [grey](needed for audio extraction and thumbnails)[/]",
        ["header.destination"] = "[grey]Destination:[/] {0}",
        ["header.config"] = "[grey]Config:  {0}[/]",

        // Actions (reused by several flows)
        ["action.downloadNow"] = "Download now",
        ["action.enqueue"] = "Send to queue",
        ["action.viewInfo"] = "View info",
        ["action.cancel"] = "Cancel",
        ["action.back"] = "Back",

        // Download flow
        ["download.presetPrompt"] = "Preset for this download",
        ["download.confirmInfo"] = "View info for each URL before continuing?",
        ["download.confirmContinue"] = "Continue with the download?",
        ["download.whatTodo"] = "What do we do with the URLs?",
        ["download.enqueued"] = "[green]{0} URL(s) added to the queue.[/]",
        ["download.ok"] = "[green]✔ Downloaded:[/] {0}",
        ["download.failed"] = "[red]✘ Failed (code {0}):[/] {1}",
        ["download.noDetails"] = "  [grey](yt-dlp reported no details; retry or check the URL)[/]",
        ["download.urlsHint"] = "[grey]Type or paste URLs, one per line. Leave an empty line to finish.[/]",
        ["download.urlPrompt"] = "URL [grey](empty to finish)[/]:",
        ["download.ffmpegMissing"] = "[red]This preset extracts audio and needs ffmpeg.exe, which was not found.[/]",
        ["download.ffmpegHint"] = "[grey]Put it in [cyan]{0}[/] or set its path in Settings. See docs/setup-tools.md.[/]",

        // Presets (shared with settings)
        ["presets.none"] = "[red]No presets defined. Create them in Settings.[/]",
        ["presets.nonePlain"] = "[grey]No presets defined.[/]",
        ["presets.namePrompt"] = "Preset name:",
        ["presets.duplicate"] = "[red]A preset with that name already exists.[/]",
        ["presets.descriptionPrompt"] = "Description [grey](optional)[/]:",
        ["presets.audioOnlyPrompt"] = "Is this an audio-only preset (needs ffmpeg)?",
        ["presets.argsPrompt"] = "yt-dlp arguments [grey](e.g. -f \"bv*+ba/b\")[/]:",
        ["presets.added"] = "[green]Preset added.[/]",
        ["presets.removePrompt"] = "Preset to remove",
        ["presets.removed"] = "[green]Preset removed.[/]",
        ["presets.colName"] = "Name",
        ["presets.colAudioOnly"] = "Audio only",
        ["presets.colArgs"] = "Args",
        ["presets.yes"] = "yes",
        ["presets.no"] = "no",

        // Search flow
        ["search.prompt"] = "What are you looking for? [grey](video or song name)[/]:",
        ["search.searching"] = "Searching…",
        ["search.failed"] = "[red]Search failed:[/] {0}",
        ["search.noResults"] = "[yellow]No results. Try different words.[/]",
        ["search.resultsTitle"] = "[yellow]{0} result(s)[/] — mark with [cyan]space[/], confirm with [cyan]enter[/]",
        ["search.instructions"] = "[grey](space = mark, enter = confirm, a = toggle all)[/]",
        ["search.selected"] = "[grey]{0} result(s) selected.[/]",
        ["search.whatTodo"] = "What do we do with the results?",
        ["search.presetForItems"] = "Preset for these items",
        ["search.enqueued"] = "[green]{0} item(s) added to the queue.[/]",
        ["search.unknownChannel"] = "(unknown channel)",

        // iTunes search flow
        ["itunes.hint"] = "[grey]Select one or more songs in iTunes before continuing.[/]",
        ["itunes.connecting"] = "Connecting to iTunes…",
        ["itunes.failed"] = "[red]Could not talk to iTunes. Make sure iTunes for Windows is installed and running.[/] [grey]({0})[/]",
        ["itunes.noSelection"] = "[yellow]No songs are selected in iTunes.[/]",
        ["itunes.selected"] = "[grey]{0} song(s) selected in iTunes:[/]",

        // Files search flow
        ["files.hint"] = "[grey]Paste your music file paths (dragging several files pastes them all quoted). Wildcards (*, ?) and folders are accepted. Leave an empty line to finish.[/]",
        ["files.prompt"] = "Path [grey](empty to finish)[/]:",
        ["files.noFiles"] = "[yellow]No music files were found in the given paths.[/]",
        ["files.read"] = "[grey]{0} file(s) read:[/]",
        ["files.readFailed"] = "[grey]{0} file(s) could not be read and were skipped.[/]",

        // Text file search flow
        ["text.prompt"] = "Text file [grey](.txt, one song per line)[/]:",
        ["text.readFailed"] = "[red]Could not read the file:[/] {0}",
        ["text.noLines"] = "[yellow]The file has no search lines.[/]",

        // Bulk download flow (shared by the three extended search sources)
        ["bulk.items"] = "[grey]{0} song(s) to search.[/]",
        ["bulk.presetPrompt"] = "Format for the whole bulk download",
        ["bulk.whatTodo"] = "What do we do with the sources of each search?",
        ["bulk.noResults"] = "[yellow]No results for:[/] {0}",
        ["bulk.found"] = "[grey]{0} source(s) found.[/]",
        ["bulk.folder"] = "[grey]Folder:[/] {0}",
        ["bulk.summary"] = "[yellow]Summary:[/] {0} song(s), {1} source(s) downloaded, {2} failed.",

        // Queue flow
        ["queue.title"] = "[yellow]Queue[/]",
        ["queue.optProcess"] = "Process pending",
        ["queue.optRetry"] = "Retry failed",
        ["queue.optAdd"] = "Add URL",
        ["queue.optRemove"] = "Remove item",
        ["queue.optClearDone"] = "Clear completed",
        ["queue.optClearAll"] = "Clear queue",
        ["queue.ruleTitle"] = "[yellow]Download queue[/]",
        ["queue.empty"] = "[grey]The queue is empty.[/]",
        ["queue.colState"] = "State",
        ["queue.colAttempts"] = "Attempts",
        ["queue.colError"] = "Error",
        ["queue.statePending"] = "[grey]Pending[/]",
        ["queue.stateDownloading"] = "[yellow]Downloading[/]",
        ["queue.stateDone"] = "[green]Done[/]",
        ["queue.stateFailed"] = "[red]Failed[/]",
        ["queue.noPending"] = "[grey]No pending items.[/]",
        ["queue.presetMissing"] = "Preset '{0}' no longer exists.",
        ["queue.exitCodeError"] = "yt-dlp exited with code {0}",
        ["queue.presetForAdded"] = "Preset for added items",
        ["queue.itemToRemove"] = "Item to remove",

        // Info flow
        ["info.fetching"] = "Fetching info…",
        ["info.failed"] = "[red]Could not get info:[/] {0}",
        ["info.unexpected"] = "[red]Unexpected yt-dlp response:[/] {0}",
        ["info.playlist"] = "[bold cyan]Playlist[/] with [cyan]{0}[/] videos",
        ["info.noTitle"] = "(no title)",
        ["info.colField"] = "Field",
        ["info.colValue"] = "Value",
        ["info.rowChannel"] = "Channel",
        ["info.rowDuration"] = "Duration",
        ["info.rowOrigin"] = "Source",
        ["info.rowUrl"] = "URL",
        ["info.formatsTitle"] = "Formats",
        ["info.colResolution"] = "Resolution",
        ["info.colSize"] = "Size",

        // Settings flow
        ["settings.title"] = "[yellow]Settings[/]",
        ["settings.optOutput"] = "Change destination folder",
        ["settings.optSearchResults"] = "Change search results count",
        ["settings.optLanguage"] = "Change language",
        ["settings.optYtDlpPath"] = "Change yt-dlp path",
        ["settings.optFfmpegPath"] = "Change ffmpeg path",
        ["settings.optViewPresets"] = "View presets",
        ["settings.optAddPreset"] = "Add preset",
        ["settings.optRemovePreset"] = "Remove preset",
        ["settings.optResetPresets"] = "Restore default presets",
        ["settings.outputPrompt"] = "Destination folder:",
        ["settings.searchResultsPrompt"] = "Results per search [grey](1-20)[/]:",
        ["settings.languagePrompt"] = "Language:",
        ["settings.ytDlpPathPrompt"] = "yt-dlp.exe path (empty = auto):",
        ["settings.ffmpegPathPrompt"] = "ffmpeg.exe path (empty = auto):",
        ["settings.resetConfirm"] = "Restore the default presets? Custom presets are lost.",
        ["settings.presetsRestored"] = "[green]Presets restored.[/]",
        ["settings.rowOutput"] = "Destination folder",
        ["settings.rowSearchResults"] = "Results per search",
        ["settings.rowLanguage"] = "Language",
        ["settings.rowPresets"] = "Presets",
        ["settings.defined"] = "{0} defined",
        ["settings.auto"] = "(auto)",
        ["settings.unset"] = "(not set)",

        // Update flow
        ["update.notAvailable"] = "[red]yt-dlp is not available, cannot update.[/]",
        ["update.running"] = "[grey]Running[/] yt-dlp -U [grey]on[/] {0} …",
        ["update.done"] = "[green]Update finished.[/]",
        ["update.failed"] = "[red]yt-dlp -U exited with code {0}.[/]",

        // Open downloads folder
        ["folder.openFailed"] = "[red]Could not open folder:[/] {0}",

        // Key navigation hints
        ["nav.hintSingle"] = "[grey](↑/↓ move · → or enter select · esc or ← back)[/]",
        ["nav.hintMulti"] = "[grey](↑/↓ move · space mark · a = toggle all · enter confirm · esc or ← cancel)[/]",

        // First run
        ["firstrun.copyPrompt"] = "yt-dlp is not in [cyan]{0}[/]. Copy it from [cyan]{1}[/]?",
        ["firstrun.copied"] = "[green]Copied to {0}.[/]",

        // Program
        ["program.error"] = "[red]Error:[/] {0}",
        ["program.ytDlpNotFound"] = "[red]yt-dlp.exe was not found. Check docs/setup-tools.md and try again.[/]",
    };
}
