using System.Security.Cryptography;
using System.Text;

namespace SentinelCore.Desktop;

// DESK-16B: sessao one-shot de reparos com confirmacao vinculada SOMENTE
// em fixture descartavel. Producao e Unavailable sem fallback: execucao
// real de reparo (servico/processo) e gate proprio pos-DESK-16D, item a
// item. Este arquivo nao contem nenhuma API real de servico/processo; a
// unica superficie de acao e a abstracao de fixture abaixo, compilada
// apenas nos testes. Base candidata nao formalizada: copia pos-16A+01,
// sem validacao Windows nem reconciliacao com HEAD canonico; merge so
// apos validacao integral na base exata e revisao sem bloqueador.
internal enum RepairSessionState { Prepared, Completed, Blocked, Cancelled, Refused, Unavailable }
internal enum RepairItemOutcome { NotStarted, Applied, Blocked, Cancelled }
internal enum RepairUndoOutcome { NotAttempted, Restored, NoExactUndo, Blocked }
internal sealed record RepairSessionResult(bool Accepted, RepairSessionState State,
    RepairItemOutcome[] Outcomes, RepairUndoOutcome[] UndoOutcomes)
{
    internal int Applied => Outcomes.Count(o => o == RepairItemOutcome.Applied);
    internal int BlockedCount => Outcomes.Count(o => o == RepairItemOutcome.Blocked);
    internal int CancelledCount => Outcomes.Count(o => o == RepairItemOutcome.Cancelled);
    internal int Pending => Outcomes.Count(o => o == RepairItemOutcome.NotStarted);
    internal int Restored => UndoOutcomes.Count(o => o == RepairUndoOutcome.Restored);
    internal int NoExactUndo => UndoOutcomes.Count(o => o == RepairUndoOutcome.NoExactUndo);
    // Reconciliacao fechada: confirmados = aplicados + bloqueados +
    // cancelados + pendentes. Parcial nunca e conclusao.
    internal bool Reconciles => Outcomes.Length == Applied + BlockedCount + CancelledCount + Pending
        && UndoOutcomes.Length == Outcomes.Length;
}

// Estado observado na fixture. Identidade Explorer completa e obrigatoria:
// Usuario (principal exato), Sessao (>= 0), Caminho (executavel do shell)
// e ProcessoId. Dependencias de spooler/audio fazem parte do snapshot e
// da confirmacao; quando nao observadas, DependenciasConhecidas=false e a
// ausencia e declarada explicitamente no resumo de confirmacao e no
// digest, nunca omitida em silencio.
internal sealed record RepairFixtureState(string Estado, string TipoInicializacao,
    string[] Dependencias, bool DependenciasConhecidas,
    string Usuario, int Sessao, string Caminho, int ProcessoId);

internal interface IRepairFixtureStore
{
    string ScopeProof { get; }
    bool TryRead(string identidade, out RepairFixtureState? state);
    void StartService(string identidade);
    void RestartService(string identidade);
    void StopService(string identidade);
    void StartShell(string identidade);
    void RestartShell(string identidade);
}

internal sealed class RepairConfirmation
{
    internal Guid SessionId { get; }
    internal string SelectionDigest { get; }
    internal string Principal { get; }
    internal string Scope { get; }
    internal DateTimeOffset IssuedUtc { get; }
    internal DateTimeOffset ExpiresUtc { get; }
    internal RepairConfirmation(Guid sessionId, string selectionDigest, string principal,
        string scope, DateTimeOffset issuedUtc, DateTimeOffset expiresUtc)
    {
        SessionId = sessionId; SelectionDigest = selectionDigest; Principal = principal;
        Scope = scope; IssuedUtc = issuedUtc; ExpiresUtc = expiresUtc;
    }
}

internal sealed class RepairSession : IDisposable
{
    internal const string FixtureScope = "fixture:reparos-fechados";
    internal const string ExplorerIdentity = "processo:explorer.exe";
    internal static readonly TimeSpan MaxConfirmationValidity = TimeSpan.FromMinutes(2);
    private readonly RepairPlanItem[] items;
    private readonly RepairFixtureState[] snapshot;
    private readonly string principal;
    private readonly Func<DateTimeOffset> clock;
    private readonly Guid sessionId = Guid.NewGuid();
    private readonly string selectionDigest;
    private readonly object gate = new();
    private IRepairFixtureStore? store;
    private RepairItemOutcome[] outcomes;
    private RepairUndoOutcome[] undoOutcomes;
    private bool consumed;
    private bool undoUsed;
    private bool disposed;
    private bool operationRunning;
    private readonly ManualResetEventSlim operationEnded = new(true);

