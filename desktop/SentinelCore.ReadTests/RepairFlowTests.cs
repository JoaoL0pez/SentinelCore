using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-16C: fluxo da UI seletiva de reparos sobre fixture 16B. Producao
// Unavailable, selecao vazia inicial, inelegiveis com motivo, confirmacao
// vinculada opaca com resumo acao/estado/avisos/dependencias, progresso,
// resultado antes/depois honesto e Desfazer com painel confirmado.
internal static class RepairFlowTests
{
    private sealed class FakeStore : IRepairFixtureStore
    {
        internal Dictionary<string, RepairFixtureState> States = new(StringComparer.Ordinal);
        internal List<string> Calls = [];
        internal ManualResetEventSlim? BlockRestart;
        internal ManualResetEventSlim RestartEntered = new(false);
        public string ScopeProof => RepairSession.FixtureScope;
        public bool TryRead(string id, out RepairFixtureState? state) =>
            States.TryGetValue(id, out state);
        private void Set(string id, string estado, int pidDelta = 0)
        {
            Calls.Add(id + ":" + estado);
            var s = States[id];
            States[id] = s with { Estado = estado, ProcessoId = s.ProcessoId + pidDelta };
        }
        public void StartService(string id) => Set(id, "em-execucao");
        public void RestartService(string id)
        {
            RestartEntered.Set();
            BlockRestart?.Wait(TimeSpan.FromSeconds(10));
            Set(id, "em-execucao");
        }
        public void StopService(string id) => Set(id, "parado");
        public void StartShell(string id) => Set(id, "em-execucao", 100);
        public void RestartShell(string id) => Set(id, "em-execucao", 1);
    }

    private const string Principal = "S-1-5-21-fixture";

    private static RepairPlan Plan(string spooler = "parado", string audio = "em-execucao",
        string explorer = "em-execucao", string spoolerTipo = "automatico")
    {
        var now = DateTimeOffset.UtcNow;
        return RepairPlanBuilder.Build(new RepairSnapshot(1, now,
            ["servicos", "processos-usuario"],
            [
                new("servico:Spooler", "maquina", spooler, spoolerTipo, "servicos"),
                new("servico:Audiosrv", "maquina", audio, "manual", "servicos"),
                new("processo:explorer.exe", "usuario-atual", explorer, "nao-aplicavel", "processos-usuario"),
            ]), now);
    }

    private static FakeStore Store(string spooler = "parado", string audio = "em-execucao",
        string explorer = "em-execucao") => new()
    {
        States = new(StringComparer.Ordinal)
        {
            ["servico:Spooler"] = new(spooler, "automatico", ["PrintNotify"], true, "", -1, "", 0),
            ["servico:Audiosrv"] = new(audio, "manual", ["AudioEndpointBuilder"], true, "", -1, "", 0),
            ["processo:explorer.exe"] = new(explorer, "nao-aplicavel", [], true,
                Principal, 1, @"C:\Windows\explorer.exe", explorer == "em-execucao" ? 4242 : 0),
        },
    };

    private static RepairFlow FixtureFlow(FakeStore store, Func<DateTimeOffset>? clock = null) =>
        new((plan, ids) => RepairSession.PrepareFixture(plan, ids, Principal, store, clock), clock);

