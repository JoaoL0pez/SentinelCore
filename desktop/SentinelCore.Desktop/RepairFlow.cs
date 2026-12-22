namespace SentinelCore.Desktop;

// DESK-16C: controlador de fluxo da UI seletiva de reparos (sem WPF),
// espelhando o desenho do DESK-15C/D. A janela so renderiza esta maquina
// de estados; o renderizador nunca fornece alvos nem consentimento.
// Selecao inicialmente vazia, sem recomendacao automatica; somente itens
// elegiveis do plano 16A (catalogo fechado spooler/audio/Explorer,
// identidade exata, estado e tipo de inicializacao fechados) podem ser
// selecionados, 1 a 3. A confirmacao vive apenas em campo privado,
// emitida somente pelo gesto Confirm(), nunca exibida/serializada/logada,
// vinculada ao prazo restante do painel (sem clonagem com nova validade).
// Recusa, fechar, perda de foco e timeout significam nao executar;
// qualquer desfecho exige repreparar+reconfirmar com sessao nova
// (one-shot, 16B). Producao e Unavailable sem fallback: execucao real de
// reparo continua gate pos-16D, entao a UI de producao cai em Unavailable
// honesto e nunca mostra painel de confirmacao sobre sessao inexistente.
// Apply/Undo da sessao existem somente em fixture
// (SENTINELCORE_EXECUTOR_FIXTURE, testes); sem o simbolo, RunConfirmed e
// Undo recusam sem tocar nada. Base candidata nao formalizada: copia
// pos-16B, sem validacao Windows nem reconciliacao com HEAD canonico.
//
// Resultado honesto antes/depois por item: estado do plano (antes) e
// estado derivado somente dos itens aplicados e verificados pela sessao
// (depois). Nunca "problema resolvido", nunca causa comprovada:
// reiniciar pode restabelecer, nao comprova causa. Explorer aplicado nao
// tem Desfazer exato (irreversivel quanto ao estado anterior); Desfazer
// so existe para servico aplicado, com painel confirmado proprio.
internal enum RepairFlowState
{
    Idle, Selected, Prepared, AwaitingConfirmation, Running,
    Completed, Blocked, Cancelled, Refused, Expired, Unavailable,
    Undone, UndoBlocked
}

internal sealed record RepairFlowResult(RepairFlowState State,
    RepairItemOutcome[] Outcomes, RepairUndoOutcome[] UndoOutcomes, string[] Lines)
{
    internal int Applied => Outcomes.Count(o => o == RepairItemOutcome.Applied);
    internal int BlockedCount => Outcomes.Count(o => o == RepairItemOutcome.Blocked);
    internal int CancelledCount => Outcomes.Count(o => o == RepairItemOutcome.Cancelled);
    internal int Pending => Outcomes.Count(o => o == RepairItemOutcome.NotStarted);
    internal int Restored => UndoOutcomes.Count(o => o == RepairUndoOutcome.Restored);
    internal int NoExactUndo => UndoOutcomes.Count(o => o == RepairUndoOutcome.NoExactUndo);
    // Reconciliacao fechada: confirmados = aplicados + bloqueados +
    // cancelados + pendentes. Parcial nunca e conclusao.
    internal bool Reconciles => Outcomes.Length == Applied + BlockedCount + CancelledCount + Pending
        && UndoOutcomes.Length == Outcomes.Length;
}

// Cartoes da Central de Solucoes Rapidas: somente o catalogo fechado do
// DESK-16 abre o fluxo seletivo; os demais permanecem indisponiveis com
// motivo explicito e gate proprio, nunca habilitados em silencio.
internal sealed record RepairCard(string Id, string Titulo, bool AbreFluxo, string Motivo);

internal sealed class RepairFlow : IDisposable
{
    internal static readonly RepairCard[] Cards =
    [
        new("spooler", "Reiniciar spooler de impressao", true,
            "Abre o fluxo seletivo; execucao real continua bloqueada nesta versao."),
        new("audio", "Reiniciar servico de audio", true,
            "Abre o fluxo seletivo; execucao real continua bloqueada nesta versao."),
        new("explorer", "Reiniciar Explorer (shell do usuario atual)", true,
            "Abre o fluxo seletivo; irreversivel quanto ao estado anterior exato, sem Desfazer exato."),
        new("defender", "Atualizar Defender", false,
            "Indisponivel: envolve rede e autoridade administrativa; gate proprio fora do DESK-16."),
        new("dns", "Limpar cache DNS", false,
            "Indisponivel: irreversivel por natureza, sem Desfazer honesto; gate proprio fora do DESK-16."),
        new("windows-update", "Verificar Windows Update", false,
            "Indisponivel: envolve rede e autoridade administrativa; gate proprio fora do DESK-16."),
        new("horario", "Verificar horario", false,
            "Indisponivel: sincronizacao sem Desfazer honesto; gate proprio fora do DESK-16."),
    ];

