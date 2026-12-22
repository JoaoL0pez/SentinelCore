using System.IO;

namespace SentinelCore.Desktop;

// PROT-04M-A: pure planning only. No filesystem access, signature provider or dispatcher.
// A suggestion is not an identity or authorization. Future UI must confirm the frozen targets.
internal sealed record BatchPlanRow(int Index, string Name, string? Path, string State);
internal sealed record BatchPlan(IReadOnlyList<BatchPlanRow> Rows, int EligibleCount, long ReservedBytes);
internal static class ApplicationBatchPlan
{
    internal const int MaxTargets = 4;
    internal const long MaxReservedBytes = (long)MaxTargets * FileIntegrity.MaxBytes;
    internal static BatchPlan Create(IReadOnlyList<ApplicationCatalogEntry> entries, IReadOnlyList<int> selected, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (entries.Count > 4096 || selected.Count > entries.Count) throw new InvalidDataException("Seleção inválida.");
        var indexes = new HashSet<int>();
        foreach (int index in selected)
        {
            token.ThrowIfCancellationRequested();
            if (index < 0 || index >= entries.Count || !indexes.Add(index)) throw new InvalidDataException("Seleção inválida.");
        }
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rows = new List<BatchPlanRow>();
        int count = 0;
        // Preserve catalog order, independent of selection order. Explicit reasons for every selected record.
        for (int i = 0; i < entries.Count; i++)
        {
            token.ThrowIfCancellationRequested();
            if (!indexes.Contains(i)) continue;
            var entry = entries[i];
            string? path = entry.Candidate;
            string state;
            if (path is null || !FileIntegrity.IsLocalPath(path) || !path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) state = "sem_alvo";
            else if (!paths.Add(path)) state = "duplicado";
            else if (count >= MaxTargets) state = "limite_lote";
            else { count++; state = "a_confirmar"; }
            rows.Add(new(i, entry.Name, state == "a_confirmar" ? path : null, state));
        }
        token.ThrowIfCancellationRequested();
        return new(rows.AsReadOnly(), count, (long)count * FileIntegrity.MaxBytes);
    }
}

// A single synchronous worker, called only after explicit confirmation of the frozen plan.
internal sealed record BatchReadRow(BatchPlanRow Target, string State, FileIntegrityResult? Result);
internal sealed record BatchReadProgress(int Completed, int Total, int Percent, string Name);
internal static class ApplicationBatchRunner
{
    internal static IReadOnlyList<BatchReadRow> Run(BatchPlan plan, bool confirmed, CancellationToken token,
        Action<BatchReadProgress>? progress = null, Func<string, CancellationToken, Action<int>, FileIntegrityResult>? read = null)
    {
        var rows = plan.Rows.ToArray();
        var targets = rows.Where(x => x.State == "a_confirmar").ToArray();
        if (!confirmed || rows.Length > 4096 || targets.Length < 1 || targets.Length > ApplicationBatchPlan.MaxTargets ||
            targets.Length != plan.EligibleCount || plan.ReservedBytes != (long)targets.Length * FileIntegrity.MaxBytes ||
            rows.Select(x => x.Index).Distinct().Count() != rows.Length || rows.Any(x => x.Index < 0 || x.Index >= 4096) ||
            targets.Any(x => x.Path is null || !FileIntegrity.IsLocalPath(x.Path) || !x.Path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) ||
            targets.Select(x => x.Path).Distinct(StringComparer.OrdinalIgnoreCase).Count() != targets.Length ||
            rows.Any(x => x.State != "a_confirmar" && (x.Path is not null || x.State is not ("sem_alvo" or "duplicado" or "limite_lote"))))
            throw new InvalidDataException("Plano não autorizado ou inválido.");
        read ??= (path, cancellation, report) => FileIntegrity.ReadLocal(path, null, cancellation, false, report);
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(token);
        budget.CancelAfter(TimeSpan.FromSeconds(60));
        var result = new List<BatchReadRow>();
        int completed = 0;
        bool stopped = false;
        foreach (var row in rows)
        {
            if (row.State != "a_confirmar") { result.Add(new(row, row.State, null)); continue; }
            if (stopped || budget.IsCancellationRequested) { result.Add(new(row, "nao_iniciado", null)); continue; }
            using var item = CancellationTokenSource.CreateLinkedTokenSource(budget.Token);
            item.CancelAfter(TimeSpan.FromSeconds(20));
            try
            {
                item.Token.ThrowIfCancellationRequested();
                progress?.Invoke(new(completed, targets.Length, 0, row.Name));
                var value = read(row.Path!, item.Token, percent =>
                {
                    item.Token.ThrowIfCancellationRequested();
                    progress?.Invoke(new(completed, targets.Length, Math.Clamp(percent, 0, 100), row.Name));
                });
                item.Token.ThrowIfCancellationRequested();
                if (value.Bytes < 0 || value.Bytes > FileIntegrity.MaxBytes || !FileIntegrity.IsReference(value.Sha256) || value.Signature is not null || value.Matches is not null)
                    throw new InvalidDataException("Resultado inválido.");
                result.Add(new(row, "hash_calculado", value));
            }
            catch (OperationCanceledException)
            { result.Add(new(row, "interrompido", null)); stopped = true; }
            catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or System.Security.SecurityException)
            {
                bool interrupted = item.IsCancellationRequested;
                result.Add(new(row, interrupted ? "interrompido" : "indisponivel", null));
                stopped = interrupted;
            }
            if (!stopped) { completed++; progress?.Invoke(new(completed, targets.Length, 100, row.Name)); }
        }
        return result.AsReadOnly();
    }
}
