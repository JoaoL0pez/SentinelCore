using SentinelCore.Core;

namespace SentinelCore.ReadTests;

internal static class MonitoringLoopLabTests
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan Maximum = TimeSpan.FromSeconds(300);
    private sealed class Clock : TimeProvider
    {
        internal ManualTimer? Timer;
        public override DateTimeOffset GetUtcNow() => new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        public override long GetTimestamp() => 0;
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
            => Timer = new(callback, state);
    }
    private sealed class ManualTimer(TimerCallback callback, object? state) : ITimer
    {
        private bool disposed;
        public bool Change(TimeSpan dueTime, TimeSpan period) => !disposed;
        public void Fire() { if (!disposed) callback(state); }
        public void Dispose() => disposed = true;
        public ValueTask DisposeAsync() { Dispose(); return ValueTask.CompletedTask; }
    }
    private static Task<MonitoringReading?> Reading(int? a = 0, int? b = 40, int? c = 80) => Task.FromResult<MonitoringReading?>(new(a,b,c));
    private static MonitoringLoopLab Loop(Func<CancellationToken, Task<MonitoringReading?>> collect,
        Func<TimeSpan, CancellationToken, Task> delay, Clock? clock = null) => new(collect, clock ?? new(), delay, Interval, Timeout, Maximum);
    private static Task NoDelay(TimeSpan _, CancellationToken __) => throw new Exception("Unexpected delay");
    public static async Task RunAsync()
    {
        int count = 0;
        void Check(bool ok, string name)
        {
            if (!ok) throw new Exception("FAIL: " + name);
            Console.WriteLine($"PASS: {++count:00}/10 {name}");
        }
        bool invalid = false;
        try { _ = new MonitoringLoopLab(_ => Reading(), new Clock(), NoDelay, Interval, Interval + Timeout, Maximum); }
        catch (ArgumentOutOfRangeException) { invalid = true; }
        Check(invalid, "bounded configuration");
        using (var stop = new CancellationTokenSource())
        {
            stop.Cancel(); int calls = 0;
            var loop = Loop(_ => { calls++; return Reading(); }, NoDelay);
            await loop.RunAsync(stop.Token);
            Check(calls == 0 && loop.State == new MonitoringState(MonitoringPhase.Stopped, null), "pre cancelled does not collect");
        }
        using (var stop = new CancellationTokenSource())
        {
            MonitoringLoopLab? loop = null; MonitoringState? waiting = null;
            loop = Loop(_ => Reading(), (d, _) => { waiting = loop!.State; stop.Cancel(); return Task.CompletedTask; });
            await loop.RunAsync(stop.Token);
            var sample = waiting?.LastCompleted;
            Check(waiting?.Phase == MonitoringPhase.Waiting && sample is { Sequence: 1, Outcome: MonitoringOutcome.Complete, Reading.CpuPercent: 0 }
                && sample.StartedUtc.Offset == TimeSpan.Zero, "complete sample preserves zero and UTC");
        }
        using (var stop = new CancellationTokenSource())
        {
            var loop = Loop(_ => Reading(-1, 40, 101), (_, _) => { stop.Cancel(); return Task.CompletedTask; });
            await loop.RunAsync(stop.Token);
            Check(loop.State.LastCompleted is { Outcome: MonitoringOutcome.Partial, Reading: { CpuPercent: null, RamPercent: 40, DiskFreePercent: null } }, "invalid metrics remain unknown");
        }
        using (var stop = new CancellationTokenSource())
        {
            var loop = Loop(_ => Reading(null,null,null), (_, _) => { stop.Cancel(); return Task.CompletedTask; });
            await loop.RunAsync(stop.Token);
            Check(loop.State.LastCompleted is { Outcome: MonitoringOutcome.Unavailable, Reading: null }, "empty sample is unavailable");
        }
        using (var stop = new CancellationTokenSource())
        {
            int calls = 0; var outcomes = new List<MonitoringSample>(); MonitoringLoopLab? loop = null;
            loop = Loop(_ => ++calls == 2 ? throw new UnauthorizedAccessException("private") : Reading(), (_, _) =>
            { outcomes.Add(loop!.State.LastCompleted!); if (calls == 3) stop.Cancel(); return Task.CompletedTask; });
            await loop.RunAsync(stop.Token);
            Check(outcomes.Count == 3 && outcomes[0].Reading is not null && outcomes[1] is { Outcome: MonitoringOutcome.Failed, Reading: null }
                && outcomes[2] is { Sequence: 3, Outcome: MonitoringOutcome.Complete }, "failure clears reading and recovers");
        }
        using (var stop = new CancellationTokenSource())
        {
            int calls = 0; var delays = new List<TimeSpan>();
            var loop = Loop(_ => ++calls <= 4 ? Reading(null,null,null) : Reading(), (d, _) =>
            { delays.Add(d); if (calls == 5) stop.Cancel(); return Task.CompletedTask; });
            await loop.RunAsync(stop.Token);
            Check(delays.Select(d => d.TotalSeconds).SequenceEqual(new double[] {120,240,300,300,60}), "backoff capped and reset after success");
        }
        using (var stop = new CancellationTokenSource())
        {
            var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var loop = Loop(_ => Reading(), (_, token) => { entered.SetResult(); return Task.Delay(System.Threading.Timeout.InfiniteTimeSpan, token); });
            var run = loop.RunAsync(stop.Token); await entered.Task.WaitAsync(TimeSpan.FromSeconds(5)); stop.Cancel();
            await run.WaitAsync(TimeSpan.FromSeconds(5));
            Check(loop.State is { Phase: MonitoringPhase.Stopped, LastCompleted.Outcome: MonitoringOutcome.Complete }, "stop interrupts waiting");
        }
        using (var stop = new CancellationTokenSource())
        {
            var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var loop = Loop(async token => { entered.SetResult(); await Task.Delay(System.Threading.Timeout.InfiniteTimeSpan, token); return new(1,2,3); }, NoDelay);
            var run = loop.RunAsync(stop.Token); await entered.Task.WaitAsync(TimeSpan.FromSeconds(5)); stop.Cancel();
            await run.WaitAsync(TimeSpan.FromSeconds(5));
            Check(loop.State.LastCompleted is { Outcome: MonitoringOutcome.Cancelled, Reading: null }, "stop cancels active sample without data");
        }
        using (var stop = new CancellationTokenSource())
        {
            var clock = new Clock(); int calls = 0; CancellationToken observed = default;
            var release = new TaskCompletionSource<MonitoringReading?>(TaskCreationOptions.RunContinuationsAsynchronously);
            var loop = Loop(token => { calls++; observed = token; return release.Task; }, (_, _) => { stop.Cancel(); return Task.CompletedTask; }, clock);
            var run = loop.RunAsync(stop.Token); clock.Timer!.Fire();
            bool single = false; try { await loop.RunAsync(stop.Token); } catch (InvalidOperationException) { single = true; }
            bool blocked = calls == 1 && !run.IsCompleted && observed.IsCancellationRequested;
            release.SetResult(new(1,2,3)); await run.WaitAsync(TimeSpan.FromSeconds(5));
            Check(single && blocked && calls == 1 && loop.State.LastCompleted is { Outcome: MonitoringOutcome.TimedOut, Reading: null }, "deadline discards late data and forbids overlap");
        }
        Console.WriteLine("SVC-01B monitoring lab: 10 tests passed.");
    }
}