    private readonly Func<RepairPlan, string[], RepairSession?> opener;
    private readonly Func<DateTimeOffset> clock;
    private readonly object gate = new();
    private RepairPlan? plan;
    private string[] selection = [];
    private RepairSession? session;
    private RepairConfirmation? confirmation;
    private DateTimeOffset confirmationDeadline;
    private bool confirmed;
    private bool running;
    private bool undoAvailable;
    private bool undoConfirmationPending;
    private bool undoLostWarning;
    private string[] appliedSelection = [];
    private bool disposeRequested;
    private bool disposed;
    private int generation;
    private readonly ManualResetEventSlim runEnded = new(true);

    internal RepairFlow(Func<RepairPlan, string[], RepairSession?> opener,
        Func<DateTimeOffset>? clock = null)
    {
        this.opener = opener;
        this.clock = clock ?? (() => DateTimeOffset.UtcNow);
    }

    // Producao recusada sem fallback enquanto execucao real for gate.
    internal static RepairFlow CreateProduction() =>
        new((_, _) => RepairSession.TryOpenProduction());

    internal RepairFlowState State { get; private set; } = RepairFlowState.Idle;
    internal bool IsDisposed { get { lock (gate) return disposed; } }
    internal bool IsRunning { get { lock (gate) return running; } }
    internal bool CanUndo { get { lock (gate) return undoAvailable && !running && !disposed; } }
    internal bool UndoConfirmationPending { get { lock (gate) return undoConfirmationPending; } }
    // Aviso explicito: mudar selecao/plano apos aplicar descarta a sessao e
    // perde o Desfazer; a UI deve mostrar isto, nunca perder em silencio.
    internal bool UndoLostWarning { get { lock (gate) return undoLostWarning; } }
    internal bool WaitForRunEnd(TimeSpan timeout) => runEnded.Wait(timeout);
    internal IReadOnlyList<string> Selection => selection;
    internal int SelectionCount => selection.Length;
    internal RepairPlan? Plan => plan;

    internal TimeSpan ConfirmationRemaining =>
        State == RepairFlowState.AwaitingConfirmation
            ? confirmationDeadline - clock() is var left && left > TimeSpan.Zero ? left : TimeSpan.Zero
            : TimeSpan.Zero;

    // Novo plano (nova coleta) invalida selecao, preparacao e confirmacao.
    // Selecao volta a vazia: nada pre-marcado, sem recomendacao.
    internal bool SetPlan(RepairPlan newPlan)
    {
        lock (gate)
        {
            if (running || disposed) return false;
            if (undoAvailable) undoLostWarning = true;
            DiscardSessionLocked();
            generation++;
            plan = newPlan;
            selection = [];
            undoAvailable = false;
            State = RepairFlowState.Idle;
            return true;
        }
    }

    // Selecao validada pelo plano 16A (vazia permitida como estado inicial;
    // inelegivel, duplicado, alias de caixa ou acima de 3 recusados antes
    // de existir sessao). Mudanca de selecao invalida preparacao/confirmacao.
    internal bool SetSelection(IReadOnlyList<string> identities)
    {
        lock (gate)
        {
            if (running || disposed || plan is null) return false;
            if (undoAvailable) undoLostWarning = true;
            DiscardSessionLocked();
            generation++;
            undoAvailable = false;
            if (identities.Count == 0)
            {
                selection = [];
                State = RepairFlowState.Idle;
                return true;
            }
            try { selection = RepairPlanBuilder.ValidateSelection(plan, identities); }
            catch (ArgumentException)
            {
                selection = [];
                State = RepairFlowState.Idle;
                return false;
            }
            State = RepairFlowState.Selected;
            return true;
        }
    }

