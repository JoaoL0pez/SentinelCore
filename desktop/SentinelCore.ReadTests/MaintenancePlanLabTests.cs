using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class MaintenancePlanLabTests
{
    internal static void Run()
    {
        int count = 0;
        void Check(bool ok, string label) { if (!ok) throw new Exception("FAIL: " + label); Console.WriteLine($"PASS: {++count:00}/12 {label}"); }
        var windows = TemporaryScope.Windows; var user = TemporaryScope.CurrentUser;
        TemporaryEntry E(long size) => new TemporaryEntry(TemporaryEntryState.EligibleMetadata, size);
        TemporaryObservation O(TemporaryScope scope, params TemporaryEntry[] entries) => new(scope, true, true, entries);
        MaintenanceEstimate Plan(TemporaryObservation[] observations, params TemporaryScope[] selected) => MaintenancePlanLab.Plan(observations, selected);
        var a = O(windows, E(128), E(0), new TemporaryEntry(TemporaryEntryState.Recent, null), new TemporaryEntry(TemporaryEntryState.Evidence, null));
        var b = O(user, E(256));
        var plan = Plan([a,b], user, windows);
        Check(plan.Coverage == "completa" && plan.LogicalBytes == 384 && plan.Categories[0].Scope == windows && plan.Categories[0].Candidates == 2 && plan.Categories[0].Excluded == 2, "selected metadata counts and logical bytes");
        Check(Plan([a,b], user).LogicalBytes == 256 && Plan([a,b]).Coverage == "sem_selecao", "selection never implies all scopes");
        Check(Plan([O(windows)], windows).LogicalBytes == 0 && Plan([], windows).LogicalBytes is null, "known empty distinct from unavailable");
        var partial = Plan([a], windows, user);
        Check(partial.Coverage == "parcial" && partial.LogicalBytes == 128 && partial.Categories[1].LogicalBytes is null, "missing scope preserves known estimate");
        var exclusions = O(user, E(3), new TemporaryEntry(TemporaryEntryState.Redirected, null), new TemporaryEntry(TemporaryEntryState.Unknown, null));
        Check(Plan([exclusions], user).Coverage == "parcial" && Plan([exclusions], user).LogicalBytes == 3, "links and unknown metadata limit coverage");
        Check(Plan([b with { Complete = false }], user).Coverage == "parcial" && Plan([b with { Available = false }], user).LogicalBytes is null, "incomplete and unavailable scans distinct");
        Check(Plan([a,a], windows).LogicalBytes is null && Plan([a], windows, windows).LogicalBytes is null && Plan([a], (TemporaryScope)9).LogicalBytes is null, "duplicate and unknown scopes denied");
        Check(Plan([O(user, E(-1))], user).LogicalBytes is null && Plan([O(user, new TemporaryEntry(TemporaryEntryState.Evidence, 9))], user).LogicalBytes is null, "invalid metadata never counted");
        Check(Plan([O(user, E(MaintenancePlanLab.MaxLogicalBytes), E(1))], user).LogicalBytes is null && Plan([O(user, Enumerable.Repeat(E(1), MaintenancePlanLab.MaxEntriesPerScope+1).ToArray())], user).LogicalBytes is null, "entry and byte budgets enforced");
        var advice = MaintenancePlanLab.Advise(85, null, 9, true, true);
        Check(advice[0].State == "atencao" && advice[1].State == "desconhecido" && advice[2].State == "critico" && advice[3].State == "preservar", "optimization reuses metric rules without invented cause");
        Check(MaintenancePlanLab.Advise(0, 0, 100, false, false)[3].State == "bloqueado" && MaintenancePlanLab.Advise(null,null,null,null,null)[3].State == "desconhecido", "power policy and unknown remain explicit");
        using var cts = new CancellationTokenSource(); cts.Cancel(); bool cancelled = false;
        try { MaintenancePlanLab.Plan([a], [windows], cts.Token); } catch (OperationCanceledException) { cancelled = true; }
        Check(cancelled, "cancelled plan cannot publish estimate");
        Console.WriteLine("DESK-13A maintenance plan lab: 12 tests passed.");
    }
}
