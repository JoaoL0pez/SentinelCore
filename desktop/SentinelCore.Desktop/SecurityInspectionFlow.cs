using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SentinelCore.Desktop;

// DESK-17C: fluxo de vistoria de seguranca SOMENTE LEITURA, sem WPF.
// So roda por gesto explicito (RunAsync chamado pela janela); compoe os
// coletores ja existentes (Defender, WSC/BitLocker, ambiente/UAC e
// historico do Defender) com progresso por fonte, cancelamento
// cooperativo entre fontes e resultado VOLATIL na sessao: nada e
// persistido, exportado ou enviado. Falha de uma fonte nao vira ok:
// a fonte foi tentada e o achado fica desconhecido/indisponivel com
// motivo. Cancelar nao publica resultado parcial como conclusao.
// Nenhuma escrita, verificacao iniciada, acao sobre ameaca ou rede
// neste fluxo; complementar ao Defender/antivirus principal.
internal enum SecurityInspectionFlowState { Idle, Running, Completed, Cancelled }

internal sealed record SecurityInspectionSourceProgress(
    string Fonte, string Rotulo, int Concluidas, int Total, bool Terminou);

// Confirmacao vinculada ao escopo exibido: so o gesto de confirmar
// no painel emite uma, valida por ate 2 minutos e apenas para as
// linhas de escopo vigentes. Sem ela, RunAsync nao coleta nada.
internal sealed record SecurityInspectionConfirmation(
    DateTimeOffset ConfirmadoEm, string Escopo, Guid Vinculo = default);

internal sealed record SecurityInspectionResult(
    SecurityInspection Inspecao,
    DefenderHistorySnapshot Historico,
    DateTimeOffset ConcluidoEm);

internal sealed class SecurityInspectionFlow : IDisposable
{
    internal static readonly (string Fonte, string Rotulo)[] Sources =
    [
        ("defender", "Defender — postura"),
        ("wsc", "Central de Seguranca e BitLocker"),
        ("uac", "UAC — configuracao"),
        ("historico", "Historico de deteccoes do Defender (30 dias)")
    ];

    private readonly Func<CancellationToken, Task<DefenderSnapshot?>> defender;
    private readonly Func<CancellationToken, Task<SecuritySample?>> security;
    private readonly Func<CancellationToken, Task<EnvironmentSample?>> environment;
    private readonly Func<string?, CancellationToken, Task<DefenderHistorySnapshot>> history;
    private readonly Func<DateTimeOffset> clock;
    private readonly object gate = new();
    private bool disposed;
    private bool running;
    private int generation;
    private SecurityInspectionConfirmation? pendingConfirmation;
    private SecurityInspectionResult? result;
    // Retencao maxima do resultado volatil: 5 minutos (frescor 17A).
    internal static readonly TimeSpan ResultRetention = TimeSpan.FromMinutes(5);

    internal SecurityInspectionFlowState State { get; private set; } =
        SecurityInspectionFlowState.Idle;
    // Resultado volátil: vive só nesta instância, por ate 5 minutos;
    // expirado, e descartado na leitura (nunca exibido como atual).
    internal SecurityInspectionResult? Result
    {
        get
        {
            lock (gate)
            {
                if (result is not null
                    && (disposed || clock() - result.ConcluidoEm > ResultRetention
                        || result.ConcluidoEm > clock()))
                {
                    result = null;
                    if (!running && !disposed) State = SecurityInspectionFlowState.Idle;
                }
                return result;
            }
        }
        private set { lock (gate) result = value; }
    }
    internal bool IsDisposed { get { lock (gate) return disposed; } }

    internal SecurityInspectionFlow(
        Func<CancellationToken, Task<DefenderSnapshot?>> defender,
        Func<CancellationToken, Task<SecuritySample?>> security,
        Func<CancellationToken, Task<EnvironmentSample?>> environment,
        Func<string?, CancellationToken, Task<DefenderHistorySnapshot>> history,
        Func<DateTimeOffset>? clock = null)
    {
        this.defender = defender;
        this.security = security;
        this.environment = environment;
        this.history = history;
        this.clock = clock ?? (() => DateTimeOffset.UtcNow);
    }

