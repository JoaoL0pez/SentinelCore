using System.Security.Cryptography;
using System.Text;

namespace SentinelCore.Desktop;

// DESK-15B/25: sessao one-shot de inicializacao seletiva com confirmacao
// vinculada e rollback exato. DESK-25 libera producao somente HKCU
// (StartupRegistryStore): sem recomendacao automatica e sem promessa de
// desempenho. A escrita real vive em StartupProduction.cs; aqui so a
// abstracao de store, usada por fixture e producao.
internal enum StartupSessionState { Prepared, Completed, Blocked, Cancelled, Refused, Unavailable }
internal enum StartupItemOutcome { NotStarted, Applied, Blocked, Cancelled }
internal sealed record StartupSessionResult(bool Accepted, StartupSessionState State,
    StartupItemOutcome[] Outcomes)
{
    internal int Applied => Outcomes.Count(o => o == StartupItemOutcome.Applied);
    internal int BlockedCount => Outcomes.Count(o => o == StartupItemOutcome.Blocked);
    internal int CancelledCount => Outcomes.Count(o => o == StartupItemOutcome.Cancelled);
    internal int Pending => Outcomes.Count(o => o == StartupItemOutcome.NotStarted);
    // Reconciliacao fechada: confirmados = aplicados + bloqueados +
    // cancelados + pendentes. Parcial nunca e conclusao.
    internal bool Reconciles => Outcomes.Length == Applied + BlockedCount + CancelledCount + Pending;
}

// Fixture descartavel (registro falso em memoria nos testes). ScopeProof
// deve provar exatamente o escopo HKCU Run; qualquer outro escopo recusa a
// preparacao. TryReadApproval distingue ausencia (false) de valor presente.
internal interface IStartupApprovalFixtureStore
{
    string ScopeProof { get; }
    bool RunEntryExists(string exactName);
    bool TryReadApproval(string exactName, out byte[]? bytes);
    void WriteApproval(string exactName, byte[] bytes);
    void DeleteApproval(string exactName);
}

internal sealed class StartupConfirmation
{
    internal Guid SessionId { get; }
    internal string SelectionDigest { get; }
    internal string Principal { get; }
    internal string Scope { get; }
    internal DateTimeOffset IssuedUtc { get; }
    internal DateTimeOffset ExpiresUtc { get; }
    internal StartupConfirmation(Guid sessionId, string selectionDigest, string principal,
        string scope, DateTimeOffset issuedUtc, DateTimeOffset expiresUtc)
    {
        SessionId = sessionId; SelectionDigest = selectionDigest; Principal = principal;
        Scope = scope; IssuedUtc = issuedUtc; ExpiresUtc = expiresUtc;
    }
}

internal sealed class StartupSession : IDisposable
{
    internal const string HkcuRunScope = @"HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    internal static readonly TimeSpan MaxConfirmationValidity = TimeSpan.FromMinutes(2);
    private readonly StartupPlanItem[] items;
    private readonly byte[]?[] snapshot; // bytes originais; null = ausencia
    private readonly string principal;
    private readonly Func<DateTimeOffset> clock;
    private readonly Guid sessionId = Guid.NewGuid();
    private readonly string selectionDigest;
    private readonly object gate = new();
    private IStartupApprovalFixtureStore? store;
    private StartupItemOutcome[] outcomes;
    private bool consumed;
    private bool undoUsed;
    private bool disposed;
    private bool operationRunning;
    private readonly ManualResetEventSlim operationEnded = new(true);

