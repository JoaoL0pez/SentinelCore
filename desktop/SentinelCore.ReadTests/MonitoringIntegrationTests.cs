using System.Text;
using SentinelCore.Core;

namespace SentinelCore.ReadTests;

internal static class MonitoringIntegrationTests
{
    private static readonly DateTimeOffset Origin = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = Origin;
        public override DateTimeOffset GetUtcNow() => Now;
        public override long GetTimestamp() => 0;
    }
    private static Action<bool,string> Ledger(int total)
    {
        int n = 0;
        return (ok, label) => { if (!ok) throw new Exception("FAIL: " + label); Console.WriteLine($"PASS: {++n:00}/{total:00} {label}"); };
    }
    private static Task<int?> Value(int? value) => Task.FromResult(value);
    private static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text);
    private static string Text(byte[] bytes) => Encoding.UTF8.GetString(bytes);
    private static MonitoringSample Sample(long sequence, int second, MonitoringOutcome outcome, MonitoringReading? reading)
        => new(sequence, Origin.AddSeconds(second), Origin.AddSeconds(second+1), TimeSpan.FromSeconds(1), outcome, reading);
    private static bool Throws<T>(Action action) where T : Exception
    { try { action(); return false; } catch (T) { return true; } }
    private static async Task<bool> ThrowsAsync<T>(Func<Task> action) where T : Exception
    { try { await action(); return false; } catch (T) { return true; } }

    public static async Task SessionAsync()
    {
        var check = Ledger(8);
        var clock = new Clock();
        using var stop = new CancellationTokenSource();
        int calls = 0, delays = 0;
        var collector = new MachineCollectorLab(_ => Value(++calls == 2 ? null : 0), _ => Value(90), _ => Value(5));
        MonitoringSessionLab? session = null;
        bool committedBeforeDelay = true;
        session = new(collector, clock, (_, _) => {
            delays++;
            committedBeforeDelay &= session!.History().Count == Math.Min(delays,2)
                && session.History()[^1].Sample == session.State.LastCompleted;
            clock.Now = clock.Now.AddSeconds(60);
            if (delays == 3) stop.Cancel();
            return Task.CompletedTask;
        }, MonitoringSettings.Default with { Capacity = 2, RetentionMinutes = 60 });
        await session.RunAsync(stop.Token);
        var entries = session.History();
        check(calls == 3 && committedBeforeDelay, "one terminal record before each wait");
        check(entries.Select(x => x.Sample.Sequence).SequenceEqual(new long[]{2,3}), "session retention preserves newest records");
        check(entries[0].Sample.Outcome == MonitoringOutcome.Partial && entries[0].Assessment?.KnownState == "critico", "partial retains adverse assessment");
        check(session.State.Phase == MonitoringPhase.Stopped && session.State.LastCompleted == entries[1].Sample && !session.HistoryRejected, "stop preserves final correlated record");
        check(await ThrowsAsync<InvalidOperationException>(() => session.RunAsync(default)), "session cannot restart sequence");
        using var pre = new CancellationTokenSource(); pre.Cancel();
        var empty = new MonitoringSessionLab(collector, clock, (_, _) => throw new Exception("unexpected"), MonitoringPolicy.Default, 2, TimeSpan.FromHours(1));
        await empty.RunAsync(pre.Token);
        check(empty.History().Count == 0 && empty.State.LastCompleted is null, "pre cancellation produces no record");
        using var active = new CancellationTokenSource();
        var cancelling = new MonitoringSessionLab(new MachineCollectorLab(_ => { active.Cancel(); return Value(2); }, _ => Value(3), _ => Value(4)), clock,
            (_, _) => throw new Exception("unexpected"), MonitoringPolicy.Default, 2, TimeSpan.FromHours(1));
        await cancelling.RunAsync(active.Token);
        check(cancelling.History().Single() is { Sample.Outcome: MonitoringOutcome.Cancelled, Sample.Reading: null, Assessment: null }, "active cancellation recorded without stale data");
        var rollbackClock = new Clock();
        var rejected = new MonitoringSessionLab(new MachineCollectorLab(_ => { rollbackClock.Now = Origin.AddSeconds(-1); return Value(1); }, _ => Value(2), _ => Value(3)), rollbackClock,
            (_, _) => throw new Exception("unexpected"), MonitoringPolicy.Default, 2, TimeSpan.FromHours(1));
        check(await ThrowsAsync<InvalidOperationException>(() => rejected.RunAsync(default)) && rejected.HistoryRejected && rejected.State.Phase == MonitoringPhase.Stopped && rejected.History().Count == 0, "history rejection stops the session explicitly");
        Console.WriteLine("SVC-02C monitoring session lab: 8 tests passed.");
    }

    public static void Archive()
    {
        var check = Ledger(8);
        var settings = MonitoringSettings.Default with { Capacity = 2, RetentionMinutes = 1 };
        var history = new MonitoringHistoryLab(2,TimeSpan.FromMinutes(1));
        var now = Origin.AddSeconds(10);
        history.TryAppend(Sample(1,0,MonitoringOutcome.Complete,new(0,90,5)),now);
        history.TryAppend(Sample(2,2,MonitoringOutcome.Failed,null),now);
        var data = MonitoringDataLab.Export(history,now);
        var restored = MonitoringDataLab.Inspect(data,settings,now);
        check(restored is { Count: 2 } && restored[0].Assessment?.Cpu.Value == 0 && restored[0].Assessment?.KnownState == "critico", "archive roundtrip recomputes assessment");
        check(restored![1].Assessment is null && !Text(data).Contains("Assessment"), "archive does not trust derived state");
        check(MonitoringDataLab.Inspect(Bytes(Text(data).Replace("\"Schema\":1", "\"Schema\":2")),settings,now) is null, "archive rejects unknown schema");
        check(MonitoringDataLab.Inspect(Bytes(Text(data).Replace("\"Sequence\":2", "\"Sequence\":1")),settings,now) is null, "archive rejects duplicate sequence");
        check(MonitoringDataLab.Inspect(Bytes(Text(data).Replace("\"CpuPercent\":0", "\"CpuPercent\":101")),settings,now) is null, "archive rejects invalid metrics");
        check(MonitoringDataLab.Inspect(data,settings,Origin.AddSeconds(65)) is null && MonitoringDataLab.Inspect(data,settings,Origin) is null, "archive rejects expired and future records");
        check(MonitoringDataLab.Inspect(data,settings with { Capacity = 1 },now) is null && MonitoringDataLab.Inspect(new byte[4*1024*1024+1],settings,now) is null, "archive enforces count and byte bounds");
        check(MonitoringDataLab.Inspect(Bytes(Text(data)[..^1]),settings,now) is null && MonitoringDataLab.Inspect(Bytes(Text(data).Replace("\"Schema\":1", "\"Schema\":1,\"Other\":0")),settings,now) is null && history.Snapshot(now).Count == 2, "invalid archive never mutates original history");
        Console.WriteLine("SVC-05B monitoring archive lab: 8 tests passed.");
    }

    public static void Settings()
    {
        var check = Ledger(6);
        var settings = MonitoringSettings.Default;
        var data = MonitoringDataLab.EncodeSettings(settings);
        check(MonitoringDataLab.DecodeSettings(data) == settings && settings.CreatePolicy().Interval.TotalSeconds == 60, "settings roundtrip and defaults");
        check(MonitoringDataLab.DecodeSettings(Bytes(Text(data).Replace("\"Schema\":1", "\"Schema\":2"))) is null, "settings reject unknown schema");
        check(MonitoringDataLab.DecodeSettings(Bytes(Text(data).Replace("\"TimeoutSeconds\":20", "\"TimeoutSeconds\":61"))) is null && Throws<ArgumentOutOfRangeException>(() => MonitoringDataLab.EncodeSettings(settings with { Capacity = 0 })), "settings enforce policy and retention limits");
        check(MonitoringDataLab.DecodeSettings(Bytes(Text(data).Replace("\"Schema\":1", "\"Schema\":1,\"Schema\":1"))) is null && MonitoringDataLab.DecodeSettings(Bytes(Text(data).Replace("\"Schema\":1", "\"Schema\":1,\"Command\":0"))) is null, "settings deny duplicate and additional fields");
        check(MonitoringDataLab.DecodeSettings(Bytes(Text(data).Replace("\"Capacity\":1000,", ""))) is null && MonitoringDataLab.DecodeSettings(Bytes(Text(data).Replace("\"Schema\":1", "\"Schema\":\"1\""))) is null, "settings deny missing and wrong types");
        check(MonitoringDataLab.DecodeSettings(new byte[513]) is null && MonitoringDataLab.DecodeSettings(Bytes(Text(data)+" ")) is null && MonitoringDataLab.DecodeSettings(null) is null, "settings require bounded canonical data");
        Console.WriteLine("SVC-06B monitoring settings lab: 6 tests passed.");
    }
}
