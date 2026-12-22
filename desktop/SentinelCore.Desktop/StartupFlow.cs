namespace SentinelCore.Desktop;

// DESK-15C/D: controlador de fluxo da UI seletiva de inicializacao (sem WPF),
// espelhando o desenho do DESK-14B/C. A janela so renderiza esta maquina
// de estados; o renderizador nunca fornece alvos nem consentimento.
// Selecao inicialmente vazia, sem recomendacao automatica; somente itens
// elegiveis do plano 15A (CurrentUser, estado conhecido, fonte consultada)
// podem ser selecionados, 1 a 32, identidade exata. A confirmacao vive
// apenas em campo privado, emitida somente pelo gesto Confirm(), nunca
// exibida/serializada/logada, vinculada ao prazo restante do painel (sem
// clonagem com nova validade). Recusa, fechar, perda de foco e timeout
// significam nao executar; qualquer desfecho exige repreparar+reconfirmar
// com sessao nova (one-shot, 15B). Producao e Unavailable sem fallback:
// escrita real em registro continua gate, entao a UI de producao cai em
// Unavailable honesto e nunca mostra painel de confirmacao sobre sessao
// inexistente. Apply/Undo da sessao existem somente em fixture
// (SENTINELCORE_EXECUTOR_FIXTURE, testes); sem o simbolo, RunConfirmed e
// Undo recusam sem tocar nada.
//
// Medicao honesta antes/depois: contagens por origem/estado do plano
// (antes) e contagens derivadas somente dos itens efetivamente aplicados
// e verificados pela sessao (depois). E contagem de entradas, nunca tempo
// de boot, nunca promessa de desempenho.
internal enum StartupFlowState
{
    Idle, Selected, Prepared, AwaitingConfirmation, Running,
    Completed, Blocked, Cancelled, Refused, Expired, Unavailable,
    Undone, UndoBlocked
}

internal sealed record StartupFlowResult(StartupFlowState State,
    StartupItemOutcome[] Outcomes, StartupPlanCounts[] Before, StartupPlanCounts[] After)
{
    internal int Applied => Outcomes.Count(o => o == StartupItemOutcome.Applied);
    internal int BlockedCount => Outcomes.Count(o => o == StartupItemOutcome.Blocked);
    internal int CancelledCount => Outcomes.Count(o => o == StartupItemOutcome.Cancelled);
    internal int Pending => Outcomes.Count(o => o == StartupItemOutcome.NotStarted);
    // Reconciliacao fechada: confirmados = aplicados + bloqueados +
    // cancelados + pendentes. Parcial nunca e conclusao.
    internal bool Reconciles => Outcomes.Length == Applied + BlockedCount + CancelledCount + Pending;
}

internal sealed class StartupFlow : IDisposable
{
    private readonly Func<StartupPlan, string[], StartupSession?> opener;
    private readonly Func<DateTimeOffset> clock;
    private readonly object gate = new();
    private StartupPlan? plan;
    private string[] selection = [];
    private StartupSession? session;
    private StartupConfirmation? confirmation;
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

    internal StartupFlow(Func<StartupPlan, string[], StartupSession?> opener,
        Func<DateTimeOffset>? clock = null)
    {
        this.opener = opener;
        this.clock = clock ?? (() => DateTimeOffset.UtcNow);
    }

    // Producao recusada sem fallback enquanto escrita real for gate.
    internal static StartupFlow CreateProduction() =>
        new((_, _) => StartupSession.TryOpenProduction());

    internal StartupFlowState State { get; private set; } = StartupFlowState.Idle;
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
    internal StartupPlan? Plan => plan;

    internal TimeSpan ConfirmationRemaining =>
        State == StartupFlowState.AwaitingConfirmation
            ? confirmationDeadline - clock() is var left && left > TimeSpan.Zero ? left : TimeSpan.Zero
            : TimeSpan.Zero;

