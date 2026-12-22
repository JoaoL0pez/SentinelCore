using SentinelCore.Core;
using System.Text.Json;

namespace SentinelCore.ReadTests;

internal static class MonitoringContractsTests
{
    private static readonly DateTimeOffset Origin = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static Task<int?> Value(int? value) => Task.FromResult(value);
    private static bool Throws<T>(Action action) where T : Exception
    {
        try { action(); return false; } catch (T) { return true; }
    }
    private static async Task<bool> ThrowsAsync<T>(Func<Task> action) where T : Exception
    {
        try { await action(); return false; } catch (T) { return true; }
    }
    private static Action<bool,string> Ledger(int total) { int n = 0; return (ok, label) => {
        if (!ok) throw new Exception("FAIL: " + label);
        Console.WriteLine($"PASS: {++n:00}/{total:00} {label}");
    }; }

    public static async Task CollectAsync()
    {
        var check = Ledger(8);
        check(Throws<ArgumentNullException>(() => _ = new MachineCollectorLab(null!, _ => Value(0), _ => Value(0))), "fixed sources required");
        var ordered = new List<int>();
        var collector = new MachineCollectorLab(_ => { ordered.Add(1); return Value(0); },
            _ => { ordered.Add(2); return Value(85); }, _ => { ordered.Add(3); return Value(9); });
        check(await collector.CollectAsync(default) == new MonitoringReading(0,85,9) && ordered.SequenceEqual(new[]{1,2,3}), "ordered source reads preserve zero");
        var broken = new MachineCollectorLab(_ => throw new UnauthorizedAccessException("private"), _ => Value(100), _ => Value(101));
        check(await broken.CollectAsync(default) == new MonitoringReading(null,100,null), "source failure and invalid value isolated");
        var missing = new MachineCollectorLab(_ => Value(null), _ => throw new OperationCanceledException(), _ => Value(-1));
        check(await missing.CollectAsync(default) == new MonitoringReading(null,null,null), "all unknown and foreign cancellation isolated");
        using (var stop = new CancellationTokenSource())
        {
            stop.Cancel(); ordered.Clear();
            check(await ThrowsAsync<OperationCanceledException>(() => collector.CollectAsync(stop.Token)) && ordered.Count == 0, "pre cancellation avoids all sources");
        }
        using (var stop = new CancellationTokenSource())
        {
            int later = 0;
            var cancel = new MachineCollectorLab(_ => { stop.Cancel(); return Value(20); }, _ => { later++; return Value(2); }, _ => Value(3));
            check(await ThrowsAsync<OperationCanceledException>(() => cancel.CollectAsync(stop.Token)) && later == 0, "cancel discards sample before remaining sources");
        }
        var pending = new TaskCompletionSource<int?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var concurrent = new MachineCollectorLab(_ => pending.Task, _ => Value(2), _ => Value(3));
        var first = concurrent.CollectAsync(default);
        bool denied = await ThrowsAsync<InvalidOperationException>(() => concurrent.CollectAsync(default));
        pending.SetResult(1);
        check(denied && await first == new MonitoringReading(1,2,3), "overlapping collection denied");
        check(await concurrent.CollectAsync(default) == new MonitoringReading(1,2,3), "next cycle admitted after completion");
        Console.WriteLine("SVC-02B machine collector lab: 8 tests passed.");
    }

