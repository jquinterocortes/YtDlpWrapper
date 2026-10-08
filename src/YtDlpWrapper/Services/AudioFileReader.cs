using YtDlpWrapper.Models;

namespace YtDlpWrapper.Services;

/// <summary>Reads song name and artist from audio files via their metadata tags
/// (TagLib#, the same library iTunesMatchTagger uses), falling back to
/// "Artist - Title" filename parsing when the tags are empty.</summary>
public static class AudioFileReader
{
    /// <summary>Extensions accepted when expanding folders and wildcards.</summary>
    public static readonly string[] MusicExtensions =
    [
        ".mp3", ".m4a", ".m4b", ".mp4", ".aac", ".flac", ".wav", ".wma",
        ".ogg", ".oga", ".opus", ".aiff", ".aif", ".ape",
    ];

    /// <summary>Reads every file that can be parsed; unreadable files are skipped.</summary>
    public static IReadOnlyList<SongRequest> Read(IEnumerable<string> paths)
    {
        List<SongRequest> songs = [];
        foreach (var path in paths)
        {
            var song = Read(path);
            if (song is not null)
            {
                songs.Add(song);
            }
        }

        return songs;
    }

    /// <summary>Reads one audio file; returns null when the file cannot be read.</summary>
    public static SongRequest? Read(string path)
    {
        try
        {
            using var file = TagLib.File.Create(path);
            var tag = file.Tag;
            var title = tag.Title?.Trim();
            var artist = FirstNonEmpty(tag.FirstPerformer, tag.FirstAlbumArtist);
            if (string.IsNullOrEmpty(title) && artist.Length == 0)
            {
                return FromFileName(path);
            }

            return new SongRequest { Title = title ?? string.Empty, Artist = artist, Origin = path };
        }
        catch (Exception ex) when (ex is TagLib.CorruptFileException
                                      or TagLib.UnsupportedFormatException
                                      or IOException
                                      or UnauthorizedAccessException
                                      or NotSupportedException
                                      or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>Fallback for tagless files: "Artist - Title.mp3" splits into artist
    /// and title; a name without " - " becomes the title with no artist.</summary>
    public static SongRequest FromFileName(string path)
    {
        var name = Path.GetFileNameWithoutExtension(path).Trim();
        var dash = name.IndexOf(" - ", StringComparison.Ordinal);
        var (artist, title) = dash > 0
            ? (name[..dash].Trim(), name[(dash + 3)..].Trim())
            : (string.Empty, name);
        return new SongRequest { Title = title, Artist = artist, Origin = path };
    }

    private static string FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim() ?? string.Empty;
}
