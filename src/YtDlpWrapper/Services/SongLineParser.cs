using YtDlpWrapper.Models;

namespace YtDlpWrapper.Services;

/// <summary>Turns the lines of a text file into search requests: one non-empty
/// line per song, normalized and deduplicated. The line is used as-is for the
/// search so both "Title Artist" and "Artist - Title" orders keep working.</summary>
public static class SongLineParser
{
    public static IReadOnlyList<SongRequest> Parse(IEnumerable<string> lines)
    {
        List<SongRequest> songs = [];
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in lines)
        {
            var line = MediaQuery.Normalize(raw);
            if (line.Length == 0 || !seen.Add(line))
            {
                continue;
            }

            songs.Add(new SongRequest { Title = line, Origin = line });
        }

        return songs;
    }
}
