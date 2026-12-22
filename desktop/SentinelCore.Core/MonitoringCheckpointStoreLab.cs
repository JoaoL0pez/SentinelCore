namespace SentinelCore.Core;

// SVC-05E: in-memory publication model, not a disk adapter or an authentication boundary.
public enum CheckpointPublication { Accepted, Invalid, Conflict, Stale, Exhausted }
public sealed record CheckpointVersion(long Generation, byte[] Bytes);
public sealed record CheckpointStoreView(CheckpointVersion? Current, CheckpointVersion? Previous);

public sealed class MonitoringCheckpointStoreLab
{
    private readonly object gate = new();
    private readonly MonitoringSettings settings;
    private CheckpointVersion? current, previous;
    private long sequence;
    private DateTimeOffset? watermark, finished;

    public MonitoringCheckpointStoreLab(MonitoringSettings settings, MonitoringPolicyLimits limits)
    {
        if (limits is null || !limits.Allows(settings)) throw new ArgumentOutOfRangeException(nameof(settings));
        this.settings = settings;
    }

    // No caller-supplied file paths, callbacks or actual persistence.
    // Caller must supply trusted provenance independently in a future physical adapter.
    public CheckpointPublication Publish(long expectedGeneration, byte[]? candidate, DateTimeOffset now)
    {
        if (expectedGeneration < 0 || now.Offset != TimeSpan.Zero || candidate is null ||
            candidate.Length is 0 or > 4 * 1024 * 1024) return CheckpointPublication.Invalid;
        var bytes = (byte[])candidate.Clone();
        var restored = MonitoringDataLab.RestoreCheckpoint(bytes, settings, now);
        if (restored is null) return CheckpointPublication.Invalid;
        // The original checkpoint's own watermark is required, not the time of inspection.
        // Canonical decoding was already validated by RestoreCheckpoint.
        var evidence = System.Text.Json.JsonSerializer.Deserialize<MonitoringCheckpoint>(bytes)!;
        lock (gate)
        {
            var generation = current?.Generation ?? 0;
            if (generation != expectedGeneration) return CheckpointPublication.Conflict;
            if (generation == long.MaxValue) return CheckpointPublication.Exhausted;
            if (current is not null && (evidence.LastSequence <= sequence || evidence.WatermarkUtc < watermark!.Value ||
                (finished.HasValue && (evidence.LastFinishedUtc is null || evidence.LastFinishedUtc.Value < finished.Value))))
                return CheckpointPublication.Stale;
            previous = current;
            current = new(generation + 1, bytes);
            sequence = evidence.LastSequence;
            watermark = evidence.WatermarkUtc;
            finished = evidence.LastFinishedUtc;
            return CheckpointPublication.Accepted;
        }
    }

    private static CheckpointVersion? Copy(CheckpointVersion? version) => version is null ? null :
        new(version.Generation, (byte[])version.Bytes.Clone());
    public CheckpointStoreView Read()
    {
        lock (gate) return new(Copy(current), Copy(previous));
    }
}
