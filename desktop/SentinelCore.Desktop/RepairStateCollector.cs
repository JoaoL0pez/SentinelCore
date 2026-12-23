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
// motivo explicito. DESK-21C-01 fecha o bloqueador de revisao:
// identidade Explorer exige usuario/sessao/PID/inicio/instancia e
// igualdade com o caminho canonico esperado declarado; dependencias
// desconhecidas e ausencia sem caminho canonico completo sao
// inelegiveis. Coletor nao autoriza execucao: reparo real segue gate
// proprio, item a item. Base candidata: copia pos-DESK-21C.
internal enum RepairCollectionState { Complete, Partial, Unavailable }

// Linha bruta de servico como uma fonte declarada a entregaria
// (nomes/estados no vocabulario do Windows). Nada aqui e lido do
// sistema nesta versao; a fixture declara as linhas.
internal sealed record RepairRawService(string? Name, string? State, string? StartMode,
    bool? DelayedAutoStart, string[]? Dependencies, bool DependenciesKnown);
internal sealed record RepairRawExplorer(string? User, int? SessionId, string? Path,
    int? ProcessId, DateTimeOffset? ProcessStartedAt, string? InstanceId);
internal sealed record RepairRawCollection(DateTimeOffset CapturedAt,
    bool ServicesConsulted, bool ExplorerConsulted, bool ExplorerSearchComplete,
    string? CurrentUser, int? CurrentSession, string? ExpectedExplorerPath,
    RepairRawService[] Services, RepairRawExplorer[] Explorers);