    // Novo plano (nova coleta) invalida selecao, preparacao e confirmacao.
    // Selecao volta a vazia: nada pre-marcado, sem recomendacao.
    internal bool SetPlan(StartupPlan newPlan)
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
            State = StartupFlowState.Idle;
            return true;
        }
    }

    // Selecao validada pelo plano 15A (vazia permitida como estado inicial;
    // inelegivel, duplicado, alias de caixa ou acima de 32 recusados antes
    // de existir sessao). Mudanca de selecao invalida preparacao/confirmacao.
    internal bool SetSelection(IReadOnlyList<string> names)
    {
        lock (gate)
        {
            if (running || disposed || plan is null) return false;
            if (undoAvailable) undoLostWarning = true;
            DiscardSessionLocked();
            generation++;
            undoAvailable = false;
            if (names.Count == 0)
            {
                selection = [];
                State = StartupFlowState.Idle;
                return true;
            }
            try { selection = StartupPlanBuilder.ValidateSelection(plan, names); }
            catch (ArgumentException)
            {
                selection = [];
                State = StartupFlowState.Idle;
                return false;
            }
            State = StartupFlowState.Selected;
            return true;
        }
    }

    internal StartupFlowState Prepare()
    {
        StartupPlan currentPlan;
        string[] snapshot;
        int prepareGeneration;
        lock (gate)
        {
            if (disposed || running || State != StartupFlowState.Selected || plan is null) return State;
            currentPlan = plan;
            snapshot = selection;
            prepareGeneration = generation;
        }
        StartupSession? opened;
        try { opened = opener(currentPlan, snapshot); }
        catch (Exception) { return Settle(StartupFlowState.Blocked); }
        lock (gate)
        {
            if (disposed || prepareGeneration != generation || State != StartupFlowState.Selected)
            {
                opened?.Dispose();
                return State;
            }
            if (opened is null || opened.ItemCount != selection.Length)
            {
                opened?.Dispose();
                State = StartupFlowState.Unavailable;
                return State;
            }
            session = opened;
            State = StartupFlowState.Prepared;
            return State;
        }
    }

    // Abre o painel de confirmacao. O prazo e fixado aqui; o gesto
    // Confirm() posterior nao pode estende-lo.
    internal bool RequestConfirmation()
    {
        lock (gate)
        {
            if (disposed || running || State != StartupFlowState.Prepared || session is null) return false;
            confirmationDeadline = clock() + StartupSession.MaxConfirmationValidity;
            State = StartupFlowState.AwaitingConfirmation;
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
            if (disposed || running || State != StartupFlowState.AwaitingConfirmation || session is null || confirmed)
                return false;
            var remaining = confirmationDeadline - clock();
            if (remaining <= TimeSpan.Zero)
            {
                DiscardSessionLocked();
                State = StartupFlowState.Expired;
                return false;
            }
            confirmation = session.Confirm(remaining);
            confirmed = true;
            return true;
        }
    }

    // Resumo de confirmacao por item (ressalva 15C): nome, estado atual e
    // acao proposta de cada item selecionado, para o painel mostrar
    // exatamente o que sera alterado. Somente leitura do plano.
    internal string[] ConfirmationSummaryLines()
    {
        lock (gate)
        {
            if (plan is null) return [];
            return selection.Select(name =>
            {
                var item = plan.Itens.Single(x => x.Elegivel && x.Nome == name);
                return $"{item.Nome} · estado atual: {item.EstadoAtual} · acao: {item.AcaoProposta}";
            }).ToArray();
        }
    }

    // Resumo do Desfazer por item aplicado: restaurar estado original.
    internal string[] UndoSummaryLines()
    {
        lock (gate)
        {
            if (plan is null || !undoAvailable) return [];
            return appliedSelection.Select(name =>
            {
                var item = plan.Itens.Single(x => x.Elegivel && x.Nome == name);
                return $"{item.Nome} · restaurar estado original: {item.EstadoAtual} (desfazer {item.AcaoProposta})";
            }).ToArray();
        }
    }

    // Desfazer exige painel confirmado proprio (ressalva 15C): abrir o
    // painel nao executa; recusar mantem o Desfazer disponivel; Undo()
    // sem painel confirmado recusa sem tocar a sessao.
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
    internal StartupFlowState Refuse()
    {
        lock (gate)
        {
            if (running) return State;
            if (State is StartupFlowState.Prepared or StartupFlowState.AwaitingConfirmation)
            {
                DiscardSessionLocked();
                generation++;
                State = StartupFlowState.Refused;
            }
            return State;
        }
    }

    internal bool ExpireIfNeeded()
    {
        lock (gate)
        {
            if (running || confirmed || State != StartupFlowState.AwaitingConfirmation) return false;
            if (clock() < confirmationDeadline) return false;
            DiscardSessionLocked();
            generation++;
            State = StartupFlowState.Expired;
            return true;
        }
    }

    // Contagens antes: as do plano coletado. Depois: derivadas somente dos
    // itens aplicados e verificados (desabilitar move habilitado ->
    // desabilitado; reabilitar o inverso). Sem nova coleta e sem promessa.
    private StartupPlanCounts[] CountsAfter(StartupItemOutcome[] outcomes, bool undone)
    {
        var before = plan?.Contagens ?? [];
        if (undone || outcomes.Length == 0) return before;
        int disabled = 0, enabled = 0;
        for (int i = 0; i < outcomes.Length && i < selection.Length; i++)
        {
            if (outcomes[i] != StartupItemOutcome.Applied) continue;
            var item = plan!.Itens.Single(x => x.Elegivel && x.Nome == selection[i]);
            if (item.AcaoProposta == "desabilitar") disabled++; else enabled++;
        }
        return before.Select(c => c.Origem != "user" ? c : c with
        {
            Habilitados = c.Habilitados - disabled + enabled,
            Desabilitados = c.Desabilitados + disabled - enabled,
        }).ToArray();
    }

    private StartupFlowResult ResultLocked(StartupFlowState state, StartupItemOutcome[] outcomes,
        bool undone = false) =>
        new(state, outcomes, plan?.Contagens ?? [], CountsAfter(outcomes, undone));

    private StartupItemOutcome[] NotStarted() =>
        Enumerable.Repeat(StartupItemOutcome.NotStarted, selection.Length).ToArray();

    // Executa somente o subconjunto confirmado, via sessao 15B. A sessao e
    // mantida apos a execucao para o Desfazer proprio; e descartada no
    // Desfazer, em nova selecao/plano ou no Dispose. Progresso monotonico
    // de itens aplicados sobre o total confirmado.
    internal StartupFlowResult RunConfirmed(Action<int, int>? progress, CancellationToken token)
    {
        StartupSession current;
        StartupConfirmation presented;
        lock (gate)
        {
            if (disposed || running || !confirmed || session is null || confirmation is null ||
                State != StartupFlowState.AwaitingConfirmation)
                return ResultLocked(State, NotStarted());
            if (clock() > confirmationDeadline)
            {
                DiscardSessionLocked();
                State = StartupFlowState.Expired;
                return ResultLocked(State, NotStarted());
            }
            if (token.IsCancellationRequested)
            {
                DiscardSessionLocked();
                generation++;
                State = StartupFlowState.Cancelled;
                var before = NotStarted();
                if (before.Length > 0) before[0] = StartupItemOutcome.Cancelled;
                return ResultLocked(State, before);
            }
            current = session;
            presented = confirmation;
            confirmation = null;
            confirmed = false;
            running = true;
            State = StartupFlowState.Running;
            runEnded.Reset();
        }
        StartupSessionResult? result = null;
        StartupFlowState final;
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
                StartupSessionState.Completed => StartupFlowState.Completed,
                StartupSessionState.Cancelled => StartupFlowState.Cancelled,
                StartupSessionState.Refused => StartupFlowState.Refused,
                _ => StartupFlowState.Blocked,
            };
