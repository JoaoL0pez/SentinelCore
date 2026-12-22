using SentinelCore.Core;
using SentinelCore.MachineRead;
using static SentinelCore.ReadTests.MonitoringProcessTests;

namespace SentinelCore.ReadTests;

internal static class ServiceExecutableTests
{
    internal static async Task RunAsync()
    {
        int n = 0;
        void Check(bool ok, string label)
        { if (!ok) throw new Exception("FAIL: " + label); Console.WriteLine($"PASS: {++n:00}/07 {label}"); }
        Check(await Scenario((p,t) => Finish(p,3,t), []), "dedicated executable defaults to refusal");
        Check(await Scenario((p,t) => Finish(p,3,t), ["--unknown"]), "unknown mode refused");
        Check(await Scenario((p,t) => Finish(p,3,t), ["--monitoring-lab-child", "extra"]), "additional arguments refused");
        int reads = 0;
        bool partial = false;
        Dictionary<string,object?>? Fake(string query,string[] fields)
        {
            reads++;
            if (query.Contains("PerfOS")) return new() { ["PercentProcessorTime"] = 0ul };
            if (query.Contains("OperatingSystem")) return partial ? throw new UnauthorizedAccessException() :
                new() { ["TotalVisibleMemorySize"] = 1000ul, ["FreePhysicalMemory"] = 500ul };
            if (query.Contains("LogicalDisk")) return new() { ["Size"] = 100ul, ["FreeSpace"] = 25ul };
            throw new InvalidOperationException();
        }
        WindowsMachineProvider Provider() => new(Fake,"C:");
        var sample = await MachineSessionProbe.RunAsync(Provider(), TimeProvider.System, CancellationToken.None);
        Check(reads == 3 && sample is { Sequence: 1, Outcome: MonitoringOutcome.Complete,
            Reading: { CpuPercent: 0, RamPercent: 50, DiskFreePercent: 25 } }, "single bound session returns one complete record");
        reads = 0; partial = true;
        sample = await MachineSessionProbe.RunAsync(Provider(), TimeProvider.System, CancellationToken.None);
        Check(reads == 3 && sample is { Sequence: 1, Outcome: MonitoringOutcome.Partial,
            Reading: { CpuPercent: 0, RamPercent: null, DiskFreePercent: 25 } }, "partial record preserves known values");
        reads = 0;
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        bool refused = false;
        try { await MachineSessionProbe.RunAsync(Provider(), TimeProvider.System, cancelled.Token); }
        catch (OperationCanceledException) { refused = true; }
        Check(refused && reads == 0, "pre cancelled probe does not read");
        using var activeStop = new CancellationTokenSource();
        refused = false;
        var interrupted = new WindowsMachineProvider((q,f) => { var value = Fake(q,f); activeStop.Cancel(); return value; },"C:");
        try { await MachineSessionProbe.RunAsync(interrupted, TimeProvider.System, activeStop.Token); }
        catch (OperationCanceledException) { refused = true; }
        Check(refused && reads == 1, "active cancellation publishes no result or later query");
        Console.WriteLine("SVC-01G/02H dedicated service lab: 7 tests passed.");
    }
}