// Detalhe coletado por item do catalogo: dependencias (ou ausencia
// declarada) e identidade Explorer completa, para a sessao 16B vincular
// na confirmacao. Ausencia declarada nunca vira "nenhuma dependencia".
internal sealed record RepairCollectedDetail(string Identidade, string[] Dependencias,
    bool DependenciasConhecidas, string Usuario, int Sessao, string Caminho, int ProcessoId,
    DateTimeOffset? ProcessoInicio, string Instancia);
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

    // DESK-25: fonte real somente leitura (RepairProductionSource);
    // nenhuma elevacao pedida na coleta, nenhum estado inventado.
    internal static RepairCollectionState ProductionState => RepairCollectionState.Complete;
    internal static RepairCollectionResult CollectProduction(DateTimeOffset now) =>
        CollectFixture(new RepairProductionSource(), now);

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

    // Caminho canonico esperado: absoluto local (unidade), sem segmentos
    // relativos/vazios/espacos e terminado exatamente em \explorer.exe.
    // Nao se aceita qualquer pasta terminada em explorer.exe nem UNC.
    private static bool CanonicalExplorerPath(string? path)
    {
        if (string.IsNullOrEmpty(path) || path.Length < 16 || path.Length > 260
            || path.Trim() != path || path.Contains('/') || path.Contains("\\\\")
            || path[1] != ':' || path[2] != '\\'
            || !(path[0] is >= 'A' and <= 'Z' or >= 'a' and <= 'z')
            || !path.EndsWith(@"\explorer.exe", StringComparison.OrdinalIgnoreCase))
            return false;
        string[] segments = path[3..].Split('\\');
        return segments.All(segment => segment.Length > 0 && segment.Trim() == segment
            && segment is not ("." or "..")
            && !segment.Any(c => char.IsControl(c) || "<>:\"|?*".Contains(c)));
    }

    private static bool CompleteExplorerIdentity(RepairRawExplorer? explorer,
        RepairRawCollection raw) =>
        explorer is not null
        && explorer.User == raw.CurrentUser
        && explorer.SessionId == raw.CurrentSession
        && CanonicalExplorerPath(raw.ExpectedExplorerPath)
        && CanonicalExplorerPath(explorer.Path)
        && string.Equals(explorer.Path, raw.ExpectedExplorerPath,
            StringComparison.OrdinalIgnoreCase)
        && explorer.ProcessId is > 0
        && explorer.ProcessStartedAt is not null
        && explorer.ProcessStartedAt.Value <= raw.CapturedAt
        && !string.IsNullOrWhiteSpace(explorer.InstanceId)
        && explorer.InstanceId.Trim() == explorer.InstanceId
        && explorer.InstanceId.Length <= 128
        && !explorer.InstanceId.Any(char.IsControl);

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
                    && only.Dependencies.All(d => !string.IsNullOrWhiteSpace(d)
                        && d.Trim() == d && !d.Any(char.IsControl))
                    && only.Dependencies.Distinct(StringComparer.OrdinalIgnoreCase).Count()
                        == only.Dependencies.Length;
                if (!depsKnown)
                { reasons.Add("dependencias-nao-observadas"); partial = true; }
                details.Add(new(identity,
                    depsKnown ? only.Dependencies!.ToArray() : [], depsKnown,
                    "", -1, "", 0, null, ""));
            }
        }

        // Explorer: somente o shell do usuario/sessao atuais, com PID,
        // inicio, instancia e caminho igual ao canonico esperado. Outro
        // usuario/sessao, inicio/instancia ausentes ou caminho divergente
        // nao prova nada: desconhecido, nunca elegivel. Ausencia so e
        // "parado" elegivel com busca completa e caminho canonico
        // esperado completo; sem ele e desconhecido inelegivel.
        if (!raw.ExplorerConsulted) { reasons.Add("explorer-nao-consultado"); partial = true; }
        else if (raw.Explorers is null || raw.Explorers.Length > MaxRawRows
            || string.IsNullOrWhiteSpace(raw.CurrentUser) || raw.CurrentSession is null or < 0
            || !CanonicalExplorerPath(raw.ExpectedExplorerPath))
        { reasons.Add("explorer-identidade-atual-desconhecida"); partial = true; }
        else
        {
            consulted.Add("processos-usuario");
            var exact = raw.Explorers
                .Where(e => CompleteExplorerIdentity(e, raw)).ToArray();
            int currentCandidates = raw.Explorers.Count(e => e is not null
                && e.User == raw.CurrentUser && e.SessionId == raw.CurrentSession);
            if (exact.Length == 1 && currentCandidates == 1)
            {
                observations.Add(new("processo:explorer.exe", "usuario-atual",
                    "em-execucao", "nao-aplicavel", "processos-usuario"));
                details.Add(new("processo:explorer.exe", [], true,
                    exact[0].User!, exact[0].SessionId!.Value,
                    raw.ExpectedExplorerPath!, exact[0].ProcessId!.Value,
                    exact[0].ProcessStartedAt, exact[0].InstanceId!));
            }
            else if (exact.Length > 1 || (exact.Length == 1 && currentCandidates > 1))
            {
                for (int i = 0; i < currentCandidates; i++)
                    observations.Add(new("processo:explorer.exe", "usuario-atual",
                        "em-execucao", "nao-aplicavel", "processos-usuario"));
                reasons.Add("explorer-duplicado"); partial = true;
            }
            else if (raw.ExplorerSearchComplete && raw.Explorers.Length == 0)
            {
                observations.Add(new("processo:explorer.exe", "usuario-atual",
                    "parado", "nao-aplicavel", "processos-usuario"));
                // Ausencia provada com caminho canonico esperado
                // completo declarado: iniciar-shell elegivel, sem PID/
                // inicio/instancia inventados para processo ausente.
                details.Add(new("processo:explorer.exe", [], true,
                    raw.CurrentUser!, raw.CurrentSession!.Value,
                    raw.ExpectedExplorerPath!, 0, null, ""));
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
        var builtPlan = RepairPlanBuilder.Build(snapshot, now);
        // Dependencias desconhecidas nunca sao elegiveis: o plano 16A
        // nao conhece dependencias, entao o coletor rebaixa o item com
        // motivo explicito e recalcula as contagens honestas.
        var unknownDeps = details
            .Where(d => !d.DependenciasConhecidas)
            .Select(d => d.Identidade).ToHashSet(StringComparer.Ordinal);
        var items = builtPlan.Itens.Select(item =>
            unknownDeps.Contains(item.Identidade) && item.Elegivel
                ? item with { AcaoProposta = "nenhuma", Elegivel = false,
                    Motivo = "dependencias-nao-observadas" }
                : item).ToArray();
        var plan = builtPlan with
        {
            Itens = items,
            Contagens = new(items.Count(i => i.Elegivel),
                items.Count(i => !i.Elegivel),
                builtPlan.Contagens.Inesperados,
                builtPlan.Contagens.ForaDoCatalogo),
        };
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
