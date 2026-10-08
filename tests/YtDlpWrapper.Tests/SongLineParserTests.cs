using YtDlpWrapper.Models;
using YtDlpWrapper.Services;

namespace YtDlpWrapper.Tests;

public class SongLineParserTests
{
    [Fact]
    public void Parse_skips_blank_lines_and_normalizes_whitespace()
    {
        var songs = SongLineParser.Parse(["  Alice  ", "", "   ", "Bohemian\tRhapsody  "]);

        Assert.Equal(2, songs.Count);
        Assert.Equal("Alice", songs[0].Title);
        Assert.Equal("Bohemian Rhapsody", songs[1].Title);
    }

    [Fact]
    public void Parse_deduplicates_case_insensitive()
    {
        var songs = SongLineParser.Parse(["Get Lucky", "  get lucky ", "Get Lucky"]);

        Assert.Single(songs);
    }

    [Fact]
    public void Parse_keeps_the_line_as_is_for_the_search()
    {
        var songs = SongLineParser.Parse(["Daft Punk - Get Lucky"]);

        var song = Assert.Single(songs);
        Assert.Equal("Daft Punk - Get Lucky", song.ToSearchText());
    }

    [Fact]
    public void SongRequest_builds_search_text_with_artist()
    {
        var song = new SongRequest { Title = "Get Lucky", Artist = "Daft Punk" };

        Assert.Equal("Daft Punk Get Lucky", song.ToSearchText());
        Assert.Equal("Daft Punk - Get Lucky", song.DisplayLabel);
    }

    [Fact]
    public void SongRequest_without_artist_falls_back_to_title_only()
    {
        var song = new SongRequest { Title = "Get Lucky" };

        Assert.Equal("Get Lucky", song.ToSearchText());
        Assert.Equal("Get Lucky", song.DisplayLabel);
    }
}
