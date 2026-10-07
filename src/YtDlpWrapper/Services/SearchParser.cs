using System.Text.Json;

namespace YtDlpWrapper.Services;

/// <summary>Parses the JSON of a flat yt-dlp search (--flat-playlist + --dump-single-json
/// over a ytsearch term) into <see cref="SearchResult"/> rows. Extracted from
/// YtDlpClient so it can be unit-tested without spawning yt-dlp.</summary>
public static class SearchParser
{
    public static IReadOnlyList<SearchResult> Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (!root.TryGetProperty("entries", out var entries) || entries.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        List<SearchResult> results = [];
        foreach (var entry in entries.EnumerateArray())
        {
            var url = GetString(entry, "url");
            if (url.Length == 0)
            {
                // Flat entries without a resolved url cannot be downloaded later.
                continue;
            }

            results.Add(new SearchResult
            {
                Title = GetString(entry, "title"),
                Channel = GetString(entry, "uploader"),
                Duration = ParseDuration(entry),
                Url = url,
            });
        }

        return results;
    }

    private static string GetString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? string.Empty
            : string.Empty;

    private static TimeSpan? ParseDuration(JsonElement element) =>
        element.TryGetProperty("duration", out var duration) && duration.ValueKind == JsonValueKind.Number
            ? TimeSpan.FromSeconds(duration.GetDouble())
            : null;
}
