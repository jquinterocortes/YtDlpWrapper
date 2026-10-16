using YtDlpWrapper.Models;
using YtDlpWrapper.Services;

namespace YtDlpWrapper.Tests;

public class DownloadQueueTests : IDisposable
{
    private readonly string _path = Path.Combine(
        Path.GetTempPath(),
        $"ytdlpwrapper-tests-{Guid.NewGuid():N}",
        "queue.json");

    [Fact]
    public void Add_and_pending_work()
    {
        var queue = new DownloadQueue();
        queue.Add("https://example.com/a", "Video");
        queue.Add("https://example.com/b", "Video");

        Assert.Equal(2, queue.Pending.Count);
    }

    [Fact]
    public void Add_with_subfolder_stores_it_on_the_item()
    {
        var queue = new DownloadQueue();

        var item = queue.Add("https://example.com/a", "Video", "Get Lucky");

        Assert.Equal("Get Lucky", item.OutputSubDir);
    }

    [Fact]
    public void Add_without_subfolder_leaves_it_null()
    {
        var queue = new DownloadQueue();

        var item = queue.Add("https://example.com/a", "Video");

        Assert.Null(item.OutputSubDir);
    }

    [Fact]
    public void Retry_failed_resets_state()
    {
        var queue = new DownloadQueue();
        var item = queue.Add("https://example.com/a", "Video");
        item.State = QueueState.Failed;
        item.Error = "boom";

        queue.RetryFailed();

        var pending = Assert.Single(queue.Pending);
        Assert.Null(pending.Error);
    }

    [Fact]
    public void Clear_finished_only_removes_done_items()
    {
        var queue = new DownloadQueue();
        queue.Add("a", "P").State = QueueState.Done;
        queue.Add("b", "P").State = QueueState.Failed;
        queue.Add("c", "P");

        queue.ClearFinished();

        Assert.Equal(2, queue.Items.Count);
    }

    [Fact]
    public void Queue_persists_via_store()
    {
        var queue = new DownloadQueue();
        queue.Add("https://example.com/a", "Audio M4A (AAC)");

        QueueStore.Save(queue, _path);
        var loaded = QueueStore.Load(_path);

        var item = Assert.Single(loaded.Items);
        Assert.Equal("https://example.com/a", item.Url);
        Assert.Equal("Audio M4A (AAC)", item.PresetName);
        Assert.Equal(QueueState.Pending, item.State);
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