    private static MonitoringSample Sample(long seq, int seconds, MonitoringOutcome outcome = MonitoringOutcome.Complete, MonitoringReading? reading = null)
        => new(seq, Origin.AddSeconds(seconds), Origin.AddSeconds(seconds + 1), TimeSpan.FromSeconds(1), outcome,
            outcome == MonitoringOutcome.Complete ? reading ?? new(0,20,40) : reading);
    public static void History()
    {
        var check = Ledger(10);
        var retention = TimeSpan.FromMinutes(1);
        var h = new MonitoringHistoryLab(2, retention);
        var now = Origin.AddSeconds(10);
        check(Throws<ArgumentOutOfRangeException>(() => _ = new MonitoringHistoryLab(0, retention)) && Throws<ArgumentOutOfRangeException>(() => _ = new MonitoringHistoryLab(1, TimeSpan.Zero)), "bounded retention configuration");
        check(h.TryAppend(Sample(1,0), now) && h.Snapshot(now)[0] is { Schema: 1, Assessment.Cpu.Value: 0 }, "complete sample projected with zero");
        var partial = Sample(2,2,MonitoringOutcome.Partial,new(null,85,0));
        check(h.TryAppend(partial, now) && h.Snapshot(now)[1].Assessment is { Coverage: "parcial", KnownState: "critico" }, "partial retains known severity");
        var detached = h.Snapshot(now);
        check(!h.TryAppend(Sample(3,4,MonitoringOutcome.Partial,new(1,2,3)),now) && !h.TryAppend(Sample(3,4,MonitoringOutcome.Failed,new(1,2,3)),now) && h.Snapshot(now).Count == 2, "contradictory evidence denied without mutation");
        check(h.TryAppend(Sample(3,4,MonitoringOutcome.Failed),now) && h.Snapshot(now).Select(x => x.Sample.Sequence).SequenceEqual(new long[]{2,3}) && h.Snapshot(now)[1].Assessment is null, "capacity evicts oldest and failure has no assessment");
        check(detached.Count == 2 && detached[0].Sample.Sequence == 1, "snapshots detached");
        check(!h.TryAppend(Sample(2,6),now) && !h.TryAppend(Sample(4,3),now) && !h.TryAppend(Sample(4,20),now), "replay overlap and future sample denied");
        check(!h.TryAppend(Sample(4,6),Origin.AddSeconds(9)) && Throws<ArgumentOutOfRangeException>(() => h.Snapshot(Origin.AddSeconds(9))), "clock rollback denied");
        var later = Origin.AddSeconds(65);
        check(h.Snapshot(later).Count == 0 && !h.TryAppend(Sample(3,64),later) && !h.TryAppend(Sample(4,4),later), "expiry boundary and replay watermark retained");
        check(h.TryAppend(Sample(5,65),Origin.AddSeconds(66)) && !JsonSerializer.Serialize(h.Snapshot(Origin.AddSeconds(66))).Contains("Usuario"), "new sequence after expiry and minimized projection");
        Console.WriteLine("SVC-05A monitoring history lab: 10 tests passed.");
    }
    public static void Policy()
    {
        var check = Ledger(6);
        var p = MonitoringPolicy.Default;
        check(p.Interval.TotalSeconds == 60 && p.Timeout.TotalSeconds == 20 && p.MaximumBackoff.TotalSeconds == 300, "default policy matches architecture");
        check(Throws<ArgumentOutOfRangeException>(() => _ = new MonitoringPolicy(TimeSpan.Zero,p.Timeout,p.MaximumBackoff)) && Throws<ArgumentOutOfRangeException>(() => _ = new MonitoringPolicy(p.Interval,p.Interval + p.Timeout,p.MaximumBackoff)), "invalid interval and timeout rejected");
        check(Throws<ArgumentOutOfRangeException>(() => _ = new MonitoringPolicy(p.Interval,p.Timeout,TimeSpan.FromSeconds(59))) && Throws<ArgumentOutOfRangeException>(() => _ = new MonitoringPolicy(p.Interval,p.Timeout,TimeSpan.FromSeconds(301))), "invalid backoff rejected");
        var next = p.Interval;
        var delays = new List<double>();
        foreach (var outcome in new[]{MonitoringOutcome.Partial,MonitoringOutcome.Unavailable,MonitoringOutcome.Failed,MonitoringOutcome.TimedOut}) { next = p.NextDelay(next,outcome); delays.Add(next.TotalSeconds); }
        check(delays.SequenceEqual(new double[]{120,240,300,300}), "degraded outcomes back off with cap");
        check(p.NextDelay(next,MonitoringOutcome.Complete) == p.Interval, "complete cycle resets delay");
        check(Throws<ArgumentOutOfRangeException>(() => p.NextDelay(next,MonitoringOutcome.Cancelled)) && Throws<ArgumentOutOfRangeException>(() => p.NextDelay(next,(MonitoringOutcome)99)) && Throws<ArgumentOutOfRangeException>(() => p.NextDelay(TimeSpan.Zero,MonitoringOutcome.Complete)), "cancelled unknown and invalid delay denied");
        Console.WriteLine("SVC-06A monitoring policy: 6 tests passed.");
    }
}
