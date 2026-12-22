using System.Text;
using SentinelCore.Core;

namespace SentinelCore.ReadTests;

internal static class MonitoringRecoveryTests
{
    private static readonly DateTimeOffset Origin = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly MonitoringSettings Settings = MonitoringSettings.Default with { Capacity = 2, RetentionMinutes = 1 };
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = Origin;
        public override DateTimeOffset GetUtcNow() => Now;
        public override long GetTimestamp() => 0;
    }
    private static Action<bool, string> Ledger(int total)
    {
        int n = 0;
        return (ok, label) => { if (!ok) throw new Exception("FAIL: " + label); Console.WriteLine($"PASS: {++n:00}/{total:00} {label}"); };
    }
    private static byte[] Replace(byte[] bytes, string from, string to)
    {
        var text = Encoding.UTF8.GetString(bytes);
        if (!text.Contains(from, StringComparison.Ordinal)) throw new Exception("Missing fixture field.");
        return Encoding.UTF8.GetBytes(text.Replace(from, to, StringComparison.Ordinal));
    }
    private static MonitoringSample Sample(long sequence, int second) => new(sequence, Origin.AddSeconds(second),
        Origin.AddSeconds(second + 1), TimeSpan.FromSeconds(1), MonitoringOutcome.Complete, new(0, 90, 5));
    private static MachineCollectorLab Collector() => new(_ => Task.FromResult<int?>(0), _ => Task.FromResult<int?>(90), _ => Task.FromResult<int?>(5));
    private static bool Throws<T>(Action action) where T : Exception
    { try { action(); return false; } catch (T) { return true; } }

    public static void Checkpoint()
    {
        var check = Ledger(10);
        var history = new MonitoringHistoryLab(2, TimeSpan.FromMinutes(1));
        var now = Origin.AddSeconds(10);
        history.TryAppend(Sample(1, 0), now);
        history.TryAppend(Sample(2, 2), now);
        history.TryAppend(Sample(3, 4), now);
        var bytes = MonitoringDataLab.EncodeCheckpoint(history, now);
        var restored = MonitoringDataLab.RestoreCheckpoint(bytes, Settings, now);
        check(restored is not null && restored.Snapshot(now).Select(x => x.Sample.Sequence).SequenceEqual(new long[] { 2, 3 }), "checkpoint preserves retained sequence");
        check(restored!.Snapshot(now)[0].Assessment?.KnownState == "critico" && restored.Snapshot(now)[0].Assessment?.Cpu.Value == 0, "checkpoint recomputes assessment");
        check(!restored.TryAppend(Sample(3, 8), now) && restored.TryAppend(Sample(4, 8), now), "restored sequence rejects replay");
        var later = Origin.AddSeconds(65);
        var expired = MonitoringDataLab.RestoreCheckpoint(bytes, Settings, later);
        check(expired is not null && expired.Snapshot(later).Count == 0 && !expired.TryAppend(Sample(3, 63), later) && expired.TryAppend(Sample(4, 63), later), "expired checkpoint retains sequence watermark");
        var empty = MonitoringDataLab.EncodeCheckpoint(history, later);
        var emptyRestored = MonitoringDataLab.RestoreCheckpoint(empty, Settings, later);
        check(emptyRestored is not null && !emptyRestored.TryAppend(Sample(3, 63), later) && emptyRestored.TryAppend(Sample(4, 63), later), "empty retained checkpoint preserves last sequence");
        check(MonitoringDataLab.RestoreCheckpoint(bytes, Settings, Origin) is null && MonitoringDataLab.RestoreCheckpoint(bytes, Settings with { Capacity = 3 }, now) is null && MonitoringDataLab.RestoreCheckpoint(bytes, Settings with { RetentionMinutes = 2 }, now) is null, "checkpoint rejects rollback and policy mismatch");
        check(MonitoringDataLab.RestoreCheckpoint(Replace(bytes, "\"LastSequence\":3", "\"LastSequence\":4"), Settings, now) is null && MonitoringDataLab.RestoreCheckpoint(Replace(bytes, "\"LastSequence\":3", "\"LastSequence\":0"), Settings, now) is null, "checkpoint rejects inconsistent sequence");
        check(MonitoringDataLab.RestoreCheckpoint(Replace(bytes, "\"CpuPercent\":0", "\"CpuPercent\":101"), Settings, now) is null && MonitoringDataLab.RestoreCheckpoint(Replace(bytes, "\"Schema\":1", "\"Schema\":2"), Settings, now) is null, "checkpoint rejects invalid sample and schema");
        check(MonitoringDataLab.RestoreCheckpoint(bytes[..^1], Settings, now) is null && MonitoringDataLab.RestoreCheckpoint(new byte[4 * 1024 * 1024 + 1], Settings, now) is null && MonitoringDataLab.RestoreCheckpoint(MonitoringDataLab.Export(history, later), Settings, later) is null, "checkpoint rejects malformed oversized and export data");
        var fresh = new MonitoringHistoryLab(2, TimeSpan.FromMinutes(1));
        var freshBytes = MonitoringDataLab.EncodeCheckpoint(fresh, now);
        var freshRestored = MonitoringDataLab.RestoreCheckpoint(freshBytes, Settings, now);
        check(freshRestored is not null && freshRestored.TryAppend(Sample(1, 8), now) && history.Snapshot(later).Count == 0, "fresh checkpoint and detached recovery");
        Console.WriteLine("SVC-05C monitoring checkpoint lab: 10 tests passed.");
    }

    public static async Task ResumeAsync()
    {
        var check = Ledger(6);
        var clock = new Clock();
        using var stop = new CancellationTokenSource();
        var first = new MonitoringSessionLab(Collector(), clock, (_, _) => { stop.Cancel(); return Task.CompletedTask; }, Settings);
        check(Throws<InvalidOperationException>(() => first.Checkpoint()), "checkpoint requires stopped session");
        await first.RunAsync(stop.Token);
        var data = first.Checkpoint();
        clock.Now = Origin.AddSeconds(65);
        using var stop2 = new CancellationTokenSource();
        var recovered = MonitoringSessionLab.Recover(Collector(), clock, (_, _) => { stop2.Cancel(); return Task.CompletedTask; }, Settings, data);
        check(recovered is not null && recovered.State.LastCompleted is null && recovered.History().Count == 0, "recovery does not publish stale live state");
        await recovered!.RunAsync(stop2.Token);
        check(recovered.State.LastCompleted?.Sequence == 2 && recovered.History().Single().Sample.Sequence == 2, "recovered session resumes next sequence");
        check(first.History().Count == 0 && MonitoringSessionLab.Recover(Collector(), clock, (_, _) => Task.CompletedTask, Settings, data[..^1]) is null, "recovery is detached and rejects corrupt bytes");
        var rejectedClock = new Clock();
        var bad = new MonitoringSessionLab(new MachineCollectorLab(_ => { rejectedClock.Now = Origin.AddSeconds(-1); return Task.FromResult<int?>(1); }, _ => Task.FromResult<int?>(2), _ => Task.FromResult<int?>(3)), rejectedClock, (_, _) => Task.CompletedTask, Settings);
        bool rejected = false;
        try { await bad.RunAsync(default); } catch (InvalidOperationException) { rejected = true; }
        check(rejected && bad.HistoryRejected && Throws<InvalidOperationException>(() => bad.Checkpoint()), "rejected history cannot publish checkpoint");
        clock.Now = Origin;
        var prior = new MonitoringHistoryLab(2, TimeSpan.FromMinutes(1));
        prior.TryAppend(Sample(long.MaxValue - 1, 0), Origin.AddSeconds(1));
        clock.Now = Origin.AddSeconds(1);
        int reads = 0;
        var last = MonitoringSessionLab.Recover(new MachineCollectorLab(_ => { reads++; return Task.FromResult<int?>(0); }, _ => Task.FromResult<int?>(1), _ => Task.FromResult<int?>(2)), clock, (_, _) => Task.CompletedTask, Settings, MonitoringDataLab.EncodeCheckpoint(prior, clock.Now));
        bool overflow = false;
        try { await last!.RunAsync(default); } catch (OverflowException) { overflow = true; }
        check(overflow && reads == 1 && last!.State.LastCompleted?.Sequence == long.MaxValue && last.State.Phase == MonitoringPhase.Stopped, "sequence overflow stops before another collection");
        Console.WriteLine("SVC-02D monitoring recovery lab: 6 tests passed.");
    }

    public static void Limits()
    {
        var check = Ledger(6);
        var limits = new MonitoringPolicyLimits(60, 20, 120, 200, 60);
        var allowed = Settings with { MaximumBackoffSeconds = 120, RetentionMinutes = 60, Capacity = 200 };
        check(MonitoringPolicyLimits.ProductBounds.Allows(MonitoringSettings.Default), "product bounds preserve valid default");
        check(limits.Allows(allowed), "injected policy accepts exact boundaries");
        check(!limits.Allows(allowed with { IntervalSeconds = 59 }) && !limits.Allows(allowed with { TimeoutSeconds = 21 }), "policy denies excessive collection and timeout");
        check(!limits.Allows(allowed with { MaximumBackoffSeconds = 121 }) && !limits.Allows(allowed with { Capacity = 201 }) && !limits.Allows(allowed with { RetentionMinutes = 61 }), "policy denies excess backoff and retention");
        check(!limits.Allows(null) && !limits.Allows(allowed with { Schema = 2 }) && !limits.Allows(allowed with { TimeoutSeconds = 0 }), "policy denies invalid proposed settings");
        check(!(limits with { MaximumCapacity = 0 }).Allows(allowed) && !(limits with { MinimumIntervalSeconds = 121 }).Allows(allowed) && allowed.Capacity == 200, "invalid policy fails closed without clamping");
        Console.WriteLine("SVC-06C monitoring policy limits: 6 tests passed.");
    }
}
