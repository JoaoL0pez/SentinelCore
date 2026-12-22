using System;
using System.Collections.Generic;
using System.Linq;

namespace SentinelCore.Desktop;

// DESK-16A: elegibilidade de reparos SOMENTE LEITURA, catalogo fechado
// (spooler de impressao, servico de audio, Explorer do usuario atual).
// Nenhuma escrita, nenhuma execucao, nenhuma recomendacao automatica,
// nenhuma promessa de correcao: reiniciar pode restabelecer, nao comprova
// causa nem garante resolucao. Producao bloqueada neste bloco; execucao
// real e gate proprio pos-DESK-16D, item a item.
internal sealed record RepairObservation(string Identidade, string Escopo, string Estado, string TipoInicializacao, string Fonte);
internal sealed record RepairSnapshot(int Schema, DateTimeOffset CapturadoEm, string[] FontesConsultadas, RepairObservation[] Observacoes);
internal sealed record RepairPlanItem(string Identidade, string Nome, string EstadoAtual, string TipoInicializacao,
    string AcaoProposta, bool Elegivel, string Motivo, bool Reversivel, string Aviso);
internal sealed record RepairPlanCounts(int Elegiveis, int Inelegiveis, int Inesperados, int ForaDoCatalogo);
internal sealed record RepairPlan(RepairPlanItem[] Itens, RepairPlanCounts Contagens, string[] SelecaoInicial, bool Expirado);

internal static class RepairPlanBuilder
{
    internal const int MaxSelection = 3;
    // Sessao/timeout: snapshot de elegibilidade vale no maximo 2 minutos,
    // alinhado a confirmacao vinculada dos blocos DESK-14/15. Snapshot
    // expirado ou do futuro torna todos os itens inelegiveis.
    internal static readonly TimeSpan MaxSnapshotAge = TimeSpan.FromMinutes(2);

    // Catalogo fechado com identidade exata. Alias de caixa ou nome
    // parecido nunca resolve para o item do catalogo.
    private static readonly (string Identidade, string Nome, string Escopo, bool Reversivel, string Aviso)[] Catalog =
    [
        ("servico:Spooler", "Spooler de impressao", "maquina", true,
            "Impressoes em andamento podem ser interrompidas e trabalhos na fila podem ser afetados; o estado do servico e restauravel, trabalhos de impressao nao sao garantidos."),
        ("servico:Audiosrv", "Servico de audio do Windows", "maquina", true,
            "Audio em reproducao pode ser interrompido e servicos dependentes podem ser afetados; o estado do servico e restauravel, a reproducao em curso nao."),
        ("processo:explorer.exe", "Explorer (shell do usuario atual)", "usuario-atual", false,
            "Irreversivel quanto ao estado anterior exato: janelas do shell fecham e nao ha Desfazer exato; relancar o Explorer nao restaura janelas, posicoes ou estado da sessao."),
    ];

    // Estados fechados. Transitorios e desconhecidos sao inelegiveis;
    // qualquer outro valor conta como inesperado, nunca como conhecido.
    private static readonly string[] KnownStates = ["em-execucao", "parado"];
    private static readonly string[] TransitionalStates = ["iniciando", "parando", "pausado", "continuando"];
    // Tipos de inicializacao fechados por natureza do item. Servico
    // desabilitado NUNCA e elegivel: iniciar/reiniciar exigiria alterar
    // o tipo de inicializacao, que e gate proprio fora do DESK-16.
    // Desconhecido e qualquer outro valor sao inelegiveis com motivo
    // explicito; Explorer so aceita "nao-aplicavel".
    private static readonly string[] EligibleServiceStartupTypes =
        ["automatico", "automatico-atrasado", "manual"];
    private static readonly string[] KnownServiceStartupTypes =
        ["automatico", "automatico-atrasado", "manual", "desabilitado", "desconhecido"];

    private static string StartupTypeReason(string identity, string startupType) =>
        identity == "processo:explorer.exe"
            ? startupType == "nao-aplicavel" ? "elegivel"
                : startupType == "desconhecido" ? "tipo-inicializacao-desconhecido"
                : "tipo-inicializacao-incompativel"
            : EligibleServiceStartupTypes.Contains(startupType) ? "elegivel"
            : startupType == "desabilitado" ? "tipo-inicializacao-desabilitado"
            : startupType == "desconhecido" ? "tipo-inicializacao-desconhecido"
            : "tipo-inicializacao-inesperado";

