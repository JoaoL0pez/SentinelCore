using System.Text.Json;

namespace SentinelCore.Core;

// SVC-05B / SVC-06B: canonical, bounded data contracts only; no storage or trust claim.
public sealed record MonitoringSettings(int Schema, int IntervalSeconds, int TimeoutSeconds,
    int MaximumBackoffSeconds, int Capacity, int RetentionMinutes)
{
    public static MonitoringSettings Default => new(1, 60, 20, 300, 1000, 1440);
    public MonitoringPolicy CreatePolicy()
    {
        if (Schema != 1 || Capacity is < 1 or > 10000 || RetentionMinutes is < 1 or > 43200
            || IntervalSeconds is < 1 or > 300 || TimeoutSeconds is < 1 or > 300
            || MaximumBackoffSeconds is < 1 or > 300)
            throw new ArgumentOutOfRangeException(nameof(Schema));
        return new(TimeSpan.FromSeconds(IntervalSeconds), TimeSpan.FromSeconds(TimeoutSeconds),
            TimeSpan.FromSeconds(MaximumBackoffSeconds));
    }
}

public static class MonitoringDataLab
{
    private const int SettingsBytes = 512;
    private const int ArchiveBytes = 4 * 1024 * 1024;
    private sealed record Archive(int Schema, MonitoringSample[] Samples);

    private static T? Decode<T>(byte[]? bytes, int limit) where T : class
    {
        if (bytes is null || bytes.Length == 0 || bytes.Length > limit) return null;
        // Detach caller-owned buffer. Exact canonical re-encoding rejects extra,
        // duplicate, missing, noncanonical and differently typed fields.
        var snapshot = (byte[])bytes.Clone();
        try
        {
            var value = JsonSerializer.Deserialize<T>(snapshot);
            return value is not null && snapshot.AsSpan().SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(value)) ? value : null;
        }
        catch (JsonException) { return null; }
        catch (ArgumentException) { return null; }
    }

    public static byte[] EncodeSettings(MonitoringSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _ = settings.CreatePolicy();
        return JsonSerializer.SerializeToUtf8Bytes(settings);
    }

    public static MonitoringSettings? DecodeSettings(byte[]? bytes)
    {
        var settings = Decode<MonitoringSettings>(bytes, SettingsBytes);
        if (settings is null) return null;
        try { _ = settings.CreatePolicy(); return settings; }
        catch (ArgumentOutOfRangeException) { return null; }
    }

    // Separate checkpoint format; never interpret an export as a recovery checkpoint.
    public static byte[] EncodeCheckpoint(MonitoringHistoryLab history, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(history);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(history.Capture(now));
        if (bytes.Length > ArchiveBytes) throw new InvalidOperationException("Checkpoint exceeds limit.");
        return bytes;
    }

    public static MonitoringHistoryLab? RestoreCheckpoint(byte[]? bytes, MonitoringSettings settings, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _ = settings.CreatePolicy();
        return MonitoringHistoryLab.Restore(Decode<MonitoringCheckpoint>(bytes, ArchiveBytes), settings, now);
    }

    // Export/validate detached snapshots, NOT restoration of a live stream or its watermark.
    public static byte[] Export(MonitoringHistoryLab history, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(history);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new Archive(1, history.Snapshot(now).Select(e => e.Sample).ToArray()));
        if (bytes.Length > ArchiveBytes) throw new InvalidOperationException("Archive exceeds limit.");
        return bytes;
    }

    public static IReadOnlyList<MonitoringHistoryEntry>? Inspect(byte[]? bytes, MonitoringSettings settings, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _ = settings.CreatePolicy();
        if (now.Offset != TimeSpan.Zero) return null;
        var archive = Decode<Archive>(bytes, ArchiveBytes);
        if (archive is null || archive.Schema != 1 || archive.Samples is null || archive.Samples.Length > settings.Capacity) return null;
        var candidate = new MonitoringHistoryLab(settings.Capacity, TimeSpan.FromMinutes(settings.RetentionMinutes));
        foreach (var sample in archive.Samples)
            if (!candidate.TryAppend(sample, now)) return null;
        return candidate.Snapshot(now);
    }
}
