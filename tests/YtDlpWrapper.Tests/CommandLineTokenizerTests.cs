using YtDlpWrapper.Services;

namespace YtDlpWrapper.Tests;

public class CommandLineTokenizerTests
{
    [Fact]
    public void Splits_quoted_and_unquoted_tokens()
    {
        var tokens = CommandLineTokenizer.Split("""-f "bv*+ba/b" -x --audio-format "mp3" --audio-quality 320K""");

        Assert.Equal(new[] { "-f", "bv*+ba/b", "-x", "--audio-format", "mp3", "--audio-quality", "320K" }, tokens);
    }

    [Fact]
    public void Empty_input_returns_no_tokens()
    {
        Assert.Empty(CommandLineTokenizer.Split("   "));
    }
}
