using System.Security.Cryptography;
using SentinelCore.Core;

namespace SentinelCore.ReadTests;

internal static class MonitoringStorageRecoveryTests
{
    private static readonly DateTimeOffset Origin = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly MonitoringSettings Settings = MonitoringSettings.Default with { Capacity = 2, RetentionMinutes = 1 };
    private static readonly MonitoringPolicyLimits Limits = MonitoringPolicyLimits.ProductBounds;
    private static readonly StorageSlot Missing = new(StorageSlotState.Absent);
    private static StorageSlot Sample(long generation, long sequence, int second)
    {
        var history = new MonitoringHistoryLab(2, TimeSpan.FromMinutes(1));
        var start = Origin.AddSeconds(second);
        if (!history.TryAppend(new(sequence, start, start.AddSeconds(1), TimeSpan.FromSeconds(1),
            MonitoringOutcome.Complete, new(0, 85, 70)), start.AddSeconds(2))) throw new Exception("Invalid fixture");
        return new(StorageSlotState.Present, new(generation, MonitoringDataLab.EncodeCheckpoint(history, start.AddSeconds(2))));
    }
    private static string? Hash(StorageSlot slot) => slot.Version is { } v ? Convert.ToHexString(SHA256.HashData(v.Bytes)) : null;
    private static StorageAnchor Anchor(long gen, StorageSlot current, StorageSlot previous) => new(gen, Hash(current), Hash(previous), Settings);

    public static void Run()
    {
        int count = 0; const int total = 14;
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++count:00}/{total:00} {label}");
        }
        var a = Sample(1, 1, 0); var b = Sample(2, 2, 5);
        var empty = Anchor(0, Missing, Missing); var first = Anchor(1, a, Missing); var second = Anchor(2, b, a);
        var now = Origin.AddSeconds(20);
        StorageRecovery Inspect(StorageAnchor? anchor, StorageSlot? current, StorageSlot? previous,
            bool authority = true, bool ambiguous = false, DateTimeOffset? at = null) =>
            MonitoringStorageRecoveryLab.Inspect(anchor, current, previous, Settings, Limits, at ?? now, authority, ambiguous);
        StoragePublicationEvidence Publish(StorageAnchor original, StorageAnchor intended, StorageSlot current, StorageSlot previous,
            bool ambiguous = false) => MonitoringStorageRecoveryLab.AssessPublication(original, intended, current, previous, Settings, Limits, now, true, ambiguous);
        Check(Inspect(empty, Missing, Missing) == StorageRecovery.Empty && Inspect(empty, a, Missing) == StorageRecovery.Blocked, "empty anchor requires both slots absent");
        Check(Inspect(first, a, Missing) == StorageRecovery.CurrentCandidate && Inspect(first, a, a) == StorageRecovery.Blocked, "first generation requires absent predecessor");
        Check(Inspect(second, b, a) == StorageRecovery.CurrentCandidate, "consecutive anchored generations accepted");
        Check(Inspect(second, b, Missing) == StorageRecovery.Blocked && Inspect(second, b, b) == StorageRecovery.Blocked, "missing or replaced predecessor blocked");
        Check(Inspect(second, a, a) == StorageRecovery.ManualReview && Inspect(second, Missing, a) == StorageRecovery.ManualReview, "rollback and missing current require manual review");
        var corrupt = new StorageSlot(StorageSlotState.Present, new(2, [1, 2, 3]));
        Check(Inspect(second, corrupt, a) == StorageRecovery.ManualReview && Inspect(Anchor(2, corrupt, a), corrupt, a) == StorageRecovery.ManualReview, "corrupt current never becomes recovery candidate");
        var denied = new StorageSlot(StorageSlotState.Denied);
        Check(Inspect(second, denied, a) == StorageRecovery.Blocked && Inspect(second, b, denied) == StorageRecovery.Blocked && Inspect(second, null, a) == StorageRecovery.Blocked, "denied or unknown evidence blocks recovery");
        Check(Inspect(second, b, a, authority:false) == StorageRecovery.Blocked && Inspect(second, b, a, ambiguous:true) == StorageRecovery.Blocked && Inspect(null, b, a) == StorageRecovery.Blocked, "authority and ambiguity fail closed");
        Check(Inspect(second with { Settings = Settings with { IntervalSeconds = 120 } }, b, a) == StorageRecovery.Blocked && Inspect(second, b, a, at:Origin) != StorageRecovery.CurrentCandidate, "policy and clock mismatch rejected");
        var stale = Sample(2, 1, 6);
        Check(Inspect(Anchor(2, stale, a), stale, a) == StorageRecovery.Blocked && Inspect(second, b, a, at:Origin.AddMinutes(5)) == StorageRecovery.CurrentCandidate, "sequence monotonic even after retention expiry");
        Check(Publish(empty, first, a, Missing) == StoragePublicationEvidence.ConfirmedCandidate && Publish(empty, first, Missing, Missing) == StoragePublicationEvidence.OriginalCandidate, "first publication observations distinguished");
        Check(Publish(first, second, b, a) == StoragePublicationEvidence.ConfirmedCandidate && Publish(first, second, a, Missing) == StoragePublicationEvidence.OriginalCandidate, "replacement observations distinguished");
        Check(Publish(first, second, corrupt, a) == StoragePublicationEvidence.Ambiguous && Publish(first, second, b, Missing) == StoragePublicationEvidence.Ambiguous && Publish(first, second, b, a, true) == StoragePublicationEvidence.Ambiguous, "interrupted or ambiguous publication never confirmed");
        Check(Publish(first, second with { PreviousHash = second.CurrentHash }, b, a) == StoragePublicationEvidence.Ambiguous && Publish(first, second with { Generation = 3 }, b, a) == StoragePublicationEvidence.Ambiguous, "intended lineage mismatch never confirmed");
        Console.WriteLine("SVC-05G/H storage recovery lab: 14 tests passed.");
    }
}