    private static bool UnexpectedStartupType(string identity, string startupType) =>
        identity == "processo:explorer.exe"
            ? startupType is not ("nao-aplicavel" or "desconhecido")
            : !KnownServiceStartupTypes.Contains(startupType);

    internal static RepairPlan Build(RepairSnapshot snapshot, DateTimeOffset agora)
    {
        bool expired = agora < snapshot.CapturadoEm || agora - snapshot.CapturadoEm > MaxSnapshotAge;
        var sources = new HashSet<string>(snapshot.FontesConsultadas, StringComparer.Ordinal);
        var catalogIds = new HashSet<string>(Catalog.Select(c => c.Identidade), StringComparer.Ordinal);
        int foraDoCatalogo = snapshot.Observacoes.Count(o => !catalogIds.Contains(o.Identidade));
        int inesperados = snapshot.Observacoes.Count(o =>
            catalogIds.Contains(o.Identidade)
            && ((!KnownStates.Contains(o.Estado) && !TransitionalStates.Contains(o.Estado)
                    && o.Estado != "desconhecido")
                || UnexpectedStartupType(o.Identidade, o.TipoInicializacao)));

        var items = Catalog.Select(entry =>
        {
            // Identidade exata byte a byte; duplicados (inclusive alias de
            // caixa do mesmo alvo) sao inelegiveis, nunca resolvidos.
            var exact = snapshot.Observacoes.Where(o => o.Identidade == entry.Identidade).ToArray();
            var aliases = snapshot.Observacoes.Count(o =>
                !catalogIds.Contains(o.Identidade)
                && string.Equals(o.Identidade, entry.Identidade, StringComparison.OrdinalIgnoreCase));
            var obs = exact.Length == 1 ? exact[0] : null;
            string state = obs?.Estado ?? "desconhecido";
            string startupType = obs?.TipoInicializacao ?? "desconhecido";
            string reason =
                expired ? "snapshot-expirado"
                : exact.Length > 1 || aliases > 0 ? "duplicado"
                : obs is null ? "nao-observado"
                : !sources.Contains(obs.Fonte) ? "fonte-nao-consultada"
                : obs.Escopo != entry.Escopo ? "escopo-divergente"
                : TransitionalStates.Contains(state) ? "estado-transitorio"
                : state == "desconhecido" ? "estado-desconhecido"
                : !KnownStates.Contains(state) ? "estado-inesperado"
                : StartupTypeReason(entry.Identidade, startupType);
            bool eligible = reason == "elegivel";
            // Semantica honesta: parado = iniciar (nunca "reiniciar");
            // em execucao = reiniciar. Explorer parado = iniciar-shell,
            // sem promessa de restaurar sessao anterior.
            string action = !eligible ? "nenhuma"
                : entry.Identidade == "processo:explorer.exe"
                    ? (state == "em-execucao" ? "reiniciar-shell" : "iniciar-shell")
                    : (state == "em-execucao" ? "reiniciar" : "iniciar");
            return new RepairPlanItem(entry.Identidade, entry.Nome, state, startupType, action,
                eligible, reason, entry.Reversivel, entry.Aviso);
        }).ToArray();

        var counts = new RepairPlanCounts(
            items.Count(i => i.Elegivel), items.Count(i => !i.Elegivel), inesperados, foraDoCatalogo);
        // Selecao inicialmente vazia: nada pre-marcado, sem recomendacao.
        return new RepairPlan(items, counts, [], expired);
    }

    internal static string[] ValidateSelection(RepairPlan plan, IEnumerable<string> identities)
    {
        if (plan.Expirado) throw new ArgumentException("Snapshot expirado: recolher elegibilidade.");
        var list = identities.ToArray();
        if (list.Length is < 1 or > MaxSelection) throw new ArgumentException("Selecao deve ter de 1 a 3 itens.");
        if (list.Distinct(StringComparer.OrdinalIgnoreCase).Count() != list.Length)
            throw new ArgumentException("Selecao com duplicados.");
        // Identidade exata: selecao deve ser byte a byte a identidade
        // elegivel do catalogo; alias de caixa e recusado.
        var eligible = new HashSet<string>(
            plan.Itens.Where(i => i.Elegivel).Select(i => i.Identidade), StringComparer.Ordinal);
        foreach (string id in list)
            if (!eligible.Contains(id)) throw new ArgumentException($"Item inelegivel ou fora do catalogo: {id}");
        return list;
    }
}
