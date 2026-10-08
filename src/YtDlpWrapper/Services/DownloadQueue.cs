using YtDlpWrapper.Models;

namespace YtDlpWrapper.Services;

/// <summary>In-memory download queue with JSON persistence.</summary>
public sealed class DownloadQueue
{
    public List<QueueItem> Items { get; set; } = [];

    public IReadOnlyList<QueueItem> Pending => Items.Where(i => i.State == QueueState.Pending).ToList();

    public IReadOnlyList<QueueItem> Failed => Items.Where(i => i.State == QueueState.Failed).ToList();

    public QueueItem Add(string url, string presetName, string? outputSubDir = null)
    {
        var item = new QueueItem { Url = url, PresetName = presetName, OutputSubDir = outputSubDir };
        Items.Add(item);
        return item;
    }

    public void Remove(QueueItem item) => Items.Remove(item);

    public void ClearFinished() => Items.RemoveAll(i => i.State == QueueState.Done);

    public void Clear() => Items.Clear();

    /// <summary>Puts every failed item back into the pending state.</summary>
    public void RetryFailed()
    {
        foreach (var item in Failed)
        {
            item.State = QueueState.Pending;
            item.Error = null;
        }
    }
}
