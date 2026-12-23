namespace SentinelCore.Desktop;

// DESK-21C: coletor SOMENTE LEITURA do estado dos reparos do catalogo
// fechado (spooler, audio, Explorer do usuario atual), fixture-first.
// Normaliza linhas brutas declaradas para o snapshot do plano 16A sem
// nenhuma API real de servico/processo/registro, sem elevacao e sem
// escrita: a unica fonte e a abstracao de fixture abaixo, com prova de
// escopo fechado. Producao e Unavailable sem fallback (nenhuma fonte
// real ligada nesta versao): o plano de producao nasce sem observacoes
// e todo o catalogo fica inelegivel nao-observado, nunca elegivel por
// ausencia de dados. Desconhecido nunca e elegivel: estado/tipo fora do
// mapa fechado, identidade incompleta, duplicado, alias de caixa, fonte
// nao consultada e coleta expirada/futura rebaixam para inelegivel com
// motivo explicito. Coletor nao autoriza execucao: reparo real segue
// gate proprio, item a item. Base candidata: copia pos-DESK-21-FIX2.
internal enum RepairCollectionState { Complete, Partial, Unavailable }

// Linha bruta de servico como uma fonte declarada a entregaria
// (nomes/estados no vocabulario do Windows). Nada aqui e lido do
// sistema nesta versao; a fixture declara as linhas.
internal sealed record RepairRawService(string? Name, string? State, string? StartMode,
    bool? DelayedAutoStart, string[]? Dependencies, bool DependenciesKnown);
internal sealed record RepairRawExplorer(string? User, int? SessionId, string? Path, int? ProcessId);
internal sealed record RepairRawCollection(DateTimeOffset CapturedAt,
    bool ServicesConsulted, bool ExplorerConsulted, bool ExplorerSearchComplete,
    string? CurrentUser, int? CurrentSession,
    RepairRawService[] Services, RepairRawExplorer[] Explorers);

// Detalhe coletado por item do catalogo: dependencias (ou ausencia
// declarada) e identidade Explorer completa, para a sessao 16B vincular
// na confirmacao. Ausencia declarada nunca vira "nenhuma dependencia".
internal sealed record RepairCollectedDetail(string Identidade, string[] Dependencias,
    bool DependenciasConhecidas, string Usuario, int Sessao, string Caminho, int ProcessoId);
internal sealed record RepairCollectionResult(RepairCollectionState State,
    RepairSnapshot Snapshot, RepairPlan Plan, RepairCollectedDetail[] Details, string[] Reasons);

internal interface IRepairStateFixtureSource
{
    string ScopeProof { get; }
    RepairRawCollection Read();
}

internal static class RepairStateCollector
{
    internal const string FixtureScope = "fixture:coleta-reparos-somente-leitura";
    private const int MaxRawRows = 8;

    // Producao recusada sem fallback: nenhuma fonte real, nenhuma
    // elevacao pedida, nenhum estado inventado.
    internal static RepairCollectionState ProductionState => RepairCollectionState.Unavailable;
    internal static RepairCollectionResult CollectProduction(DateTimeOffset now) =>
        Unavailable(now, "producao-indisponivel");

    private static RepairCollectionResult Unavailable(DateTimeOffset now, string reason)
    {
        var snapshot = new RepairSnapshot(1, now, [], []);
        return new(RepairCollectionState.Unavailable, snapshot,
            RepairPlanBuilder.Build(snapshot, now), [], [reason]);
    }

    // Mapa fechado de estados: fora dele e desconhecido, nunca chutado.
    private static string MapState(string? state) => state switch
    {
        "Running" => "em-execucao",
        "Stopped" => "parado",
        "StartPending" => "iniciando",
        "StopPending" => "parando",
        "Paused" => "pausado",
        "ContinuePending" => "continuando",
        _ => "desconhecido",
    };

    // Mapa fechado de inicializacao: Auto sem o atraso declarado e
    // desconhecido (nao se inventa automatico simples); fora do mapa e
    // desconhecido. Desabilitado e preservado para o plano recusar.
    private static string MapStartMode(string? startMode, bool? delayed) => startMode switch
    {
        "Auto" when delayed == true => "automatico-atrasado",
        "Auto" when delayed == false => "automatico",
        "Manual" => "manual",
        "Disabled" => "desabilitado",
        _ => "desconhecido",
    };

