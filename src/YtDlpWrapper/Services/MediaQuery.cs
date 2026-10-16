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

    /// <summary>Turns a download URL into a safe folder name so every direct download
    /// lands in its own folder: the video id for the known YouTube shapes
    /// (<c>watch?v=</c>, <c>youtu.be/&lt;id&gt;</c>, <c>/shorts/</c>, <c>/embed/</c>,
    /// <c>/live/</c>), the playlist id when the link only points at a playlist, and
    /// host + path for any other http(s) URL. Text that is not an http(s) URL is
    /// sanitized as plain text. Returns empty only for null/whitespace input.</summary>
    public static string ToUrlFolderName(string? url)
    {
        var text = (url ?? string.Empty).Trim();
        if (text.Length == 0)
        {
            return string.Empty;
        }

        // Only http(s) URLs get the structured treatment: other schemes ("ytsearch1:…"
        // or a bare id typed in the URL prompt) are sanitized as plain text.
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return ToFolderName(text);
        }

        var videoId = TryGetVideoId(uri);
        if (videoId.Length > 0)
        {
            return ToFolderName(videoId);
        }

        var playlistId = GetQueryValue(uri, "list");
        if (playlistId.Length > 0)
        {
            return ToFolderName(playlistId);
        }

        // Any other site: host + path (no scheme, query or fragment); '/' folds to a space.
        var host = uri.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? uri.Host[4..] : uri.Host;
        var path = uri.AbsolutePath.Trim('/');
        var folder = ToFolderName(path.Length > 0 ? host + " " + path : host);
        return folder.Length > 0 ? folder : ToFolderName(text);
    }

    /// <summary>Video id for the YouTube URL shapes yt-dlp accepts, empty for
    /// any other host.</summary>
    private static string TryGetVideoId(Uri uri)
    {
        var host = uri.Host;
        if (host.Equals("youtu.be", StringComparison.OrdinalIgnoreCase)
            || host.EndsWith(".youtu.be", StringComparison.OrdinalIgnoreCase))
        {
            return FirstPathSegment(uri);
        }

        var isYouTube = host.Equals("youtube.com", StringComparison.OrdinalIgnoreCase)
                        || host.EndsWith(".youtube.com", StringComparison.OrdinalIgnoreCase)
                        || host.Equals("youtube-nocookie.com", StringComparison.OrdinalIgnoreCase)
                        || host.EndsWith(".youtube-nocookie.com", StringComparison.OrdinalIgnoreCase);
        if (!isYouTube)
        {
            return string.Empty;
        }

        // /watch?v=<id> wins over any playlist parameter in the same link.
        var watchId = GetQueryValue(uri, "v");
        if (watchId.Length > 0)
        {
            return watchId;
        }

        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segments.Length >= 2 && IdPathSegments.Contains(segments[0], StringComparer.OrdinalIgnoreCase)
            ? segments[1]
            : string.Empty;
    }

    private static readonly string[] IdPathSegments = ["shorts", "embed", "live", "v"];

    private static string FirstPathSegment(Uri uri)
    {
        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segments.Length > 0 ? segments[0] : string.Empty;
    }

    /// <summary>Value of one query-string key, case-insensitive, unescaped; empty when absent.</summary>
    private static string GetQueryValue(Uri uri, string key)
    {
        foreach (var pair in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = pair.IndexOf('=');
            var name = separator >= 0 ? pair[..separator] : pair;
            if (name.Equals(key, StringComparison.OrdinalIgnoreCase))
            {
                return separator >= 0 ? Uri.UnescapeDataString(pair[(separator + 1)..]) : string.Empty;
            }
        }

        return string.Empty;
    }

    private static readonly HashSet<string> ReservedNames = new(StringComparer.Ordinal)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };
}
