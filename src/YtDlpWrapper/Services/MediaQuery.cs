namespace YtDlpWrapper.Services;

/// <summary>Classifies user input as a URL or a free-text search, and
/// converts free text into yt-dlp's <c>ytsearchN:</c> syntax so downloads
/// can start from a song/video name instead of a URL.</summary>
public static class MediaQuery
{
    /// <summary>True when the line already is a URL (scheme://…).</summary>
    public static bool IsUrl(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var colon = text.IndexOf(':');
        return colon > 0
            && Uri.CheckSchemeName(text[..colon]);
    }

    /// <summary>True when the line is already an yt-dlp search term ("ytsearch10:…").</summary>
    public static bool IsSearchTerm(string text) =>
        text.StartsWith("ytsearch", StringComparison.OrdinalIgnoreCase)
        && text.AsSpan(8).Contains(':');

    /// <summary>Wraps free text as a YouTube search term returning <paramref name="count"/>
    /// results. Text that is already a URL or a search term is returned unchanged.</summary>
    public static string ToYtSearchTerm(string text, int count = 1)
    {
        var query = Normalize(text);
        if (IsUrl(query) || IsSearchTerm(query))
        {
            return query;
        }

        return $"ytsearch{count}:{query}";
    }

    /// <summary>Folds internal whitespace so the query survives the command line cleanly,
    /// trims, strips accidental quotes, and drops surrounding order tokens.</summary>
    public static string Normalize(string text)
    {
        var query = text.Trim().Trim('"');
        var parts = query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', parts);
    }

    /// <summary>Max length for a bulk-run folder name; it also leaves room for any
    /// " (2)" Windows dedup suffix inside a 255-char path segment budget.</summary>
    public const int MaxFolderNameLength = 100;

    /// <summary>Turns a search text into a safe Windows folder name: replaces
    /// illegal characters (<>:"/\\|?*) and other control chars with spaces,
    /// folds whitespace, caps the length, and avoids reserved device names
    /// (CON, PRN, NUL...) and names that would end in a dot. Returns a non-empty
    /// name for any input it can salvage, empty only for null/whitespace input.</summary>
    public static string ToFolderName(string? text)
    {
        var query = Normalize(text ?? string.Empty);
        if (query.Length == 0)
        {
            return string.Empty;
        }

        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(query.Select(ch => invalid.Contains(ch) || char.IsControl(ch) ? ' ' : ch).ToArray());
        var parts = cleaned.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var name = string.Join(' ', parts);

        if (name.Length > MaxFolderNameLength)
        {
            name = name[..MaxFolderNameLength].TrimEnd();
        }

        // Windows strips trailing dots/spaces from directory names, which could
        // mangle the intended name; also refuse reserved device names.
        name = name.TrimEnd('.', ' ');
        var stem = name.Contains('.') ? name[..name.IndexOf('.')] : name;
        if (ReservedNames.Contains(stem.ToUpperInvariant()))
        {
            name = "_" + name;
        }

        return name;
    }

    private static readonly HashSet<string> ReservedNames = new(StringComparer.Ordinal)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };
}