    internal static void Run()
    {
        int n = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++n:00}/17 {label}");
        }
        var plan = Plan();
        var empty = FixtureFlow(Store());
        empty.SetPlan(plan);
        Check(empty.State == RepairFlowState.Idle && empty.SelectionCount == 0
            && plan.SelecaoInicial.Length == 0 && !empty.CanUndo,
            "repair flow initial selection empty nothing pre-marked");
        Check(RepairFlow.Cards.Count(c => c.AbreFluxo) == 3
            && RepairFlow.Cards.Where(c => !c.AbreFluxo).All(c => c.Motivo.Contains("Indisponivel"))
            && RepairFlow.Cards.Single(c => c.Id == "dns").Motivo.Contains("irreversivel"),
            "central cards closed catalog opens flow others unavailable with reason");
        var production = RepairFlow.CreateProduction();
        production.SetPlan(plan);
        production.SetSelection(["processo:explorer.exe"]);
        Check(production.Prepare() == RepairFlowState.Unavailable
            && !production.RequestConfirmation() && !production.Confirm(),
            "repair production unavailable without confirmation panel or fallback");
        var disabledPlan = Plan(spoolerTipo: "desabilitado");
        var flow = FixtureFlow(Store());
        flow.SetPlan(disabledPlan);
        Check(!flow.SetSelection(["servico:Spooler"])
            && disabledPlan.Itens.Single(i => i.Identidade == "servico:Spooler").Motivo
                == "tipo-inicializacao-desabilitado"
            && !flow.SetSelection(["servico:spooler"])
            && !flow.SetSelection(["servico:Audiosrv", "servico:Audiosrv"])
            && !flow.SetSelection(["servico:Desconhecido"])
            && flow.State == RepairFlowState.Idle,
            "ineligible alias duplicate and outside catalog selection rejected with reason");
        var store = Store();
        flow = FixtureFlow(store);
        flow.SetPlan(plan);
        flow.SetSelection(["servico:Spooler", "servico:Audiosrv"]);
        Check(flow.Prepare() == RepairFlowState.Prepared && flow.RequestConfirmation()
            && flow.ConfirmationRemaining > TimeSpan.Zero
            && flow.ConfirmationRemaining <= RepairSession.MaxConfirmationValidity,
            "repair prepare and confirmation panel bound to two minutes");
        var lines = flow.ConfirmationSummaryLines();
        Check(lines.Any(l => l.Contains("servico:Spooler") && l.Contains("iniciar")
                && l.Contains("parado") && l.Contains("PrintNotify"))
            && lines.Any(l => l.Contains("servico:Audiosrv") && l.Contains("reiniciar")
                && l.Contains("AudioEndpointBuilder"))
            && lines.Any(l => l.Contains("aviso") && l.Contains("fila"))
            && lines.Any(l => l.Contains("nao comprova causa")),
            "confirmation summary action state warnings dependencies per item");
        Check(flow.Confirm(), "repair confirm gesture issues bound confirmation once");
        int progressCalls = 0, lastProgress = 0;
        var result = flow.RunConfirmed((applied, _) => { progressCalls++; lastProgress = applied; },
            CancellationToken.None);
        Check(result.State == RepairFlowState.Completed && result.Reconciles && result.Applied == 2
            && progressCalls == 2 && lastProgress == 2 && flow.CanUndo
            && store.States["servico:Spooler"].Estado == "em-execucao",
            "confirmed subset only completes with monotonic progress");
        Check(result.Lines.Any(l => l.Contains("antes: parado") && l.Contains("depois: em-execucao"))
            && result.Lines.Any(l => l.Contains("nao comprova causa nem problema resolvido"))
            && !result.Lines.Any(l => l.Contains("resolvido") && !l.Contains("nao comprova")),
            "result before after honest state only no resolved claim");
        var unconfirmed = flow.Undo();
        Check(unconfirmed.State == RepairFlowState.Completed && flow.CanUndo
            && flow.RequestUndoConfirmation() && flow.RefuseUndo() && flow.CanUndo
            && flow.UndoSummaryLines().Length == 2,
            "repair undo requires confirmed panel and refusal keeps undo");
        flow.RequestUndoConfirmation();
        var undone = flow.Undo();
        Check(undone.State == RepairFlowState.Undone && !flow.CanUndo && undone.Restored == 2
            && store.States["servico:Spooler"].Estado == "parado"
            && store.States["servico:Audiosrv"].Estado == "em-execucao",
            "confirmed undo panel restores service state exactly once");
        var explorerStore = Store();
        var explorer = FixtureFlow(explorerStore);
        explorer.SetPlan(plan); explorer.SetSelection(["processo:explorer.exe"]);
        explorer.Prepare(); explorer.RequestConfirmation(); explorer.Confirm();
        var explorerResult = explorer.RunConfirmed(null, CancellationToken.None);
        Check(explorerResult.State == RepairFlowState.Completed && explorerResult.Applied == 1
            && !explorer.CanUndo
            && explorerResult.Lines.Any(l => l.Contains("Explorer")),
            "explorer only applied offers no exact undo honestly");
        var refuseStore = Store();
        var refuse = FixtureFlow(refuseStore);
        refuse.SetPlan(plan); refuse.SetSelection(["servico:Spooler"]);
        refuse.Prepare(); refuse.RequestConfirmation();
        Check(refuse.Refuse() == RepairFlowState.Refused && refuseStore.Calls.Count == 0
            && !refuse.Confirm(),
            "repair refusal means do not execute and preserves fixture");
        var now = DateTimeOffset.UtcNow;
        var expireStore = Store();
        var expire = FixtureFlow(expireStore, () => now);
        expire.SetPlan(plan); expire.SetSelection(["servico:Spooler"]);
        expire.Prepare(); expire.RequestConfirmation();
        now = now.AddMinutes(3);
        Check(expire.ExpireIfNeeded() && expire.State == RepairFlowState.Expired
            && expireStore.Calls.Count == 0 && !expire.Confirm(),
            "repair confirmation timeout expires without execution");
        var cancelStore = Store();
        var cancel = FixtureFlow(cancelStore);
        cancel.SetPlan(plan); cancel.SetSelection(["servico:Spooler", "servico:Audiosrv"]);
        cancel.Prepare(); cancel.RequestConfirmation(); cancel.Confirm();
        using var stop = new CancellationTokenSource();
        var cancelled = cancel.RunConfirmed((_, _) => stop.Cancel(), stop.Token);
        Check(cancelled.State == RepairFlowState.Cancelled && cancelled.Applied == 1
            && cancelled.CancelledCount == 1 && cancelled.Reconciles && cancel.CanUndo,
            "repair cancellation partial reconciles and keeps undo");
        var warnStore = Store();
        var warn = FixtureFlow(warnStore);
        warn.SetPlan(plan); warn.SetSelection(["servico:Spooler"]);
        warn.Prepare(); warn.RequestConfirmation(); warn.Confirm();
        warn.RunConfirmed(null, CancellationToken.None);
        bool hadUndo = warn.CanUndo;
        warn.SetSelection(["servico:Audiosrv"]);
        Check(hadUndo && !warn.CanUndo && warn.UndoLostWarning,
            "repair selection change warns undo lost explicitly");
        var blockStore = Store();
        blockStore.BlockRestart = new ManualResetEventSlim(false);
        var during = FixtureFlow(blockStore);
        during.SetPlan(plan); during.SetSelection(["servico:Audiosrv", "servico:Spooler"]);
        during.Prepare(); during.RequestConfirmation(); during.Confirm();
        int callbacks = 0;
        var task = Task.Run(() => during.RunConfirmed((_, _) => Interlocked.Increment(ref callbacks),
            CancellationToken.None));
        bool entered = blockStore.RestartEntered.Wait(TimeSpan.FromSeconds(5));
        Parallel.For(0, 8, _ => during.Dispose());
        bool sealedDuring = entered && during.IsRunning && !during.CanUndo;
        blockStore.BlockRestart.Set();
        bool finished = task.Wait(TimeSpan.FromSeconds(10));
        Check(sealedDuring && finished && during.IsDisposed && !during.CanUndo
            && during.WaitForRunEnd(TimeSpan.FromSeconds(5))
            && task.Result.Reconciles,
            "repair dispose during execution deterministic reconciles no undo");
        Console.WriteLine("DESK-16C repair selective flow: 17 tests passed.");
    }
}
