using YtDlpWrapper.Services;

namespace YtDlpWrapper.Tests;

public class SearchParserTests
{
    private const string FlatSearchJson = """
        {
            "id": "ytsearch10:test",
            "title": "ytsearch10:test",
            "_type": "playlist",
            "entries": [
                {
                    "_type": "url",
                    "title": "Daft Punk - Get Lucky",
                    "uploader": "Daft Punk",
                    "duration": 369.0,
                    "url": "https://www.youtube.com/watch?v=5NV6Rdv1a3I"
                },
                {
                    "_type": "url",
                    "title": "Daft Punk - Instant Crush",
                    "uploader": null,
                    "duration": null,
                    "url": "https://www.youtube.com/watch?v=a5uQMwRMHcs"
                },
                {
                    "_type": "url",
                    "title": "(sin url resuelta)",
                    "uploader": "x",
                    "duration": 10.0,
                    "url": null
                }
            ]
        }
        """;

    [Fact]
    public void Parse_reads_entries_from_flat_playlist_json()
    {
        var results = SearchParser.Parse(FlatSearchJson);

        Assert.Equal(2, results.Count);
    }

    [Fact]
    public void Parse_maps_title_channel_duration_url()
    {
        var first = SearchParser.Parse(FlatSearchJson)[0];

        Assert.Equal("Daft Punk - Get Lucky", first.Title);
        Assert.Equal("Daft Punk", first.Channel);
        Assert.Equal(TimeSpan.FromMinutes(6.15), first.Duration);
        Assert.Equal("https://www.youtube.com/watch?v=5NV6Rdv1a3I", first.Url);
    }

    [Fact]
    public void Parse_allows_null_channel_and_duration()
    {
        var second = SearchParser.Parse(FlatSearchJson)[1];

        Assert.Equal(string.Empty, second.Channel);
        Assert.Null(second.Duration);
    }

    [Fact]
    public void Parse_returns_empty_for_non_playlist_json()
    {
        Assert.Empty(SearchParser.Parse("""{"title": "not a playlist"}"""));
    }
}