    internal static RepairCollectionResult CollectFixture(IRepairStateFixtureSource source,
        DateTimeOffset now, CancellationToken token = default)
    {
        if (source.ScopeProof != FixtureScope) return Unavailable(now, "escopo-fixture-invalido");
        if (token.IsCancellationRequested) return Unavailable(now, "coleta-cancelada");
        RepairRawCollection raw;
        try { raw = source.Read(); }
        catch (Exception) { return Unavailable(now, "fonte-fixture-falhou"); }
        if (token.IsCancellationRequested) return Unavailable(now, "coleta-cancelada");
        if (raw is null) return Unavailable(now, "fonte-fixture-falhou");

        var reasons = new List<string>();
        var observations = new List<RepairObservation>();
        var details = new List<RepairCollectedDetail>();
        var consulted = new List<string>();
        bool partial = false;

        if (raw.CapturedAt > now) { reasons.Add("coleta-futura"); partial = true; }
        else if (now - raw.CapturedAt > RepairPlanBuilder.MaxSnapshotAge)
        { reasons.Add("coleta-expirada"); partial = true; }

        // Servicos: somente os dois nomes exatos do catalogo (alias de
        // caixa e preservado como observacao para o plano marcar
        // duplicado; nome fora do catalogo nao vira observacao).
        if (!raw.ServicesConsulted) { reasons.Add("servicos-nao-consultados"); partial = true; }
        else if (raw.Services is null || raw.Services.Length > MaxRawRows)
        { reasons.Add("servicos-linhas-invalidas"); partial = true; }
        else
        {
            consulted.Add("servicos");
            foreach (string name in new[] { "Spooler", "Audiosrv" })
            {
                string identity = "servico:" + name;
                var exact = raw.Services.Where(s => s?.Name == name).ToArray();
                var aliases = raw.Services.Where(s => s is not null && s.Name is not null && s.Name != name
                    && string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)).ToArray();
                foreach (var alias in aliases)
                    observations.Add(new("servico:" + alias.Name, "maquina",
                        MapState(alias.State), MapStartMode(alias.StartMode, alias.DelayedAutoStart),
                        "servicos"));
                if (aliases.Length > 0) { reasons.Add("alias-duplicado"); partial = true; }
                if (exact.Length == 0)
                { reasons.Add("servico-nao-observado"); partial = true; continue; }
                foreach (var row in exact)
                    observations.Add(new(identity, "maquina", MapState(row.State),
                        MapStartMode(row.StartMode, row.DelayedAutoStart), "servicos"));
                if (exact.Length > 1) { reasons.Add("servico-duplicado"); partial = true; continue; }
                var only = exact[0];
                if (MapState(only.State) == "desconhecido"
                    || MapStartMode(only.StartMode, only.DelayedAutoStart) == "desconhecido")
                { reasons.Add("servico-estado-ou-tipo-desconhecido"); partial = true; }
                bool depsKnown = only.DependenciesKnown && only.Dependencies is not null
                    && only.Dependencies.All(d => !string.IsNullOrWhiteSpace(d));
                if (!depsKnown)
                { reasons.Add("dependencias-nao-observadas"); partial = true; }
                details.Add(new(identity,
                    depsKnown ? only.Dependencies!.ToArray() : [], depsKnown,
                    "", -1, "", 0));
            }
        }

        // Explorer: somente o shell do usuario/sessao atuais, caminho
        // terminado em \explorer.exe e processo valido. Outro usuario,
        // outra sessao ou caminho divergente nao prova nada sobre o
        // shell atual: desconhecido, nunca elegivel. Ausencia so e
        // "parado" com busca completa declarada e identidade atual
        // conhecida; busca incompleta e desconhecido.
        if (!raw.ExplorerConsulted) { reasons.Add("explorer-nao-consultado"); partial = true; }
        else if (raw.Explorers is null || raw.Explorers.Length > MaxRawRows
            || string.IsNullOrWhiteSpace(raw.CurrentUser) || raw.CurrentSession is null or < 0)
        { reasons.Add("explorer-identidade-atual-desconhecida"); partial = true; }
        else
        {
            consulted.Add("processos-usuario");
            var exact = raw.Explorers.Where(e => e is not null
                && e.User == raw.CurrentUser && e.SessionId == raw.CurrentSession
                && e.Path is not null
                && e.Path.EndsWith(@"\explorer.exe", StringComparison.OrdinalIgnoreCase)
                && e.ProcessId is > 0).ToArray();
            if (exact.Length == 1)
            {
                observations.Add(new("processo:explorer.exe", "usuario-atual",
                    "em-execucao", "nao-aplicavel", "processos-usuario"));
                details.Add(new("processo:explorer.exe", [], true,
                    exact[0].User!, exact[0].SessionId!.Value, exact[0].Path!,
                    exact[0].ProcessId!.Value));
            }
            else if (exact.Length > 1)
            {
                foreach (var _ in exact)
                    observations.Add(new("processo:explorer.exe", "usuario-atual",
                        "em-execucao", "nao-aplicavel", "processos-usuario"));
                reasons.Add("explorer-duplicado"); partial = true;
            }
            else if (raw.ExplorerSearchComplete && raw.Explorers.Length == 0)
            {
                observations.Add(new("processo:explorer.exe", "usuario-atual",
                    "parado", "nao-aplicavel", "processos-usuario"));
                // Ausencia provada, caminho do shell nao observado:
                // nao se inventa caminho; detalhe incompleto, parcial.
                reasons.Add("explorer-caminho-nao-observado"); partial = true;
                details.Add(new("processo:explorer.exe", [], true,
                    raw.CurrentUser!, raw.CurrentSession!.Value, "", 0));
            }
            else
            {
                observations.Add(new("processo:explorer.exe", "usuario-atual",
                    "desconhecido", "nao-aplicavel", "processos-usuario"));
                reasons.Add("explorer-estado-desconhecido"); partial = true;
            }
        }

        var snapshot = new RepairSnapshot(1, raw.CapturedAt,
            consulted.ToArray(), observations.ToArray());
        var plan = RepairPlanBuilder.Build(snapshot, now);
        // Cobertura completa exige as duas fontes, os tres itens
        // observados sem rebaixamento e nenhum motivo parcial; plano
        // com inelegivel por estado conhecido (transitorio/desabilitado)
        // ainda e coleta completa do fato, nao elegibilidade.
        var state = consulted.Count == 0 ? RepairCollectionState.Unavailable
            : partial ? RepairCollectionState.Partial
            : RepairCollectionState.Complete;
        return new(state, snapshot, plan, details.ToArray(),
            reasons.Distinct(StringComparer.Ordinal).ToArray());
    }
}
