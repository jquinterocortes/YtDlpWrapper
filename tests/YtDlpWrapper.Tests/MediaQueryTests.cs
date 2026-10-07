using YtDlpWrapper.Services;

namespace YtDlpWrapper.Tests;

public class MediaQueryTests
{
    [Theory]
    [InlineData("https://example.com/watch?v=1", true)]
    [InlineData("http://example.com/v", true)]
    [InlineData("ytsearch10:bad bunny", true)]
    [InlineData("Bad Bunny - Tití Me Preguntó", false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    public void IsUrl_detects_schemes(string text, bool expected)
    {
        Assert.Equal(expected, MediaQuery.IsUrl(text));
    }

    [Theory]
    [InlineData("ytsearch1:queen", true)]
    [InlineData("ytsearchall:queen", true)]
    [InlineData("https://example.com", false)]
    [InlineData("queen", false)]
    public void IsSearchTerm_detects_ytsearch_prefix(string text, bool expected)
    {
        Assert.Equal(expected, MediaQuery.IsSearchTerm(text));
    }

    [Fact]
    public void ToYtSearchTerm_wraps_plain_text()
    {
        var term = MediaQuery.ToYtSearchTerm("Hans Zimmer   -  Time", 5);

        Assert.Equal("ytsearch5:Hans Zimmer - Time", term);
    }

    [Fact]
    public void ToYtSearchTerm_keeps_urls_untouched()
    {
        const string url = "https://www.youtube.com/watch?v=dQw4w9WgXcQ";

        Assert.Equal(url, MediaQuery.ToYtSearchTerm(url, 5));
    }

    [Fact]
    public void ToYtSearchTerm_keeps_existing_search_terms_untouched()
    {
        const string term = "ytsearch3:lofi hip hop";

        Assert.Equal(term, MediaQuery.ToYtSearchTerm(term, 5));
    }

    [Theory]
    [InlineData("  \"quoted name\"  ", "quoted name")]
    [InlineData("a\t b", "a b")]
    public void Normalize_trims_quotes_and_whitespace(string input, string expected)
    {
        Assert.Equal(expected, MediaQuery.Normalize(input));
    }
}
