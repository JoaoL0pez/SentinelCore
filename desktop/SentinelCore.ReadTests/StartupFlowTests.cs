using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-15C/D: fluxo da UI seletiva sobre fixture 15B. Producao Unavailable,
// selecao vazia inicial, confirmacao vinculada opaca, contagens
// antes/depois honestas e Desfazer proprio.
internal static class StartupFlowTests
{
    private sealed class FixtureStore : IStartupApprovalFixtureStore
    {
        internal Dictionary<string, byte[]> Approval = new(StringComparer.Ordinal);
        internal HashSet<string> Run = new(StringComparer.Ordinal);
        internal int Writes;
        internal ManualResetEventSlim? WriteEntered;
        internal ManualResetEventSlim? WriteRelease;
        public string ScopeProof => StartupSession.HkcuRunScope;
        public bool RunEntryExists(string exactName) => Run.Contains(exactName);
        public bool TryReadApproval(string exactName, out byte[]? bytes)
        {
            bool found = Approval.TryGetValue(exactName, out byte[]? value);
            bytes = value?.ToArray();
            return found;
        }
        public void WriteApproval(string exactName, byte[] bytes)
        {
            WriteEntered?.Set();
            WriteRelease?.Wait(TimeSpan.FromSeconds(10));
            Writes++;
            Approval[exactName] = bytes.ToArray();
        }
        public void DeleteApproval(string exactName) => Approval.Remove(exactName);
    }

    private static byte[] Bytes(byte first, byte tail = 0)
    {
        var b = new byte[12]; b[0] = first; b[11] = tail; return b;
    }

    private static StartupPlan Plan() => StartupPlanBuilder.Build(new StartupSnapshot(1, DateTimeOffset.UtcNow,
        [new("machine64", "consultada"), new("user", "consultada")],
        [new("UserOn", "user", "habilitado"), new("UserOff", "user", "desabilitado"),
         new("SecondOn", "user", "habilitado"), new("MachineOn", "machine64", "habilitado"),
         new("UserUnknown", "user", "desconhecido")]));

    private static FixtureStore Store()
    {
        var store = new FixtureStore();
        store.Run.UnionWith(["UserOn", "UserOff", "SecondOn"]);
        store.Approval["UserOn"] = Bytes(2);
        store.Approval["UserOff"] = Bytes(3, 7);
        store.Approval["SecondOn"] = Bytes(2);
        return store;
    }

    private const string Principal = "S-1-5-21-1";

    private static StartupFlow FixtureFlow(FixtureStore store, Func<DateTimeOffset>? clock = null) =>
        new((plan, names) => StartupSession.PrepareFixture(plan, names, Principal, store, clock), clock);