    internal static SecurityInspectionFlow CreateProduction() => new(
        token => ReadDefender.CollectAsync(token),
        async token => await ReadSecurity.CollectAsync(token),
        async token => await ReadEnvironment.CollectAsync(token),
        (mode, token) => ReadDefenderHistory.CollectAsync(mode, token));

    // Emitida ao abrir o painel de escopo, vinculada a esta
    // instancia e de uso unico: RunAsync consome a pendente exata;
    // confirmacao forjada, de outra instancia, expirada ou reusada
    // (replay) nao coleta nada. Voltar/Dispose invalida a pendente.
    internal SecurityInspectionConfirmation CreateConfirmation()
    {
        lock (gate)
        {
            pendingConfirmation = new(clock(),
                SecurityInspectionPresentation.ScopeText(), Guid.NewGuid());
            return pendingConfirmation;
        }
    }

    internal void InvalidateConfirmation()
    {
        lock (gate) pendingConfirmation = null;
    }

    internal async Task<SecurityInspectionFlowState> RunAsync(
        SecurityInspectionConfirmation? confirmation,
        Action<SecurityInspectionSourceProgress>? progress, CancellationToken token)
    {
        var agora = clock();
        lock (gate)
        {
            if (confirmation is null || pendingConfirmation is null
                || confirmation != pendingConfirmation
                || confirmation.Vinculo == Guid.Empty
                || confirmation.Escopo != SecurityInspectionPresentation.ScopeText()
                || confirmation.ConfirmadoEm > agora
                || agora - confirmation.ConfirmadoEm > TimeSpan.FromMinutes(2))
                return State;
            pendingConfirmation = null; // uso unico, mesmo se cancelar
            if (disposed || running) return State;
            generation++;
            running = true;
            State = SecurityInspectionFlowState.Running;
            result = null;
        }
        int runGeneration;
        lock (gate) runGeneration = generation;
        int done = 0;
        void Report(int index, bool finished)
        {
            if (finished) done++;
            lock (gate) { if (disposed) return; }
            progress?.Invoke(new(Sources[index].Fonte, Sources[index].Rotulo,
                done, Sources.Length, finished));
        }
        async Task<T?> Attempt<T>(int index, Func<Task<T?>> collect) where T : class
        {
            Report(index, false);
            T? value;
            try { value = await collect(); }
            catch (OperationCanceledException) { throw; }
            catch (Exception) { value = null; }
            token.ThrowIfCancellationRequested();
            Report(index, true);
            return value;
        }
        try
        {
            var defenderSnapshot = await Attempt(0, () => defender(token));
            var securitySample = await Attempt(1, () => security(token));
            var environmentSample = await Attempt(2, () => environment(token));
            Report(3, false);
            DefenderHistorySnapshot historySnapshot;
            try { historySnapshot = await history(defenderSnapshot?.Modo, token); }
            catch (OperationCanceledException) { throw; }
            catch (Exception)
            {
                var now = clock();
                historySnapshot = new(1, now, now.AddDays(-ReadDefenderHistory.WindowDays),
                    "indisponivel", "fonte-indisponivel", false, []);
            }
            token.ThrowIfCancellationRequested();
            Report(3, true);
            // Dependencia do modo: historico so e aceito se o modo
            // amostrado nesta vistoria for Normal; snapshot
            // inconsistente (schema/janela/limites/estados) e
            // rebaixado a parcial declarado, nunca exibido como fato.
            if (defenderSnapshot?.Modo != "Normal"
                && historySnapshot.FonteEstado != "indisponivel")
            {
                var at = clock();
                historySnapshot = new(1, at,
                    at.AddDays(-ReadDefenderHistory.WindowDays), "indisponivel",
                    "modo-defender-nao-normal-historico-nao-aceito", false, []);
            }
            else if (!SecurityInspectionPresentation.HistoryConsistent(
                historySnapshot, clock()))
            {
                var at = clock();
                historySnapshot = new(1, at,
                    at.AddDays(-ReadDefenderHistory.WindowDays), "parcial",
                    "historico-inconsistente-nao-exibido", false, []);
            }

            // Fonte tentada entra como consultada: falha vira
            // desconhecido no modelo, nunca ok por ausencia. WSC e
            // BitLocker compartilham a amostra de seguranca.
            var inspection = SecurityInspectionBuilder.Build(new(
                defenderSnapshot, securitySample,
                environmentSample?.UacConfigured, environmentSample?.ColetaUtc,
                ["defender", "wsc", "bitlocker", "uac"]), clock());
            lock (gate)
            {
                // Clear/Dispose/nova vistoria durante a coleta
                // invalida esta geracao: nada e publicado/retido.
                if (disposed || generation != runGeneration)
                {
                    result = null;
                    if (!disposed) State = SecurityInspectionFlowState.Cancelled;
                    return State;
                }
                result = new(inspection, historySnapshot, clock());
                State = SecurityInspectionFlowState.Completed;
                return State;
            }
        }
        catch (OperationCanceledException)
        {
            lock (gate)
            {
                result = null;
                if (!disposed) State = SecurityInspectionFlowState.Cancelled;
                return State;
            }
        }
        finally { lock (gate) running = false; }
    }

