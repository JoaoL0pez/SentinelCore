using System.Runtime.InteropServices;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class BitLockerBackoffTests
{
    internal static async Task RunAsync()
    {
        int count = 0, calls = 0, wscCalls = 0;
        long now = 100;
        var backoff = new BitLockerAccessBackoff(() => now);
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++count:00}/08 {label}");
        }
        object? Denied() { calls++; now += 5000; throw new COMException("fixture", unchecked((int)0x80041003)); }
        object? Healthy() { calls++; return 1u; }
        SecurityObservation Observe(Func<object?> source, CancellationToken token = default) => ReadSecurity.Observe(
            _ => { wscCalls++; return (0, 0); }, () => backoff.Read(source, token), token, () => now);
        var first = Observe(Denied);
        Check(calls == 1 && first.Sample.BitLocker is null && first.Timings[2] == new SecuritySourceTiming("bitlocker", "acesso_negado", 5000) &&
            first.Sample.BitLockerReason == "acesso_negado", "explicit denial recorded without health");
        var deniedAt = now;
        now += 1;
        var deferred = Observe(Healthy);
        var finding = ReadSecurity.Evaluate(deferred.Sample).Itens.Single(x => x.Id == "SEC-004");
        Check(calls == 1 && wscCalls == 4 && deferred.Sample.BitLocker is null && finding.Estado == "desconhecido" &&
            deferred.Timings[2] == new SecuritySourceTiming("bitlocker", "adiada_acesso_negado", 0), "deferred read remains unknown and WSC stays fresh");
        now = deniedAt + BitLockerAccessBackoff.DelayMs - 1;
        _ = Observe(Healthy);
        now++;
        var recovered = Observe(Healthy);
        Check(calls == 2 && recovered.Sample.BitLocker == true && recovered.Sample.BitLockerReason is null &&
            recovered.Timings[2].Estado == "retornou", "expiry retries and accepts only fresh protection");
        var next = Observe(() => { calls++; return 0u; });
        Check(calls == 3 && next.Sample.BitLocker == false, "success never cached");
        var unrelated = Observe(() => { calls++; throw new COMException("fixture", unchecked((int)0x80041004)); });
        var afterUnrelated = Observe(Healthy);
        Check(calls == 5 && unrelated.Timings[2].Estado == "falha" && afterUnrelated.Sample.BitLocker == true &&
            !ReadSecurity.IsAccessDenied(new TimeoutException()) && ReadSecurity.IsAccessDenied(new UnauthorizedAccessException()) &&
            ReadSecurity.IsAccessDenied(new COMException("fixture", unchecked((int)0x80070005))), "other failures never postpone retry");
        using var cancelled = new CancellationTokenSource();
        bool stopped = false;
        try { _ = Observe(() => { cancelled.Cancel(); return Denied(); }, cancelled.Token); }
        catch (OperationCanceledException) { stopped = true; }
        var afterCancel = Observe(Healthy);
        Check(stopped && calls == 7 && afterCancel.Sample.BitLocker == true, "cancelled denial does not establish cooldown");
        _ = Observe(Denied);
        now--;
        var rollback = Observe(Healthy);
        var newSession = new BitLockerAccessBackoff(() => now);
        Check(rollback.Sample.BitLocker == true && (uint?)newSession.Read(Healthy, CancellationToken.None) == 1u && calls == 10,
            "clock reversal and fresh session permit new reads");
        async Task<PortableTimingReport> Report(SecuritySourceTiming[] details)
        {
            long clock = 0;
            var timing = new PortableCycleTiming(() => clock);
            await timing.MeasureAsync("security", () => { clock = 6000; return Task.FromResult(1); });
            return timing.Complete("manual", false, details);
        }
        var valid = await Report(deferred.Timings);
        var invalid = deferred.Timings.ToArray();
        invalid[0] = invalid[0] with { Estado = "adiada_acesso_negado" };
        Check(valid.Schema == 3 && valid.DetalhesSeguranca is not null &&
            (await Report(first.Timings)).DetalhesSeguranca is not null && (await Report(invalid)).DetalhesSeguranca is null,
            "schema three admits only BitLocker denial and deferral");
        Console.WriteLine("DESK-12C/D BitLocker backoff: 8 tests passed.");
    }
}
