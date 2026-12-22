namespace SentinelCore.Core;

// SVC-01C: lifecycle boundary for an injected, single-use read-only session.
// No SCM, OS provider, transport, file writes or production authority.
public enum MonitoringHostPhase { Created, Running, Stopping, Stopped, Faulted }
public sealed record MonitoringHostObservation(MonitoringHostPhase Phase, MonitoringPhase? WorkerPhase,
    MonitoringSample? LastObserved);

public sealed class MonitoringHostLab
{
    private readonly object gate = new();
    private readonly MonitoringSessionLab session;
    private MonitoringHostPhase phase = MonitoringHostPhase.Created;
    private CancellationToken stop;

    public MonitoringHostLab(Func<CancellationToken, Task<int?>> cpu,
        Func<CancellationToken, Task<int?>> ram, Func<CancellationToken, Task<int?>> disk,
        TimeProvider clock, Func<TimeSpan, CancellationToken, Task> delay,
        MonitoringSettings settings, MonitoringPolicyLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        if (!limits.Allows(settings)) throw new ArgumentOutOfRangeException(nameof(settings));
        session = new(new MachineCollectorLab(cpu, ram, disk), clock, delay, settings);
    }

    private MonitoringHostLab(MonitoringSessionLab session) => this.session = session;

    // Used only by the in-memory composition, after its independent inspection.
    internal static MonitoringHostLab? Recover(Func<CancellationToken, Task<int?>> cpu,
        Func<CancellationToken, Task<int?>> ram, Func<CancellationToken, Task<int?>> disk,
        TimeProvider clock, Func<TimeSpan, CancellationToken, Task> delay,
        MonitoringSettings settings, MonitoringPolicyLimits limits, byte[] checkpoint)
    {
        if (limits is null || !limits.Allows(settings)) return null;
        var restored = MonitoringSessionLab.Recover(new MachineCollectorLab(cpu, ram, disk),
            clock, delay, settings, checkpoint);
        return restored is null ? null : new MonitoringHostLab(restored);
    }

    public async Task RunAsync(CancellationToken lifetime)
    {
        lock (gate)
        {
            if (phase != MonitoringHostPhase.Created)
                throw new InvalidOperationException("Host is single-use.");
            stop = lifetime;
            phase = MonitoringHostPhase.Running;
        }
        try
        {
            await session.RunAsync(lifetime).ConfigureAwait(false);
            lock (gate) phase = MonitoringHostPhase.Stopped;
        }
        catch
        {
            lock (gate) phase = MonitoringHostPhase.Faulted;
            throw;
        }
    }

    // Latest accepted observation, not a live health assertion or an authenticated IPC response.
    // Suppress prior measurements during collection, cancellation, termination and failure.
    public MonitoringHostObservation Observe()
    {
        lock (gate)
        {
            if (phase != MonitoringHostPhase.Running) return new(phase, null, null);
            var worker = session.State;
            if (stop.IsCancellationRequested || worker.Phase == MonitoringPhase.Stopped)
                return new(MonitoringHostPhase.Stopping, worker.Phase, null);
            return new(phase, worker.Phase,
                worker.Phase is MonitoringPhase.Waiting or MonitoringPhase.Degraded ? worker.LastCompleted : null);
        }
    }

    // Bytes only, after a clean terminal state; no persistence or trusted provenance implied.
    public byte[] ExportStoppedCheckpoint()
    {
        lock (gate)
        {
            if (phase != MonitoringHostPhase.Stopped)
                throw new InvalidOperationException("Host has not stopped cleanly.");
            return session.Checkpoint();
        }
    }
}