    internal void Clear()
    {
        lock (gate)
        {
            generation++; // invalida coleta em andamento
            pendingConfirmation = null;
            result = null;
            if (!disposed) State = running
                ? SecurityInspectionFlowState.Cancelled
                : SecurityInspectionFlowState.Idle;
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            generation++;
            disposed = true;
            pendingConfirmation = null;
            result = null;
            State = SecurityInspectionFlowState.Idle;
        }
    }
}

// Apresentacao honesta da vistoria: linhas puras para a janela e para o
// ledger. Contrato de texto: sem veredito global, sem pontuacao, sem
// percentual e sem oferta de acao sobre ameaca; alertas sempre com
// motivo, fonte, horario e orientacao para a Seguranca do Windows ou
// administrador. Historico descreve apenas o que o Defender ja
// registrou na janela consultada.
internal static class SecurityInspectionPresentation
{
    private static string When(DateTimeOffset? at) => at is null
        ? "horario nao informado"
        : at.Value.ToLocalTime().ToString("g", CultureInfo.GetCultureInfo("pt-BR"));

    internal static string StateLabel(string estado) => estado switch
    {
        "ok" => "ok nesta amostra",
        "atencao" => "atencao",
        "desconhecido" => "desconhecido",
        "indisponivel" => "indisponivel",
        _ => "desconhecido"
    };

    // Cobertura efetiva da vistoria inteira: a cobertura da postura
    // (17A) nao completa a vistoria se o historico, fonte dependente
    // do modo do Defender, ficou parcial/indisponivel/truncado.
    private static readonly string[] HistorySeverities =
        ["baixa", "moderada", "alta", "grave", "desconhecida"];
    private static readonly string[] HistoryStates =
        ["detectada", "limpa", "quarentena", "removida", "permitida",
         "bloqueada", "falha-quarentena", "falha-remocao",
         "falha-permissao", "abandonada", "falha-bloqueio", "desconhecido"];
    // Acao anterior fechada; a chave interna de exclusao do 17B e
    // reconhecida pela traducao em HistoryAction, nao repetida aqui.
    private static readonly string[] HistoryActions =
        ["limpar", "quarentena", "desconhecida"];

    // Snapshot de historico so e fato exibivel se for internamente
    // consistente: schema, janela fechada de 30 dias, coleta fresca,
    // limite, ordenacao, estados fechados e motivo coerente com a
    // fonte. Qualquer divergencia rebaixa a cobertura.
    // Motivos fechados do historico: texto livre nao e fato exibivel.
    private static readonly string[] HistoryPartialReasons =
        ["limite-de-itens", "identidade-ameaca-incompleta-ou-ambigua",
         "linhas-invalidas-ou-catalogo-parcial",
         "historico-inconsistente-nao-exibido"];
    private static readonly string[] HistoryUnavailableReasons =
        ["defender-passivo-antivirus-terceiros", "modo-defender-desconhecido",
         "acesso-negado-elevacao-nao-solicitada", "fonte-indisponivel",
         "modo-defender-nao-normal-historico-nao-aceito"];

