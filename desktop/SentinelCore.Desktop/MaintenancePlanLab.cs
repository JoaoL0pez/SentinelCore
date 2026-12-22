using SentinelCore.Core;

namespace SentinelCore.Desktop;

// Metadata-only fixture contract. No paths, file operations, commands or execution authority.
internal enum TemporaryScope { Windows, CurrentUser }
internal enum TemporaryEntryState { EligibleMetadata, Recent, Evidence, Redirected, Unknown, Excluded }
internal sealed record TemporaryEntry(TemporaryEntryState State, long? LogicalBytes);
internal sealed record TemporaryObservation(TemporaryScope Scope, bool Available, bool Complete, TemporaryEntry[] Entries);
internal sealed record TemporaryEstimate(TemporaryScope Scope, string Coverage, long? LogicalBytes, int Candidates, int Excluded);
internal sealed record MaintenanceEstimate(string Coverage, long? LogicalBytes, TemporaryEstimate[] Categories);
internal sealed record MaintenanceAdvice(string Id, string State, string Message);

internal static class MaintenancePlanLab
{
    internal const int MaxEntriesPerScope = 10000;
    internal const long MaxLogicalBytes = 1L << 50;
    // An eligible row is only metadata supplied by a future constrained collector.
    // Never infer eligibility from filename or trust this result for deletion.
    internal static TemporaryEstimate Estimate(TemporaryObservation observation, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        if (!Enum.IsDefined(observation.Scope)) throw new ArgumentException("Unknown scope.");
        TemporaryEstimate Unavailable() => new(observation.Scope, "indisponivel", null, 0, 0);
        if (!observation.Available || observation.Entries is null || observation.Entries.Length > MaxEntriesPerScope) return Unavailable();
        long bytes = 0; int candidates = 0, excluded = 0;
        bool partial = !observation.Complete;
        foreach (var entry in observation.Entries)
        {
            token.ThrowIfCancellationRequested();
            if (entry is null || !Enum.IsDefined(entry.State)) return Unavailable();
            if (entry.State == TemporaryEntryState.EligibleMetadata)
            {
                if (entry.LogicalBytes is not long size || size < 0 || size > MaxLogicalBytes - bytes) return Unavailable();
                bytes += size; candidates++;
            }
            else
            {
                // Excluded entries cannot contribute bytes; unknowns and links limit coverage.
                if (entry.LogicalBytes.HasValue) return Unavailable();
                excluded++;
                partial |= entry.State is TemporaryEntryState.Unknown or TemporaryEntryState.Redirected;
            }
        }
        token.ThrowIfCancellationRequested();
        return new(observation.Scope, partial ? "parcial" : "completa", bytes, candidates, excluded);
    }

    internal static MaintenanceEstimate Plan(TemporaryObservation[] observations, TemporaryScope[] selected, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        if (observations.Length > 2 || selected.Length > 2 || observations.Any(x => x is null || !Enum.IsDefined(x.Scope)) ||
            observations.Select(x => x.Scope).Distinct().Count() != observations.Length ||
            selected.Any(x => !Enum.IsDefined(x)) || selected.Distinct().Count() != selected.Length)
            return new("indisponivel", null, []);
        if (selected.Length == 0) return new("sem_selecao", null, []);
        var results = selected.OrderBy(x => x).Select(scope => Estimate(observations.SingleOrDefault(x => x.Scope == scope) ??
            new(scope, false, false, []), token)).ToArray();
        token.ThrowIfCancellationRequested();
        var known = results.Where(x => x.LogicalBytes.HasValue).ToArray();
        if (known.Length == 0) return new("indisponivel", null, results);
        return new(results.All(x => x.Coverage == "completa") ? "completa" : "parcial", known.Sum(x => x.LogicalBytes!.Value), results);
    }

    internal static MaintenanceAdvice[] Advise(int? cpu, int? ram, int? freeDisk, bool? portable, bool? policyAllowsChanges)
    {
        var rules = MachineMetricRules.Evaluate(cpu, ram, freeDisk);
        return [
            new("OPT-CPU", rules.Cpu.State, "Observe a utilização ao longo do tempo; uma amostra não identifica a causa."),
            new("OPT-RAM", rules.Ram.State, "Revise os processos consumidores; não use liberação artificial de memória."),
            new("OPT-DISK", rules.Disk.State, "Revise o armazenamento e estime temporários antes de qualquer exclusão."),
            new("OPT-POWER", portable is null || policyAllowsChanges is null ? "desconhecido" :
                !policyAllowsChanges.Value ? "bloqueado" : portable.Value ? "preservar" : "revisar",
                "Mantenha o plano atual até avaliar energia, temperatura, bateria, política e necessidade real."),
            new("OPT-STARTUP", "revisar", "Revise o plano de inicialização somente leitura; nenhuma entrada é recomendada ou desativada automaticamente.")
        ];
    }
}
