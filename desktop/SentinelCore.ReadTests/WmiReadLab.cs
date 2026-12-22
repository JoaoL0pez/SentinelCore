using System.Diagnostics;
using System.Security.Principal;
using System.Text.Json;
using SentinelCore.Core;
using SentinelCore.MachineRead;

namespace SentinelCore.ReadTests;

// Explicit, one-shot VM exercise; never called by the automated suite.
internal static class WmiReadLab
{
    internal static async Task<int> RunAsync()
    {
        if (!OperatingSystem.IsWindows() || Process.GetCurrentProcess().SessionId == 0)
            return 3;
        using var identity = WindowsIdentity.GetCurrent();
        if (identity.IsSystem || new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
            return 3;
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        ConsoleCancelEventHandler handler = (_, e) => { e.Cancel = true; cancellation.Cancel(); };
        Console.CancelKeyPress += handler;
        var elapsed = Stopwatch.StartNew();
        var started = DateTimeOffset.UtcNow;
        try
        {
            var reading = await WindowsMachineProvider.Local().CollectAsync(cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            return Publish(reading, started, elapsed.ElapsedMilliseconds, false);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            return Publish(null, started, elapsed.ElapsedMilliseconds, true);
        }
        finally { Console.CancelKeyPress -= handler; }
    }

    private static int Publish(MonitoringReading? reading, DateTimeOffset started, long durationMs, bool cancelled)
    {
        int coverage = cancelled || reading is null ? 0 : new int?[] {
            reading.CpuPercent, reading.RamPercent, reading.DiskFreePercent }.Count(v => v.HasValue);
        string status = cancelled ? "cancelled" : coverage == 3 ? "complete" : coverage == 0 ? "unavailable" : "partial";
        Console.WriteLine(JsonSerializer.Serialize(new {
            schema = 1, source = "local-wmi-lab", startedUtc = started, durationMs, status, coverage,
            cpuPercent = cancelled ? null : reading?.CpuPercent,
            ramPercent = cancelled ? null : reading?.RamPercent,
            diskFreePercent = cancelled ? null : reading?.DiskFreePercent
        }));
        return cancelled ? 2 : coverage == 3 ? 0 : 4;
    }
}
