using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class StartupPlanTests
{
    internal static void Run()
    {
        int n = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++n:00}/10 {label}");
        }
        var snap = new StartupSnapshot(1, DateTimeOffset.UtcNow,
            [new("machine64", "consultada"), new("machine32", "consultada"), new("user", "consultada")],
            [new("UserOn", "user", "habilitado"), new("UserOff", "user", "desabilitado"),
             new("UserUnknown", "user", "desconhecido"), new("MachineOn", "machine64", "habilitado"),
             new("Machine32On", "machine32", "habilitado")]);
        var plan = StartupPlanBuilder.Build(snap);
        Check(plan.SelecaoInicial.Length == 0, "initial selection empty no recommendation");
        Check(plan.Itens.Single(i => i.Nome == "UserOn") is { Elegivel: true, AcaoProposta: "desabilitar" }, "user enabled eligible to disable");
        Check(plan.Itens.Single(i => i.Nome == "UserOff") is { Elegivel: true, AcaoProposta: "reabilitar" }, "user disabled eligible to re-enable");
        Check(plan.Itens.Single(i => i.Nome == "UserUnknown") is { Elegivel: false, Motivo: "estado-desconhecido", AcaoProposta: "nenhuma" }, "unknown state ineligible explicit reason");
        Check(plan.Itens.Where(i => i.Origem != "user").All(i => !i.Elegivel && i.Motivo == "origem-maquina"), "machine entries ineligible explicit reason");
        var partial = StartupPlanBuilder.Build(snap with { Fontes = [new("machine64", "consultada"), new("machine32", "consultada"), new("user", "parcial")] });
        Check(partial.Itens.Where(i => i.Origem == "user").All(i => !i.Elegivel), "partial user source ineligible");
        var odd = StartupPlanBuilder.Build(snap with { Entradas = [.. snap.Entradas, new("Odd", "user", "estranho"), new("useron", "user", "habilitado")] });
        Check(plan.Contagens.Single(c => c.Origem == "user") == new StartupPlanCounts("user", 1, 1, 1, 0)
            && odd.Contagens.Single(c => c.Origem == "user").Inesperados == 1
            && odd.Itens.Where(i => i.Nome.Equals("UserOn", StringComparison.OrdinalIgnoreCase)).All(i => !i.Elegivel && i.Motivo == "duplicado"),
            "counts before by source and state");
        bool alias = false;
        try { StartupPlanBuilder.ValidateSelection(plan, ["useron"]); } catch (ArgumentException) { alias = true; }
        Check(StartupPlanBuilder.ValidateSelection(plan, ["UserOn"]).Length == 1 && alias
            && plan.Itens.Single(i => i.Nome == "UserOn").Identidade == "user\nUserOn", "valid selection accepted");
        bool dup = false, ineligible = false;
        try { StartupPlanBuilder.ValidateSelection(plan, ["UserOn", "useron"]); } catch (ArgumentException) { dup = true; }
        try { StartupPlanBuilder.ValidateSelection(plan, ["MachineOn"]); } catch (ArgumentException) { ineligible = true; }
        Check(dup && ineligible, "duplicates and ineligible selection rejected");
        bool empty = false, over = false;
        try { StartupPlanBuilder.ValidateSelection(plan, []); } catch (ArgumentException) { empty = true; }
        try { StartupPlanBuilder.ValidateSelection(plan, Enumerable.Range(0, 33).Select(i => "X" + i)); } catch (ArgumentException) { over = true; }
        Check(empty && over, "selection limits 1 to 32 enforced");
        Console.WriteLine("DESK-15A startup plan: 10 tests passed.");
    }
}
