using System.Security.Cryptography;
using System.Text.Json;

namespace SentinelCore.Core;

// SVC-05I / SVC-01F: composition of the lifecycle and two-generation store.
// All state, including the independent expected anchor, is process-local memory.
// No external checkpoint injection, physical durability, ACL or real authority.
public enum RuntimeLabPublication { Published, NoNewSample, NotOwned, NotStopped, Blocked }

public sealed class MonitoringRuntimeLab
{
    private readonly object gate = new();
    private readonly MonitoringSettings settings;
    private readonly MonitoringPolicyLimits limits;
    private readonly TimeProvider clock;
    private readonly MonitoringCheckpointStoreLab store;
    private StorageAnchor anchor;
    private MonitoringHostLab? active;
    private long lastSequence;
    private bool blocked;

    public MonitoringRuntimeLab(MonitoringSettings settings, MonitoringPolicyLimits limits, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        if (limits is null || !limits.Allows(settings)) throw new ArgumentOutOfRangeException(nameof(settings));
        this.settings = settings; this.limits = limits; this.clock = clock;
        store = new(settings, limits);
        anchor = new(0, null, null, settings);
    }

    private static StorageSlot Slot(CheckpointVersion? version) => version is null
        ? new(StorageSlotState.Absent) : new(StorageSlotState.Present, version);
    private StorageRecovery Inspect(CheckpointStoreView view, DateTimeOffset now) =>
        MonitoringStorageRecoveryLab.Inspect(anchor, Slot(view.Current), Slot(view.Previous),
            settings, limits, now, authorityFixtureVerified: true, ambiguousPublication: false);

    public MonitoringHostLab Open(Func<CancellationToken, Task<int?>> cpu,
        Func<CancellationToken, Task<int?>> ram, Func<CancellationToken, Task<int?>> disk,
        Func<TimeSpan, CancellationToken, Task> delay)
    {
        lock (gate)
        {
            if (blocked || active is not null) throw new InvalidOperationException("Runtime unavailable or occupied.");
            var view = store.Read();
            var recovery = Inspect(view, clock.GetUtcNow());
            if (recovery == StorageRecovery.Empty)
                active = new(cpu, ram, disk, clock, delay, settings, limits);
            else if (recovery == StorageRecovery.CurrentCandidate && view.Current is not null)
                active = MonitoringHostLab.Recover(cpu, ram, disk, clock, delay, settings, limits, view.Current.Bytes);
            if (active is null)
            {
                blocked = true;
                throw new InvalidOperationException("Recovery refused; no fresh fallback.");
            }
            return active;
        }
    }

    // A stopped host remains owned until its terminal checkpoint is handled.
    // No public method accepts caller-supplied checkpoint bytes or anchor evidence.
    public RuntimeLabPublication PublishStopped(MonitoringHostLab host)
    {
        lock (gate)
        {
            if (blocked) return RuntimeLabPublication.Blocked;
            if (host is null || !ReferenceEquals(active, host)) return RuntimeLabPublication.NotOwned;
            var phase = host.Observe().Phase;
            if (phase == MonitoringHostPhase.Faulted) { blocked = true; return RuntimeLabPublication.Blocked; }
            if (phase != MonitoringHostPhase.Stopped) return RuntimeLabPublication.NotStopped;
            try
            {
                var bytes = host.ExportStoppedCheckpoint();
                var now = clock.GetUtcNow();
                var original = store.Read();
                var recovery = Inspect(original, now);
                if (recovery is not (StorageRecovery.Empty or StorageRecovery.CurrentCandidate) ||
                    MonitoringDataLab.RestoreCheckpoint(bytes, settings, now) is null) return Block();
                var checkpoint = JsonSerializer.Deserialize<MonitoringCheckpoint>(bytes)!;
                if (checkpoint.LastSequence < lastSequence) return Block();
                if (checkpoint.LastSequence == lastSequence)
                {
                    active = null;
                    return RuntimeLabPublication.NoNewSample;
                }
                if (anchor.Generation == long.MaxValue) return Block();
                var intended = new StorageAnchor(anchor.Generation + 1,
                    Convert.ToHexString(SHA256.HashData(bytes)), anchor.CurrentHash, settings);
                if (store.Publish(anchor.Generation, bytes, now) != CheckpointPublication.Accepted) return Block();
                var observed = store.Read();
                if (MonitoringStorageRecoveryLab.AssessPublication(anchor, intended,
                    Slot(observed.Current), Slot(observed.Previous), settings, limits, now,
                    authorityFixtureVerified: true, ambiguousPublication: false) != StoragePublicationEvidence.ConfirmedCandidate)
                    return Block();
                anchor = intended;
                lastSequence = checkpoint.LastSequence;
                active = null;
                return RuntimeLabPublication.Published;
            }
            catch (Exception) { return Block(); } // terminal failure is latched; no retry or promotion
        }
    }

    private RuntimeLabPublication Block() { blocked = true; return RuntimeLabPublication.Blocked; }

    // Detached diagnostic copies; never an authority for recovery or a persistence API.
    public CheckpointStoreView InspectCopies()
    {
        lock (gate) return store.Read();
    }
}
