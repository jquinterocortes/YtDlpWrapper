using System.Text.Json;
using YtDlpWrapper.Models;

namespace YtDlpWrapper.Settings;

public static class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string SettingsDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "YtDlpWrapper");

    public static string DefaultFilePath => Path.Combine(SettingsDirectory, "settings.json");

    public static AppSettings Load(string? path = null)
    {
        var filePath = path ?? DefaultFilePath;
        try
        {
            if (File.Exists(filePath))
            {
                var loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(filePath), JsonOptions);
                if (loaded is not null)
                {
                    loaded.Presets ??= PresetDefaults.Create();
                    return loaded;
                }
            }
        }
        catch (JsonException)
        {
            // Corrupt settings fall back to defaults and get overwritten on the next save.
        }

        return new AppSettings();
    }

    public static void Save(AppSettings settings, string? path = null)
    {
        var filePath = path ?? DefaultFilePath;
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        File.WriteAllText(filePath, JsonSerializer.Serialize(settings, JsonOptions));
    }
}
