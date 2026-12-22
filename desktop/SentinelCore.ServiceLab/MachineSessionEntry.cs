using System.Diagnostics;
using System.Security.Principal;
using System.Text.Json;
using SentinelCore.Core;
using SentinelCore.MachineRead;

namespace SentinelCore.ServiceLab;

// Manually authorized, isolated VM only. Argument is acknowledgement, not VM attestation.
internal static class MachineSessionEntry
{
    internal static async Task<int> RunAsync()
    {
        try
        {
            if (!OperatingSystem.IsWindows() || Process.GetCurrentProcess().SessionId == 0) return 3;
            using var identity = WindowsIdentity.GetCurrent();
            if (!identity.IsAuthenticated || identity.IsSystem ||
                new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator)) return 3;
            using var stop = new CancellationTokenSource();
            ConsoleCancelEventHandler handler = (_, e) => { e.Cancel = true; stop.Cancel(); };
            Console.CancelKeyPress += handler;
            try
            {
                var sample = await MachineSessionProbe.RunAsync(WindowsMachineProvider.Local(), TimeProvider.System, stop.Token);
                stop.Token.ThrowIfCancellationRequested();
                var reading = sample.Reading;
                Console.WriteLine(JsonSerializer.Serialize(new {
                    schema = 1, source = "machine-session-vm-lab", sequence = sample.Sequence,
                    startedUtc = sample.StartedUtc, finishedUtc = sample.FinishedUtc,
                    durationMs = sample.Elapsed.TotalMilliseconds, outcome = sample.Outcome.ToString(),
                    coverage = new int?[] { reading?.CpuPercent, reading?.RamPercent, reading?.DiskFreePercent }.Count(v => v.HasValue),
                    cpuPercent = reading?.CpuPercent, ramPercent = reading?.RamPercent, diskFreePercent = reading?.DiskFreePercent
                }));
                return sample.Outcome == MonitoringOutcome.Complete ? 0 : 4;
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested) { return 2; }
            finally { Console.CancelKeyPress -= handler; }
        }
        catch { return 5; } // no exception details or raw machine identifiers
    }
}