    internal RepairFlowState Prepare()
    {
        RepairPlan currentPlan;
        string[] snapshot;
        int prepareGeneration;
        lock (gate)
        {
            if (disposed || running || State != RepairFlowState.Selected || plan is null) return State;
            currentPlan = plan;
            snapshot = selection;
            prepareGeneration = generation;
        }
        RepairSession? opened;
        try { opened = opener(currentPlan, snapshot); }
        catch (Exception) { return Settle(RepairFlowState.Blocked); }
        lock (gate)
        {
            if (disposed || prepareGeneration != generation || State != RepairFlowState.Selected)
            {
                opened?.Dispose();
                return State;
            }
            if (opened is null || opened.ItemCount != selection.Length)
            {
                opened?.Dispose();
                State = RepairFlowState.Unavailable;
                return State;
            }
            session = opened;
            State = RepairFlowState.Prepared;
            return State;
        }
    }

    // Abre o painel de confirmacao. O prazo e fixado aqui; o gesto
    // Confirm() posterior nao pode estende-lo.
    internal bool RequestConfirmation()
    {
        lock (gate)
        {
            if (disposed || running || State != RepairFlowState.Prepared || session is null) return false;
            confirmationDeadline = clock() + RepairSession.MaxConfirmationValidity;
            State = RepairFlowState.AwaitingConfirmation;
            return true;
        }
    }

    // Unico emissor da confirmacao: o gesto explicito da UI. Painel
    // expirado significa Expired e nenhuma execucao; o objeto permanece
    // privado e opaco, vinculado ao prazo restante.
    internal bool Confirm()
    {
        lock (gate)
        {
            if (disposed || running || State != RepairFlowState.AwaitingConfirmation || session is null || confirmed)
                return false;
            var remaining = confirmationDeadline - clock();
            if (remaining <= TimeSpan.Zero)
            {
                DiscardSessionLocked();
                State = RepairFlowState.Expired;
                return false;
            }
            confirmation = session.Confirm(remaining);
            confirmed = true;
            return true;
        }
    }

    // Resumo de confirmacao por item: acao, estado atual, tipo de
    // inicializacao, dependencias ou ausencia declarada e identidade
    // Explorer completa (sessao 16B), seguidos do aviso de impacto de
    // cada item do plano. Somente leitura; nada aqui autoriza execucao.
    internal string[] ConfirmationSummaryLines()
    {
        lock (gate)
        {
            if (plan is null || session is null) return [];
            var lines = new List<string>(session.ConfirmationSummary);
            foreach (string id in selection)
            {
                var item = plan.Itens.Single(x => x.Elegivel && x.Identidade == id);
                lines.Add($"{item.Nome} · aviso: {item.Aviso}");
            }
            lines.Add("Reiniciar pode restabelecer; nao comprova causa nem garante correcao.");
            return lines.ToArray();
        }
    }

    // Resumo do Desfazer por item aplicado: servico restaura o estado
    // original exato; Explorer aplicado e declarado sem Desfazer exato,
    // nunca apresentado como restauravel.
    internal string[] UndoSummaryLines()
    {
        lock (gate)
        {
            if (plan is null || !undoAvailable) return [];
            return appliedSelection.Select(id =>
            {
                var item = plan.Itens.Single(x => x.Elegivel && x.Identidade == id);
                return id == RepairSession.ExplorerIdentity
                    ? $"{item.Nome} · sem Desfazer exato: estado anterior do shell nao e restauravel"
                    : $"{item.Nome} · restaurar estado original: {item.EstadoAtual} (desfazer {item.AcaoProposta})";
            }).ToArray();
        }
    }

    // Desfazer exige painel confirmado proprio: abrir o painel nao
    // executa; recusar mantem o Desfazer disponivel; Undo() sem painel
    // confirmado recusa sem tocar a sessao.
    internal bool RequestUndoConfirmation()
    {
        lock (gate)
        {
            if (disposed || running || !undoAvailable || session is null) return false;
            undoConfirmationPending = true;
            return true;
        }
    }

    internal bool RefuseUndo()
    {
        lock (gate)
        {
            if (!undoConfirmationPending) return false;
            undoConfirmationPending = false;
            return undoAvailable;
        }
    }

