using System.Text.Json;
using YtDlpWrapper.Models;

namespace YtDlpWrapper.Services;

public static class QueueStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string DefaultFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "YtDlpWrapper",
        "queue.json");

    public static DownloadQueue Load(string? path = null)
    {
        var filePath = path ?? DefaultFilePath;
        try
        {
            if (File.Exists(filePath))
            {
                var loaded = JsonSerializer.Deserialize<DownloadQueue>(File.ReadAllText(filePath), JsonOptions);
                if (loaded is not null)
                {
                    return loaded;
                }
            }
        }
        catch (JsonException)
        {
            // Corrupt queue falls back to empty and gets overwritten on the next save.
        }

        return new DownloadQueue();
    }

    public static void Save(DownloadQueue queue, string? path = null)
    {
        var filePath = path ?? DefaultFilePath;
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        File.WriteAllText(filePath, JsonSerializer.Serialize(queue, JsonOptions));
    }
}