#else
            // Sem fixture nao ha superficie de escrita: producao recusada.
            final = StartupFlowState.Unavailable;
#endif
        }
        catch (OperationCanceledException) { final = StartupFlowState.Cancelled; }
        catch (Exception) { final = StartupFlowState.Blocked; }
        StartupFlowResult flowResult;
        lock (gate)
        {
            running = false;
            State = final;
            undoAvailable = !disposeRequested && result is not null && result.Applied > 0 &&
                final is StartupFlowState.Completed or StartupFlowState.Blocked or StartupFlowState.Cancelled;
            if (undoAvailable) appliedSelection = selection.Where((_, i) => result!.Outcomes[i] == StartupItemOutcome.Applied).ToArray();
            if (!undoAvailable && ReferenceEquals(session, current)) session = null;
            if (disposeRequested) disposed = true;
            flowResult = ResultLocked(final, result?.Outcomes ?? NotStarted());
        }
        if (!undoAvailable) current.Dispose();
        runEnded.Set();
        return flowResult;
    }

    // Desfazer proprio da sessao aplicada: one-shot, restaura byte a byte
    // (15B-01 relê o estado atual e bloqueia divergencia sem escrever).
    // Contagens depois voltam as de antes somente se o Desfazer completar.
    internal StartupFlowResult Undo()
    {
        StartupSession current;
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
        StartupSessionResult? result = null;
        StartupFlowState final;
        try
        {
#if SENTINELCORE_EXECUTOR_FIXTURE
            result = current.UndoFixture();
            final = result.State == StartupSessionState.Completed && result.Accepted
                ? StartupFlowState.Undone : StartupFlowState.UndoBlocked;
#else
            final = StartupFlowState.Unavailable;
#endif
        }
        catch (Exception) { final = StartupFlowState.UndoBlocked; }
        StartupFlowResult flowResult;
        lock (gate)
        {
            running = false;
            State = final;
            if (ReferenceEquals(session, current)) session = null;
            if (disposeRequested) disposed = true;
            flowResult = ResultLocked(final, result?.Outcomes ?? NotStarted(),
                undone: final == StartupFlowState.Undone);
        }
        current.Dispose();
        runEnded.Set();
        return flowResult;
    }

    // Linhas honestas de contagem antes/depois para a UI e testes: somente
    // contagem de entradas por origem/estado, sem tempo nem desempenho.
    internal static string[] CountLines(StartupFlowResult result)
    {
        string Line(string label, StartupPlanCounts c) =>
            $"{label} · {c.Origem}: {c.Habilitados} habilitado(s), {c.Desabilitados} desabilitado(s), " +
            $"{c.Desconhecidos} desconhecido(s), {c.Inesperados} inesperado(s)";
        var lines = new List<string>();
        foreach (var c in result.Before) lines.Add(Line("Antes", c));
        foreach (var c in result.After) lines.Add(Line("Depois", c));
        lines.Add("Contagem de entradas apenas; sem medicao de tempo de inicializacao nem promessa de desempenho.");
        return lines.ToArray();
    }

    private StartupFlowState Settle(StartupFlowState state)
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
