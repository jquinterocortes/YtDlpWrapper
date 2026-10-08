namespace YtDlpWrapper.Models;

/// <summary>One pending name-based search, gathered from any source: a typed
/// query, the iTunes selection, an audio file's tags, or a text file line.</summary>
public sealed record SongRequest
{
    public string Title { get; init; } = string.Empty;

    public string Artist { get; init; } = string.Empty;

    /// <summary>Where this request came from (file path, iTunes, text line) so the
    /// UI can show it while the search runs.</summary>
    public string Origin { get; init; } = string.Empty;

    /// <summary>"Artist Title" — the text fed to yt-dlp's ytsearchN:; the title
    /// alone when there is no artist.</summary>
    public string ToSearchText() =>
        Artist.Length > 0 ? $"{Artist} {Title}" : Title;

    public string DisplayLabel =>
        Artist.Length > 0 ? $"{Artist} - {Title}" : Title;
}
