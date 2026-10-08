using YtDlpWrapper.Services;

namespace YtDlpWrapper.Tests;

public class AudioFileReaderTests
{
    [Fact]
    public void FromFileName_splits_artist_and_title()
    {
        var song = AudioFileReader.FromFileName(@"C:\Music\Daft Punk - Get Lucky.mp3");

        Assert.Equal("Daft Punk", song.Artist);
        Assert.Equal("Get Lucky", song.Title);
    }

    [Fact]
    public void FromFileName_uses_the_whole_name_when_there_is_no_separator()
    {
        var song = AudioFileReader.FromFileName(@"C:\Music\Bohemian Rhapsody.flac");

        Assert.Equal(string.Empty, song.Artist);
        Assert.Equal("Bohemian Rhapsody", song.Title);
    }

    [Fact]
    public void Read_returns_null_for_missing_or_unreadable_files()
    {
        Assert.Null(AudioFileReader.Read(@"C:\definitely\missing\song.mp3"));
        Assert.Null(AudioFileReader.Read(string.Empty));
    }
}
