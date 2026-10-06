using YtDlpWrapper.Services;

namespace YtDlpWrapper.Tests;

public class YtDlpProgressParserTests
{
    [Theory]
    [InlineData("[download]  42.3% of 5.33MiB at 1.20MiB/s ETA 00:03", 42.3)]
    [InlineData("[download] 100% of 2.50MiB in 00:00:05 at 512.00KiB/s", 100.0)]
    [InlineData("[download]   0.0% of ~ 10.00MiB", 0.0)]
    public void Parses_percent_from_download_lines(string line, double expected)
    {
        Assert.Equal(expected, YtDlpProgressParser.TryParsePercent(line));
    }

    [Theory]
    [InlineData("[download] Destination: video.f137.mp4")]
    [InlineData("[info] abc123: Downloading webpage")]
    [InlineData("")]
    [InlineData("some random output")]
    public void Returns_null_for_non_progress_lines(string line)
    {
        Assert.Null(YtDlpProgressParser.TryParsePercent(line));
    }
}