    private RepairSession(RepairPlanItem[] items, RepairFixtureState[] snapshot,
        string principal, IRepairFixtureStore store, Func<DateTimeOffset> clock)
    {
        this.items = items; this.snapshot = snapshot; this.principal = principal;
        this.store = store; this.clock = clock;
        outcomes = items.Select(_ => RepairItemOutcome.NotStarted).ToArray();
        undoOutcomes = items.Select(_ => RepairUndoOutcome.NotAttempted).ToArray();
        // Digest vincula selecao, acao, estado/tipo do snapshot, identidade
        // Explorer completa e dependencias (ou ausencia declarada).
        var text = new StringBuilder(FixtureScope);
        for (int i = 0; i < items.Length; i++)
            text.Append('\n').Append(items[i].Identidade).Append(':').Append(items[i].AcaoProposta)
                .Append(':').Append(snapshot[i].Estado).Append(':').Append(snapshot[i].TipoInicializacao)
                .Append(':').Append(snapshot[i].Usuario).Append(':').Append(snapshot[i].Sessao)
                .Append(':').Append(snapshot[i].Caminho).Append(':').Append(snapshot[i].ProcessoId)
                .Append(':').Append(snapshot[i].DependenciasConhecidas
                    ? string.Join(",", snapshot[i].Dependencias) : "dependencias-nao-observadas");
        selectionDigest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())));
    }

    internal int ItemCount => items.Length;
    internal bool IsDisposed { get { lock (gate) return disposed; } }
    // Resumo honesto da confirmacao, por item: acao, estado atual, tipo de
    // inicializacao, dependencias observadas ou ausencia declarada e, para
    // Explorer, identidade completa e irreversibilidade sem Desfazer exato.
    internal string[] ConfirmationSummary => items.Select((item, i) =>
        item.Identidade == ExplorerIdentity
            ? $"{item.Identidade}: {item.AcaoProposta} (estado {snapshot[i].Estado}; usuario {snapshot[i].Usuario}; sessao {snapshot[i].Sessao}; caminho {snapshot[i].Caminho}; processo {snapshot[i].ProcessoId}; irreversivel, sem Desfazer exato)"
            : $"{item.Identidade}: {item.AcaoProposta} (estado {snapshot[i].Estado}; inicializacao {snapshot[i].TipoInicializacao}; "
                + (snapshot[i].DependenciasConhecidas
                    ? $"dependencias: {(snapshot[i].Dependencias.Length == 0 ? "nenhuma observada" : string.Join(", ", snapshot[i].Dependencias))})"
                    : "dependencias nao observadas - ausencia declarada)")).ToArray();
    // Desfecho deterministico do Dispose concorrente (padrao 15B-01):
    // Dispose nao espera nem lanca; a operacao para entre itens (restante
    // Cancelled no Apply, Blocked no Undo), nenhum callback apos Dispose.
    internal bool WaitForOperationEnd(TimeSpan timeout) => operationEnded.Wait(timeout);

    private RepairSessionResult Result(bool accepted, RepairSessionState state)
    {
        lock (gate) return new(accepted, state, outcomes.ToArray(), undoOutcomes.ToArray());
    }
    private void SetOutcome(int i, RepairItemOutcome value) { lock (gate) outcomes[i] = value; }
    private void SetUndoOutcome(int i, RepairUndoOutcome value) { lock (gate) undoOutcomes[i] = value; }

    private bool TryBeginOperation(out IRepairFixtureStore? active)
    {
        lock (gate)
        {
            active = null;
            if (disposed || operationRunning || store is null) return false;
            operationRunning = true;
            operationEnded.Reset();
            active = store;
            return true;
        }
    }

    private void EndOperation()
    {
        lock (gate) operationRunning = false;
        operationEnded.Set();
    }

    // DESK-25: producao catalogo fechado (RepairProductionStore).
    internal static RepairSession? TryOpenProduction(RepairPlan plan,
        IEnumerable<string> selection) =>
        Prepare(plan, selection, RepairProduction.CurrentUserName(),
            new RepairProductionStore());
    internal static RepairSessionState ProductionState => RepairSessionState.Prepared;

    private static bool SameState(RepairFixtureState? a, RepairFixtureState b) =>
        a is not null && a.Estado == b.Estado && a.TipoInicializacao == b.TipoInicializacao
        && a.DependenciasConhecidas == b.DependenciasConhecidas
        && a.Dependencias.SequenceEqual(b.Dependencias)
        && a.Usuario == b.Usuario && a.Sessao == b.Sessao
        && a.Caminho == b.Caminho && a.ProcessoId == b.ProcessoId;

    // Preparacao (fixture ou producao catalogo fechado): prova de escopo fechado, selecao
    // validada pelo plano 16A (vazia/inelegivel/duplicado recusados),
    // snapshot exato conferido com o plano e identidade Explorer completa
    // (usuario = principal, sessao valida, caminho do shell, processo).
    internal static RepairSession? Prepare(RepairPlan plan, IEnumerable<string> selection,
        string principal, IRepairFixtureStore store, Func<DateTimeOffset>? clock = null)
    {
        if (store.ScopeProof != FixtureScope || string.IsNullOrWhiteSpace(principal)) return null;
        string[] names;
        try { names = RepairPlanBuilder.ValidateSelection(plan, selection); }
        catch (ArgumentException) { return null; }
        var items = names.Select(n => plan.Itens.Single(i => i.Elegivel && i.Identidade == n)).ToArray();
        var snapshot = new RepairFixtureState[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            if (!store.TryRead(items[i].Identidade, out var state) || state is null) return null;
            if (state.Estado != items[i].EstadoAtual
                || state.TipoInicializacao != items[i].TipoInicializacao) return null;
            if (items[i].Identidade == ExplorerIdentity)
            {
                // Identidade completa: outro usuario, sessao invalida ou
                // caminho que nao e o shell recusam a preparacao.
                if (state.Usuario != principal || state.Sessao < 0
                    || !state.Caminho.EndsWith(@"\explorer.exe", StringComparison.OrdinalIgnoreCase)
                    || (state.Estado == "em-execucao" && state.ProcessoId <= 0)) return null;
            }
            snapshot[i] = state with { Dependencias = state.Dependencias.ToArray() };
        }
        return new(items, snapshot, principal, store, clock ?? (() => DateTimeOffset.UtcNow));
    }

    internal static RepairSession? PrepareFixture(RepairPlan plan, IEnumerable<string> selection,
        string principal, IRepairFixtureStore store, Func<DateTimeOffset>? clock = null) =>
        Prepare(plan, selection, principal, store, clock);

    internal RepairConfirmation Confirm(TimeSpan? validity = null)
    {
        var now = clock();
        var span = validity ?? MaxConfirmationValidity;
        if (span > MaxConfirmationValidity) span = MaxConfirmationValidity;
        return new(sessionId, selectionDigest, principal, FixtureScope, now, now + span);
    }

    private bool Claim(RepairConfirmation? confirmation)
    {
        lock (gate)
        {
            if (consumed || disposed) return false;
            consumed = true;
            var now = clock();
            return confirmation is not null && confirmation.SessionId == sessionId &&
                confirmation.SelectionDigest == selectionDigest &&
                confirmation.Principal == principal && confirmation.Scope == FixtureScope &&
                now >= confirmation.IssuedUtc && now <= confirmation.ExpiresUtc;
        }
    }

    // Aplica somente o subconjunto confirmado, item a item, com releitura
    // previa exata (divergencia bloqueia sem agir), acao fixture
    // iniciar/reiniciar e verificacao por releitura (estado, tipo,
    // dependencias e identidade). Indeterminado interrompe sem retry;
    // cancelamento preserva aplicados e reconcilia o restante.
    internal RepairSessionResult Apply(RepairConfirmation? confirmation,
        CancellationToken token, Action<int, int>? progress = null)
    {
        if (!TryBeginOperation(out var active) || active is null)
            return Result(false, RepairSessionState.Refused);
        try
        {
            if (!Claim(confirmation))
                return Result(false, RepairSessionState.Refused);
            for (int i = 0; i < items.Length; i++)
            {
                if (token.IsCancellationRequested || IsDisposed)
                {
                    for (int j = i; j < items.Length; j++) SetOutcome(j, RepairItemOutcome.Cancelled);
                    return Result(true, RepairSessionState.Cancelled);
                }
                try
                {
                    if (!active.TryRead(items[i].Identidade, out var current)
                        || !SameState(current, snapshot[i]))
                    {
                        SetOutcome(i, RepairItemOutcome.Blocked);
                        return Result(true, RepairSessionState.Blocked);
                    }
                    switch (items[i].AcaoProposta)
                    {
                        case "iniciar": active.StartService(items[i].Identidade); break;
                        case "reiniciar": active.RestartService(items[i].Identidade); break;
                        case "iniciar-shell": active.StartShell(items[i].Identidade); break;
                        case "reiniciar-shell": active.RestartShell(items[i].Identidade); break;
                        default: throw new InvalidOperationException("Acao fora do catalogo.");
                    }
                    if (!active.TryRead(items[i].Identidade, out var after) || after is null
                        || after.Estado != "em-execucao"
                        || after.TipoInicializacao != snapshot[i].TipoInicializacao
                        || after.DependenciasConhecidas != snapshot[i].DependenciasConhecidas
                        || !after.Dependencias.SequenceEqual(snapshot[i].Dependencias)
                        || (items[i].Identidade == ExplorerIdentity
                            && (after.Usuario != snapshot[i].Usuario
                                || after.Sessao != snapshot[i].Sessao
                                || after.Caminho != snapshot[i].Caminho
                                || after.ProcessoId <= 0
                                || (items[i].AcaoProposta == "reiniciar-shell"
                                    && after.ProcessoId == snapshot[i].ProcessoId))))
                    {
                        SetOutcome(i, RepairItemOutcome.Blocked);
                        return Result(true, RepairSessionState.Blocked);
                    }
                }
                catch (Exception)
                {
                    SetOutcome(i, RepairItemOutcome.Blocked);
                    return Result(true, RepairSessionState.Blocked);
                }
                SetOutcome(i, RepairItemOutcome.Applied);
                if (progress is not null && !IsDisposed)
                {
                    try { progress(Result(true, RepairSessionState.Prepared).Applied, items.Length); }
                    catch (Exception)
                    {
                        return Result(true, RepairSessionState.Blocked);
                    }
                }
            }
            return Result(true, RepairSessionState.Completed);
        }
        finally { EndOperation(); }
    }

    // Desfazer proprio one-shot, ordem inversa, somente servicos: relê o
    // estado atual e so restaura se for exatamente o alvo aplicado
    // (em-execucao, mesmo tipo/dependencias); divergencia bloqueia sem
    // agir. Servico que estava parado volta a parado; que ja estava em
    // execucao permanece em execucao sem novo reinicio. Explorer aplicado
    // e declarado NoExactUndo, nunca "restaurado".
    internal RepairSessionResult Undo()
    {
        if (!TryBeginOperation(out var active) || active is null)
            return Result(false, RepairSessionState.Refused);
        try
        {
            lock (gate)
            {
                if (undoUsed || !outcomes.Any(o => o == RepairItemOutcome.Applied))
                    return Result(false, RepairSessionState.Refused);
                // So Explorer aplicado: sem Desfazer exato honesto, recusado
                // sem tocar a fixture e sem consumir o Desfazer de servico.
                if (!items.Where((item, i) => outcomes[i] == RepairItemOutcome.Applied
                        && item.Identidade != ExplorerIdentity).Any())
                {
                    for (int i = 0; i < items.Length; i++)
                        if (outcomes[i] == RepairItemOutcome.Applied)
                            undoOutcomes[i] = RepairUndoOutcome.NoExactUndo;
                    return Result(false, RepairSessionState.Refused);
                }
                undoUsed = true;
            }
            for (int i = items.Length - 1; i >= 0; i--)
            {
                if (Result(true, RepairSessionState.Prepared).Outcomes[i] != RepairItemOutcome.Applied)
                    continue;
                if (items[i].Identidade == ExplorerIdentity)
                {
                    SetUndoOutcome(i, RepairUndoOutcome.NoExactUndo);
                    continue;
                }
                if (IsDisposed)
                {
                    SetUndoOutcome(i, RepairUndoOutcome.Blocked);
                    return Result(true, RepairSessionState.Blocked);
                }
                try
                {
                    if (!active.TryRead(items[i].Identidade, out var current) || current is null
                        || current.Estado != "em-execucao"
                        || current.TipoInicializacao != snapshot[i].TipoInicializacao
                        || current.DependenciasConhecidas != snapshot[i].DependenciasConhecidas
                        || !current.Dependencias.SequenceEqual(snapshot[i].Dependencias))
                    {
                        SetUndoOutcome(i, RepairUndoOutcome.Blocked);
                        return Result(true, RepairSessionState.Blocked);
                    }
                    if (snapshot[i].Estado == "parado")
                        active.StopService(items[i].Identidade);
                    if (!active.TryRead(items[i].Identidade, out var after) || after is null
                        || after.Estado != snapshot[i].Estado
                        || after.TipoInicializacao != snapshot[i].TipoInicializacao)
                    {
                        SetUndoOutcome(i, RepairUndoOutcome.Blocked);
                        return Result(true, RepairSessionState.Blocked);
                    }
                }
                catch (Exception)
                {
                    SetUndoOutcome(i, RepairUndoOutcome.Blocked);
                    return Result(true, RepairSessionState.Blocked);
                }
                SetUndoOutcome(i, RepairUndoOutcome.Restored);
            }
            return Result(true, RepairSessionState.Completed);
        }
        finally { EndOperation(); }
    }

    internal RepairSessionResult ApplyFixture(RepairConfirmation? confirmation,
        CancellationToken token, Action<int, int>? progress = null) =>
        Apply(confirmation, token, progress);
    internal RepairSessionResult UndoFixture() => Undo();

    // Idempotente e thread-safe: nunca espera, nunca lanca e nao
    // interrompe o item em curso (para deterministicamente entre itens).
    public void Dispose()
    {
        lock (gate)
        {
            disposed = true;
            store = null;
        }
    }
}
