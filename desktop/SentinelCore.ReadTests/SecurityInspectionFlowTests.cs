using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class SecurityInspectionFlowTests
{
    internal static async Task RunAsync()
    {
        int n = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++n:00}/25 {label}");
        }
        var now = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
        DefenderSnapshot Def(string? modo = "Normal", bool? tempoReal = true) =>
            new(1, now, modo, true, true, tempoReal, true,
                "1.0.0.0", 1, now, "1.0.0.0", "1.0.0.0", 2, 10);
        DefenderHistorySnapshot History(string estado = "consultada", DefenderHistoryEntry[]? itens = null,
            string? motivo = null, bool truncado = false) =>
            new(1, now, now.AddDays(-30), estado, motivo, truncado, itens ?? []);
        SecurityInspectionFlow Flow(
            Func<CancellationToken, Task<DefenderSnapshot?>>? defender = null,
            Func<CancellationToken, Task<SecuritySample?>>? security = null,
            Func<CancellationToken, Task<EnvironmentSample?>>? environment = null,
            Func<string?, CancellationToken, Task<DefenderHistorySnapshot>>? history = null) =>
            new(defender ?? (_ => Task.FromResult<DefenderSnapshot?>(Def())),
                security ?? (_ => Task.FromResult<SecuritySample?>(new(now, 0, 0, true))),
                environment ?? (_ => Task.FromResult<EnvironmentSample?>(
                    new(now, "Running", "Running", "Running", true, true))),
                history ?? ((_, _) => Task.FromResult(History())),
                () => now);
        Task<SecurityInspectionFlowState> RunConfirmed(SecurityInspectionFlow f,
            Action<SecurityInspectionSourceProgress>? progress = null,
            CancellationToken token = default) =>
            f.RunAsync(f.CreateConfirmation(), progress, token);

        // Nada roda sem gesto explicito: construir nao coleta.
        int calls = 0;
        var idle = Flow(defender: _ => { calls++; return Task.FromResult<DefenderSnapshot?>(Def()); });
        Check(idle.State == SecurityInspectionFlowState.Idle && idle.Result is null && calls == 0,
            "inspection explicit gesture only nothing collected on open");

        var progress = new List<SecurityInspectionSourceProgress>();
        var flow = Flow();
        var state = await RunConfirmed(flow, progress.Add);
        Check(state == SecurityInspectionFlowState.Completed && flow.Result is not null
            && flow.Result.Inspecao.Cobertura == "completa"
            && progress.Where(p => p.Terminou).Select(p => p.Fonte)
                .SequenceEqual(["defender", "wsc", "uac", "historico"])
            && progress[^1].Concluidas == 4 && progress[^1].Total == 4,
            "explicit run progress per source complete coverage");

        var summary = string.Join("\n", SecurityInspectionPresentation.SummaryLines(flow.Result!));
        Check(summary.Contains("somente leitura") && summary.Contains("nao substitui")
            && summary.Contains("Cobertura da vistoria: completa")
            && summary.Contains("nada foi salvo") && summary.Contains("Seguranca do Windows"),
            "summary read only complementary coverage volatile guidance");

        var alerts = string.Join("\n", SecurityInspectionPresentation.AlertLines(flow.Result!));
        Check(alerts.Contains("Nenhum alerta") && alerts.Contains("nao comprova ausencia de ameacas"),
            "no alerts never absence of threats verdict");

        var attention = Flow(defender: _ => Task.FromResult<DefenderSnapshot?>(Def(tempoReal: false)));
        await RunConfirmed(attention);
        var alertLines = SecurityInspectionPresentation.AlertLines(attention.Result!);
        Check(alertLines.Any(l => l.Contains("SEC-008") && l.Contains("atencao")
                && l.Contains("tempo-real-inativo") && l.Contains("fonte defender")
                && l.Contains("Seguranca do Windows")),
            "alerts carry reason source time windows security guidance");

        var allText = summary + alerts + string.Join("\n", alertLines)
            + string.Join("\n", SecurityInspectionPresentation.DetailLines(flow.Result!))
            + string.Join("\n", SecurityInspectionPresentation.HistoryLines(flow.Result!));
        Check(!allText.Contains("limpo") && !allText.Contains("protegido")
            && !allText.Contains("score") && !allText.Contains("sem malware")
            && !allText.Contains("remover") && !allText.Contains("quarentenar")
            && !allText.Contains("%"),
            "forbidden texts absent no verdict score or threat action");

        var emptyHistory = string.Join("\n", SecurityInspectionPresentation.HistoryLines(flow.Result!));
        Check(emptyHistory.Contains("fonte consultada")
            && emptyHistory.Contains("janela de 30 dias")
            && emptyHistory.Contains("limite de 50 itens mais recentes")
            && emptyHistory.Contains("Resultado vazio nesta coleta consultada: 0 itens retornados")
            && emptyHistory.Contains("Nenhuma conclusao sobre ameacas e extraida")
            && !emptyHistory.Contains("Nenhuma deteccao")
            && !emptyHistory.Contains("sem ameacas")
            && !emptyHistory.Contains("limpo") && !emptyHistory.Contains("protegido"),
            "empty history window fact not clean verdict");

        var item = new DefenderHistoryEntry(now.AddDays(-1), "Trojan:Win32/Exemplo",
            "alta", "quarentena", "quarentena", true);
        var withHistory = Flow(history: (_, _) => Task.FromResult(History(itens: [item])));
        await RunConfirmed(withHistory);
        var historyLines = string.Join("\n", SecurityInspectionPresentation.HistoryLines(withHistory.Result!));
        Check(historyLines.Contains("Trojan:Win32/Exemplo") && historyLines.Contains("severidade alta")
            && historyLines.Contains("isolada anteriormente")
            && historyLines.Contains("nenhuma acao sobre eles e oferecida"),
            "history item described past defender action no action offered");

        var unavailable = Flow(history: (_, _) => Task.FromResult(
            History("indisponivel", motivo: "defender-passivo-antivirus-terceiros")));
        await RunConfirmed(unavailable);
        var unavailableLines = string.Join("\n", SecurityInspectionPresentation.HistoryLines(unavailable.Result!));
        Check(unavailableLines.Contains("indisponivel") && unavailableLines.Contains("defender-passivo")
            && unavailableLines.Contains("Resultado vazio por fonte indisponivel: 0 itens descritos")
            && unavailableLines.Contains("Nenhuma conclusao sobre ameacas e extraida")
            && !unavailableLines.Contains("Nenhuma deteccao"),
            "history unavailable honest never no detections");

        var failed = Flow(
            defender: _ => throw new InvalidOperationException("fonte"),
            security: _ => Task.FromResult<SecuritySample?>(null));
        await RunConfirmed(failed);
        Check(failed.Result!.Inspecao.Cobertura == "parcial"
            && failed.Result.Inspecao.Achados.Single(a => a.Id == "SEC-005").Estado == "desconhecido"
            && failed.Result.Inspecao.Contagens.Ok < 12,
            "source failure partial unknown never ok");

        string? modeSeen = "sentinel";
        var passive = Flow(
            defender: _ => Task.FromResult<DefenderSnapshot?>(Def(modo: "Passive Mode")),
            history: (mode, _) => { modeSeen = mode; return Task.FromResult(
                History("indisponivel", motivo: "defender-passivo-antivirus-terceiros")); });
        await RunConfirmed(passive);
        Check(modeSeen == "Passive Mode"
            && passive.Result!.Inspecao.Achados.Single(a => a.Id == "SEC-005").Estado == "desconhecido",
            "passive mode passed to history unknown context");

        using var cts = new CancellationTokenSource();
        var cancelled = Flow(security: token =>
        {
            cts.Cancel();
            token.ThrowIfCancellationRequested();
            return Task.FromResult<SecuritySample?>(null);
        });
        var cancelledState = await RunConfirmed(cancelled, null, cts.Token);
        Check(cancelledState == SecurityInspectionFlowState.Cancelled && cancelled.Result is null,
            "cancellation publishes no partial result");

        var volatileFlow = Flow();
        await RunConfirmed(volatileFlow);
        volatileFlow.Clear();
        bool cleared = volatileFlow.Result is null && volatileFlow.State == SecurityInspectionFlowState.Idle;
        await RunConfirmed(volatileFlow);
        volatileFlow.Dispose();
        Check(cleared && volatileFlow.Result is null && volatileFlow.IsDisposed,
            "volatile result cleared on close dispose idempotent");
        volatileFlow.Dispose();

        // Truncado coerente exige exatamente o limite de itens
        // (HistoryConsistent): 50 itens deterministicos, distintos e
        // ordenados do mais recente ao mais antigo dentro da janela.
        var truncatedItems = Enumerable.Range(0, ReadDefenderHistory.Limit)
            .Select(i => new DefenderHistoryEntry(now.AddHours(-(i + 1)),
                $"Trojan:Win32/Exemplo{i:00}", "alta", "quarentena",
                "quarentena", true))
            .ToArray();
        var truncated = Flow(history: (_, _) => Task.FromResult(
            History("parcial", truncatedItems, "limite-de-itens", truncado: true)));
        await RunConfirmed(truncated);
        var truncatedLines = string.Join("\n", SecurityInspectionPresentation.HistoryLines(truncated.Result!));
        Check(truncated.Result!.Historico.Itens.Length == ReadDefenderHistory.Limit
            && truncatedLines.Contains("parcial")
            && truncatedLines.Contains("truncada no limite de 50")
            && truncatedLines.Contains("Trojan:Win32/Exemplo00")
            && truncatedLines.Contains("Trojan:Win32/Exemplo49"),
            "truncated history partial explicit limit");

        // Cobertura efetiva inclui o historico dependente: postura
        // completa com historico indisponivel nunca e vistoria completa.
        var unavailableSummary = string.Join("\n",
            SecurityInspectionPresentation.SummaryLines(unavailable.Result!));
        Check(SecurityInspectionPresentation.EffectiveCoverage(unavailable.Result!) == "parcial"
            && unavailableSummary.Contains("Cobertura da vistoria: parcial")
            && unavailableSummary.Contains("postura completa")
            && unavailableSummary.Contains("historico indisponivel"),
            "effective coverage includes dependent history never complete when unavailable");

        var confirmation = string.Join("\n",
            SecurityInspectionPresentation.ConfirmationLines());
        Check(confirmation.Contains("historico de deteccoes do Defender")
            && confirmation.Contains("antivirus principal nao e identificado")
            && confirmation.Contains("Central de Seguranca")
            && confirmation.Contains("ate 50 itens")
            && confirmation.Contains("passivo ou com modo desconhecido")
            && confirmation.Contains("nenhuma elevacao sera pedida")
            && confirmation.Contains("descarta o resultado exibido")
            && confirmation.Contains("temporario por ate 5 minutos")
            && confirmation.Contains("Nada sera alterado")
            && confirmation.Contains("nada sera salvo")
            && !confirmation.Contains("limpo") && !confirmation.Contains("protegido"),
            "confirmation scope sources limits defender only history informed gesture");

        int gatedCalls = 0;
        var gated = Flow(defender: _ => { gatedCalls++; return Task.FromResult<DefenderSnapshot?>(Def()); });
        var noConfirm = await gated.RunAsync(null, null, CancellationToken.None);
        var expired = await gated.RunAsync(
            new SecurityInspectionConfirmation(now.AddMinutes(-3),
                SecurityInspectionPresentation.ScopeText()), null, CancellationToken.None);
        var wrongScope = await gated.RunAsync(
            new SecurityInspectionConfirmation(now, "outro escopo"), null, CancellationToken.None);
        Check(noConfirm == SecurityInspectionFlowState.Idle
            && expired == SecurityInspectionFlowState.Idle
            && wrongScope == SecurityInspectionFlowState.Idle
            && gatedCalls == 0 && gated.Result is null,
            "unconfirmed expired wrong scope confirmation collects nothing");

        // Acao desconhecida: o coletor real marca a fonte parcial
        // (linhas-invalidas-ou-catalogo-parcial) e mantem o item;
        // consultada com item nao totalmente conhecido e snapshot
        // impossivel e seria rebaixado a inconsistente sem exibicao.
        var activeItem = new DefenderHistoryEntry(now.AddDays(-1),
            "Trojan:Win32/Exemplo", "alta", "detectada", "desconhecida", false);
        var active = Flow(history: (_, _) => Task.FromResult(
            History("parcial", [activeItem],
                "linhas-invalidas-ou-catalogo-parcial")));
        await RunConfirmed(active);
        var activeAlerts = string.Join("\n",
            SecurityInspectionPresentation.AlertLines(active.Result!));
        var activeSummary = string.Join("\n",
            SecurityInspectionPresentation.SummaryLines(active.Result!));
        var activeHistory = string.Join("\n",
            SecurityInspectionPresentation.HistoryLines(active.Result!));
        Check(active.Result!.Historico.FonteEstado == "parcial"
            && active.Result.Historico.Motivo
                == "linhas-invalidas-ou-catalogo-parcial"
            && activeAlerts.Contains("Trojan:Win32/Exemplo")
            && activeAlerts.Contains("Historico do Defender parcial")
            && activeAlerts.Contains("Seguranca do Windows")
            && !activeAlerts.Contains("Nenhum alerta")
            && activeHistory.Contains("acao anterior nao informada")
            && activeHistory.Contains("sucesso nao confirmado")
            // Item ativo/desconhecido + fonte parcial nao confirmada.
            && activeSummary.Contains("historico parcial")
            && activeSummary.Contains("2 alerta(s) de historico")
            && SecurityInspectionPresentation.HistoryAlertCount(active.Result!) == 2
            && SecurityInspectionPresentation.EffectiveCoverage(active.Result!) == "parcial",
            "active history detection alerts summary coverage never complete unknown action");

        var inconsistent = Flow(history: (_, _) => Task.FromResult(
            History("consultada", [item], motivo: "limite-de-itens", truncado: true)));
        await RunConfirmed(inconsistent);
        Check(inconsistent.Result!.Historico.FonteEstado == "parcial"
            && inconsistent.Result.Historico.Motivo == "historico-inconsistente-nao-exibido"
            && inconsistent.Result.Historico.Itens.Length == 0
            && SecurityInspectionPresentation.EffectiveCoverage(inconsistent.Result!) == "parcial",
            "inconsistent history snapshot downgraded partial never shown as fact");

        var modeMismatch = Flow(
            defender: _ => Task.FromResult<DefenderSnapshot?>(Def(modo: "Passive Mode")),
            history: (_, _) => Task.FromResult(History(itens: [item])));
        await RunConfirmed(modeMismatch);
        Check(modeMismatch.Result!.Historico.FonteEstado == "indisponivel"
            && modeMismatch.Result.Historico.Itens.Length == 0
            && SecurityInspectionPresentation.EffectiveCoverage(modeMismatch.Result!) == "parcial",
            "history accepted only with normal mode sampled same inspection");
        var knownActive = new DefenderHistoryEntry(now.AddDays(-1),
            "Trojan:Win32/Exemplo", "alta", "detectada", "quarentena", true);
        var abandoned = new DefenderHistoryEntry(now.AddDays(-2),
            "Trojan:Win32/Outro", "moderada", "abandonada", "limpar", true);
        var knownAlert = Flow(history: (_, _) => Task.FromResult(
            History(itens: [knownActive, abandoned])));
        await RunConfirmed(knownAlert);
        Check(SecurityInspectionPresentation.EffectiveCoverage(knownAlert.Result!) == "parcial"
            && SecurityInspectionPresentation.HistoryAlertCount(knownAlert.Result!) == 2
            && string.Join("\n", SecurityInspectionPresentation.SummaryLines(knownAlert.Result!))
                .Contains("2 alerta(s) de historico"),
            "known active abandoned history alerts coverage never complete");

        var forgedResult = new SecurityInspectionResult(flow.Result!.Inspecao,
            History(itens: [new DefenderHistoryEntry(now.AddDays(-1),
                "C:/Users/pessoa/ameaca", "alta", "detectada", "quarentena", true)]), now);
        var forgedLines = string.Join("\n",
            SecurityInspectionPresentation.HistoryLines(forgedResult))
            + string.Join("\n", SecurityInspectionPresentation.AlertLines(forgedResult))
            + string.Join("\n", SecurityInspectionPresentation.SummaryLines(forgedResult));
        Check(!SecurityInspectionPresentation.HistoryConsistent(forgedResult.Historico, now)
            && !forgedLines.Contains("C:/Users")
            && forgedLines.Contains("0 item(ns) descrito(s)")
            && SecurityInspectionPresentation.HistoryAlertCount(forgedResult) == 1,
            "inconsistent path identity history items hidden count alert single");

        int replayCalls = 0;
        var replay = Flow(defender: _ => { replayCalls++; return Task.FromResult<DefenderSnapshot?>(Def()); });
        var issued = replay.CreateConfirmation();
        var firstRun = await replay.RunAsync(issued, null, CancellationToken.None);
        var replayRun = await replay.RunAsync(issued, null, CancellationToken.None);
        var otherFlow = Flow(defender: _ => { replayCalls++; return Task.FromResult<DefenderSnapshot?>(Def()); });
        var crossRun = await otherFlow.RunAsync(otherFlow.CreateConfirmation() with
            { Vinculo = issued.Vinculo }, null, CancellationToken.None);
        Check(firstRun == SecurityInspectionFlowState.Completed
            && replayRun == SecurityInspectionFlowState.Completed
            && crossRun == SecurityInspectionFlowState.Idle
            && replayCalls == 1 && otherFlow.Result is null,
            "confirmation one shot bound instance replay cross flow collect nothing");
        var emptyPartial = Flow(history: (_, _) => Task.FromResult(
            History("parcial", motivo: "linhas-invalidas-ou-catalogo-parcial")));
        await RunConfirmed(emptyPartial);
        var emptyPartialLines = string.Join("\n",
            SecurityInspectionPresentation.HistoryLines(emptyPartial.Result!));
        Check(emptyPartialLines.Contains("fonte parcial")
            && emptyPartialLines.Contains("motivo linhas-invalidas-ou-catalogo-parcial")
            && emptyPartialLines.Contains("janela de 30 dias")
            && emptyPartialLines.Contains("limite de 50 itens mais recentes")
            && emptyPartialLines.Contains("Resultado vazio nesta coleta parcial: 0 itens retornados")
            && emptyPartialLines.Contains("Nenhuma conclusao sobre ameacas e extraida")
            && !emptyPartialLines.Contains("Nenhuma deteccao")
            && !emptyPartialLines.Contains("sem ameacas")
            && SecurityInspectionPresentation.EffectiveCoverage(emptyPartial.Result!) == "parcial"
            && SecurityInspectionPresentation.EffectiveCoverage(flow.Result!) == "completa",
            "empty partial history declared source window limit coverage no threat conclusion");
        // Retencao: Clear/Dispose durante a coleta nao publica;
        // resultado expira em 5 minutos; cobertura completa com
        // historico vazio consultada so fresca, stale vira parcial.
        var gateSource = new TaskCompletionSource<DefenderSnapshot?>();
        var clearing = Flow(defender: _ => gateSource.Task);
        var clearingRun = RunConfirmed(clearing);
        clearing.Clear();
        gateSource.SetResult(Def());
        var clearingState = await clearingRun;
        var clockNow = now;
        var expiring = new SecurityInspectionFlow(
            _ => Task.FromResult<DefenderSnapshot?>(Def()),
            _ => Task.FromResult<SecuritySample?>(new(now, 0, 0, true)),
            _ => Task.FromResult<EnvironmentSample?>(
                new(now, "Running", "Running", "Running", true, true)),
            (_, _) => Task.FromResult(History()), () => clockNow);
        await RunConfirmed(expiring);
        bool freshComplete = expiring.Result is not null
            && SecurityInspectionPresentation.EffectiveCoverage(
                expiring.Result!, now.AddMinutes(5)) == "completa"
            && SecurityInspectionPresentation.EffectiveCoverage(
                expiring.Result!, now.AddMinutes(6)) == "parcial";
        clockNow = now.AddMinutes(6);
        Check(clearingState == SecurityInspectionFlowState.Cancelled
            && clearing.Result is null && freshComplete
            && expiring.Result is null
            && expiring.State == SecurityInspectionFlowState.Idle,
            "clear during run publishes nothing result expires stale empty coverage partial");
        Console.WriteLine("DESK-17C security inspection flow: 25 tests passed.");
    }
}
