using YtDlpWrapper.Services;

namespace YtDlpWrapper.Tests;

public class MediaQueryFolderNameTests
{
    [Fact]
    public void ToFolderName_replaces_illegal_characters()
    {
        var name = MediaQuery.ToFolderName(@"Daft Punk: ""Get Lucky"" <Remix>");

        Assert.DoesNotContain(':', name);
        Assert.DoesNotContain('"', name);
        Assert.DoesNotContain('<', name);
        Assert.DoesNotContain('>', name);
        Assert.StartsWith("Daft Punk", name, StringComparison.Ordinal);
    }

    [Fact]
    public void ToFolderName_keeps_spaces_and_normalizes_whitespace()
    {
        Assert.Equal("Bohemian Rhapsody", MediaQuery.ToFolderName("  Bohemian\tRhapsody  "));
    }

    [Fact]
    public void ToFolderName_caps_the_length()
    {
        var longName = new string('a', 300);

        var name = MediaQuery.ToFolderName(longName);

        Assert.True(name.Length <= MediaQuery.MaxFolderNameLength);
        Assert.Equal(new string('a', MediaQuery.MaxFolderNameLength), name);
    }

    [Fact]
    public void ToFolderName_avoids_reserved_device_names()
    {
        var name = MediaQuery.ToFolderName("CON");

        Assert.Equal("_CON", name);
    }

    [Fact]
    public void ToFolderName_strips_trailing_dots_and_spaces()
    {
        Assert.Equal("song", MediaQuery.ToFolderName("song.. "));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(@"<>:""/\|?*")]
    public void ToFolderName_returns_empty_for_unusable_input(string? input)
    {
        Assert.Equal(string.Empty, MediaQuery.ToFolderName(input!));
    }
}
