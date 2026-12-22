namespace SentinelCore.Core;

// SVC-05A: minimized, single-stream, bounded in-memory history. No persistence or ACL claims.
public sealed record MonitoringHistoryEntry(int Schema, MonitoringSample Sample, MachineMetricAssessment? Assessment);

// Checkpoint is a laboratory data contract, not authenticated storage.
internal sealed record MonitoringCheckpoint(int Schema, int Capacity, TimeSpan Retention,
    DateTimeOffset WatermarkUtc, long LastSequence, DateTimeOffset? LastFinishedUtc, MonitoringSample[] Samples);

public sealed class MonitoringHistoryLab
{
    private readonly object gate = new();
    private readonly Queue<MonitoringHistoryEntry> entries = new();
    private readonly int capacity;
    private readonly TimeSpan retention;
    private long lastSequence;
    private DateTimeOffset? watermark, lastFinished;

    public MonitoringHistoryLab(int capacity, TimeSpan retention)
    {
        if (capacity is < 1 or > 10000 || retention < TimeSpan.FromMinutes(1) || retention > TimeSpan.FromDays(30))
            throw new ArgumentOutOfRangeException(nameof(capacity));
        this.capacity = capacity; this.retention = retention;
    }

    private static bool ValidPercent(int? value) => value is null or >= 0 and <= 100;

    private static bool TryProject(MonitoringSample? sample, out MonitoringHistoryEntry? entry)
    {
        entry = null;
        if (sample is null || sample.Sequence < 1 || sample.StartedUtc.Offset != TimeSpan.Zero
            || sample.FinishedUtc.Offset != TimeSpan.Zero || sample.FinishedUtc < sample.StartedUtc
            || sample.Elapsed < TimeSpan.Zero || !Enum.IsDefined(sample.Outcome)) return false;
        MachineMetricAssessment? assessment = null;
        if (sample.Outcome is MonitoringOutcome.Complete or MonitoringOutcome.Partial)
        {
            if (sample.Reading is not { } reading || !ValidPercent(reading.CpuPercent)
                || !ValidPercent(reading.RamPercent) || !ValidPercent(reading.DiskFreePercent)) return false;
            assessment = MachineMetricRules.Evaluate(reading.CpuPercent, reading.RamPercent, reading.DiskFreePercent);
            if (assessment.Coverage != (sample.Outcome == MonitoringOutcome.Complete ? "completa" : "parcial")) return false;
        }
        else if (sample.Reading is not null) return false;
        entry = new(1, sample, assessment);
        return true;
    }

    private bool ValidNow(DateTimeOffset now) => now.Offset == TimeSpan.Zero && (watermark is null || now >= watermark.Value);
    private void Prune(DateTimeOffset now)
    {
        while (entries.Count > 0 && now - entries.Peek().Sample.FinishedUtc >= retention) entries.Dequeue();
        watermark = now;
    }

    public bool TryAppend(MonitoringSample? sample, DateTimeOffset now)
    {
        if (!TryProject(sample, out var entry) || entry is null) return false;
        lock (gate)
        {
            var s = entry.Sample;
            if (!ValidNow(now) || s.Sequence <= lastSequence || s.FinishedUtc > now
                || now - s.FinishedUtc >= retention || (lastFinished is not null && s.StartedUtc < lastFinished.Value)) return false;
            Prune(now);
            if (entries.Count == capacity) entries.Dequeue();
            entries.Enqueue(entry);
            lastSequence = s.Sequence; lastFinished = s.FinishedUtc;
            return true;
        }
    }

    internal MonitoringCheckpoint Capture(DateTimeOffset now)
    {
        lock (gate)
        {
            if (!ValidNow(now)) throw new ArgumentOutOfRangeException(nameof(now));
            Prune(now);
            return new(1, capacity, retention, now, lastSequence, lastFinished,
                entries.Select(x => x.Sample).ToArray());
        }
    }

    // Restore only from a previously trusted source; shape checks are not authentication.
    internal static MonitoringHistoryLab? Restore(MonitoringCheckpoint? checkpoint,
        MonitoringSettings settings, DateTimeOffset now)
    {
        var retention = TimeSpan.FromMinutes(settings.RetentionMinutes);
        if (checkpoint is null || checkpoint.Schema != 1 || checkpoint.Capacity != settings.Capacity
            || checkpoint.Retention != retention || now.Offset != TimeSpan.Zero
            || checkpoint.WatermarkUtc.Offset != TimeSpan.Zero || now < checkpoint.WatermarkUtc
            || checkpoint.LastSequence < 0 || checkpoint.LastSequence == long.MaxValue
            || checkpoint.Samples is null || checkpoint.Samples.Length > settings.Capacity) return null;
        var candidate = new MonitoringHistoryLab(settings.Capacity, retention);
        var at = checkpoint.WatermarkUtc;
        if (checkpoint.LastSequence == 0)
        {
            if (checkpoint.LastFinishedUtc is not null || checkpoint.Samples.Length != 0) return null;
        }
        else
        {
            if (checkpoint.LastFinishedUtc is not { } finished || finished.Offset != TimeSpan.Zero || finished > at) return null;
            if (checkpoint.Samples.Length == 0)
            {
                if (at - finished < retention) return null;
            }
            else
            {
                foreach (var sample in checkpoint.Samples)
                    if (!candidate.TryAppend(sample, at)) return null;
                if (candidate.lastSequence != checkpoint.LastSequence || candidate.lastFinished != finished) return null;
            }
        }
        candidate.lastSequence = checkpoint.LastSequence;
        candidate.lastFinished = checkpoint.LastFinishedUtc;
        candidate.Prune(now);
        return candidate;
    }

    public IReadOnlyList<MonitoringHistoryEntry> Snapshot(DateTimeOffset now)
    {
        lock (gate)
        {
            if (!ValidNow(now)) throw new ArgumentOutOfRangeException(nameof(now), "Invalid history clock.");
            Prune(now);
            return Array.AsReadOnly(entries.ToArray());
        }
    }
}
