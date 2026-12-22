using System.Security.Cryptography;
using System.Text.Json;

namespace SentinelCore.Core;

// SVC-05G/H: synthetic observations only. No file access, authority verification,
// trusted anchor storage, or permission to promote or restore data.
public enum StorageSlotState { Absent, Present, Denied }
public sealed record StorageSlot(StorageSlotState State, CheckpointVersion? Version = null);
public sealed record StorageAnchor(long Generation, string? CurrentHash, string? PreviousHash,
    MonitoringSettings Settings);
public enum StorageRecovery { Blocked, Empty, CurrentCandidate, ManualReview }
public enum StoragePublicationEvidence { Ambiguous, ConfirmedCandidate, OriginalCandidate }

public static class MonitoringStorageRecoveryLab
{
    private const int MaximumBytes = 4 * 1024 * 1024;
    private static bool HashShape(string? hash) => hash is { Length: 64 } &&
        hash.All(c => c is >= '0' and <= '9' or >= 'A' and <= 'F');
    private static bool AnchorValid(StorageAnchor? anchor, MonitoringSettings settings) =>
        anchor is not null && anchor.Settings == settings && anchor.Generation >= 0 &&
        (anchor.Generation == 0 ? anchor.CurrentHash is null && anchor.PreviousHash is null :
            HashShape(anchor.CurrentHash) && (anchor.Generation == 1 ? anchor.PreviousHash is null : HashShape(anchor.PreviousHash)));
    private static bool Absent(StorageSlot? slot) => slot is { State: StorageSlotState.Absent, Version: null };
    private static bool Observable(StorageSlot? slot) => Absent(slot) || slot is { State: StorageSlotState.Present, Version: not null };

    private static MonitoringCheckpoint? InspectSlot(StorageSlot? slot, long generation, string? expectedHash,
        MonitoringSettings settings, DateTimeOffset now)
    {
        if (slot is not { State: StorageSlotState.Present, Version: { } version } || version.Generation != generation ||
            version.Bytes is not { Length: > 0 and <= MaximumBytes } || !HashShape(expectedHash)) return null;
        var bytes = (byte[])version.Bytes.Clone();
        if (Convert.ToHexString(SHA256.HashData(bytes)) != expectedHash ||
            MonitoringDataLab.RestoreCheckpoint(bytes, settings, now) is null) return null;
        // RestoreCheckpoint already checked canonical encoding, bounds and retention.
        return JsonSerializer.Deserialize<MonitoringCheckpoint>(bytes);
    }

    public static StorageRecovery Inspect(StorageAnchor? anchor, StorageSlot? current, StorageSlot? previous,
        MonitoringSettings settings, MonitoringPolicyLimits limits, DateTimeOffset now,
        bool authorityFixtureVerified, bool ambiguousPublication)
    {
        if (!authorityFixtureVerified || ambiguousPublication || now.Offset != TimeSpan.Zero ||
            limits is null || !limits.Allows(settings) || !AnchorValid(anchor, settings) ||
            !Observable(current) || !Observable(previous)) return StorageRecovery.Blocked;
        var trusted = anchor!;
        if (trusted.Generation == 0)
            return Absent(current) && Absent(previous) ? StorageRecovery.Empty : StorageRecovery.Blocked;
        var a = InspectSlot(current, trusted.Generation, trusted.CurrentHash, settings, now);
        if (trusted.Generation == 1)
            return a is not null && Absent(previous) ? StorageRecovery.CurrentCandidate : StorageRecovery.Blocked;
        var b = InspectSlot(previous, trusted.Generation - 1, trusted.PreviousHash, settings, now);
        if (b is null) return StorageRecovery.Blocked;
        if (a is null) return StorageRecovery.ManualReview;
        if (a.LastSequence <= b.LastSequence || a.WatermarkUtc < b.WatermarkUtc ||
            (b.LastFinishedUtc is { } end && (a.LastFinishedUtc is null || a.LastFinishedUtc.Value < end)))
            return StorageRecovery.Blocked;
        return StorageRecovery.CurrentCandidate;
    }

    // Classify an observed post-publication state against independent synthetic
    // anchors. No retry, promotion, deletion, or assertion of physical durability.
    public static StoragePublicationEvidence AssessPublication(StorageAnchor? original, StorageAnchor? intended,
        StorageSlot? current, StorageSlot? previous, MonitoringSettings settings, MonitoringPolicyLimits limits,
        DateTimeOffset now, bool authorityFixtureVerified, bool ambiguousPublication)
    {
        if (!AnchorValid(original, settings) || !AnchorValid(intended, settings) || original!.Generation == long.MaxValue ||
            intended!.Generation != original.Generation + 1 || intended.PreviousHash != original.CurrentHash ||
            intended.CurrentHash == original.CurrentHash) return StoragePublicationEvidence.Ambiguous;
        var next = Inspect(intended, current, previous, settings, limits, now, authorityFixtureVerified, ambiguousPublication);
        var old = Inspect(original, current, previous, settings, limits, now, authorityFixtureVerified, ambiguousPublication);
        if (next == StorageRecovery.CurrentCandidate && old != StorageRecovery.CurrentCandidate && old != StorageRecovery.Empty)
            return StoragePublicationEvidence.ConfirmedCandidate;
        if (next != StorageRecovery.CurrentCandidate && (old is StorageRecovery.CurrentCandidate or StorageRecovery.Empty))
            return StoragePublicationEvidence.OriginalCandidate;
        return StoragePublicationEvidence.Ambiguous;
    }
}
