using YtDlpWrapper.Services;

namespace YtDlpWrapper.Tests;

public class FilePathsParserTests
{
    [Fact]
    public void SplitPaths_reads_drag_and_drop_quoted_paths()
    {
        var tokens = FilePathsParser.SplitPaths(@"""C:\Musica\a.mp3"" ""C:\Musica\b c.mp3""");

        Assert.Equal(2, tokens.Count);
        Assert.Equal(@"C:\Musica\a.mp3", tokens[0]);
        Assert.Equal(@"C:\Musica\b c.mp3", tokens[1]);
    }

    [Fact]
    public void SplitPaths_splits_unquoted_paths_on_whitespace()
    {
        var tokens = FilePathsParser.SplitPaths(@"C:\a.mp3  C:\b.flac");

        Assert.Equal([@"C:\a.mp3", @"C:\b.flac"], tokens);
    }

    [Fact]
    public void SplitPaths_handles_empty_and_null_lines()
    {
        Assert.Empty(FilePathsParser.SplitPaths(string.Empty));
        Assert.Empty(FilePathsParser.SplitPaths("   "));
    }

    [Fact]
    public void IsMusicFile_ignores_unknown_extensions()
    {
        Assert.True(FilePathsParser.IsMusicFile(@"C:\song.MP3"));
        Assert.True(FilePathsParser.IsMusicFile(@"C:\song.flac"));
        Assert.False(FilePathsParser.IsMusicFile(@"C:\picture.jpg"));
    }

    [Fact]
    public void Expand_expands_a_folder_and_deduplicates()
    {
        var folder = Directory.CreateTempSubdirectory("ytdlwp-files");
        try
        {
            var a = Path.Combine(folder.FullName, "a.mp3");
            var b = Path.Combine(folder.FullName, "b.mp3");
            File.WriteAllText(a, "x");
            File.WriteAllText(b, "y");
            File.WriteAllText(Path.Combine(folder.FullName, "cover.jpg"), "x");

            var files = FilePathsParser.Expand([folder.FullName, a]);

            Assert.Equal(2, files.Count);
            Assert.Contains(a, files);
            Assert.Contains(b, files);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public void Expand_expands_wildcards_and_drops_missing_tokens()
    {
        var folder = Directory.CreateTempSubdirectory("ytdlwp-wild");
        try
        {
            var a = Path.Combine(folder.FullName, "a.m4a");
            var b = Path.Combine(folder.FullName, "b.m4a");
            File.WriteAllText(a, "x");
            File.WriteAllText(b, "y");

            var files = FilePathsParser.Expand([
                Path.Combine(folder.FullName, "*.m4a"),
                Path.Combine(folder.FullName, "missing.mp3"),
            ]);

            Assert.Equal(2, files.Count);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
