using System;
using System.Collections.Generic;
using System.Linq;

namespace SentinelCore.Desktop;

// DESK-15A: elegibilidade e plano de inicializacao SOMENTE LEITURA.
// Nenhuma escrita, nenhuma recomendacao automatica, nenhuma promessa de
// desempenho. Producao nao tem acao neste bloco.
internal sealed record StartupPlanItem(string Nome, string Origem, string EstadoAtual, string AcaoProposta, bool Elegivel, string Motivo);
internal sealed record StartupPlanCounts(string Origem, int Habilitados, int Desabilitados, int Desconhecidos);
internal sealed record StartupPlan(StartupPlanItem[] Itens, StartupPlanCounts[] Contagens, string[] SelecaoInicial);

internal static class StartupPlanBuilder
{
    internal const int MaxSelection = 32;

    internal static StartupPlan Build(StartupSnapshot snapshot)
    {
        var sourceState = snapshot.Fontes.ToDictionary(f => f.Origem, f => f.Estado, StringComparer.Ordinal);
        var items = snapshot.Entradas.Select(e =>
        {
            bool user = e.Origem == "user";
            bool known = e.Estado is "habilitado" or "desabilitado";
            bool sourceOk = sourceState.TryGetValue(e.Origem, out var st) && st == "consultada";
            bool eligible = user && known && sourceOk;
            string reason = eligible ? "elegivel"
                : !user ? "origem-maquina"
                : !known ? "estado-desconhecido"
                : "fonte-parcial-ou-indisponivel";
            string action = eligible ? (e.Estado == "habilitado" ? "desabilitar" : "reabilitar") : "nenhuma";
            return new StartupPlanItem(e.Nome, e.Origem, e.Estado, action, eligible, reason);
        }).ToArray();
        var counts = snapshot.Fontes.Select(f => new StartupPlanCounts(f.Origem,
            snapshot.Entradas.Count(e => e.Origem == f.Origem && e.Estado == "habilitado"),
            snapshot.Entradas.Count(e => e.Origem == f.Origem && e.Estado == "desabilitado"),
            snapshot.Entradas.Count(e => e.Origem == f.Origem && e.Estado == "desconhecido"))).ToArray();
        // Selecao inicialmente vazia: nada pre-marcado, sem recomendacao.
        return new StartupPlan(items, counts, []);
    }

    internal static string[] ValidateSelection(StartupPlan plan, IEnumerable<string> names)
    {
        var list = names.ToArray();
        if (list.Length is < 1 or > MaxSelection) throw new ArgumentException("Selecao deve ter de 1 a 32 itens.");
        if (list.Distinct(StringComparer.OrdinalIgnoreCase).Count() != list.Length) throw new ArgumentException("Selecao com duplicados.");
        var eligible = new HashSet<string>(plan.Itens.Where(i => i.Elegivel).Select(i => i.Nome), StringComparer.OrdinalIgnoreCase);
        foreach (string name in list)
            if (!eligible.Contains(name)) throw new ArgumentException($"Item inelegivel ou inexistente: {name}");
        return list;
    }
}
