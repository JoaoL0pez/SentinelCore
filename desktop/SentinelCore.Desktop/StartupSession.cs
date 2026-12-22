using System.Security.Cryptography;
using System.Text;

namespace SentinelCore.Desktop;

// DESK-15B: sessao one-shot de inicializacao seletiva com confirmacao
// vinculada e rollback exato SOMENTE em fixture descartavel. Producao e
// Unavailable sem fallback: escrita real em registro e gate proibido neste
// bloco, sem recomendacao automatica e sem promessa de desempenho. Este
// arquivo nao contem nenhuma API de escrita em registro; a unica superficie
// de escrita e a abstracao de fixture abaixo, compilada apenas nos testes.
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

    // Producao recusada sem fallback enquanto escrita real for gate.
    internal static StartupSession? TryOpenProduction() => null;
    internal static StartupSessionState ProductionState => StartupSessionState.Unavailable;

#if SENTINELCORE_EXECUTOR_FIXTURE
    // Preparacao somente em fixture: prova HKCU Run, identidade exata de
    // cada entrada no Run, selecao validada pelo plano (vazia/inelegivel/
    // duplicado recusados) e snapshot byte a byte incluindo ausencia.
    // Ausencia original so e aceita para desabilitar item habilitado do
    // plano; reabilitar exige os bytes desabilitados presentes (mesmo
    // fechamento nos dois sentidos). Divergencia de estado recusa.
    internal static StartupSession? PrepareFixture(StartupPlan plan, IEnumerable<string> selection,
        string principal, IStartupApprovalFixtureStore store, Func<DateTimeOffset>? clock = null)
    {
        if (store.ScopeProof != HkcuRunScope) return null;
        string[] names;
        try { names = StartupPlanBuilder.ValidateSelection(plan, selection); }
        catch (ArgumentException) { return null; }
        var items = names.Select(n => plan.Itens.Single(i => i.Elegivel && i.Nome == n)).ToArray();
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
#endif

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

#if SENTINELCORE_EXECUTOR_FIXTURE
    // Aplica somente o subconjunto confirmado, item a item, com releitura
    // previa (divergencia bloqueia sem escrever), escrita canonica de 12
    // bytes e releitura de verificacao. Indeterminado interrompe sem retry;
    // cancelamento preserva aplicados e reconcilia o restante.
    internal StartupSessionResult ApplyFixture(StartupConfirmation? confirmation,
        CancellationToken token, Action<int, int>? progress = null)
    {
        if (!Claim(confirmation) || store is null)
            return new(false, StartupSessionState.Refused, outcomes.ToArray());
        for (int i = 0; i < items.Length; i++)
        {
            if (token.IsCancellationRequested)
            {
                for (int j = i; j < items.Length; j++) outcomes[j] = StartupItemOutcome.Cancelled;
                return new(true, StartupSessionState.Cancelled, outcomes.ToArray());
            }
            try
            {
                if (!store.RunEntryExists(items[i].Nome)) throw new InvalidOperationException("Run entry vanished.");
                bool present = store.TryReadApproval(items[i].Nome, out byte[]? current);
                if (!SameBytes(present ? current : null, snapshot[i]))
                {
                    outcomes[i] = StartupItemOutcome.Blocked;
                    return new(true, StartupSessionState.Blocked, outcomes.ToArray());
                }
                byte[] target = TargetBytes(items[i].AcaoProposta);
                store.WriteApproval(items[i].Nome, target);
                bool verified = store.TryReadApproval(items[i].Nome, out byte[]? after)
                    && SameBytes(after, target)
                    && ReadStartup.ApprovalState(after) ==
                        (items[i].AcaoProposta == "desabilitar" ? "desabilitado" : "habilitado");
                if (!verified)
                {
                    outcomes[i] = StartupItemOutcome.Blocked;
                    return new(true, StartupSessionState.Blocked, outcomes.ToArray());
                }
            }
            catch (Exception)
            {
                outcomes[i] = StartupItemOutcome.Blocked;
                return new(true, StartupSessionState.Blocked, outcomes.ToArray());
            }
            outcomes[i] = StartupItemOutcome.Applied;
            try { progress?.Invoke(outcomes.Count(o => o == StartupItemOutcome.Applied), items.Length); }
            catch (Exception)
            {
                return new(true, StartupSessionState.Blocked, outcomes.ToArray());
            }
        }
        return new(true, StartupSessionState.Completed, outcomes.ToArray());
    }

    // Desfazer proprio da sessao: restaura byte a byte o snapshot de cada
    // item aplicado (ausencia original remove o valor criado), em ordem
    // inversa, com releitura de verificacao. One-shot; sem aplicados ou
    // repetido e recusado sem tocar a fixture.
    internal StartupSessionResult UndoFixture()
    {
        lock (gate)
        {
            if (disposed || undoUsed || store is null ||
                !outcomes.Any(o => o == StartupItemOutcome.Applied))
                return new(false, StartupSessionState.Refused, outcomes.ToArray());
            undoUsed = true;
        }
        for (int i = items.Length - 1; i >= 0; i--)
        {
            if (outcomes[i] != StartupItemOutcome.Applied) continue;
            try
            {
                if (snapshot[i] is null) store.DeleteApproval(items[i].Nome);
                else store.WriteApproval(items[i].Nome, snapshot[i]!.ToArray());
                bool present = store.TryReadApproval(items[i].Nome, out byte[]? after);
                if (!SameBytes(present ? after : null, snapshot[i]))
                    return new(true, StartupSessionState.Blocked, outcomes.ToArray());
            }
            catch (Exception)
            {
                return new(true, StartupSessionState.Blocked, outcomes.ToArray());
            }
        }
        return new(true, StartupSessionState.Completed, outcomes.ToArray());
    }
#endif

    public void Dispose()
    {
        lock (gate)
        {
            disposed = true;
            store = null;
        }
    }
}
