namespace SentinelCore.Core;

// SVC-01B: isolated prototype. No OS provider, SCM, network or persistent sink.
public enum MonitoringPhase { Created, Collecting, Waiting, Degraded, Stopped }
public enum MonitoringOutcome { Complete, Partial, Unavailable, Failed, TimedOut, Cancelled }
public sealed record MonitoringReading(int? CpuPercent, int? RamPercent, int? DiskFreePercent);
public sealed record MonitoringSample(long Sequence, DateTimeOffset StartedUtc, DateTimeOffset FinishedUtc,
    TimeSpan Elapsed, MonitoringOutcome Outcome, MonitoringReading? Reading);
public sealed record MonitoringState(MonitoringPhase Phase, MonitoringSample? LastCompleted);

public sealed class MonitoringLoopLab
{
    private readonly Func<CancellationToken, Task<MonitoringReading?>> collect;
    private readonly Func<TimeSpan, CancellationToken, Task> delay;
    private readonly TimeProvider clock;
    private readonly MonitoringPolicy policy;
    private readonly Action<MonitoringSample>? record;
    private readonly long initialSequence;
    private int started;
    private MonitoringState state = new(MonitoringPhase.Created, null);
    public MonitoringState State => Volatile.Read(ref state);

    public MonitoringLoopLab(Func<CancellationToken, Task<MonitoringReading?>> collect,
        TimeProvider clock, Func<TimeSpan, CancellationToken, Task> delay,
        TimeSpan interval, TimeSpan timeout, TimeSpan maximumBackoff)
        : this(collect, clock, delay, interval, timeout, maximumBackoff, null) { }

    internal MonitoringLoopLab(Func<CancellationToken, Task<MonitoringReading?>> collect,
        TimeProvider clock, Func<TimeSpan, CancellationToken, Task> delay,
        TimeSpan interval, TimeSpan timeout, TimeSpan maximumBackoff, Action<MonitoringSample>? record, long initialSequence = 0)
    {
        ArgumentNullException.ThrowIfNull(collect);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(delay);
        this.collect = collect;
        this.clock = clock;
        this.delay = delay;
        this.record = record;
        if (initialSequence < 0 || initialSequence == long.MaxValue) throw new ArgumentOutOfRangeException(nameof(initialSequence));
        this.initialSequence = initialSequence;
        policy = new(interval, timeout, maximumBackoff);
    }

    private static int? Normalize(int? value) => value is >= 0 and <= 100 ? value : null;
    private void Publish(MonitoringPhase phase, MonitoringSample? sample) =>
        Volatile.Write(ref state, new MonitoringState(phase, sample));

    // A loop instance is single-use, including after a stop. A timeout requests
    // cancellation; it never starts another collection while the old one runs.
    public async Task RunAsync(CancellationToken stop)
    {
        if (Interlocked.Exchange(ref started, 1) != 0)
            throw new InvalidOperationException("Monitoring loop is single-use.");
        long sequence = initialSequence;
        MonitoringSample? last = null;
        var nextDelay = policy.Interval;
        try
        {
            while (!stop.IsCancellationRequested)
            {
                sequence = checked(sequence + 1);
                Publish(MonitoringPhase.Collecting, last);
                var startUtc = clock.GetUtcNow().ToUniversalTime();
                var startStamp = clock.GetTimestamp();
                {
                    using var deadline = new CancellationTokenSource(policy.Timeout, clock);
                    using var linked = CancellationTokenSource.CreateLinkedTokenSource(stop, deadline.Token);
                    MonitoringReading? reading = null;
                    var failed = false;
                    try
                    {
                        linked.Token.ThrowIfCancellationRequested();
                        reading = await collect(linked.Token).ConfigureAwait(false);
                    }
                    catch (Exception) { failed = true; } // no exception text or stale values in state
                    var elapsed = clock.GetElapsedTime(startStamp);
                    MonitoringOutcome outcome;
                    if (stop.IsCancellationRequested) outcome = MonitoringOutcome.Cancelled;
                    else if (deadline.IsCancellationRequested || elapsed >= policy.Timeout) outcome = MonitoringOutcome.TimedOut;
                    else if (failed) outcome = MonitoringOutcome.Failed;
                    else
                    {
                        reading = reading is null ? new(null, null, null) : new(
                            Normalize(reading.CpuPercent), Normalize(reading.RamPercent), Normalize(reading.DiskFreePercent));
                        int known = (reading.CpuPercent.HasValue ? 1 : 0) + (reading.RamPercent.HasValue ? 1 : 0)
                            + (reading.DiskFreePercent.HasValue ? 1 : 0);
                        outcome = known == 3 ? MonitoringOutcome.Complete : known == 0
                            ? MonitoringOutcome.Unavailable : MonitoringOutcome.Partial;
                    }
                    if (outcome is not (MonitoringOutcome.Complete or MonitoringOutcome.Partial)) reading = null;
                    last = new(sequence, startUtc, clock.GetUtcNow().ToUniversalTime(), elapsed < TimeSpan.Zero ? TimeSpan.Zero : elapsed, outcome, reading);
                }
                record?.Invoke(last);
                if (stop.IsCancellationRequested) break;
                bool degraded = last.Outcome != MonitoringOutcome.Complete;
                nextDelay = policy.NextDelay(nextDelay, last.Outcome);
                Publish(degraded ? MonitoringPhase.Degraded : MonitoringPhase.Waiting, last);
                await delay(nextDelay, stop).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
        finally { Publish(MonitoringPhase.Stopped, last); }
    }
}