    internal static bool HistoryConsistent(
        DefenderHistorySnapshot history, DateTimeOffset agora) =>
        history.Schema == 1
        && history.InicioUtc == history.ColetaUtc.AddDays(-ReadDefenderHistory.WindowDays)
        && history.ColetaUtc <= agora
        && agora - history.ColetaUtc <= TimeSpan.FromMinutes(10)
        && history.Itens.Length <= ReadDefenderHistory.Limit
        && history.Itens.All(i => i.HorarioUtc >= history.InicioUtc
            && i.HorarioUtc <= history.ColetaUtc
            && (i.NomeAmeaca is null
                || ReadDefenderHistory.IsValidThreatName(i.NomeAmeaca))
            && HistorySeverities.Contains(i.Severidade)
            && HistoryStates.Contains(i.Estado)
            && (HistoryActions.Contains(i.AcaoDefender)
                || HistoryAction(i.AcaoDefender) == "exclusao anterior"))
        // Ordenacao deterministica do coletor e sem duplicado exato.
        && history.Itens.Zip(history.Itens.Skip(1), (a, b) =>
            a.HorarioUtc > b.HorarioUtc
            || (a.HorarioUtc == b.HorarioUtc
                && (string.CompareOrdinal(a.NomeAmeaca, b.NomeAmeaca) < 0
                    || (a.NomeAmeaca == b.NomeAmeaca
                        && string.CompareOrdinal(a.Estado, b.Estado) < 0))))
            .All(x => x)
        && history.Itens.Distinct().Count() == history.Itens.Length
        && (history.FonteEstado switch
        {
            // Consultada exige todo item totalmente conhecido: item
            // desconhecido em fonte consultada e snapshot inconsistente.
            "consultada" => history.Motivo is null && !history.Truncado
                && history.Itens.All(HistoryItemKnown),
            "parcial" => history.Motivo is not null
                && HistoryPartialReasons.Contains(history.Motivo)
                && (history.Truncado
                    ? history.Motivo == "limite-de-itens"
                        && history.Itens.Length == ReadDefenderHistory.Limit
                    : history.Motivo != "limite-de-itens"),
            "indisponivel" => history.Motivo is not null
                && HistoryUnavailableReasons.Contains(history.Motivo)
                && !history.Truncado && history.Itens.Length == 0,
            _ => false
        });

    private static bool HistoryItemKnown(DefenderHistoryEntry item) =>
        item.NomeAmeaca is not null && item.Severidade != "desconhecida"
        && item.Estado != "desconhecido" && item.AcaoDefender != "desconhecida"
        && item.AcaoSucesso is not null;

    internal static string EffectiveCoverage(SecurityInspectionResult result) =>
        EffectiveCoverage(result, result.ConcluidoEm);

    // Cobertura completa (inclusive historico vazio consultada) so
    // vale fresca: resultado retido alem de 5 minutos, ou com
    // horario futuro, rebaixa para parcial — vazio antigo nao e fato
    // atual nem conclusao sobre ameacas.
    internal static string EffectiveCoverage(
        SecurityInspectionResult result, DateTimeOffset agora) =>
        agora >= result.ConcluidoEm
            && agora - result.ConcluidoEm <= SecurityInspectionFlow.ResultRetention
            && result.Inspecao.Cobertura == "completa"
            && result.Historico.FonteEstado == "consultada"
            && !result.Historico.Truncado
            && HistoryConsistent(result.Historico, result.ConcluidoEm)
            && result.Historico.Itens.All(HistoryItemKnown)
            && HistoryAlertCount(result) == 0
            ? "completa"
            : result.Inspecao.Cobertura == "indisponivel"
                && result.Historico.FonteEstado == "indisponivel"
                ? "indisponivel" : "parcial";

