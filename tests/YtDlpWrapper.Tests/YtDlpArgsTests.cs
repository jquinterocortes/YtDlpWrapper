using YtDlpWrapper.Models;
using YtDlpWrapper.Services;

namespace YtDlpWrapper.Tests;

public class YtDlpArgsTests
{
    private static readonly Preset VideoPreset = new()
    {
        Name = "test",
        Args = ["-f", "bv*+ba/b", "--merge-output-format", "mp4"],
    };

    [Fact]
    public void Download_args_end_with_separator_and_url()
    {
        var args = YtDlpArgs.BuildDownloadArgs(VideoPreset, "https://example.com/watch?v=1", @"C:\Salida");

        Assert.Equal("--", args[^2]);
        Assert.Equal("https://example.com/watch?v=1", args[^1]);
    }

    [Fact]
    public void Download_args_include_progress_flags_output_dir_and_preset_args()
    {
        var args = YtDlpArgs.BuildDownloadArgs(VideoPreset, "https://example.com/v", @"C:\Mi Carpeta");

        Assert.Contains("--color", args);
        Assert.Contains("never", args);
        Assert.Contains("--newline", args);
        Assert.Contains("-P", args);
        Assert.Contains(@"C:\Mi Carpeta", args);
        Assert.Contains("bv*+ba/b", args);
    }

    [Fact]
    public void Version_and_update_args_are_simple()
    {
        Assert.Equal(new[] { "--version" }, YtDlpArgs.BuildVersionArgs());
        Assert.Equal(new[] { "-U" }, YtDlpArgs.BuildUpdateArgs());
    }

    [Fact]
    public void Json_args_dump_single_json_with_url_last()
    {
        var args = YtDlpArgs.BuildJsonArgs("https://example.com/v");

        Assert.Contains("--dump-single-json", args);
        Assert.Equal("https://example.com/v", args[^1]);
    }

    [Fact]
    public void Flat_search_args_dump_playlist_json_with_search_term_last()
    {
        var args = YtDlpArgs.BuildFlatSearchArgs("ytsearch10:queen bohemian");

        Assert.Contains("--flat-playlist", args);
        Assert.Contains("--dump-single-json", args);
        Assert.Equal("--", args[^2]);
        Assert.Equal("ytsearch10:queen bohemian", args[^1]);
    }

    [Fact]
    public void Download_args_with_subfolder_use_it_as_final_destination()
    {
        var args = YtDlpArgs.BuildDownloadArgs(VideoPreset, "https://example.com/v", @"C:\Salida", "Get Lucky");

        // Home path (final destination) must be the subfolder...
        var homeIdx = args.ToList().IndexOf("-P");
        Assert.Equal(@"C:\Salida\Get Lucky", args[homeIdx + 1]);

        // ...and the temp path (where partials land before the move) too.
        var tempPath = "temp:" + Path.Combine(@"C:\Salida", "Get Lucky");
        var tempIdx = args.ToList().IndexOf(tempPath);
        Assert.True(tempIdx >= 0);
        Assert.Equal("-P", args[tempIdx - 1]);

        Assert.Equal("https://example.com/v", args[^1]);
    }

    [Fact]
    public void Download_args_without_subfolder_have_no_temp_path()
    {
        var args = YtDlpArgs.BuildDownloadArgs(VideoPreset, "https://example.com/v", @"C:\Salida");

        Assert.Equal(1, args.Count(a => a == "-P"));
        Assert.Equal(0, args.Count(a => a.StartsWith("temp:", StringComparison.Ordinal)));
        Assert.Equal(@"C:\Salida", args[^3]);
        Assert.Equal("--", args[^2]);
        Assert.Equal("https://example.com/v", args[^1]);
    }
}