    internal static void Run()
    {
        int n = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++n:00}/18 {label}");
        }
        var plan = Plan();
        var empty = FixtureFlow(Store());
        empty.SetPlan(plan);
        Check(empty.State == StartupFlowState.Idle && empty.SelectionCount == 0
            && plan.SelecaoInicial.Length == 0 && !empty.CanUndo,
            "initial selection empty nothing pre-marked or prepared");
        var production = StartupFlow.CreateProduction();
        production.SetPlan(plan);
        production.SetSelection(["UserOn"]);
        Check(production.Prepare() == StartupFlowState.Unavailable
            && !production.RequestConfirmation() && !production.Confirm(),
            "production unavailable without confirmation panel or fallback");
        var store = Store();
        var flow = FixtureFlow(store);
        flow.SetPlan(plan);
        Check(!flow.SetSelection(["MachineOn"]) && !flow.SetSelection(["useron"])
            && !flow.SetSelection(["UserOn", "UserOn"]) && !flow.SetSelection(["UserUnknown"])
            && flow.State == StartupFlowState.Idle,
            "machine alias duplicate and unknown selection rejected");
        flow.SetSelection(["UserOn", "SecondOn"]);
        Check(flow.Prepare() == StartupFlowState.Prepared && flow.RequestConfirmation()
            && flow.ConfirmationRemaining > TimeSpan.Zero
            && flow.ConfirmationRemaining <= StartupSession.MaxConfirmationValidity,
            "prepare and confirmation panel bound to two minutes");
        Check(flow.Confirm(), "confirm gesture issues bound confirmation once");
        int progressCalls = 0, lastProgress = 0;
        var result = flow.RunConfirmed((applied, _) => { progressCalls++; lastProgress = applied; },
            CancellationToken.None);
        var userBefore = result.Before.Single(c => c.Origem == "user");
        var userAfter = result.After.Single(c => c.Origem == "user");
        Check(result.State == StartupFlowState.Completed && result.Reconciles && result.Applied == 2
            && progressCalls == 2 && lastProgress == 2 && flow.CanUndo,
            "confirmed subset only completes with monotonic progress");
        Check(userBefore.Habilitados == 2 && userBefore.Desabilitados == 1
            && userAfter.Habilitados == 0 && userAfter.Desabilitados == 3
            && StartupFlow.CountLines(result).Any(l => l.Contains("sem medicao de tempo")),
            "counts before after honest entries only no performance promise");
        flow.RequestUndoConfirmation();
        var undone = flow.Undo();
        Check(undone.State == StartupFlowState.Undone && !flow.CanUndo
            && store.Approval["UserOn"].AsSpan().SequenceEqual(Bytes(2))
            && undone.After.Single(c => c.Origem == "user").Habilitados == 2,
            "own undo restores bytes and counts");
        var refuseStore = Store();
        var refuse = FixtureFlow(refuseStore);
        refuse.SetPlan(plan); refuse.SetSelection(["UserOn"]);
        refuse.Prepare(); refuse.RequestConfirmation();
        Check(refuse.Refuse() == StartupFlowState.Refused && refuseStore.Writes == 0
            && !refuse.Confirm(),
            "refusal means do not execute and preserves fixture");
        var now = DateTimeOffset.UtcNow;
        var expireStore = Store();
        var expire = FixtureFlow(expireStore, () => now);
        expire.SetPlan(plan); expire.SetSelection(["UserOn"]);
        expire.Prepare(); expire.RequestConfirmation();
        now = now.AddMinutes(3);
        Check(expire.ExpireIfNeeded() && expire.State == StartupFlowState.Expired
            && expireStore.Writes == 0 && !expire.Confirm(),
            "confirmation timeout expires without execution");
        var changeStore = Store();
        var change = FixtureFlow(changeStore);
        change.SetPlan(plan); change.SetSelection(["UserOn"]);
        change.Prepare(); change.RequestConfirmation();
        change.SetSelection(["SecondOn"]);
        Check(change.State == StartupFlowState.Selected && !change.Confirm()
            && changeStore.Writes == 0,
            "selection change invalidates preparation and confirmation");
        var cancelStore = Store();
        var cancel = FixtureFlow(cancelStore);
        cancel.SetPlan(plan); cancel.SetSelection(["UserOn", "SecondOn"]);
        cancel.Prepare(); cancel.RequestConfirmation(); cancel.Confirm();
        using var stop = new CancellationTokenSource();
        var cancelled = cancel.RunConfirmed((_, _) => stop.Cancel(), stop.Token);
        Check(cancelled.State == StartupFlowState.Cancelled && cancelled.Applied == 1
            && cancelled.CancelledCount == 1 && cancelled.Reconciles && cancel.CanUndo
            && cancelled.After.Single(c => c.Origem == "user").Habilitados == 1,
            "cancellation partial reconciles counts and keeps undo");
        var disposed = FixtureFlow(Store());
        disposed.SetPlan(plan); disposed.SetSelection(["UserOn"]);
        Parallel.For(0, 16, _ => disposed.Dispose());
        Check(disposed.IsDisposed && disposed.Prepare() == StartupFlowState.Selected
            && !disposed.SetSelection(["SecondOn"])
            && disposed.WaitForRunEnd(TimeSpan.FromSeconds(5)),
            "dispose idempotent seals flow deterministically");

        var summaryStore = Store();
        var summary = FixtureFlow(summaryStore);
        summary.SetPlan(plan); summary.SetSelection(["UserOn", "UserOff"]);
        summary.Prepare(); summary.RequestConfirmation();
        var lines = summary.ConfirmationSummaryLines();
        Check(lines.Length == 2 && lines[0].Contains("UserOn") && lines[0].Contains("habilitado")
            && lines[0].Contains("desabilitar") && lines[1].Contains("UserOff")
            && lines[1].Contains("desabilitado") && lines[1].Contains("reabilitar"),
            "confirmation summary shows action and state per item");
        summary.Confirm();
        summary.RunConfirmed(null, CancellationToken.None);
        var unconfirmed = summary.Undo();
        Check(unconfirmed.State == StartupFlowState.Completed && summary.CanUndo
            && summary.RequestUndoConfirmation() && summary.RefuseUndo() && summary.CanUndo
            && summary.UndoSummaryLines().Length == 2,
            "undo requires confirmed panel and refusal keeps undo");
        summary.RequestUndoConfirmation();
        Check(summary.Undo().State == StartupFlowState.Undone && !summary.CanUndo,
            "confirmed undo panel executes own undo once");
        var warnStore = Store();
        var warn = FixtureFlow(warnStore);
        warn.SetPlan(plan); warn.SetSelection(["UserOn"]);
        warn.Prepare(); warn.RequestConfirmation(); warn.Confirm();
        warn.RunConfirmed(null, CancellationToken.None);
        bool hadUndo = warn.CanUndo;
        warn.SetSelection(["SecondOn"]);
        Check(hadUndo && !warn.CanUndo && warn.UndoLostWarning,
            "selection change warns undo lost explicitly");
        var blockStore = Store();
        blockStore.WriteEntered = new ManualResetEventSlim(false);
        blockStore.WriteRelease = new ManualResetEventSlim(false);
        var during = FixtureFlow(blockStore);
        during.SetPlan(plan); during.SetSelection(["UserOn", "SecondOn"]);
        during.Prepare(); during.RequestConfirmation(); during.Confirm();
        int callbacks = 0;
        var task = Task.Run(() => during.RunConfirmed((_, _) => Interlocked.Increment(ref callbacks),
            CancellationToken.None));
        bool entered = blockStore.WriteEntered.Wait(TimeSpan.FromSeconds(5));
        Parallel.For(0, 8, _ => during.Dispose());
        bool sealedDuring = entered && during.IsRunning && !during.CanUndo;
        blockStore.WriteRelease.Set();
        bool finished = task.Wait(TimeSpan.FromSeconds(10));
        Check(sealedDuring && finished && during.IsDisposed && !during.CanUndo
            && during.WaitForRunEnd(TimeSpan.FromSeconds(5))
            && task.Result.Reconciles,
            "dispose during execution deterministic reconciles no undo");
        Console.WriteLine("DESK-15C/D startup selective flow: 18 tests passed.");
    }
}
