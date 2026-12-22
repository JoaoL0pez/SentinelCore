using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class SecurityTimingTests
{
    internal static async Task RunAsync()
    {
        int count = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++count:00}/06 {label}");
        }
        long clock = 0;
        var observation = ReadSecurity.Observe(p => { clock += p == 4 ? 10 : 20; return (0, 0); },
            () => { clock += 50; return 1u; }, CancellationToken.None, () => clock);
        Check(observation.Sample.Antivirus == 0 && observation.Sample.Firewall == 0 && observation.Sample.BitLocker == true,
            "security values unchanged");
        Check(observation.Timings.SequenceEqual(new[] { new SecuritySourceTiming("wsc_antivirus", "retornou", 10),
            new SecuritySourceTiming("wsc_firewall", "retornou", 20), new SecuritySourceTiming("bitlocker", "retornou", 50) }),
            "three ordered provider timings");
        var denied = ReadSecurity.Observe(p => p == 4 ? throw new UnauthorizedAccessException() : (1, 0),
            () => null, CancellationToken.None, () => clock);
        Check(denied.Sample.Antivirus is null && denied.Sample.Firewall is null && denied.Sample.BitLocker is null &&
            denied.Timings[0].Estado == "falha" && denied.Timings[1].Estado == "retornou" && denied.Timings[2].DuracaoMs == 0,
            "failure and unknown remain distinct");
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        bool cancellation = false;
        try { ReadSecurity.Observe(_ => throw new Exception("unexpected"), () => throw new Exception("unexpected"), cancelled.Token, () => clock); }
        catch (OperationCanceledException) { cancellation = true; }
        Check(cancellation, "pre cancellation avoids all provider calls");
        async Task<PortableTimingReport> Report(SecuritySourceTiming[] details, bool failed = false)
        {
            long time = 0;
            var timing = new PortableCycleTiming(() => time);
            try { await timing.MeasureAsync("security", () => { time = 100; return failed ? Task.FromException<int>(new TimeoutException()) : Task.FromResult(1); }); }
            catch (TimeoutException) { }
            time = 110;
            return timing.Complete("manual", failed, details);
        }
        var report = await Report(observation.Timings);
        Check(report.Schema == 3 && report.DuracaoMs == 110 && report.ForaDosColetoresMs == 10 &&
            report.DetalhesSeguranca is not null && report.DetalhesSeguranca.SequenceEqual(observation.Timings) &&
            !ReferenceEquals(report.DetalhesSeguranca, observation.Timings), "nested timings not double counted");
        Check((await Report(observation.Timings, true)).DetalhesSeguranca is null &&
            (await Report([new("bitlocker", "retornou", 200)])).DetalhesSeguranca is null,
            "failed or inconsistent nested evidence omitted");
        Console.WriteLine("DESK-08J security timing: 6 tests passed.");
    }
}
