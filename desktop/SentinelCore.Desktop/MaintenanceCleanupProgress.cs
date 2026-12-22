namespace SentinelCore.Desktop;

// DESK-14C: progress, cancellation and reconciled results (no WPF).
// Bytes are always "observed/confirmed" logical bytes, never "freed":
// production stays refused/Unavailable today, so nothing here may promise
// released space. A partial outcome is never presented as completion, an
// indeterminate (blocked/defect) outcome stops the run with no retry, and
// counts and bytes always reconcile:
//   total = observed + blocked + cancelled + pending   (count and bytes)
internal sealed record CleanupProgressSnapshot(
    int Completed, int Total, long ObservedBytes, long TotalBytes,
    CleanupTargetOutcome[] Outcomes)
{
    internal int ObservedCount => Outcomes.Count(o => o == CleanupTargetOutcome.Observed);
    internal int BlockedCount => Outcomes.Count(o => o == CleanupTargetOutcome.Blocked);
    internal int CancelledCount => Outcomes.Count(o => o == CleanupTargetOutcome.Cancelled);
    internal int PendingCount => Outcomes.Count(o => o == CleanupTargetOutcome.NotStarted);
    internal double Fraction => Total == 0 ? 0 : (double)Completed / Total;
}

internal sealed record CleanupRunSummary(
    CleanupFlowState State, int Total, long TotalBytes,
    int ObservedCount, long ObservedBytes,
    int BlockedCount, long BlockedBytes,
    int CancelledCount, long CancelledBytes,
    int PendingCount, long PendingBytes,
    bool Defect, CleanupTargetOutcome[] Outcomes)
{
    internal bool IsPartial => State != CleanupFlowState.Completed || PendingCount > 0 ||
        BlockedCount > 0 || CancelledCount > 0;
    internal bool IsIndeterminate => BlockedCount > 0 || Defect;
    internal bool Reconciles =>
        Total == ObservedCount + BlockedCount + CancelledCount + PendingCount &&
        TotalBytes == ObservedBytes + BlockedBytes + CancelledBytes + PendingBytes &&
        Outcomes.Length == Total;

    internal static CleanupRunSummary Build(CleanupFlowState state,
        IReadOnlyList<CleanupSelectionItem> selection, CleanupTargetOutcome[] outcomes, bool defect)
    {
        long BytesOf(CleanupTargetOutcome outcome) => selection
            .Select((item, i) => i < outcomes.Length && outcomes[i] == outcome ? item.Bytes : 0).Sum();
        int CountOf(CleanupTargetOutcome outcome) => outcomes.Count(o => o == outcome);
        return new(state, selection.Count, selection.Sum(i => i.Bytes),
            CountOf(CleanupTargetOutcome.Observed), BytesOf(CleanupTargetOutcome.Observed),
            CountOf(CleanupTargetOutcome.Blocked), BytesOf(CleanupTargetOutcome.Blocked),
            CountOf(CleanupTargetOutcome.Cancelled), BytesOf(CleanupTargetOutcome.Cancelled),
            CountOf(CleanupTargetOutcome.NotStarted), BytesOf(CleanupTargetOutcome.NotStarted),
            defect, (CleanupTargetOutcome[])outcomes.Clone());
    }

    // Honest pt-BR presentation. Never freed-space wording: observed/confirmed
    // logical bytes only, partial never worded as conclusion, indeterminate
    // stops without retry and says so. No file was deleted in this version.
    internal string Headline => State switch
    {
        CleanupFlowState.Completed when !IsPartial =>
            "Reobservação concluída dos itens confirmados. Nenhum arquivo foi excluído nesta versão.",
        CleanupFlowState.Cancelled =>
            "Resultado parcial — cancelado, não é conclusão. Nenhum arquivo foi excluído.",
        CleanupFlowState.Blocked =>
            "Resultado parcial — interrompido por bloqueio/indeterminado, sem nova tentativa automática. Nenhum arquivo foi excluído.",
        CleanupFlowState.Unavailable =>
            "Execução de limpeza indisponível nesta versão: autoridade de produção não provisionada. Nenhum arquivo foi excluído.",
        CleanupFlowState.Expired =>
            "Confirmação expirada. Nada foi executado; nenhum arquivo foi excluído.",
        CleanupFlowState.Refused =>
            "Execução recusada. Nada foi executado; nenhum arquivo foi excluído.",
        _ => "Resultado parcial — não é conclusão. Nenhum arquivo foi excluído.",
    };

    internal string[] Lines(IReadOnlyList<CleanupSelectionItem> selection, Func<long, string> formatBytes)
    {
        var lines = new List<string>
        {
            Headline,
            $"Confirmados: {Total} item(ns) · {formatBytes(TotalBytes)} lógicos.",
            $"Observados: {ObservedCount} · {formatBytes(ObservedBytes)} observados/confirmados.",
            $"Bloqueados/indeterminados: {BlockedCount} · {formatBytes(BlockedBytes)}.",
            $"Cancelados: {CancelledCount} · {formatBytes(CancelledBytes)}.",
            $"Pendentes (não iniciados): {PendingCount} · {formatBytes(PendingBytes)}.",
        };
        if (Defect) lines.Add("Falha interna registrada como defeito (detalhes não exibidos); sem nova tentativa automática.");
        for (int i = 0; i < selection.Count && i < Outcomes.Length; i++)
            lines.Add($"· {selection[i].Name} · {formatBytes(selection[i].Bytes)} · {OutcomeLabel(Outcomes[i])}");
        return lines.ToArray();
    }

    internal static string OutcomeLabel(CleanupTargetOutcome outcome) => outcome switch
    {
        CleanupTargetOutcome.Observed => "observado",
        CleanupTargetOutcome.Blocked => "bloqueado/indeterminado",
        CleanupTargetOutcome.Cancelled => "cancelado",
        _ => "pendente",
    };
}
