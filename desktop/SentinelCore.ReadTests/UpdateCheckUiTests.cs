using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class UpdateCheckUiTests
{
    internal static void Run()
    {
        int count = 0;
        void Check(bool ok, string label) { if (!ok) throw new Exception("FAIL: " + label); Console.WriteLine($"PASS: {++count:00}/10 {label}"); }
        var now = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
        string Join(IEnumerable<string> lines) => string.Join("\n", lines);
        UpdateCheckResult Result(UpdateCheckState state, UpdateCheckCoverage coverage,
            string reason, string? found = null, DateTimeOffset? done = null) =>
            new(state, coverage, reason, "v1.0.0", UpdateChannel.Stable, found,
                found is null ? null : "nota fixture", "fixture", now, done ?? now);

        var initial = Join(UpdateCheckUi.InitialLines());
        Check(initial.Contains("desconhecida") && initial.Contains("nenhuma fonte sera consultada")
            && !initial.Contains("atualizado"), "initial unknown public version unassigned no source");
        var scope = Join(UpdateCheckUi.ScopeLines(UpdateChannel.Beta));
        Check(scope.Contains("canal beta") && scope.Contains("2 minutos")
            && scope.Contains("uso unico") && scope.Contains("5 minutos"),
            "scope consent channel validity one shot retention");
        Check(UpdateCheckUi.ButtonCaptions.All(c =>
                !c.Contains("Baixar") && !c.Contains("Instalar") && !c.Contains("Atualizar agora")),
            "no download install button captions");
        var nova = Join(UpdateCheckUi.ResultLines(
            Result(UpdateCheckState.NovaVersao, UpdateCheckCoverage.Completa,
                UpdateCheckReasons.None, "v1.1.0"), now));
        Check(nova.Contains("v1.1.0") && nova.Contains("nao autoriza")
            && nova.Contains("nada foi baixado"), "new version described discovery authorizes nothing");
        var sem = Join(UpdateCheckUi.ResultLines(
            Result(UpdateCheckState.SemNovaVersao, UpdateCheckCoverage.Completa,
                UpdateCheckReasons.None), now));
        Check(sem.Contains("Sem nova versao") && sem.Contains("completo")
            && !sem.Contains("atualizado"), "no new version complete fact no updated claim");
        var parcial = Join(UpdateCheckUi.ResultLines(
            Result(UpdateCheckState.Indisponivel, UpdateCheckCoverage.Parcial,
                UpdateCheckReasons.PartialCoverage), now));
        Check(parcial.Contains("indisponivel") && parcial.Contains("Nenhuma conclusao")
            && !parcial.Contains("Sem nova versao"), "partial unavailable unknown never no new version");
        var expirado = Join(UpdateCheckUi.ResultLines(
            Result(UpdateCheckState.SemNovaVersao, UpdateCheckCoverage.Completa,
                UpdateCheckReasons.None, done: now.AddMinutes(-6)), now));
        Check(expirado.Contains("expirado e descartado")
            && !expirado.Contains("Sem nova versao"), "stale result discarded no conclusion");
        var futuro = Join(UpdateCheckUi.ResultLines(
            Result(UpdateCheckState.NovaVersao, UpdateCheckCoverage.Completa,
                UpdateCheckReasons.None, "v1.1.0", now.AddMinutes(1)), now));
        Check(futuro.Contains("descartado") && !futuro.Contains("v1.1.0"),
            "future result discarded hidden");
        Check(Join(UpdateCheckUi.ResultLines(null, now)).Contains("Nenhuma conclusao"),
            "null result unknown no conclusion");
        Check(nova.Contains("Canal: estavel") && nova.Contains("temporario")
            && nova.Contains("Fonte: fixture"), "result source channel collection volatile declared");
        Console.WriteLine("DESK-18C update check ui: 10 tests passed.");
    }
}
