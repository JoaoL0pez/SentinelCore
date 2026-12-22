using SentinelCore.Core;

namespace SentinelCore.ReadTests;

internal static class ServiceCompositionTests
{
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
        public override long GetTimestamp() => 0;
    }
    private static bool Throws<T>(Action action) where T : Exception
    { try { action(); return false; } catch (T) { return true; } }
    private static async Task<bool> ThrowsAsync<T>(Func<Task> action) where T : Exception
    { try { await action(); return false; } catch (T) { return true; } }

    public static async Task RunAsync()
    {
        int n = 0;
        void Check(bool ok, string label)
        { if (!ok) throw new Exception("FAIL: " + label); Console.WriteLine($"PASS: {++n:00}/12 {label}"); }
        var clock = new Clock();
        var settings = MonitoringSettings.Default with { Capacity = 2, RetentionMinutes = 1 };
        var limits = MonitoringPolicyLimits.ProductBounds;
        var runtime = new MonitoringRuntimeLab(settings, limits, clock);
        int reads = 0;
        Task<int?> Cpu(CancellationToken _) => Task.FromResult<int?>(++reads == 1 ? 0 : 30);
        MonitoringHostLab Open(MonitoringRuntimeLab owner) => owner.Open(Cpu, _ => Task.FromResult<int?>(50),
            _ => Task.FromResult<int?>(25), (_, token) => Task.Delay(Timeout.InfiniteTimeSpan, token));
        var host = Open(runtime);
        var foreign = Open(new MonitoringRuntimeLab(settings, limits, clock));
        Check(reads == 0 && runtime.InspectCopies() is { Current: null, Previous: null } &&
            runtime.PublishStopped(host) == RuntimeLabPublication.NotStopped &&
            runtime.PublishStopped(foreign) == RuntimeLabPublication.NotOwned &&
            Throws<InvalidOperationException>(() => Open(runtime)), "exclusive host ownership before collection");
        var client = new IpcLabPeerIdentity("S-1-5-21-100-200-300-1001", "S-1-5-5-1-2", 1, 100,
            Guid.Parse("11111111-1111-1111-1111-111111111111"));
        var service = new ServiceLabIdentity("S-1-5-19", "S-1-5-80-1-2-3-4-5", 0, 101,
            Guid.Parse("22222222-2222-2222-2222-222222222222"));
        var c = new IpcLabPeerEvidence(client, true, true, true, true, true);
        var s = new ServiceLabEvidence(service, true, true, true, true, true, true, true);
        var req = new IpcRequest(Guid.Parse("f2bcac47-90bd-4cf7-8418-3e1c23456789"), IpcOperation.GetStatus);
        Task<ServiceLabReadResult?> Exchange(ServiceReadChannelLab channel, Stream input, Stream output,
            bool authorized = true, CancellationToken token = default) =>
            channel.ExchangeAsync(input, output, client, service, c, s, authorized, token);
        async Task<ServiceLabReadResult?> Query(MonitoringHostLab target, IpcRequest request)
        {
            using var input = new MemoryStream(IpcContract.EncodeRequest(request));
            using var output = new MemoryStream();
            var result = await Exchange(new(target), input, output);
            output.Position = 0;
            var envelope = await IpcFrameStream.ReadResponseAsync(output, request);
            if (result?.Envelope != envelope || output.Position != output.Length) throw new Exception("Invalid fixture envelope");
            return result;
        }
        using (var input = new MemoryStream(IpcContract.EncodeRequest(req)))
        using (var output = new MemoryStream())
        {
            var denied = new ServiceReadChannelLab(host);
            Check(await Exchange(denied,input,output,false) is null && input.Position == 0 && output.Length == 0 &&
                await ThrowsAsync<InvalidOperationException>(() => Exchange(denied,input,output)), "denial precedes stream read and consumes channel");
        }
        Check(await Query(host,req) is { Envelope.Status: IpcResponseStatus.Unavailable,
            Observation: { Phase: MonitoringHostPhase.Created, LastObserved: null } }, "created host has no current reading");
        using var stop = new CancellationTokenSource();
        var running = host.RunAsync(stop.Token);
        try
        {
            Check(await Query(host,req) is { Envelope.Status: IpcResponseStatus.Simulated,
                Observation.LastObserved: { Sequence: 1, Reading.CpuPercent: 0 } }, "correlated status observes accepted fixture sample");
            Check(await Query(host,req with { Operation = IpcOperation.GetCapabilities }) is
                { Envelope.Status: IpcResponseStatus.Simulated, Observation: null }, "capabilities never carry monitoring observation");
            using var bad = new MemoryStream(IpcContract.EncodeRequest(req)[..^1]);
            using var empty = new MemoryStream();
            var broken = new ServiceReadChannelLab(host);
            using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
            Check(await ThrowsAsync<EndOfStreamException>(() => Exchange(broken,bad,empty)) && empty.Length == 0 &&
                await ThrowsAsync<InvalidOperationException>(() => Exchange(broken,bad,empty)) &&
                await ThrowsAsync<OperationCanceledException>(() => Exchange(new(host),bad,empty,true,cancelled.Token)),
                "truncation and cancellation cannot confirm response");
        }
        finally { stop.Cancel(); await running.WaitAsync(TimeSpan.FromSeconds(5)); }
        Check(await Query(host,req) is { Envelope.Status: IpcResponseStatus.Unavailable, Observation.LastObserved: null } &&
            runtime.PublishStopped(host) == RuntimeLabPublication.Published &&
            runtime.InspectCopies() is { Current.Generation: 1, Previous: null } &&
            runtime.PublishStopped(host) == RuntimeLabPublication.NotOwned, "terminal publication occurs once and hides live data");
        var detached = runtime.InspectCopies(); detached.Current!.Bytes[0] = 0;
        var next = Open(runtime);
        Check(next.Observe() is { Phase: MonitoringHostPhase.Created, LastObserved: null } &&
            runtime.InspectCopies().Current!.Bytes[0] == (byte)'{', "recovery uses own detached store and no stale observation");
        using var stop2 = new CancellationTokenSource();
        var running2 = next.RunAsync(stop2.Token);
        try { Check(await Query(next,req) is { Observation.LastObserved: { Sequence: 2, Reading.CpuPercent: 30 } }, "recovered host resumes next sequence"); }
        finally { stop2.Cancel(); await running2.WaitAsync(TimeSpan.FromSeconds(5)); }
        Check(runtime.PublishStopped(next) == RuntimeLabPublication.Published &&
            runtime.InspectCopies() is { Current.Generation: 2, Previous.Generation: 1 }, "second publication preserves previous generation");
        var noNew = Open(runtime);
        await noNew.RunAsync(stop2.Token);
        Check(runtime.PublishStopped(noNew) == RuntimeLabPublication.NoNewSample &&
            runtime.InspectCopies() is { Current.Generation: 2, Previous.Generation: 1 }, "no new sample preserves generations");
        var fault = runtime.Open(Cpu, _ => Task.FromResult<int?>(50), _ => Task.FromResult<int?>(25),
            (_, _) => throw new InvalidOperationException("fixture failure"));
        bool faulted = await ThrowsAsync<InvalidOperationException>(() => fault.RunAsync(default));
        var fresh = new MonitoringRuntimeLab(settings, limits, clock);
        var first = Open(fresh); await first.RunAsync(stop2.Token);
        bool emptyPreserved = fresh.PublishStopped(first) == RuntimeLabPublication.NoNewSample && fresh.InspectCopies().Current is null;
        // Test clock rollback on a different runtime with a known checkpoint.
        using var stopped = new CancellationTokenSource();
        var once = new MonitoringRuntimeLab(settings, limits, clock);
        var r2 = once.Open(Cpu, _ => Task.FromResult<int?>(50), _ => Task.FromResult<int?>(25), (_, _) => { stopped.Cancel(); return Task.CompletedTask; });
        await r2.RunAsync(stopped.Token);
        bool committed = once.PublishStopped(r2) == RuntimeLabPublication.Published;
        clock.Now = clock.Now.AddSeconds(-1);
        Check(faulted && runtime.PublishStopped(fault) == RuntimeLabPublication.Blocked &&
            Throws<InvalidOperationException>(() => Open(runtime)) && emptyPreserved && committed &&
            Throws<InvalidOperationException>(() => Open(once)) && once.InspectCopies().Current?.Generation == 1,
            "fault and clock rollback block recovery without fallback");
        Console.WriteLine("SVC-03C/05I/01F service composition lab: 12 tests passed.");
    }
}
