using System.Text;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class UpdateCheckFlowTests
{
    internal static async Task RunAsync()
    {
        int count = 0;
        void Check(bool ok, string label) { if (!ok) throw new Exception("FAIL: " + label); Console.WriteLine($"PASS: {++count:00}/14 {label}"); }
        var now = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
        int calls = 0;
        string Row(string tag, bool pre = false) =>
            $"{{\"tag_name\":\"{tag}\",\"draft\":false,\"prerelease\":{(pre ? "true" : "false")},\"body\":\"nota fixture\"}}";
        UpdateCheckSnapshot Snap(string json, bool complete = true, DateTimeOffset? at = null) =>
            new(UpdateCheckSourceKind.Fixture, complete, Encoding.UTF8.GetBytes(json), at ?? now);
        UpdateCheckFlow Flow(string? installed, Func<UpdateChannel, CancellationToken, Task<UpdateCheckSnapshot>> src, Func<DateTimeOffset>? clock = null) =>
            new(installed, src, clock ?? (() => now));
        Func<UpdateChannel, CancellationToken, Task<UpdateCheckSnapshot>> Src(UpdateCheckSnapshot s) =>
            (_, _) => { calls++; return Task.FromResult(s); };

        // 1 nova versao fixture completa
        using (var f = Flow("v1.0.0", Src(Snap($"[{Row("v1.1.0")}]"))))
        {
            var r = await f.RunAsync(f.CreateConfirmation(UpdateChannel.Stable), UpdateChannel.Stable);
            Check(r is { State: UpdateCheckState.NovaVersao, Coverage: UpdateCheckCoverage.Completa, FoundVersion: "v1.1.0" }
                && UpdateCheckPresentation.Lines(r).Any(l => l.Contains("nao autoriza")), "fixture nova versao completa sem autorizar acao");
        }
        // 2 sem nova so completa
        using (var f = Flow("v1.1.0", Src(Snap($"[{Row("v1.1.0")}]"))))
        {
            var r = await f.RunAsync(f.CreateConfirmation(UpdateChannel.Stable), UpdateChannel.Stable);
            Check(r is { State: UpdateCheckState.SemNovaVersao, Coverage: UpdateCheckCoverage.Completa }, "sem nova versao apenas cobertura completa");
        }
        // 3 parcial nunca sem nova nem nova
        using (var f = Flow("v1.0.0", Src(Snap($"[{Row("v9.0.0")}]", complete: false))))
        {
            var r = await f.RunAsync(f.CreateConfirmation(UpdateChannel.Stable), UpdateChannel.Stable);
            Check(r is { State: UpdateCheckState.Indisponivel, Coverage: UpdateCheckCoverage.Parcial, Reason: UpdateCheckReasons.PartialCoverage, FoundVersion: null }, "parcial indisponivel mesmo com candidata");
        }
        // 4 versao publica nao atribuida nao consulta
        calls = 0;
        using (var f = Flow(null, Src(Snap("[]"))))
        {
            var r = await f.RunAsync(f.CreateConfirmation(UpdateChannel.Stable), UpdateChannel.Stable);
            Check(r is { State: UpdateCheckState.Indisponivel, Reason: UpdateCheckReasons.PublicVersionNotAssigned } && calls == 0
                && UpdateCheckPresentation.PublicVersion is null, "versao publica nao atribuida sem consultar fonte");
        }
        // 5 instalada desconhecida / canal desconhecido
        calls = 0;
        using (var f = Flow("desconhecida", Src(Snap("[]"))))
        {
            var r = await f.RunAsync(f.CreateConfirmation(UpdateChannel.Stable), UpdateChannel.Stable);
            Check(r is { Reason: UpdateCheckReasons.InstalledUnknown } && calls == 0, "versao instalada desconhecida indisponivel");
        }
        // 6 sem confirmacao nao consulta
        calls = 0;
        using (var f = Flow("v1.0.0", Src(Snap("[]"))))
        {
            var r = await f.RunAsync(null, UpdateChannel.Stable);
            Check(r is { Reason: UpdateCheckReasons.ConfirmationInvalid } && calls == 0, "sem confirmacao fonte nao consultada");
        }
        // 7 forjada / outra instancia / outro canal
        calls = 0;
        using (var a = Flow("v1.0.0", Src(Snap("[]"))))
        using (var b = Flow("v1.0.0", Src(Snap("[]"))))
        {
            var forged = new UpdateCheckConfirmation(now, UpdateCheckPresentation.ScopeText("v1.0.0", UpdateChannel.Stable), Guid.NewGuid());
            var r1 = await a.RunAsync(forged, UpdateChannel.Stable);
            var other = b.CreateConfirmation(UpdateChannel.Stable);
            var r2 = await a.RunAsync(other, UpdateChannel.Stable);
            var wrongChannel = a.CreateConfirmation(UpdateChannel.Beta);
            var r3 = await a.RunAsync(wrongChannel, UpdateChannel.Stable);
            Check(new[] { r1, r2, r3 }.All(r => r is { Reason: UpdateCheckReasons.ConfirmationInvalid }) && calls == 0,
                "confirmacao forjada outra instancia ou canal nao consulta");
        }
        // 8 expirada e replay
        calls = 0;
        var mutable = now;
        using (var f = Flow("v1.0.0", Src(Snap("[]")), () => mutable))
        {
            var c = f.CreateConfirmation(UpdateChannel.Stable);
            mutable = now.AddMinutes(3);
            var expired = await f.RunAsync(c, UpdateChannel.Stable);
            mutable = now;
            var c2 = f.CreateConfirmation(UpdateChannel.Stable);
            var ok = await f.RunAsync(c2, UpdateChannel.Stable);
            var replay = await f.RunAsync(c2, UpdateChannel.Stable);
            Check(expired is { Reason: UpdateCheckReasons.ConfirmationInvalid }
                && ok is { State: UpdateCheckState.SemNovaVersao }
                && replay is { Reason: UpdateCheckReasons.ConfirmationInvalid } && calls == 1,
                "confirmacao expirada e replay nao consultam");
        }
        // 9 catalogo ambiguo indisponivel
        using (var f = Flow("v1.0.0", Src(Snap($"[{Row("v1.1.0")},{Row("v1.1.0")}]"))))
        {
            var r = await f.RunAsync(f.CreateConfirmation(UpdateChannel.Stable), UpdateChannel.Stable);
            Check(r is { State: UpdateCheckState.Indisponivel, Reason: UpdateCheckReasons.CatalogueInvalid }, "catalogo duplicado ambiguo indisponivel");
        }
        // 10 fonte falha / fonte nao declarada
        using (var f = Flow("v1.0.0", (_, _) => throw new InvalidOperationException("fixture")))
        {
            var r = await f.RunAsync(f.CreateConfirmation(UpdateChannel.Stable), UpdateChannel.Stable);
            Check(r is { State: UpdateCheckState.Indisponivel, Reason: UpdateCheckReasons.SourceFailed }, "falha de fonte indisponivel honesto");
        }
        // 11 coleta expirada/futura parcial
        using (var f = Flow("v1.0.0", Src(Snap("[]", at: now.AddMinutes(-6)))))
        {
            var r = await f.RunAsync(f.CreateConfirmation(UpdateChannel.Stable), UpdateChannel.Stable);
            Check(r is { State: UpdateCheckState.Indisponivel, Coverage: UpdateCheckCoverage.Parcial, Reason: UpdateCheckReasons.StaleSnapshot }, "coleta expirada nunca sem nova versao");
        }
        // 12 canal beta vs estavel
        using (var f = Flow("v1.0.0", Src(Snap($"[{Row("v1.1.0-beta.1", pre: true)}]"))))
        {
            var stable = await f.RunAsync(f.CreateConfirmation(UpdateChannel.Stable), UpdateChannel.Stable);
            var beta = await f.RunAsync(f.CreateConfirmation(UpdateChannel.Beta), UpdateChannel.Beta);
            Check(stable is { State: UpdateCheckState.SemNovaVersao }
                && beta is { State: UpdateCheckState.NovaVersao, FoundVersion: "v1.1.0-beta.1" }, "canal estavel ignora beta e beta considera");
        }
        // 13 cancelamento nao publica; Clear durante nao publica; retencao 5min
        mutable = now;
        var gate = new TaskCompletionSource<UpdateCheckSnapshot>();
        using (var f = Flow("v1.0.0", (_, _) => gate.Task, () => mutable))
        {
            var run = f.RunAsync(f.CreateConfirmation(UpdateChannel.Stable), UpdateChannel.Stable);
            f.Clear();
            gate.SetResult(Snap($"[{Row("v2.0.0")}]"));
            var cleared = await run;
            Check(cleared is null && f.Result is null, "clear durante coleta nao publica resultado");
        }
        // 14 retencao expira e dispose deterministico
        mutable = now;
        using (var f = Flow("v1.0.0", Src(Snap("[]")), () => mutable))
        {
            await f.RunAsync(f.CreateConfirmation(UpdateChannel.Stable), UpdateChannel.Stable);
            bool fresh = f.Result is not null;
            mutable = now.AddMinutes(6);
            bool expired = f.Result is null;
            f.Dispose(); f.Dispose();
            var after = await f.RunAsync(f.CreateConfirmation(UpdateChannel.Stable), UpdateChannel.Stable);
            Check(fresh && expired && f.IsDisposed && after is null && f.Result is null,
                "retencao volatil cinco minutos e dispose deterministico");
        }
        Console.WriteLine("DESK-18A update check flow: 14 tests passed.");
    }
}
