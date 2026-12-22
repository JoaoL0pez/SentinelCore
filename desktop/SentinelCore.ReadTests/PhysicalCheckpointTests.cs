using SentinelCore.Core;

namespace SentinelCore.ReadTests;

internal static class PhysicalCheckpointTests
{
    private static readonly DateTimeOffset Origin = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly MonitoringSettings Settings = MonitoringSettings.Default with { Capacity = 2, RetentionMinutes = 1 };
    private static readonly DateTimeOffset Now = Origin.AddSeconds(30);
    private static readonly StorageAnchor Empty = new(0, null, null, Settings);

    private static byte[] Sample(long sequence, int second)
    {
        var history = new MonitoringHistoryLab(2, TimeSpan.FromMinutes(1));
        var start = Origin.AddSeconds(second);
        if (!history.TryAppend(new(sequence, start, start.AddSeconds(1), TimeSpan.FromSeconds(1),
            MonitoringOutcome.Complete, new(0, 85, 70)), start.AddSeconds(2))) throw new Exception("Invalid fixture");
        return MonitoringDataLab.EncodeCheckpoint(history, start.AddSeconds(2));
    }

    internal static void Run()
    {
        int count = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++count:00}/08 {label}");
        }
        using var disk = new PhysicalCheckpointLab();
        var a = Sample(1, 0); var b = Sample(2, 5); var c = Sample(3, 10);
        Check(disk.Inspect(Empty, Settings, Now) == StorageRecovery.Empty && disk.Recover(Empty, Settings, Now) is null,
            "fresh fixture has no checkpoint");
        var first = disk.Publish(Empty, a, Settings, Now);
        Check(first is { Generation: 1 } && disk.Recover(first, Settings, Now)!.SequenceEqual(a) && !File.Exists(disk.StagePath),
            "first publication reopens exact bytes");
        var second = disk.Publish(first!, b, Settings, Now);
        Check(second is { Generation: 2 } && disk.Recover(second, Settings, Now)!.SequenceEqual(b) &&
            File.ReadAllBytes(disk.SlotPath(1)).AsSpan(8).SequenceEqual(a), "second generation preserves predecessor");
        var third = disk.Publish(second!, c, Settings, Now);
        Check(third is { Generation: 3 } && disk.Recover(third, Settings, Now)!.SequenceEqual(c) &&
            File.ReadAllBytes(disk.SlotPath(2)).AsSpan(8).SequenceEqual(b), "third generation replaces only older slot");
        Check(disk.Publish(third!, b, Settings, Now) is null && disk.Publish(third!, [1, 2, 3], Settings, Now) is null &&
            disk.Recover(third!, Settings, Now)!.SequenceEqual(c), "stale and invalid candidates preserve committed bytes");
        Check(disk.Recover(second!, Settings, Now) is null && disk.Recover(third!, Settings, Origin) is null,
            "old anchor and reversed clock deny recovery");
        File.WriteAllBytes(disk.StagePath, [1]);
        Check(disk.Recover(third!, Settings, Now) is null && disk.Publish(third!, Sample(4, 15), Settings, Now) is null &&
            File.ReadAllBytes(disk.StagePath).SequenceEqual(new byte[] {1}), "interrupted staging blocks without deletion");
        File.Delete(disk.StagePath); // only the test resets its own fixture to exercise the next case
        File.WriteAllBytes(disk.SlotPath(3), [1]);
        Check(disk.Recover(third!, Settings, Now) is null && disk.Publish(third!, Sample(4, 15), Settings, Now) is null &&
            File.ReadAllBytes(disk.SlotPath(2)).AsSpan(8).SequenceEqual(b), "corrupt current never promotes predecessor");
        Console.WriteLine("SVC-05J physical checkpoint fixture: 8 tests passed.");
    }
}
