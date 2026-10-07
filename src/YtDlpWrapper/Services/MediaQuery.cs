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
}
