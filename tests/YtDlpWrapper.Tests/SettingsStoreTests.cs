using YtDlpWrapper.Models;
using YtDlpWrapper.Settings;

namespace YtDlpWrapper.Tests;

public class SettingsStoreTests : IDisposable
{
    private readonly string _path = Path.Combine(
        Path.GetTempPath(),
        $"ytdlpwrapper-tests-{Guid.NewGuid():N}",
        "settings.json");

    [Fact]
    public void Missing_file_returns_defaults_with_default_presets()
    {
        var settings = SettingsStore.Load(_path);

        Assert.Null(settings.OutputDirectory);
        Assert.Equal(PresetDefaults.Create().Count, settings.Presets.Count);
    }

    [Fact]
    public void Save_then_load_roundtrips()
    {
        var settings = new AppSettings
        {
            YtDlpPath = @"D:\tools\yt-dlp.exe",
            FfmpegPath = @"D:\tools\ffmpeg.exe",
            OutputDirectory = @"D:\descargas",
            Presets = [new Preset { Name = "Custom", AudioOnly = true, Args = ["-x", "--audio-format", "mp3"] }],
        };

        SettingsStore.Save(settings, _path);
        var loaded = SettingsStore.Load(_path);

        Assert.Equal(settings.YtDlpPath, loaded.YtDlpPath);
        Assert.Equal(settings.FfmpegPath, loaded.FfmpegPath);
        Assert.Equal(settings.OutputDirectory, loaded.OutputDirectory);
        var preset = Assert.Single(loaded.Presets);
        Assert.Equal("Custom", preset.Name);
        Assert.True(preset.AudioOnly);
    }

    [Fact]
    public void Corrupt_json_returns_defaults()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, "{ not json");

        var settings = SettingsStore.Load(_path);

        Assert.NotNull(settings);
    }

    public void Dispose()
    {
        var directory = Path.GetDirectoryName(_path)!;
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
