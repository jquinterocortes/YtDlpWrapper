using YtDlpWrapper.Localization;

namespace YtDlpWrapper.Tests;

public class StringsTests
{
    [Fact]
    public void English_has_all_the_spanish_keys()
    {
        Assert.Empty(S.MissingKeys("en"));
    }

    [Fact]
    public void Spanish_has_all_the_english_keys()
    {
        Assert.Empty(S.MissingKeys("es"));
    }

    [Fact]
    public void T_resolves_spanish_by_default()
    {
        Assert.Equal("Salir", S.T("menu.exit"));
    }

    [Fact]
    public void T_switches_to_english_and_back()
    {
        try
        {
            S.Current = "en";
            Assert.Equal("Exit", S.T("menu.exit"));
        }
        finally
        {
            S.Current = "es";
        }
    }

    [Fact]
    public void T_falls_back_to_the_key_for_unknown_entries()
    {
        Assert.Equal("no.such.key", S.T("no.such.key"));
    }
}
