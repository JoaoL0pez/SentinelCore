namespace SentinelCore.Core;

// SVC-02C: one isolated session, one history stream; no runtime host.
public sealed class MonitoringSessionLab
{
    private readonly MonitoringLoopLab loop;
    private readonly MonitoringHistoryLab history;
    private readonly TimeProvider clock;
    private int historyRejected;
    public MonitoringState State => loop.State;
    public bool HistoryRejected => Volatile.Read(ref historyRejected) != 0;

    public MonitoringSessionLab(MachineCollectorLab collector, TimeProvider clock,
        Func<TimeSpan, CancellationToken, Task> delay, MonitoringPolicy policy,
        int capacity, TimeSpan retention)
        : this(collector, clock, delay, policy, new MonitoringHistoryLab(capacity, retention), 0) { }

    private MonitoringSessionLab(MachineCollectorLab collector, TimeProvider clock,
        Func<TimeSpan, CancellationToken, Task> delay, MonitoringPolicy policy,
        MonitoringHistoryLab history, long initialSequence)
    {
        ArgumentNullException.ThrowIfNull(collector);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(policy);
        this.clock = clock;
        this.history = history;
        loop = new(collector.CollectAsync, clock, delay, policy.Interval, policy.Timeout,
            policy.MaximumBackoff, Record, initialSequence);
    }

    // Laboratory recovery only. Caller is responsible for trusted provenance and exclusive ownership.
    public static MonitoringSessionLab? Recover(MachineCollectorLab collector, TimeProvider clock,
        Func<TimeSpan, CancellationToken, Task> delay, MonitoringSettings settings, byte[]? checkpoint)
    {
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(settings);
        var policy = settings.CreatePolicy();
        var now = clock.GetUtcNow().ToUniversalTime();
        var restored = MonitoringDataLab.RestoreCheckpoint(checkpoint, settings, now);
        return restored is null ? null : new(collector, clock, delay, policy, restored, restored.Capture(now).LastSequence);
    }

    public byte[] Checkpoint()
    {
        if (loop.State.Phase != MonitoringPhase.Stopped || HistoryRejected)
            throw new InvalidOperationException("Checkpoint requires a stopped session with accepted history.");
        return MonitoringDataLab.EncodeCheckpoint(history, clock.GetUtcNow().ToUniversalTime());
    }

    public MonitoringSessionLab(MachineCollectorLab collector, TimeProvider clock,
        Func<TimeSpan, CancellationToken, Task> delay, MonitoringSettings settings)
        : this(collector, clock, delay, (settings ?? throw new ArgumentNullException(nameof(settings))).CreatePolicy(),
            settings.Capacity, TimeSpan.FromMinutes(settings.RetentionMinutes)) { }

    private void Record(MonitoringSample sample)
    {
        if (history.TryAppend(sample, clock.GetUtcNow().ToUniversalTime())) return;
        Volatile.Write(ref historyRejected, 1);
        throw new InvalidOperationException("Monitoring history rejected sample.");
    }

    public Task RunAsync(CancellationToken stop) => loop.RunAsync(stop);
    public IReadOnlyList<MonitoringHistoryEntry> History() => history.Snapshot(clock.GetUtcNow().ToUniversalTime());
}
