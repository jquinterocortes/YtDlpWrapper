namespace YtDlpWrapper.Models;

public enum QueueState
{
    Pending,
    Downloading,
    Done,
    Failed,
}

/// <summary>One enqueued download. Persisted as JSON so the queue survives restarts.</summary>
public sealed class QueueItem
{
    public string Url { get; set; } = string.Empty;

    public string PresetName { get; set; } = string.Empty;

    /// <summary>Optional sub-folder (relative to the output directory) where this
    /// download is saved. Every flow sets it now; null only for legacy items saved
    /// before folders were always used (they keep landing in the output directory).</summary>
    public string? OutputSubDir { get; set; }

    public QueueState State { get; set; } = QueueState.Pending;

    public int Attempts { get; set; }

    public string? Error { get; set; }
}