    // Recusa, fechar painel/janela, perda de foco e timeout compartilham
    // este caminho: descartar tudo, executar nada, repreparar+reconfirmar.
    internal RepairFlowState Refuse()
    {
        lock (gate)
        {
            if (running) return State;
            if (State is RepairFlowState.Prepared or RepairFlowState.AwaitingConfirmation)
            {
                DiscardSessionLocked();
                generation++;
                State = RepairFlowState.Refused;
            }
            return State;
        }
    }

    internal bool ExpireIfNeeded()
    {
        lock (gate)
        {
            if (running || confirmed || State != RepairFlowState.AwaitingConfirmation) return false;
            if (clock() < confirmationDeadline) return false;
            DiscardSessionLocked();
            generation++;
            State = RepairFlowState.Expired;
            return true;
        }
    }

    // Linhas honestas antes/depois por item: estado do plano e estado
    // derivado somente do desfecho verificado da sessao. Item aplicado
    // termina em-execucao (verificado por releitura na sessao); item
    // bloqueado/cancelado/pendente mantem o estado de antes declarado,
    // sem alegacao de correcao. Apos Desfazer completo, servico restaurado
    // volta ao estado original; Explorer permanece sem Desfazer exato.
    private string[] ResultLinesLocked(RepairItemOutcome[] outcomes,
        RepairUndoOutcome[] undoOutcomes)
    {
        if (plan is null || selection.Length == 0) return [];
        var lines = new List<string>();
        for (int i = 0; i < selection.Length && i < outcomes.Length; i++)
        {
            var item = plan.Itens.Single(x => x.Elegivel && x.Identidade == selection[i]);
            string after = undoOutcomes.Length > i && undoOutcomes[i] == RepairUndoOutcome.Restored
                ? item.EstadoAtual
                : outcomes[i] == RepairItemOutcome.Applied ? "em-execucao" : item.EstadoAtual;
            string outcome = outcomes[i] switch
            {
                RepairItemOutcome.Applied => "aplicado e verificado",
                RepairItemOutcome.Blocked => "bloqueado, sem nova tentativa automatica",
                RepairItemOutcome.Cancelled => "cancelado",
                _ => "pendente",
            };
            string undo = undoOutcomes.Length > i ? undoOutcomes[i] switch
            {
                RepairUndoOutcome.Restored => "; Desfazer restaurou o estado original",
                RepairUndoOutcome.NoExactUndo => "; sem Desfazer exato",
                RepairUndoOutcome.Blocked => "; Desfazer bloqueado por divergencia",
                _ => "",
            } : "";
            lines.Add($"{item.Nome} · antes: {item.EstadoAtual} · depois: {after} · {outcome}{undo}");
        }
        lines.Add("Estado relido apenas; nao comprova causa nem problema resolvido.");
        return lines.ToArray();
    }

    private RepairFlowResult ResultLocked(RepairFlowState state, RepairItemOutcome[] outcomes,
        RepairUndoOutcome[]? undoOutcomes = null)
    {
        var undo = undoOutcomes ?? Enumerable.Repeat(RepairUndoOutcome.NotAttempted, outcomes.Length).ToArray();
        return new(state, outcomes, undo, ResultLinesLocked(outcomes, undo));
    }

    private RepairItemOutcome[] NotStarted() =>
        Enumerable.Repeat(RepairItemOutcome.NotStarted, selection.Length).ToArray();

