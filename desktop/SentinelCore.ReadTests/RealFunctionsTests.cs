using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-25: production startup/repair boundaries. No real registry entry,
// service or Explorer process is changed by these tests.
internal static class RealFunctionsTests
{
    private static int index;
    private static void Check(bool ok, string label)
    {
        index++;
        if (!ok) throw new InvalidOperationException("DESK-25 failed: " + label);
        Console.WriteLine($"PASS: {index:D2}/09 {label}");
    }

    internal static void Run()
    {
        Check(new StartupRegistryStore().ScopeProof == StartupSession.HkcuRunScope
            && StartupSession.ProductionState == StartupSessionState.Prepared,
            "startup production hkcu scope only");
        Check(RepairSession.ProductionState == RepairSessionState.Prepared
            && RepairProduction.ServiceNames.SequenceEqual(["Spooler", "Audiosrv"]),
            "repair production closed catalog spooler audio explorer");
        Check(!RepairProduction.RunElevatedHelper(
                [RepairProduction.HelperFlag, "Winmgmt", "restart"])
            && !RepairProduction.RunElevatedHelper(
                [RepairProduction.HelperFlag, "Spooler", "delete"])
            && !RepairProduction.RunElevatedHelper(["--outro"]),
            "elevated helper rejects outside catalog and action");
        bool threw = false;
        try { RepairProduction.ServiceActionDirect("Winmgmt", "restart"); }
        catch (ArgumentException) { threw = true; }
        Check(threw, "service action direct rejects unknown service");
        Check(!new RepairProductionStore().TryRead("servico:Winmgmt", out var unknown)
            && unknown is null,
            "repair store unknown identity never observed");
        Check(RepairProduction.ExpectedExplorerPath()
                .EndsWith(@"\explorer.exe", StringComparison.OrdinalIgnoreCase)
            && RepairProduction.CurrentUserName().Contains('\\'),
            "explorer canonical path and current user identity");
        Check(RepairFlow.Cards.Single(c => c.Id == "spooler").Motivo.Contains("UAC")
            && RepairFlow.Cards.Where(c => !c.AbreFluxo)
                .All(c => c.Motivo.Contains("Indisponivel")),
            "repair cards honest uac others unavailable");
        Check(StartupRegistryStore.CurrentPrincipal().Length > 0,
            "startup principal current user bound");
        Check(RepairProduction.IsValidDependentName("PrintNotify")
            && !RepairProduction.IsValidDependentName("")
            && !RepairProduction.IsValidDependentName("a/b")
            && !RepairProduction.IsValidDependentName(" Spooler"),
            "dependent names scm format guard catalog still closed");
        Console.WriteLine("DESK-25 real startup repair boundaries: 9 tests passed.");
    }
}
