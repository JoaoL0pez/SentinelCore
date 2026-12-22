using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class StartupSessionTests
{
    private sealed class FixtureStore : IStartupApprovalFixtureStore
    {
        internal Dictionary<string, byte[]> Approval = new(StringComparer.Ordinal);
        internal HashSet<string> Run = new(StringComparer.Ordinal);
        internal int Writes;
        internal bool CorruptOnWrite;
        public string ScopeProof { get; set; } = StartupSession.HkcuRunScope;
        public bool RunEntryExists(string exactName) => Run.Contains(exactName);
        public bool TryReadApproval(string exactName, out byte[]? bytes)
        {
            bool found = Approval.TryGetValue(exactName, out byte[]? value);
            bytes = value?.ToArray();
            return found;
        }
        public void WriteApproval(string exactName, byte[] bytes)
        {
            Writes++;
            Approval[exactName] = CorruptOnWrite ? new byte[] { 9, 9, 9 } : bytes.ToArray();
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
         new("SecondOn", "user", "habilitado"), new("MachineOn", "machine64", "habilitado")]));

    private static FixtureStore Store()
    {
        var store = new FixtureStore();
        store.Run.UnionWith(["UserOn", "UserOff", "SecondOn"]);
        store.Approval["UserOn"] = Bytes(2);
        store.Approval["UserOff"] = Bytes(3, 7);
        store.Approval["SecondOn"] = Bytes(2);
        return store;
    }

    private static readonly string Principal = new("S-1-5-21-1", "S-1-5-5-0-1", 1);

    internal static void Run()
    {
        int n = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++n:00}/12 {label}");
        }
        var plan = Plan();
        Check(StartupSession.TryOpenProduction() is null
            && StartupSession.ProductionState == StartupSessionState.Unavailable,
            "production unavailable without fallback or real write");
        var wrongScope = Store(); wrongScope.ScopeProof = @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        var missingRun = Store(); missingRun.Run.Remove("UserOn"); missingRun.Run.Add("useron");
        Check(StartupSession.PrepareFixture(plan, ["UserOn"], Principal, wrongScope) is null
            && StartupSession.PrepareFixture(plan, ["UserOn"], Principal, missingRun) is null,
            "exact identity and HKCU Run proof required");
        var now = DateTimeOffset.UtcNow;
        var expiredStore = Store();
        var expired = StartupSession.PrepareFixture(plan, ["UserOn"], Principal, expiredStore, () => now)!;
        var confirmation = expired.Confirm(TimeSpan.FromMinutes(1));
        now = now.AddMinutes(3);
        var refused = expired.ApplyFixture(confirmation, CancellationToken.None);
        Check(!refused.Accepted && refused.State == StartupSessionState.Refused && expiredStore.Writes == 0,
            "confirmation binds session digest principal scope and expiry");
        var store = Store();
        var session = StartupSession.PrepareFixture(plan, ["UserOn", "SecondOn"], Principal, store)!;
        var applied = session.ApplyFixture(session.Confirm(), CancellationToken.None);
        Check(applied.State == StartupSessionState.Completed && applied.Reconciles && applied.Applied == 2
            && ReadStartup.ApprovalState(store.Approval["UserOn"]) == "desabilitado",
            "disable applies canonical bytes and reconciles");
        var undone = session.UndoFixture();
        Check(undone.State == StartupSessionState.Completed
            && store.Approval["UserOn"].AsSpan().SequenceEqual(Bytes(2))
            && store.Approval["SecondOn"].AsSpan().SequenceEqual(Bytes(2)),
            "undo restores original bytes exactly");
        var absentStore = Store(); absentStore.Approval.Remove("UserOn");
        var absent = StartupSession.PrepareFixture(plan, ["UserOn"], Principal, absentStore)!;
        var absentApplied = absent.ApplyFixture(absent.Confirm(), CancellationToken.None);
        var absentUndone = absent.UndoFixture();
        Check(absentApplied.State == StartupSessionState.Completed
            && absentUndone.State == StartupSessionState.Completed
            && !absentStore.Approval.ContainsKey("UserOn"),
            "absence original undo deletes created value");
        var reStore = Store();
        var reSession = StartupSession.PrepareFixture(plan, ["UserOff"], Principal, reStore)!;
        var reApplied = reSession.ApplyFixture(reSession.Confirm(), CancellationToken.None);
        var reUndone = reSession.UndoFixture();
        Check(reApplied.State == StartupSessionState.Completed
            && reUndone.State == StartupSessionState.Completed
            && reStore.Approval["UserOff"].AsSpan().SequenceEqual(Bytes(3, 7)),
            "re-enable uses same closure apply and undo");
        var divergedStore = Store();
        var diverged = StartupSession.PrepareFixture(plan, ["UserOn"], Principal, divergedStore)!;
        divergedStore.Approval["UserOn"] = Bytes(3, 1);
        var divergedResult = diverged.ApplyFixture(diverged.Confirm(), CancellationToken.None);
        Check(divergedResult.State == StartupSessionState.Blocked && divergedResult.Reconciles
            && divergedStore.Writes == 0, "divergence before apply blocks without write");
        var cancelStore = Store();
        using var stop = new CancellationTokenSource();
        var cancelSession = StartupSession.PrepareFixture(plan, ["UserOn", "SecondOn"], Principal, cancelStore)!;
        var cancelled = cancelSession.ApplyFixture(cancelSession.Confirm(), stop.Token,
            (_, _) => stop.Cancel());
        Check(cancelled.State == StartupSessionState.Cancelled && cancelled.Applied == 1
            && cancelled.CancelledCount == 1 && cancelled.Reconciles,
            "cancellation preserves applied and reconciles");
        var corruptStore = Store(); corruptStore.CorruptOnWrite = true;
        var corrupt = StartupSession.PrepareFixture(plan, ["UserOn", "SecondOn"], Principal, corruptStore)!;
        var corruptResult = corrupt.ApplyFixture(corrupt.Confirm(), CancellationToken.None);
        Check(corruptResult.State == StartupSessionState.Blocked && corruptResult.BlockedCount == 1
            && corruptResult.Pending == 1 && corruptStore.Writes == 1,
            "indeterminate readback blocks without retry");
        var replayStore = Store();
        var replay = StartupSession.PrepareFixture(plan, ["UserOn"], Principal, replayStore)!;
        replay.ApplyFixture(replay.Confirm(), CancellationToken.None);
        var replayed = replay.ApplyFixture(replay.Confirm(), CancellationToken.None);
        replay.UndoFixture();
        var undoReplay = replay.UndoFixture();
        Check(!replayed.Accepted && !undoReplay.Accepted && replayStore.Writes == 2,
            "one-shot apply and one-shot undo refuse replay");
        Check(StartupSession.PrepareFixture(plan, [], Principal, Store()) is null
            && StartupSession.PrepareFixture(plan, ["MachineOn"], Principal, Store()) is null
            && StartupSession.PrepareFixture(plan, ["UserOn", "UserOn"], Principal, Store()) is null
            && plan.SelecaoInicial.Length == 0,
            "empty machine and duplicate selection rejected");
        Console.WriteLine("DESK-15B startup session fixture: 12 tests passed.");
    }
}
