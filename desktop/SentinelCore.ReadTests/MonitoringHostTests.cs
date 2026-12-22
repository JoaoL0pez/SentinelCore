using SentinelCore.Core;

namespace SentinelCore.ReadTests;

internal static class MonitoringHostTests
{
    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        public override long GetTimestamp() => 0;
    }
    private static Task<int?> Value(int? value) => Task.FromResult(value);
    private static bool Throws<T>(Action action) where T : Exception
    { try { action(); return false; } catch (T) { return true; } }
    private static async Task<bool> ThrowsAsync<T>(Func<Task> action) where T : Exception
    { try { await action(); return false; } catch (T) { return true; } }

    public static async Task RunAsync()
    {
        int n = 0, calls = 0;
        void Check(bool ok, string label)
        { if (!ok) throw new Exception("FAIL: " + label); Console.WriteLine($"PASS: {++n:00}/08 {label}"); }
        var clock = new Clock();
        var settings = MonitoringSettings.Default;
        var limits = MonitoringPolicyLimits.ProductBounds;
        Func<CancellationToken, Task<int?>> cpu = _ => Value(++calls);
        Func<TimeSpan, CancellationToken, Task> noDelay = (_, _) => throw new Exception("unexpected delay");
        MonitoringHostLab Create(Func<CancellationToken, Task<int?>> source, Func<TimeSpan, CancellationToken, Task> wait)
            => new(source, _ => Value(90), _ => Value(5), clock, wait, settings, limits);
        Check(Throws<ArgumentOutOfRangeException>(() => _ = new MonitoringHostLab(cpu, cpu, cpu, clock,
            noDelay, settings with { IntervalSeconds = 0 }, limits)) && calls == 0, "invalid policy rejected before collection");
        var pre = Create(cpu, noDelay);
        Check(pre.Observe() == new MonitoringHostObservation(MonitoringHostPhase.Created, null, null)
            && Throws<InvalidOperationException>(() => pre.ExportStoppedCheckpoint()) && calls == 0, "construction has no collection or checkpoint");
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        await pre.RunAsync(cancelled.Token);
        Check(pre.Observe().Phase == MonitoringHostPhase.Stopped && calls == 0
            && pre.ExportStoppedCheckpoint().Length > 0, "pre cancelled lifetime stops without reading");
        Check(await ThrowsAsync<InvalidOperationException>(() => pre.RunAsync(default)), "host cannot restart");

        using var stop = new CancellationTokenSource();
        var entered = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        MonitoringHostLab? host = null;
        int cycles = 0;
        bool waitingAccepted = false;
        host = Create(async _ => {
            if (++cycles == 2) { entered.TrySetResult(true); await release.Task; }
            return 0;
        }, (_, _) => {
            var view = host!.Observe();
            waitingAccepted = view is { Phase: MonitoringHostPhase.Running, WorkerPhase: MonitoringPhase.Waiting,
                LastObserved: { Sequence: 1, Outcome: MonitoringOutcome.Complete, Reading.CpuPercent: 0 } };
            return Task.CompletedTask;
        });
        var run = host.RunAsync(stop.Token);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Check(waitingAccepted && host.Observe() is { Phase: MonitoringHostPhase.Running,
            WorkerPhase: MonitoringPhase.Collecting, LastObserved: null }, "accepted observation hidden during next collection");
        Check(await ThrowsAsync<InvalidOperationException>(() => host.RunAsync(default))
            && Throws<InvalidOperationException>(() => host.ExportStoppedCheckpoint()), "concurrent run and checkpoint denied");
        stop.Cancel();
        bool pending = host.Observe() is { Phase: MonitoringHostPhase.Stopping, LastObserved: null } && !run.IsCompleted;
        release.TrySetResult(true);
        await run.WaitAsync(TimeSpan.FromSeconds(5));
        Check(pending && cycles == 2 && host.Observe() is { Phase: MonitoringHostPhase.Stopped, LastObserved: null }
            && MonitoringDataLab.RestoreCheckpoint(host.ExportStoppedCheckpoint(), settings, clock.GetUtcNow())
                ?.Snapshot(clock.GetUtcNow()) is { Count: 2 } records
            && records[0].Sample is { Sequence: 1, Outcome: MonitoringOutcome.Complete }
            && records[1].Sample is { Sequence: 2, Outcome: MonitoringOutcome.Cancelled, Reading: null },
            "stop waits for active source and exports only after termination");
        var fault = Create(_ => Value(0), (_, _) => throw new InvalidOperationException("fixture failure"));
        Check(await ThrowsAsync<InvalidOperationException>(() => fault.RunAsync(default))
            && fault.Observe() is { Phase: MonitoringHostPhase.Faulted, LastObserved: null }
            && Throws<InvalidOperationException>(() => fault.ExportStoppedCheckpoint()), "fault blocks checkpoint and hides observation");
        Console.WriteLine("SVC-01C host lifecycle lab: 8 tests passed.");
    }
}