    // Executa somente o subconjunto confirmado, via sessao 16B. A sessao e
    // mantida apos a execucao para o Desfazer proprio de servico; e
    // descartada no Desfazer, em nova selecao/plano ou no Dispose.
    // Progresso monotonico de itens aplicados sobre o total confirmado.
    // Desfazer so e oferecido se algum servico foi aplicado: sessao so
    // com Explorer nao promete Desfazer que nao existe.
    internal RepairFlowResult RunConfirmed(Action<int, int>? progress, CancellationToken token)
    {
        RepairSession current;
        RepairConfirmation presented;
        lock (gate)
        {
            if (disposed || running || !confirmed || session is null || confirmation is null ||
                State != RepairFlowState.AwaitingConfirmation)
                return ResultLocked(State, NotStarted());
            if (clock() > confirmationDeadline)
            {
                DiscardSessionLocked();
                State = RepairFlowState.Expired;
                return ResultLocked(State, NotStarted());
            }
            if (token.IsCancellationRequested)
            {
                DiscardSessionLocked();
                generation++;
                State = RepairFlowState.Cancelled;
                var before = NotStarted();
                if (before.Length > 0) before[0] = RepairItemOutcome.Cancelled;
                return ResultLocked(State, before);
            }
            current = session;
            presented = confirmation;
            confirmation = null;
            confirmed = false;
            running = true;
            State = RepairFlowState.Running;
            runEnded.Reset();
        }
        RepairSessionResult? result = null;
        RepairFlowState final;
        try
        {
#if SENTINELCORE_EXECUTOR_FIXTURE
            int lastApplied = 0;
            result = current.ApplyFixture(presented, token, (applied, total) =>
            {
                int monotonic = Math.Clamp(applied, lastApplied, total);
                lastApplied = monotonic;
                progress?.Invoke(monotonic, total);
            });
            final = result.State switch
            {
                RepairSessionState.Completed => RepairFlowState.Completed,
                RepairSessionState.Cancelled => RepairFlowState.Cancelled,
                RepairSessionState.Refused => RepairFlowState.Refused,
                _ => RepairFlowState.Blocked,
            };
#else
            // Sem fixture nao ha superficie de execucao: producao recusada.
            final = RepairFlowState.Unavailable;
#endif
        }
        catch (OperationCanceledException) { final = RepairFlowState.Cancelled; }
        catch (Exception) { final = RepairFlowState.Blocked; }
        RepairFlowResult flowResult;
        lock (gate)
        {
            running = false;
            State = final;
            undoAvailable = !disposeRequested && result is not null &&
                selection.Where((id, i) => id != RepairSession.ExplorerIdentity
                    && result.Outcomes[i] == RepairItemOutcome.Applied).Any() &&
                final is RepairFlowState.Completed or RepairFlowState.Blocked or RepairFlowState.Cancelled;
            if (undoAvailable) appliedSelection = selection.Where((_, i) => result!.Outcomes[i] == RepairItemOutcome.Applied).ToArray();
            if (!undoAvailable && ReferenceEquals(session, current)) session = null;
            if (disposeRequested) disposed = true;
            flowResult = ResultLocked(final, result?.Outcomes ?? NotStarted(), result?.UndoOutcomes);
        }
        if (!undoAvailable) current.Dispose();
        runEnded.Set();
        return flowResult;
    }

    // Desfazer proprio da sessao aplicada: one-shot, ordem inversa,
    // somente servicos, com verificacao de estado atual (16B bloqueia
    // divergencia sem agir); Explorer aplicado e declarado NoExactUndo.
    internal RepairFlowResult Undo()
    {
        RepairSession current;
        lock (gate)
        {
            if (disposed || running || !undoAvailable || !undoConfirmationPending || session is null)
                return ResultLocked(State, NotStarted());
            current = session;
            running = true;
            undoAvailable = false;
            undoConfirmationPending = false;
            runEnded.Reset();
        }
        RepairSessionResult? result = null;
        RepairFlowState final;
        try
        {
#if SENTINELCORE_EXECUTOR_FIXTURE
            result = current.UndoFixture();
            final = result.State == RepairSessionState.Completed && result.Accepted
                ? RepairFlowState.Undone : RepairFlowState.UndoBlocked;
#else
            final = RepairFlowState.Unavailable;
#endif
        }
        catch (Exception) { final = RepairFlowState.UndoBlocked; }
        RepairFlowResult flowResult;
        lock (gate)
        {
            running = false;
            State = final;
            if (ReferenceEquals(session, current)) session = null;
            if (disposeRequested) disposed = true;
            flowResult = ResultLocked(final, result?.Outcomes ?? NotStarted(), result?.UndoOutcomes);
        }
        current.Dispose();
        runEnded.Set();
        return flowResult;
    }

    private RepairFlowState Settle(RepairFlowState state)
    {
        lock (gate)
        {
            if (!running) State = state;
            return State;
        }
    }

    private void DiscardSessionLocked()
    {
        confirmation = null;
        confirmed = false;
        undoAvailable = false;
        undoConfirmationPending = false;
        appliedSelection = [];
        session?.Dispose();
        session = null;
    }

    // Dono unico, idempotente. Dispose durante execucao apenas sela o
    // fluxo; a sessao e descartada ao fim da tarefa (RunConfirmed/Undo).
    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            generation++;
            if (running)
            {
                disposeRequested = true;
                return;
            }
            disposed = true;
            DiscardSessionLocked();
        }
    }
}
