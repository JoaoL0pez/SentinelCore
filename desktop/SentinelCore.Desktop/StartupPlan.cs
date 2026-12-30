using System;
using System.Collections.Generic;
using System.Linq;

namespace SentinelCore.Desktop;

// DESK-15A: elegibilidade e plano de inicializacao SOMENTE LEITURA.
// Nenhuma escrita, nenhuma recomendacao automatica, nenhuma promessa de
// desempenho. Producao nao tem acao neste bloco.
internal sealed record StartupPlanItem(string Nome, string Origem, string EstadoAtual, string AcaoProposta, bool Elegivel, string Motivo, string Identidade);
internal sealed record StartupPlanCounts(string Origem, int Habilitados, int Desabilitados, int Desconhecidos, int Inesperados);
internal sealed record StartupPlan(StartupPlanItem[] Itens, StartupPlanCounts[] Contagens, string[] SelecaoInicial);

internal static class StartupPlanBuilder
{
    internal const int MaxSelection = 32;

    internal static StartupPlan Build(StartupSnapshot snapshot)
    {
        var sourceState = snapshot.Fontes.ToDictionary(f => f.Origem, f => f.Estado, StringComparer.Ordinal);
        // DESK-15B ressalvas: identidade exata = origem + nome exato; duplicados
        // (mesma identidade ignorando caixa) sao inelegiveis, nunca resolvidos
        // por alias. Estado fora do conjunto fechado conta como inesperado.
        var identities = snapshot.Entradas.GroupBy(e => e.Origem + "\n" + e.Nome, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);
        var items = snapshot.Entradas.Select(e =>
        {
            bool user = e.Origem == "user";
            bool known = e.Estado is "habilitado" or "desabilitado";
            bool sourceOk = sourceState.TryGetValue(e.Origem, out var st) && st == "consultada";
            bool duplicate = identities[e.Origem + "\n" + e.Nome] > 1;
            // DESK-66/AUD-54: protegido pelo catalogo (seguranca/driver/
            // sync) nao e desativavel; reabilitar protegido e permitido.
            bool protectedDisable = e.Estado == "habilitado" &&
                StartupIntelligence.IsProtected(e.Nome);
            bool eligible = user && known && sourceOk && !duplicate && !protectedDisable;
            string reason = eligible ? "elegivel"
                : !user ? "origem-maquina"
                : duplicate ? "duplicado"
                : protectedDisable ? "protegido-catalogo"
                : !known ? "estado-desconhecido"
                : "fonte-parcial-ou-indisponivel";
            string action = eligible ? (e.Estado == "habilitado" ? "desabilitar" : "reabilitar") : "nenhuma";
            return new StartupPlanItem(e.Nome, e.Origem, e.Estado, action, eligible, reason, e.Origem + "\n" + e.Nome);
        }).ToArray();
        var origins = snapshot.Fontes.Select(f => f.Origem)
            .Union(snapshot.Entradas.Select(e => e.Origem), StringComparer.Ordinal);
        var counts = origins.Select(o => new StartupPlanCounts(o,
            snapshot.Entradas.Count(e => e.Origem == o && e.Estado == "habilitado"),
            snapshot.Entradas.Count(e => e.Origem == o && e.Estado == "desabilitado"),
            snapshot.Entradas.Count(e => e.Origem == o && e.Estado == "desconhecido"),
            snapshot.Entradas.Count(e => e.Origem == o && e.Estado is not ("habilitado" or "desabilitado" or "desconhecido")))).ToArray();
        // Selecao inicialmente vazia: nada pre-marcado, sem recomendacao.
        return new StartupPlan(items, counts, []);
    }

    internal static string[] ValidateSelection(StartupPlan plan, IEnumerable<string> names)
    {
        var list = names.ToArray();
        if (list.Length is < 1 or > MaxSelection) throw new ArgumentException("Selecao deve ter de 1 a 32 itens.");
        if (list.Distinct(StringComparer.OrdinalIgnoreCase).Count() != list.Length) throw new ArgumentException("Selecao com duplicados.");
        // Identidade exata: o nome selecionado deve ser byte a byte o nome
        // elegivel do plano; alias de caixa diferente e recusado.
        var eligible = new HashSet<string>(plan.Itens.Where(i => i.Elegivel).Select(i => i.Nome), StringComparer.Ordinal);
        foreach (string name in list)
            if (!eligible.Contains(name)) throw new ArgumentException($"Item inelegivel ou inexistente: {name}");
        return list;
    }
}