    // Confirmacao de escopo antes do gesto: fontes, limites e o que
    // nao sera feito, para o clique ser informado e nao implicito.
    internal static string[] ConfirmationLines() =>
    [
        "Fontes somente leitura: postura do Defender, categorias de antivirus e " +
            "firewall da Central de Seguranca, BitLocker, configuracao do UAC e " +
            "historico de deteccoes do Defender dos ultimos 30 dias (ate 50 itens " +
            "mais recentes; truncamento aparece rotulado).",
        "O historico e apenas do Defender; o antivirus principal nao e identificado " +
            "por nome e o historico dele nao e consultado. Se o Defender estiver " +
            "passivo ou com modo desconhecido, o historico fica indisponivel; " +
            "nenhuma elevacao sera pedida.",
        "Fonte que falhar aparece como desconhecida ou parcial, nunca como ok. " +
            "Nada sera alterado, nenhuma verificacao sera iniciada, nenhuma acao " +
            "sobre ameacas sera oferecida e nada sera enviado pela rede.",
        "A confirmacao vale uma unica vez e expira em 2 minutos; voltar, " +
            "cancelar ou fechar nao publica resultado parcial. O resultado e " +
            "temporario por ate 5 minutos, nada sera salvo e fazer outra vistoria " +
            "descarta o resultado exibido nesta janela."
    ];

    internal static string ScopeText() => string.Join("\n", ConfirmationLines());

    internal static string[] SummaryLines(SecurityInspectionResult result)
    {
        var inspection = result.Inspecao;
        var counts = inspection.Contagens;
        return
        [
            inspection.Declaracao,
            $"Cobertura da vistoria: {EffectiveCoverage(result)} · postura {inspection.Cobertura} · " +
                $"historico {result.Historico.FonteEstado} · avaliado em {When(inspection.AvaliadoEm)}.",
            $"Achados de postura: {counts.Ok} ok nesta amostra · {counts.Atencao} atencao · " +
                $"{counts.Desconhecido} desconhecido · {counts.Indisponivel} indisponivel.",
            $"Historico do Defender: {(HistoryConsistent(result.Historico, result.ConcluidoEm) ? result.Historico.Itens.Length : 0)} item(ns) descrito(s) · " +
                $"{HistoryAlertCount(result)} alerta(s) de historico.",
            "Resultado temporario desta sessao; nada foi salvo. Para revisar itens, " +
                "use a Seguranca do Windows ou fale com o administrador."
        ];
    }

    private static string FindingLine(SecurityInspectionFinding finding) =>
        $"{finding.Id} · {finding.Titulo}: {StateLabel(finding.Estado)} " +
        $"(fonte {finding.Fonte}, coleta {When(finding.ColetaUtc)}, motivo {finding.Motivo}). " +
        finding.Orientacao;

    private static bool HistoryItemAlert(DefenderHistoryEntry item) =>
        item.Estado is "detectada" or "permitida" or "abandonada" or "desconhecido"
        || item.Estado.StartsWith("falha-", StringComparison.Ordinal)
        || item.AcaoSucesso == false || !HistoryItemKnown(item);

    internal static int HistoryAlertCount(SecurityInspectionResult result) =>
        !HistoryConsistent(result.Historico, result.ConcluidoEm) ? 1
        : result.Historico.Itens.Count(HistoryItemAlert)
            + (result.Historico.FonteEstado == "consultada" ? 0 : 1);

