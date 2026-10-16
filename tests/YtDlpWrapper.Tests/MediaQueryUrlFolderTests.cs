using YtDlpWrapper.Services;

namespace YtDlpWrapper.Tests;

public class MediaQueryUrlFolderTests
{
    [Theory]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ&list=PLabc&index=3")]
    [InlineData("https://m.youtube.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("https://music.youtube.com/watch?v=dQw4w9WgXcQ&si=xyz")]
    [InlineData("https://www.youtube.com/watch?app=desktop&v=dQw4w9WgXcQ")]
    public void YouTube_watch_urls_use_the_video_id(string url)
    {
        Assert.Equal("dQw4w9WgXcQ", MediaQuery.ToUrlFolderName(url));
    }

    [Fact]
    public void Playlist_only_urls_use_the_playlist_id()
    {
        Assert.Equal("PLabc123DEF45", MediaQuery.ToUrlFolderName("https://www.youtube.com/playlist?list=PLabc123DEF45"));
    }

    [Theory]
    [InlineData("https://youtu.be/dQw4w9WgXcQ")]
    [InlineData("https://www.youtu.be/dQw4w9WgXcQ?si=AbCdEf123")]
    [InlineData("https://www.youtube.com/shorts/dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/embed/dQw4w9WgXcQ")]
    [InlineData("https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/live/dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/v/dQw4w9WgXcQ")]
    public void Other_youtube_shapes_use_the_video_id(string url)
    {
        Assert.Equal("dQw4w9WgXcQ", MediaQuery.ToUrlFolderName(url));
    }

    [Fact]
    public void Other_sites_use_host_and_path_without_scheme_or_query()
    {
        var name = MediaQuery.ToUrlFolderName("https://soundcloud.com/artist/track-name?in=user/sets/x");

        Assert.StartsWith("soundcloud.com", name, StringComparison.Ordinal);
        Assert.DoesNotContain("://", name, StringComparison.Ordinal);
        Assert.DoesNotContain('?', name);
        Assert.DoesNotContain('/', name);
        Assert.DoesNotContain('=', name);
    }

    [Fact]
    public void Bare_site_urls_use_the_host()
    {
        Assert.Equal("vimeo.com", MediaQuery.ToUrlFolderName("https://vimeo.com/"));
    }

    [Fact]
    public void Non_url_text_is_sanitized_as_plain_text()
    {
        // Typed straight into the URL prompt (not an http URL) — still a usable folder.
        Assert.Equal("ytsearch1 my song", MediaQuery.ToUrlFolderName("ytsearch1:my song"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Returns_empty_only_for_unusable_input(string? url)
    {
        Assert.Equal(string.Empty, MediaQuery.ToUrlFolderName(url!));
    }

    [Fact]
    public void Names_are_capped_and_free_of_illegal_characters()
    {
        var name = MediaQuery.ToUrlFolderName("https://example.com/" + new string('a', 300) + "/<x>?q=1");

        Assert.True(name.Length <= MediaQuery.MaxFolderNameLength);
        Assert.DoesNotContain('<', name);
        Assert.DoesNotContain('>', name);
        Assert.DoesNotContain('?', name);
    }

    [Fact]
    public void A_url_resolving_to_an_empty_name_falls_back_to_the_text()
    {
        // A host-less http URL cannot produce a host+path folder, so the raw text is used.
        var name = MediaQuery.ToUrlFolderName("http:/");

        Assert.NotEqual(string.Empty, name);
    }
}