    private StartupSession(StartupPlanItem[] items, byte[]?[] snapshot,
        string principal, IStartupApprovalFixtureStore store, Func<DateTimeOffset> clock)
    {
        this.items = items; this.snapshot = snapshot; this.principal = principal;
        this.store = store; this.clock = clock;
        outcomes = items.Select(_ => StartupItemOutcome.NotStarted).ToArray();
        var text = new StringBuilder(HkcuRunScope);
        foreach (var item in items)
            text.Append('\n').Append(item.Identidade).Append(':').Append(item.AcaoProposta);
        selectionDigest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())));
    }

    internal int ItemCount => items.Length;
    internal bool IsDisposed { get { lock (gate) return disposed; } }
    // Desfecho deterministico do Dispose concorrente (15B-01): Dispose nao
    // espera nem lanca; marca a sessao, a operacao em andamento para entre
    // itens (restante Cancelled no Apply, Blocked no Undo), nenhum callback
    // de progresso e invocado apos o Dispose e WaitForOperationEnd observa
    // o fim. Nao chamar WaitForOperationEnd de dentro do callback.
    internal bool WaitForOperationEnd(TimeSpan timeout) => operationEnded.Wait(timeout);

    private StartupItemOutcome[] SnapshotOutcomes() { lock (gate) return outcomes.ToArray(); }
    private void SetOutcome(int i, StartupItemOutcome value) { lock (gate) outcomes[i] = value; }

    // Posse exclusiva da operacao: Apply/Undo concorrentes nao se
    // intercalam; o segundo e recusado sem tocar a fixture. A referencia
    // local da store sobrevive ao Dispose concorrente.
    private bool TryBeginOperation(out IStartupApprovalFixtureStore? active)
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

    // DESK-25: producao HKCU somente, principal = SID do usuario atual.
    internal static StartupSession? TryOpenProduction(StartupPlan plan,
        IEnumerable<string> selection) =>
        Prepare(plan, selection, StartupRegistryStore.CurrentPrincipal(),
            new StartupRegistryStore());
    internal static StartupSessionState ProductionState => StartupSessionState.Prepared;

    // Preparacao (fixture ou producao HKCU): prova HKCU Run, identidade exata de
    // cada entrada no Run, selecao validada pelo plano (vazia/inelegivel/
    // duplicado recusados) e snapshot byte a byte incluindo ausencia.
    // Ausencia original so e aceita para desabilitar item habilitado do
    // plano; reabilitar exige os bytes desabilitados presentes (mesmo
    // fechamento nos dois sentidos). Divergencia de estado recusa.
    internal static StartupSession? Prepare(StartupPlan plan, IEnumerable<string> selection,
        string principal, IStartupApprovalFixtureStore store, Func<DateTimeOffset>? clock = null)
    {
        if (store.ScopeProof != HkcuRunScope) return null;
        string[] names;
        try { names = StartupPlanBuilder.ValidateSelection(plan, selection); }
        catch (ArgumentException) { return null; }
        var items = names.Select(n => plan.Itens.Single(i => i.Elegivel && i.Nome == n)).ToArray();
        // DESK-66/AUD-54 defesa em profundidade: plano forjado nao desativa
        // item protegido pelo catalogo, mesmo marcado elegivel.
        if (items.Any(i => i.AcaoProposta == "desabilitar" &&
                StartupIntelligence.IsProtected(i.Nome))) return null;
        var snapshot = new byte[]?[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            if (!store.RunEntryExists(items[i].Nome)) return null;
            bool present = store.TryReadApproval(items[i].Nome, out byte[]? bytes);
            if (!present)
            {
                if (items[i].AcaoProposta != "desabilitar") return null;
                snapshot[i] = null;
                continue;
            }
            if (bytes is null || ReadStartup.ApprovalState(bytes) != items[i].EstadoAtual) return null;
            snapshot[i] = bytes.ToArray();
        }
        return new(items, snapshot, principal, store, clock ?? (() => DateTimeOffset.UtcNow));
    }

    internal static StartupSession? PrepareFixture(StartupPlan plan, IEnumerable<string> selection,
        string principal, IStartupApprovalFixtureStore store, Func<DateTimeOffset>? clock = null) =>
        Prepare(plan, selection, principal, store, clock);

    internal StartupConfirmation Confirm(TimeSpan? validity = null)
    {
        var now = clock();
        var span = validity ?? MaxConfirmationValidity;
        if (span > MaxConfirmationValidity) span = MaxConfirmationValidity;
        return new(sessionId, selectionDigest, principal, HkcuRunScope, now, now + span);
    }

    private bool Claim(StartupConfirmation? confirmation)
    {
        lock (gate)
        {
            if (consumed || disposed) return false;
            consumed = true;
            var now = clock();
            return confirmation is not null && confirmation.SessionId == sessionId &&
                confirmation.SelectionDigest == selectionDigest &&
                confirmation.Principal == principal && confirmation.Scope == HkcuRunScope &&
                now >= confirmation.IssuedUtc && now <= confirmation.ExpiresUtc;
        }
    }

    private static byte[] TargetBytes(string action)
    {
        var bytes = new byte[12];
        bytes[0] = action == "desabilitar" ? (byte)3 : (byte)2;
        return bytes;
    }

    private static bool SameBytes(byte[]? a, byte[]? b) =>
        a is null ? b is null : b is not null && a.AsSpan().SequenceEqual(b);

    // Aplica somente o subconjunto confirmado, item a item, com releitura
    // previa (divergencia bloqueia sem escrever), escrita canonica de 12
    // bytes e releitura de verificacao. Indeterminado interrompe sem retry;
    // cancelamento preserva aplicados e reconcilia o restante.
    internal StartupSessionResult Apply(StartupConfirmation? confirmation,
        CancellationToken token, Action<int, int>? progress = null)
    {
        if (!TryBeginOperation(out var active) || active is null)
            return new(false, StartupSessionState.Refused, SnapshotOutcomes());
        try
        {
            if (!Claim(confirmation))
                return new(false, StartupSessionState.Refused, SnapshotOutcomes());
            for (int i = 0; i < items.Length; i++)
            {
                if (token.IsCancellationRequested || IsDisposed)
                {
                    for (int j = i; j < items.Length; j++) SetOutcome(j, StartupItemOutcome.Cancelled);
                    return new(true, StartupSessionState.Cancelled, SnapshotOutcomes());
                }
                try
                {
                    if (!active.RunEntryExists(items[i].Nome)) throw new InvalidOperationException("Run entry vanished.");
                    bool present = active.TryReadApproval(items[i].Nome, out byte[]? current);
                    if (!SameBytes(present ? current : null, snapshot[i]))
                    {
                        SetOutcome(i, StartupItemOutcome.Blocked);
                        return new(true, StartupSessionState.Blocked, SnapshotOutcomes());
                    }
                    byte[] target = TargetBytes(items[i].AcaoProposta);
                    active.WriteApproval(items[i].Nome, target);
                    bool verified = active.TryReadApproval(items[i].Nome, out byte[]? after)
                        && SameBytes(after, target)
                        && ReadStartup.ApprovalState(after) ==
                            (items[i].AcaoProposta == "desabilitar" ? "desabilitado" : "habilitado");
                    if (!verified)
                    {
                        SetOutcome(i, StartupItemOutcome.Blocked);
                        return new(true, StartupSessionState.Blocked, SnapshotOutcomes());
                    }
                }
                catch (Exception)
                {
                    SetOutcome(i, StartupItemOutcome.Blocked);
                    return new(true, StartupSessionState.Blocked, SnapshotOutcomes());
                }
                SetOutcome(i, StartupItemOutcome.Applied);
                if (progress is not null && !IsDisposed)
                {
                    try { progress(SnapshotOutcomes().Count(o => o == StartupItemOutcome.Applied), items.Length); }
                    catch (Exception)
                    {
                        return new(true, StartupSessionState.Blocked, SnapshotOutcomes());
                    }
                }
            }
            return new(true, StartupSessionState.Completed, SnapshotOutcomes());
        }
        finally { EndOperation(); }
    }

    // Desfazer proprio da sessao: restaura byte a byte o snapshot de cada
    // item aplicado (ausencia original remove o valor criado), em ordem
    // inversa, com releitura de verificacao. One-shot; sem aplicados ou
    // repetido e recusado sem tocar a fixture. Dispose concorrente para
    // entre itens com Blocked deterministico, sem novas escritas.
    internal StartupSessionResult Undo()
    {
        if (!TryBeginOperation(out var active) || active is null)
            return new(false, StartupSessionState.Refused, SnapshotOutcomes());
        try
        {
            lock (gate)
            {
                if (undoUsed || !outcomes.Any(o => o == StartupItemOutcome.Applied))
                    return new(false, StartupSessionState.Refused, outcomes.ToArray());
                undoUsed = true;
            }
            for (int i = items.Length - 1; i >= 0; i--)
            {
                if (SnapshotOutcomes()[i] != StartupItemOutcome.Applied) continue;
                if (IsDisposed)
                    return new(true, StartupSessionState.Blocked, SnapshotOutcomes());
                try
                {
                    // Divergencia desde o Apply bloqueia sem escrever: so
                    // restaura se o atual for exatamente o alvo aplicado.
                    bool currentPresent = active.TryReadApproval(items[i].Nome, out byte[]? current);
                    if (!SameBytes(currentPresent ? current : null, TargetBytes(items[i].AcaoProposta)))
                        return new(true, StartupSessionState.Blocked, SnapshotOutcomes());
                    if (snapshot[i] is null) active.DeleteApproval(items[i].Nome);
                    else active.WriteApproval(items[i].Nome, snapshot[i]!.ToArray());
                    bool present = active.TryReadApproval(items[i].Nome, out byte[]? after);
                    if (!SameBytes(present ? after : null, snapshot[i]))
                        return new(true, StartupSessionState.Blocked, SnapshotOutcomes());
                }
                catch (Exception)
                {
                    return new(true, StartupSessionState.Blocked, SnapshotOutcomes());
                }
            }
            return new(true, StartupSessionState.Completed, SnapshotOutcomes());
        }
        finally { EndOperation(); }
    }

    internal StartupSessionResult ApplyFixture(StartupConfirmation? confirmation,
        CancellationToken token, Action<int, int>? progress = null) =>
        Apply(confirmation, token, progress);
    internal StartupSessionResult UndoFixture() => Undo();

    // Idempotente e thread-safe: chamadas concorrentes/repetidas apenas
    // marcam a sessao; nunca esperam, nunca lancam e nao interrompem o
    // item em curso (a operacao para deterministicamente entre itens).
    public void Dispose()
    {
        lock (gate)
        {
            disposed = true;
            store = null;
        }
    }
}