    internal static string[] AlertLines(SecurityInspectionResult result)
    {
        var alerts = result.Inspecao.Achados
            .Where(f => f.Estado != "ok").Select(FindingLine).ToList();
        var history = result.Historico;
        if (!HistoryConsistent(history, result.ConcluidoEm))
            alerts.Add("Historico do Defender inconsistente nesta coleta: nao exibido " +
                "como fato. Consulte a Seguranca do Windows ou o administrador.");
        else if (history.FonteEstado != "consultada")
            alerts.Add($"Historico do Defender {history.FonteEstado} " +
                $"(motivo {history.Motivo ?? "nao informado"}): a vistoria nao " +
                "confirmou esse historico. Consulte a Seguranca do Windows.");
        if (HistoryConsistent(history, result.ConcluidoEm))
            alerts.AddRange(history.Itens.Where(HistoryItemAlert).Select(item =>
            $"Historico do Defender: {item.NomeAmeaca ?? "nome nao informado"} · " +
            $"{HistoryState(item.Estado)} em {When(item.HorarioUtc)} · severidade " +
            $"{item.Severidade}. Revise na Seguranca do Windows ou com o " +
            "administrador; nenhuma acao e oferecida aqui."));
        return alerts.Count == 0
            ? ["Nenhum alerta de atencao, desconhecido ou indisponivel nesta amostra. " +
               "Isso nao comprova ausencia de ameacas."]
            : alerts.ToArray();
    }

    internal static string[] DetailLines(SecurityInspectionResult result) =>
        result.Inspecao.Achados.Select(FindingLine).ToArray();

    private static string HistoryState(string estado) => estado switch
    {
        "detectada" => "detectada (estado informado pelo Defender)",
        "limpa" => "tratada anteriormente (limpeza informada pelo Defender)",
        "quarentena" => "isolada anteriormente (informado pelo Defender)",
        "removida" => "excluida anteriormente (informado pelo Defender)",
        "permitida" => "permitida (informado pelo Defender)",
        "bloqueada" => "bloqueada (informado pelo Defender)",
        "abandonada" => "abandonada (informado pelo Defender)",
        _ when estado.StartsWith("falha-", StringComparison.Ordinal) =>
            "falha de tratamento anterior informada pelo Defender",
        _ => "estado desconhecido informado pelo Defender"
    };

    private static string HistoryAction(string acao) => acao switch
    {
        "limpar" => "limpeza anterior",
        "quarentena" => "isolamento anterior",
        "remover" => "exclusao anterior",
        _ => "acao anterior nao informada"
    };

    internal static string[] HistoryLines(SecurityInspectionResult result)
    {
        var history = result.Historico;
        var header = $"Historico do Defender: fonte {history.FonteEstado}, janela de " +
            $"{ReadDefenderHistory.WindowDays} dias desde {When(history.InicioUtc)}, " +
            $"limite de {ReadDefenderHistory.Limit} itens mais recentes, " +
            $"coleta {When(history.ColetaUtc)}" +
            (history.Motivo is null ? "." : $", motivo {history.Motivo}.");
        if (!HistoryConsistent(history, result.ConcluidoEm))
            return [header,
                "Historico inconsistente nesta coleta; itens nao exibidos como fato. " +
                "Consulte a Seguranca do Windows ou o administrador."];
        if (history.FonteEstado == "indisponivel")
            return [header,
                "Resultado vazio por fonte indisponivel: 0 itens descritos nesta coleta. " +
                "Nenhuma conclusao sobre ameacas e extraida deste resultado. " +
                "Consulte a Seguranca do Windows ou o antivirus principal."];
        if (history.Itens.Length == 0)
            return [header,
                $"Resultado vazio nesta coleta {history.FonteEstado}: 0 itens retornados " +
                "pela fonte do Defender na janela e no limite declarados acima. " +
                "Nenhuma conclusao sobre ameacas e extraida deste resultado."];
        var lines = new List<string> { header };
        if (history.Truncado)
            lines.Add($"Lista truncada no limite de {ReadDefenderHistory.Limit} itens mais recentes.");
        lines.AddRange(history.Itens.Select(item =>
            $"{When(item.HorarioUtc)} · {item.NomeAmeaca ?? "nome nao informado"} · " +
            $"severidade {item.Severidade} · {HistoryState(item.Estado)} · " +
            $"Defender: {HistoryAction(item.AcaoDefender)}" +
            (item.AcaoSucesso is null ? "." : item.AcaoSucesso.Value ? " (sucesso informado)." : " (sucesso nao confirmado).")));
        lines.Add("Itens historicos apenas descritos; nenhuma acao sobre eles e oferecida aqui.");
        return lines.ToArray();
    }
}
