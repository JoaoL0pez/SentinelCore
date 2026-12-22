using System.IO;
using System.Text.Json;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class PortableTimingTests
{
    internal static async Task RunAsync()
    {
        int count = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++count:00}/08 {label}");
        }
        async Task<bool> Reject<TException>(Func<Task> action) where TException : Exception
        {
            try { await action(); return false; }
            catch (Exception ex) when (ex is TException) { return true; }
        }
        long clock = 0;
        var timing = new PortableCycleTiming(() => clock);
        var value = await timing.MeasureAsync("status", () => { clock += 40; return Task.FromResult(17); });
        Check(value == 17 && clock == 40, "return value preserved");
        var timedOut = await Reject<TimeoutException>(() => timing.MeasureAsync<int>("environment", () => { clock += 20; throw new TimeoutException(); }));
        var failed = await Reject<IOException>(() => timing.MeasureAsync<int>("network", () => { clock += 5; throw new IOException(); }));
        var cancelled = await Reject<OperationCanceledException>(() => timing.MeasureAsync<int>("events", () => throw new OperationCanceledException()));
        Check(timedOut && failed && cancelled, "exceptions preserved");
        Check(await Reject<InvalidOperationException>(() => timing.MeasureAsync("foreign", () => Task.FromResult(1))) &&
            await Reject<InvalidOperationException>(() => timing.MeasureAsync("status", () => Task.FromResult(1))), "closed catalogue and duplicates denied");
        var pending = new TaskCompletionSource<int>();
        var inFlight = timing.MeasureAsync("software", () => pending.Task);
        Check(await Reject<InvalidOperationException>(() => timing.MeasureAsync("hardware", () => Task.FromResult(1))) &&
            await Reject<InvalidOperationException>(() => Task.FromResult(timing.Complete("manual", true))), "overlap and premature completion denied");
        clock += 10; pending.SetResult(1); await inFlight;
        clock += 15;
        var report = timing.Complete("manual", true);
        Check(report.Fontes.Length == 10 && report.Fontes[0] == new PortableTimingStage("status", "retornou", 40) &&
            report.Fontes[1].Estado == "timeout" && report.Fontes[3].Estado == "falha" && report.Fontes[6].Estado == "cancelada", "ordered durations and outcomes");
        Check(report.Fontes[2] == new PortableTimingStage("security", "nao_executada", null) && report.Fontes[6].DuracaoMs == 0, "skipped distinct from zero");
        Check(report.DuracaoMs == 90 && report.ForaDosColetoresMs == 15 && report.TempoLimite, "cycle residual and timeout preserved");
        var json = JsonSerializer.Serialize(report);
        Check(!json.Contains("17") && !json.Contains("IOException") && await Reject<InvalidOperationException>(() => timing.MeasureAsync("defender", () => Task.FromResult(1))), "minimized detached terminal observation");
        Console.WriteLine("DESK-08H collector timing: 8 tests passed.");
    }
}
