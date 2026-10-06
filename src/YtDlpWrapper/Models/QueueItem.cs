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

    public QueueState State { get; set; } = QueueState.Pending;

    public int Attempts { get; set; }

    public string? Error { get; set; }
}
