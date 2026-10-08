namespace YtDlpWrapper.Services;

/// <summary>Pure helpers to turn console input into a list of file paths: drag &amp;
/// drop pastes all paths quoted, wildcards expand with Directory.GetFiles, and a
/// folder expands to its audio files. Extracted so it can be unit-tested.</summary>
public static class FilePathsParser
{
    /// <summary>Splits a pasted line into path tokens: double-quoted segments keep
    /// their spaces, the rest splits on whitespace — exactly what Windows Explorer
    /// pastes when several files are dragged onto a console window.</summary>
    public static IReadOnlyList<string> SplitPaths(string line)
    {
        List<string> tokens = [];
        var current = new System.Text.StringBuilder();
        var inQuotes = false;
        foreach (var ch in line)
        {
            if (ch == '"')
            {
                inQuotes = !inQuotes;
                continue;
            }

            if (!inQuotes && char.IsWhiteSpace(ch))
            {
                Flush(current, tokens);
                continue;
            }

            _ = current.Append(ch);
        }

        Flush(current, tokens);
        return tokens;
    }

    /// <summary>Expands tokens that exist as files, folders, or wildcard patterns
    /// into existing audio file paths (deduplicated, missing tokens dropped).</summary>
    public static IReadOnlyList<string> Expand(IEnumerable<string> tokens)
    {
        List<string> files = [];
        foreach (var token in tokens)
        {
            var full = Path.GetFullPath(token);
            if (Directory.Exists(full))
            {
                files.AddRange(Directory.GetFiles(full).Where(IsMusicFile));
                continue;
            }

            if (File.Exists(full))
            {
                files.Add(full);
                continue;
            }

            var dir = Path.GetDirectoryName(full);
            var pattern = Path.GetFileName(full);
            if (dir is not null
                && pattern.IndexOfAny(['*', '?']) >= 0
                && Directory.Exists(dir))
            {
                files.AddRange(Directory.GetFiles(dir, pattern).Where(IsMusicFile));
            }
        }

        return files
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static bool IsMusicFile(string path) =>
        AudioFileReader.MusicExtensions.Contains(Path.GetExtension(path).ToLowerInvariant());

    private static void Flush(System.Text.StringBuilder current, List<string> tokens)
    {
        if (current.Length > 0)
        {
            tokens.Add(current.ToString());
            current.Clear();
        }
    }
}
