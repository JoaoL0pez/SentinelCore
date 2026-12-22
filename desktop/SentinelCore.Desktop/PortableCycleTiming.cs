namespace SentinelCore.Desktop;

internal sealed record PortableTimingStage(string Fonte, string Estado, long? DuracaoMs);
internal sealed record PortableTimingReport(int Schema, string Origem, bool TempoLimite,
    long DuracaoMs, long ForaDosColetoresMs, PortableTimingStage[] Fontes, SecuritySourceTiming[]? DetalhesSeguranca);

// Sequential observation of the existing awaits, using the cycle monotonic clock.
// No provider data, identifiers, persistent state or new collection.
internal sealed class PortableCycleTiming(Func<long> elapsedMs)
{
    private static readonly string[] Catalog = ["status", "environment", "security", "network", "hardware",
        "software", "events", "startup", "network_details", "defender"];
    private readonly Dictionary<string, PortableTimingStage> measured = new(StringComparer.Ordinal);
    private bool active, completed;

    internal async Task<T> MeasureAsync<T>(string source, Func<Task<T>> collect)
    {
        if (active || completed || !Catalog.Contains(source, StringComparer.Ordinal) || measured.ContainsKey(source))
            throw new InvalidOperationException("Invalid timing stage");
        var started = elapsedMs();
        active = true;
        string state = "falha";
        try
        {
            T result = await collect();
            state = "retornou"; // not proof of health or availability of every metric
            return result;
        }
        catch (TimeoutException) { state = "timeout"; throw; }
        catch (OperationCanceledException) { state = "cancelada"; throw; }
        finally
        {
            var duration = elapsedMs() - started;
            active = false;
            if (duration >= 0) measured.Add(source, new(source, state, duration));
        }
    }

    internal PortableTimingReport Complete(string origin, bool timeout, SecuritySourceTiming[]? securityDetails = null)
    {
        if (active || completed || origin is not ("manual" or "periodica"))
            throw new InvalidOperationException("Invalid timing completion");
        var total = elapsedMs();
        var rows = Catalog.Select(source => measured.TryGetValue(source, out var row)
            ? row : new PortableTimingStage(source, "nao_executada", null)).ToArray();
        var sum = rows.Sum(row => row.DuracaoMs ?? 0);
        if (total < sum) throw new InvalidOperationException("Invalid timing duration");
        completed = true;
        // Details are nested observations, not additional cycle stages. Never add their durations twice.
        var security = rows.Single(row => row.Fonte == "security");
        if (security.Estado != "retornou" || securityDetails is null || securityDetails.Length != 3 ||
            !securityDetails.Select(row => row.Fonte).SequenceEqual(new[] { "wsc_antivirus", "wsc_firewall", "bitlocker" }) ||
            securityDetails.Any(row => row.DuracaoMs < 0 ||
                (row.Estado is not ("retornou" or "falha") &&
                 !(row.Fonte == "bitlocker" && row.Estado is ("acesso_negado" or "adiada_acesso_negado")))) ||
            securityDetails.Sum(row => row.DuracaoMs) > security.DuracaoMs.GetValueOrDefault())
            securityDetails = null;
        return new(3, origin, timeout, total, total - sum, rows, securityDetails?.ToArray());
    }
}
