using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class RepairSessionTests
{
    private sealed class FakeStore : IRepairFixtureStore
    {
        internal Dictionary<string, RepairFixtureState> States = new(StringComparer.Ordinal);
        internal List<string> Calls = [];
        internal bool LieAfterAction;
        internal ManualResetEventSlim? BlockRestart;
        internal ManualResetEventSlim RestartEntered = new(false);
        public string ScopeProof { get; set; } = RepairSession.FixtureScope;
        public bool TryRead(string id, out RepairFixtureState? state) =>
            States.TryGetValue(id, out state);
        private void Set(string id, string estado, int pidDelta = 0)
        {
            Calls.Add(id + ":" + estado);
            if (LieAfterAction) return;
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

    internal static void Run()
    {
        int n = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++n:00}/15 {label}");
        }
        var now = DateTimeOffset.UtcNow;
        const string principal = "S-1-5-21-fixture";
        RepairPlan Plan(string spooler = "parado", string audio = "em-execucao",
            string explorer = "em-execucao") => RepairPlanBuilder.Build(new RepairSnapshot(1, now,
            ["servicos", "processos-usuario"],
            [
                new("servico:Spooler", "maquina", spooler, "automatico", "servicos"),
                new("servico:Audiosrv", "maquina", audio, "manual", "servicos"),
                new("processo:explorer.exe", "usuario-atual", explorer, "nao-aplicavel", "processos-usuario"),
            ]), now);
        FakeStore Store(string spooler = "parado", string audio = "em-execucao",
            string explorer = "em-execucao", bool depsKnown = true) => new()
        {
            States = new(StringComparer.Ordinal)
            {
                ["servico:Spooler"] = new(spooler, "automatico",
                    depsKnown ? ["PrintNotify"] : [], depsKnown, "", -1, "", 0),
                ["servico:Audiosrv"] = new(audio, "manual",
                    depsKnown ? ["AudioEndpointBuilder"] : [], depsKnown, "", -1, "", 0),
                ["processo:explorer.exe"] = new(explorer, "nao-aplicavel", [], true,
                    principal, 1, @"C:\Windows\explorer.exe", explorer == "em-execucao" ? 4242 : 0),
            },
        };

        Check(RepairSession.ProductionState == RepairSessionState.Prepared
            && RepairSession.TryOpenProduction(Plan(), ["servico:Desconhecido"]) is null,
            "repair production closed catalog unknown refused");
        var wrongScope = Store(); wrongScope.ScopeProof = "real";
        var wrongUser = Store();
        wrongUser.States["processo:explorer.exe"] =
            wrongUser.States["processo:explorer.exe"] with { Usuario = "outro" };
        var wrongPath = Store();
        wrongPath.States["processo:explorer.exe"] =
            wrongPath.States["processo:explorer.exe"] with { Caminho = @"C:\Temp\explorer.exe.exe" };
        var wrongSession = Store();
        wrongSession.States["processo:explorer.exe"] =
            wrongSession.States["processo:explorer.exe"] with { Sessao = -1 };
        Check(RepairSession.PrepareFixture(Plan(), ["servico:Spooler"], principal, wrongScope) is null
            && RepairSession.PrepareFixture(Plan(), ["processo:explorer.exe"], principal, wrongUser) is null
            && RepairSession.PrepareFixture(Plan(), ["processo:explorer.exe"], principal, wrongPath) is null
            && RepairSession.PrepareFixture(Plan(), ["processo:explorer.exe"], principal, wrongSession) is null
            && RepairSession.PrepareFixture(Plan(), [], principal, Store()) is null,
            "fixture scope and complete explorer identity required");
        using (var s = RepairSession.PrepareFixture(Plan(),
                   ["servico:Spooler", "processo:explorer.exe"], principal, Store())!)
        {
            Check(s.ConfirmationSummary[0].Contains("dependencias: PrintNotify")
                && s.ConfirmationSummary[1].Contains("sessao 1")
                && s.ConfirmationSummary[1].Contains(@"C:\Windows\explorer.exe")
                && s.ConfirmationSummary[1].Contains("sem Desfazer exato"),
                "dependencies and explorer identity in confirmation summary");
        }
        using (var s = RepairSession.PrepareFixture(Plan(), ["servico:Audiosrv"],
                   principal, Store(depsKnown: false))!)
        {
            Check(s.ConfirmationSummary[0].Contains("ausencia declarada"),
                "unknown dependencies declared absence in confirmation");
        }
        var expiredStore = Store();
        using (var s = RepairSession.PrepareFixture(Plan(), ["servico:Spooler"],
                   principal, expiredStore, () => now)!)
        {
            var confirmation = s.Confirm(TimeSpan.FromHours(1));
            var refused = s.ApplyFixture(null, CancellationToken.None);
            Check(confirmation.ExpiresUtc - confirmation.IssuedUtc == TimeSpan.FromMinutes(2)
                && confirmation.Scope == RepairSession.FixtureScope
                && !refused.Accepted && expiredStore.Calls.Count == 0
                && !s.ApplyFixture(confirmation, CancellationToken.None).Accepted,
                "confirmation binds session digest principal scope expiry consumed");
        }
        var startStore = Store();
        using (var s = RepairSession.PrepareFixture(Plan(), ["servico:Spooler"], principal, startStore)!)
        {
            var applied = s.ApplyFixture(s.Confirm(), CancellationToken.None);
            var undone = s.UndoFixture();
            Check(applied is { Accepted: true, State: RepairSessionState.Completed, Applied: 1 }
                && applied.Reconciles
                && startStore.States["servico:Spooler"].Estado == "parado"
                && undone is { State: RepairSessionState.Completed, Restored: 1 },
                "start stopped service verified undo stops it back");
        }
        var restartStore = Store();
        using (var s = RepairSession.PrepareFixture(Plan(), ["servico:Audiosrv"], principal, restartStore)!)
        {
            var applied = s.ApplyFixture(s.Confirm(), CancellationToken.None);
            int calls = restartStore.Calls.Count;
            var undone = s.UndoFixture();
            Check(applied.Applied == 1 && undone.Restored == 1
                && restartStore.Calls.Count == calls
                && restartStore.States["servico:Audiosrv"].Estado == "em-execucao",
                "restart running service undo exact state no extra restart");
        }
        var shellStore = Store();
        using (var s = RepairSession.PrepareFixture(Plan(), ["processo:explorer.exe"], principal, shellStore)!)
        {
            var applied = s.ApplyFixture(s.Confirm(), CancellationToken.None);
            var undone = s.UndoFixture();
            Check(applied.Applied == 1
                && shellStore.States["processo:explorer.exe"].ProcessoId == 4243
                && !undone.Accepted && undone.NoExactUndo == 1 && undone.Restored == 0,
                "explorer restart shell new process undo no exact honest");
        }
        var divergent = Store();
        using (var s = RepairSession.PrepareFixture(Plan(), ["servico:Spooler"], principal, divergent)!)
        {
            divergent.States["servico:Spooler"] =
                divergent.States["servico:Spooler"] with { Estado = "em-execucao" };
            var result = s.ApplyFixture(s.Confirm(), CancellationToken.None);
            Check(result is { State: RepairSessionState.Blocked, BlockedCount: 1 }
                && divergent.Calls.Count == 0 && result.Reconciles,
                "divergence before apply blocks without action");
        }
        var cancelStore = Store();
        using (var s = RepairSession.PrepareFixture(Plan(),
                   ["servico:Spooler", "servico:Audiosrv"], principal, cancelStore)!)
        {
            using var cts = new CancellationTokenSource();
            var result = s.ApplyFixture(s.Confirm(), cts.Token, (_, _) => cts.Cancel());
            Check(result is { State: RepairSessionState.Cancelled, Applied: 1, CancelledCount: 1 }
                && result.Reconciles,
                "cancellation preserves applied and reconciles");
        }
        var lieStore = Store(); lieStore.LieAfterAction = true;
        using (var s = RepairSession.PrepareFixture(Plan(), ["servico:Spooler"], principal, lieStore)!)
        {
            var result = s.ApplyFixture(s.Confirm(), CancellationToken.None);
            Check(result is { State: RepairSessionState.Blocked, Applied: 0 }
                && lieStore.Calls.Count == 1,
                "indeterminate readback blocks without retry");
        }
        var replayStore = Store();
        using (var s = RepairSession.PrepareFixture(Plan(), ["servico:Spooler"], principal, replayStore)!)
        {
            var confirmation = s.Confirm();
            s.ApplyFixture(confirmation, CancellationToken.None);
            Check(!s.ApplyFixture(confirmation, CancellationToken.None).Accepted
                && s.UndoFixture().Restored == 1
                && !s.UndoFixture().Accepted,
                "one-shot apply and one-shot undo refuse replay");
        }
        var undoDivergent = Store();
        using (var s = RepairSession.PrepareFixture(Plan(), ["servico:Spooler"], principal, undoDivergent)!)
        {
            s.ApplyFixture(s.Confirm(), CancellationToken.None);
            undoDivergent.States["servico:Spooler"] =
                undoDivergent.States["servico:Spooler"] with { Estado = "parado" };
            int calls = undoDivergent.Calls.Count;
            var result = s.UndoFixture();
            Check(result.State == RepairSessionState.Blocked
                && result.UndoOutcomes[0] == RepairUndoOutcome.Blocked
                && undoDivergent.Calls.Count == calls,
                "undo divergence blocks without action");
        }
        var disposeStore = Store();
        var disposeSession = RepairSession.PrepareFixture(Plan(),
            ["servico:Spooler", "servico:Audiosrv"], principal, disposeStore)!;
        int callbacks = 0;
        var disposeResult = disposeSession.ApplyFixture(disposeSession.Confirm(),
            CancellationToken.None, (_, _) => { callbacks++; disposeSession.Dispose(); });
        disposeSession.Dispose();
        Check(disposeResult is { State: RepairSessionState.Cancelled, Applied: 1, CancelledCount: 1 }
            && callbacks == 1 && disposeSession.IsDisposed
            && !disposeSession.UndoFixture().Accepted,
            "dispose in progress callback deterministic no further callback");
        var blocking = Store(); blocking.BlockRestart = new ManualResetEventSlim(false);
        using (var s = RepairSession.PrepareFixture(Plan(),
                   ["servico:Audiosrv", "servico:Spooler"], principal, blocking)!)
        {
            var task = Task.Run(() => s.ApplyFixture(s.Confirm(), CancellationToken.None));
            blocking.RestartEntered.Wait(TimeSpan.FromSeconds(10));
            bool concurrentRefused = !s.UndoFixture().Accepted;
            s.Dispose();
            blocking.BlockRestart.Set();
            var result = task.GetAwaiter().GetResult();
            Check(concurrentRefused && s.WaitForOperationEnd(TimeSpan.FromSeconds(10))
                && result is { State: RepairSessionState.Cancelled, Applied: 1, CancelledCount: 1 }
                && result.Reconciles,
                "concurrent operation refused dispose during apply deterministic");
        }
        Console.WriteLine("DESK-16B repair session fixture: 15 tests passed.");
    }
}
