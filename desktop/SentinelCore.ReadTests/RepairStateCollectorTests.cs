using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-21C: coletor somente leitura de estado dos reparos, fixture-first.
// Producao Unavailable; desconhecido nunca elegivel.
internal static class RepairStateCollectorTests
{
    private sealed class Source(RepairRawCollection raw, string scope = RepairStateCollector.FixtureScope)
        : IRepairStateFixtureSource
    {
        internal int Reads;
        public string ScopeProof => scope;
        public RepairRawCollection Read() { Reads++; return raw; }
    }
    private sealed class ThrowingSource : IRepairStateFixtureSource
    {
        public string ScopeProof => RepairStateCollector.FixtureScope;
        public RepairRawCollection Read() => throw new InvalidOperationException("fixture");
    }

    internal static void Run()
    {
        int n = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++n:00}/15 {label}");
        }
        var now = DateTimeOffset.UtcNow;
        RepairRawService Svc(string name, string? state = "Running", string? mode = "Auto",
            bool? delayed = false, string[]? deps = null, bool depsKnown = true) =>
            new(name, state, mode, delayed, deps ?? [], depsKnown);
        RepairRawExplorer Exp(string user = "S-1-5-21-1", int session = 1,
            string? path = @"C:\Windows\explorer.exe", int? pid = 4242,
            DateTimeOffset? started = null, string? instance = "explorer-instance-1") =>
            new(user, session, path, pid, started ?? now.AddMinutes(-30), instance);
        RepairRawCollection Raw(RepairRawService[]? services = null,
            RepairRawExplorer[]? explorers = null, bool svcConsulted = true,
            bool expConsulted = true, bool searchComplete = true,
            DateTimeOffset? captured = null,
            string? expectedPath = @"C:\Windows\explorer.exe") =>
            new(captured ?? now, svcConsulted, expConsulted, searchComplete,
                "S-1-5-21-1", 1, expectedPath,
                services ?? [Svc("Spooler", deps: ["RPCSS"]), Svc("Audiosrv", "Stopped", "Manual")],
                explorers ?? [Exp()]);
        RepairPlanItem Item(RepairCollectionResult r, string id) =>
            r.Plan.Itens.Single(i => i.Identidade == id);

        var production = RepairStateCollector.CollectProduction(now);
        Check(RepairStateCollector.ProductionState == RepairCollectionState.Unavailable
            && production.State == RepairCollectionState.Unavailable
            && production.Plan.Itens.All(i => !i.Elegivel && i.Motivo == "nao-observado")
            && production.Reasons.SequenceEqual(["producao-indisponivel"]),
            "collector production unavailable catalog never eligible");

        var complete = RepairStateCollector.CollectFixture(new Source(Raw()), now);
        Check(complete.State == RepairCollectionState.Complete && complete.Reasons.Length == 0
            && complete.Plan.Contagens == new RepairPlanCounts(3, 0, 0, 0)
            && Item(complete, "servico:Spooler").AcaoProposta == "reiniciar"
            && Item(complete, "servico:Audiosrv").AcaoProposta == "iniciar"
            && complete.Details.Single(d => d.Identidade == "servico:Spooler")
                .Dependencias.SequenceEqual(["RPCSS"])
            && complete.Details.Single(d => d.Identidade == "processo:explorer.exe")
                is { Usuario: "S-1-5-21-1", Sessao: 1, ProcessoId: 4242,
                    Caminho: @"C:\Windows\explorer.exe",
                    Instancia: "explorer-instance-1" }
            && complete.Details.Single(d => d.Identidade == "processo:explorer.exe")
                .ProcessoInicio == now.AddMinutes(-30),
            "fixture complete collection maps catalog eligible with details");

        var stopped = RepairStateCollector.CollectFixture(new Source(Raw(
            services: [Svc("Spooler", "Stopped", "Auto", true), Svc("Audiosrv", "Stopped", "Disabled")],
            explorers: [])), now);
        Check(Item(stopped, "servico:Spooler") is
                { Elegivel: true, AcaoProposta: "iniciar", TipoInicializacao: "automatico-atrasado" }
            && Item(stopped, "servico:Audiosrv") is
                { Elegivel: false, Motivo: "tipo-inicializacao-desabilitado" }
            && Item(stopped, "processo:explorer.exe") is
                { Elegivel: true, AcaoProposta: "iniciar-shell" }
            && stopped.State == RepairCollectionState.Complete
            && stopped.Details.Single(d => d.Identidade == "processo:explorer.exe")
                is { Caminho: @"C:\Windows\explorer.exe", ProcessoId: 0,
                    ProcessoInicio: null, Instancia: "" },
            "stopped proven absence canonical path start semantics disabled refused");

        var unknown = RepairStateCollector.CollectFixture(new Source(Raw(
            services: [Svc("Spooler", "Weird", "Auto", null), Svc("Audiosrv", null, "Boot")])), now);
        Check(unknown.State == RepairCollectionState.Partial
            && Item(unknown, "servico:Spooler") is
                { Elegivel: false, EstadoAtual: "desconhecido", TipoInicializacao: "desconhecido" }
            && Item(unknown, "servico:Audiosrv").Elegivel == false
            && Item(unknown, "processo:explorer.exe").Elegivel,
            "unknown state or startup type never eligible");

        var transitional = RepairStateCollector.CollectFixture(new Source(Raw(
            services: [Svc("Spooler", "StartPending"), Svc("Audiosrv", "Paused", "Manual")])), now);
        Check(transitional.State == RepairCollectionState.Complete
            && transitional.Plan.Itens.Where(i => i.Identidade != "processo:explorer.exe")
                .All(i => !i.Elegivel && i.Motivo == "estado-transitorio"),
            "transitional known states complete fact never eligible");

        var duplicate = RepairStateCollector.CollectFixture(new Source(Raw(
            services: [Svc("Spooler"), Svc("spooler"), Svc("Audiosrv"), Svc("Audiosrv")])), now);
        Check(duplicate.State == RepairCollectionState.Partial
            && duplicate.Plan.Itens.Where(i => i.Identidade != "processo:explorer.exe")
                .All(i => !i.Elegivel && i.Motivo == "duplicado"),
            "duplicate and case alias exact identity never eligible");

        var unconsulted = RepairStateCollector.CollectFixture(new Source(Raw(
            svcConsulted: false, expConsulted: false)), now);
        Check(unconsulted.State == RepairCollectionState.Unavailable
            && unconsulted.Snapshot.Observacoes.Length == 0
            && unconsulted.Plan.Itens.All(i => !i.Elegivel && i.Motivo == "nao-observado"),
            "unconsulted sources discard raw rows never eligible");

        var foreign = RepairStateCollector.CollectFixture(new Source(Raw(
            explorers: [Exp("S-1-5-21-2", 1, pid: 7),
                        Exp(session: 2, pid: 8),
                        Exp(path: @"C:\Temp\explorer.exe", pid: 9)])), now);
        Check(foreign.State == RepairCollectionState.Partial
            && Item(foreign, "processo:explorer.exe") is
                { Elegivel: false, EstadoAtual: "desconhecido", Motivo: "estado-desconhecido" },
            "explorer other user session or noncanonical path unknown never eligible");

        var incomplete = RepairStateCollector.CollectFixture(new Source(Raw(
            explorers: [], searchComplete: false)), now);
        var dupExplorer = RepairStateCollector.CollectFixture(new Source(Raw(
            explorers: [Exp(pid: 7), Exp(pid: 8, instance: "explorer-instance-2")])), now);
        Check(Item(incomplete, "processo:explorer.exe").Elegivel == false
            && Item(dupExplorer, "processo:explorer.exe") is
                { Elegivel: false, Motivo: "duplicado" },
            "explorer incomplete absence and duplicate never eligible");

        var stale = RepairStateCollector.CollectFixture(new Source(
            Raw(captured: now.AddMinutes(-3))), now);
        var future = RepairStateCollector.CollectFixture(new Source(
            Raw(captured: now.AddMinutes(1))), now);
        Check(stale.Plan.Expirado && future.Plan.Expirado
            && stale.Plan.Itens.All(i => !i.Elegivel)
            && future.Plan.Itens.All(i => !i.Elegivel)
            && stale.Reasons.Contains("coleta-expirada")
            && future.Reasons.Contains("coleta-futura"),
            "stale or future collection expired never eligible");

        var wrongScope = new Source(Raw(), "fixture:outra");
        var refused = RepairStateCollector.CollectFixture(wrongScope, now);
        var failed = RepairStateCollector.CollectFixture(new ThrowingSource(), now);
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var cancelled = RepairStateCollector.CollectFixture(new Source(Raw()), now, cts.Token);
        Check(wrongScope.Reads == 0 && refused.State == RepairCollectionState.Unavailable
            && failed.State == RepairCollectionState.Unavailable
            && cancelled.State == RepairCollectionState.Unavailable
            && new[] { refused, failed, cancelled }
                .All(r => r.Plan.Itens.All(i => !i.Elegivel)),
            "wrong scope failure cancellation collect nothing unavailable");

        var depsUnknown = RepairStateCollector.CollectFixture(new Source(Raw(
            services: [Svc("Spooler", deps: null, depsKnown: false),
                       Svc("Audiosrv", "Stopped", "Manual")])), now);
        var excess = RepairStateCollector.CollectFixture(new Source(Raw(
            services: Enumerable.Range(0, 9).Select(_ => Svc("Spooler")).ToArray())), now);
        Check(depsUnknown.State == RepairCollectionState.Partial
            && Item(depsUnknown, "servico:Spooler") is
                { Elegivel: false, AcaoProposta: "nenhuma",
                    Motivo: "dependencias-nao-observadas" }
            && depsUnknown.Plan.Contagens.Elegiveis == 2
            && depsUnknown.Reasons.Contains("dependencias-nao-observadas")
            && depsUnknown.Details.Single(d => d.Identidade == "servico:Spooler")
                is { DependenciasConhecidas: false, Dependencias.Length: 0 }
            && excess.State == RepairCollectionState.Partial
            && excess.Reasons.Contains("servicos-linhas-invalidas")
            && excess.Plan.Itens.Where(i => i.Identidade != "processo:explorer.exe")
                .All(i => !i.Elegivel && i.Motivo == "nao-observado"),
            "unknown dependencies ineligible declared excess rows source invalid");
        var incompleteIdentity = new[]
        {
            RepairStateCollector.CollectFixture(new Source(Raw(
                explorers: [Exp(started: null) with { ProcessStartedAt = null }])), now),
            RepairStateCollector.CollectFixture(new Source(Raw(
                explorers: [Exp(instance: null)])), now),
            RepairStateCollector.CollectFixture(new Source(Raw(
                explorers: [Exp(started: now.AddMinutes(1))])), now),
            RepairStateCollector.CollectFixture(new Source(Raw(
                explorers: [Exp(), Exp(pid: 99, instance: null)])), now),
        };
        Check(incompleteIdentity.All(r => r.State == RepairCollectionState.Partial
                && !Item(r, "processo:explorer.exe").Elegivel),
            "explorer missing start instance future start ambiguity never eligible");

        var absentNoCanonical = RepairStateCollector.CollectFixture(new Source(Raw(
            explorers: [], expectedPath: null)), now);
        var absentRelative = RepairStateCollector.CollectFixture(new Source(Raw(
            explorers: [], expectedPath: @"Windows\explorer.exe")), now);
        var presentWrongCanonical = RepairStateCollector.CollectFixture(new Source(Raw(
            explorers: [Exp(path: @"D:\Windows\explorer.exe")])), now);
        Check(new[] { absentNoCanonical, absentRelative, presentWrongCanonical }
                .All(r => !Item(r, "processo:explorer.exe").Elegivel
                    && Item(r, "processo:explorer.exe").AcaoProposta == "nenhuma"),
            "explorer absent incomplete canonical path never eligible");

        var depsDuplicate = RepairStateCollector.CollectFixture(new Source(Raw(
            services: [Svc("Spooler", deps: ["RPCSS", "rpcss"]),
                       Svc("Audiosrv", "Stopped", "Manual")])), now);
        Check(Item(depsDuplicate, "servico:Spooler") is
                { Elegivel: false, Motivo: "dependencias-nao-observadas" }
            && depsDuplicate.Details.Single(d => d.Identidade == "servico:Spooler")
                .DependenciasConhecidas == false,
            "duplicate dependencies unknown never eligible");
        Console.WriteLine("DESK-21C repair state collector fixture: 15 tests passed.");
    }
}
