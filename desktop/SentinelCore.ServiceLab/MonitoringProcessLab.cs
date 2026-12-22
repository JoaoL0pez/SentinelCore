using SentinelCore.Core;

namespace SentinelCore.ServiceLab;

// SVC-01D/E: finite synthetic worker in a dedicated executable; synthetic entry only.
// Inherited standard streams are a lab control channel, NOT authenticated IPC.
internal static class MonitoringProcessLab
{
    internal const byte Start = 0x51, Stop = 0x52, First = 0x61, Second = 0x62, Terminal = 0x63;
    internal const int Disconnected = 2, Invalid = 3, Failed = 4;

    internal static async Task<int> RunChildAsync()
    {
        if (!Console.IsInputRedirected || !Console.IsOutputRedirected || !Console.IsErrorRedirected) return Invalid;
        try
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(deadline.Token);
            using var input = Console.OpenStandardInput();
            using var output = Console.OpenStandardOutput();
            async Task<int> ReadCommandAsync()
            {
                var data = new byte[1];
                int count = await input.ReadAsync(data.AsMemory(), deadline.Token).AsTask().WaitAsync(deadline.Token);
                return count == 0 ? -1 : data[0];
            }
            async Task EmitAsync(byte value)
            {
                await output.WriteAsync(new byte[] { value }, deadline.Token).AsTask().WaitAsync(deadline.Token);
                await output.FlushAsync(deadline.Token).WaitAsync(deadline.Token);
            }
            var start = await ReadCommandAsync();
            if (start != Start) return start < 0 ? Disconnected : Invalid;
            var command = ReadCommandAsync();
            var settings = new MonitoringSettings(1, 1, 1, 1, 2, 1);
            var clock = TimeProvider.System;
            int cycles = 0, decision = -2;
            MonitoringHostLab? host = null;
            var runtime = new MonitoringRuntimeLab(settings, MonitoringPolicyLimits.ProductBounds, clock);
            host = runtime.Open(_ => Task.FromResult<int?>(0), _ => Task.FromResult<int?>(50),
                _ => Task.FromResult<int?>(25), async (interval, token) =>
                {
                    var view = host!.Observe();
                    if (++cycles > 2 || view is not { Phase: MonitoringHostPhase.Running,
                        WorkerPhase: MonitoringPhase.Waiting, LastObserved: { Outcome: MonitoringOutcome.Complete,
                        Reading: { CpuPercent: 0, RamPercent: 50, DiskFreePercent: 25 } } } ||
                        view.LastObserved.Sequence != cycles) throw new InvalidOperationException("Invalid fixture observation.");
                    await EmitAsync(cycles == 1 ? First : Second);
                    // First wait uses the actual fixture cadence. Second waits for stop, not a third cycle.
                    if (cycles == 1 && await Task.WhenAny(command, Task.Delay(interval, token)) != command)
                    {
                        token.ThrowIfCancellationRequested();
                        return;
                    }
                    decision = await command.WaitAsync(token);
                    lifetime.Cancel();
                });
            await host.RunAsync(lifetime.Token);
            if (deadline.IsCancellationRequested) return Failed;
            if (decision != Stop) return decision == -1 ? Disconnected : Invalid;
            if (host.Observe() is not { Phase: MonitoringHostPhase.Stopped, LastObserved: null }) return Failed;
            if (runtime.PublishStopped(host) != RuntimeLabPublication.Published) return Failed;
            var published = runtime.InspectCopies().Current;
            if (published is not { Generation: 1 }) return Failed;
            var restored = MonitoringDataLab.RestoreCheckpoint(published.Bytes, settings, clock.GetUtcNow());
            var records = restored?.Snapshot(clock.GetUtcNow());
            if (records is null || records.Count != cycles || cycles is < 1 or > 2 ||
                records.Any(r => r.Sample.Outcome != MonitoringOutcome.Complete) ||
                !records.Select(r => r.Sample.Sequence).SequenceEqual(Enumerable.Range(1, cycles).Select(i => (long)i))) return Failed;
            await EmitAsync(Terminal);
            return 0;
        }
        catch { return Failed; } // no payload, paths, or exception details on the lab channel
    }
}
