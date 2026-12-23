using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class RepairPlanTests
{
    internal static void Run()
    {
        int n = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++n:00}/16 {label}");
        }
        var now = DateTimeOffset.UtcNow;
        RepairSnapshot Snap(params RepairObservation[] obs) =>
            new(1, now, ["servicos", "processos-usuario"], obs);
        var running = Snap(
            new RepairObservation("servico:Spooler", "maquina", "em-execucao", "automatico", "servicos"),
            new RepairObservation("servico:Audiosrv", "maquina", "parado", "manual", "servicos"),
            new RepairObservation("processo:explorer.exe", "usuario-atual", "em-execucao", "nao-aplicavel", "processos-usuario"));
        var plan = RepairPlanBuilder.Build(running, now);
        Check(plan.SelecaoInicial.Length == 0 && !plan.Expirado, "repair initial selection empty no recommendation");
        Check(plan.Itens.Length == 3 && plan.Contagens == new RepairPlanCounts(3, 0, 0, 0),
            "closed catalog three items counts reconciled");
        Check(plan.Itens.Single(i => i.Identidade == "servico:Spooler") is
            { Elegivel: true, AcaoProposta: "reiniciar", Reversivel: true }, "spooler running eligible restart");
        Check(plan.Itens.Single(i => i.Identidade == "servico:Audiosrv") is
            { Elegivel: true, AcaoProposta: "iniciar" }, "audio stopped eligible start not restart");
        var explorer = plan.Itens.Single(i => i.Identidade == "processo:explorer.exe");
        Check(explorer is { Elegivel: true, AcaoProposta: "reiniciar-shell", Reversivel: false }
            && explorer.Aviso.Contains("Irreversivel") && explorer.Aviso.Contains("nao ha Desfazer exato"),
            "explorer irreversible honest no exact undo");
        Check(plan.Itens.Single(i => i.Identidade == "servico:Spooler").Aviso.Contains("fila")
            && plan.Itens.Single(i => i.Identidade == "servico:Audiosrv").Aviso.Contains("dependentes"),
            "spooler and audio collateral warnings present");
        var odd = RepairPlanBuilder.Build(Snap(
            new RepairObservation("servico:Spooler", "maquina", "iniciando", "automatico", "servicos"),
            new RepairObservation("servico:Audiosrv", "maquina", "estranho", "manual", "servicos"),
            new RepairObservation("processo:explorer.exe", "outro-usuario", "em-execucao", "nao-aplicavel", "processos-usuario"),
            new RepairObservation("servico:Outro", "maquina", "em-execucao", "manual", "servicos")), now);
        Check(odd.Itens.Single(i => i.Identidade == "servico:Spooler").Motivo == "estado-transitorio"
            && odd.Itens.Single(i => i.Identidade == "servico:Audiosrv").Motivo == "estado-inesperado"
            && odd.Itens.Single(i => i.Identidade == "processo:explorer.exe").Motivo == "escopo-divergente"
            && odd.Contagens.Inesperados == 1 && odd.Contagens.ForaDoCatalogo == 1
            && odd.Itens.All(i => !i.Elegivel && i.AcaoProposta == "nenhuma"),
            "transitional unexpected scope ineligible explicit reasons");
        var missing = RepairPlanBuilder.Build(Snap(
            new RepairObservation("servico:spooler", "maquina", "em-execucao", "automatico", "servicos")), now);
        Check(missing.Itens.Single(i => i.Identidade == "servico:Spooler").Motivo == "duplicado"
            && missing.Itens.Where(i => i.Identidade != "servico:Spooler")
                .All(i => i.Motivo == "nao-observado"),
            "case alias duplicate and missing ineligible");
        var stale = RepairPlanBuilder.Build(running with { CapturadoEm = now.AddMinutes(-3) }, now);
        bool staleSelection = false;
        try { RepairPlanBuilder.ValidateSelection(stale, ["servico:Spooler"]); }
        catch (ArgumentException) { staleSelection = true; }
        Check(stale.Expirado && stale.Itens.All(i => !i.Elegivel && i.Motivo == "snapshot-expirado")
            && staleSelection, "expired snapshot ineligible session timeout");
        var noSource = RepairPlanBuilder.Build(running with { FontesConsultadas = ["servicos"] }, now);
        Check(noSource.Itens.Single(i => i.Identidade == "processo:explorer.exe").Motivo == "fonte-nao-consultada",
            "unconsulted source ineligible");
        bool alias = false, dup = false, over = false;
        try { RepairPlanBuilder.ValidateSelection(plan, ["servico:spooler"]); } catch (ArgumentException) { alias = true; }
        try { RepairPlanBuilder.ValidateSelection(plan, ["servico:Spooler", "servico:spooler"]); } catch (ArgumentException) { dup = true; }
        try { RepairPlanBuilder.ValidateSelection(plan, ["a", "b", "c", "d"]); } catch (ArgumentException) { over = true; }
        Check(RepairPlanBuilder.ValidateSelection(plan,
                ["servico:Spooler", "processo:explorer.exe"]).Length == 2 && alias && dup && over,
            "exact identity selection limits 1 to 3 enforced");
        var stoppedShell = RepairPlanBuilder.Build(Snap(
            new RepairObservation("processo:explorer.exe", "usuario-atual", "parado", "nao-aplicavel", "processos-usuario")), now);
        Check(stoppedShell.Itens.Single(i => i.Identidade == "processo:explorer.exe") is
            { Elegivel: true, AcaoProposta: "iniciar-shell", Reversivel: false },
            "explorer stopped start shell semantics");
        var disabled = RepairPlanBuilder.Build(Snap(
            new RepairObservation("servico:Spooler", "maquina", "parado", "desabilitado", "servicos"),
            new RepairObservation("servico:Audiosrv", "maquina", "em-execucao", "desabilitado", "servicos")), now);
        bool disabledSelection = false;
        try { RepairPlanBuilder.ValidateSelection(disabled, ["servico:Spooler"]); }
        catch (ArgumentException) { disabledSelection = true; }
        Check(disabled.Itens.Where(i => i.Identidade != "processo:explorer.exe").All(i =>
                !i.Elegivel && i.AcaoProposta == "nenhuma"
                && i.Motivo == "tipo-inicializacao-desabilitado"
                && i.TipoInicializacao == "desabilitado") && disabledSelection,
            "disabled service never eligible stopped or running");
        var oddTypes = RepairPlanBuilder.Build(Snap(
            new RepairObservation("servico:Spooler", "maquina", "parado", "desconhecido", "servicos"),
            new RepairObservation("servico:Audiosrv", "maquina", "parado", "sob-demanda-x", "servicos"),
            new RepairObservation("processo:explorer.exe", "usuario-atual", "em-execucao", "manual", "processos-usuario")), now);
        Check(oddTypes.Itens.Single(i => i.Identidade == "servico:Spooler").Motivo
                == "tipo-inicializacao-desconhecido"
            && oddTypes.Itens.Single(i => i.Identidade == "servico:Audiosrv").Motivo
                == "tipo-inicializacao-inesperado"
            && oddTypes.Itens.Single(i => i.Identidade == "processo:explorer.exe").Motivo
                == "tipo-inicializacao-incompativel"
            && oddTypes.Contagens.Inesperados == 2
            && oddTypes.Itens.All(i => !i.Elegivel && i.AcaoProposta == "nenhuma"),
            "unknown unexpected incompatible startup types ineligible");
        var eligibleTypes = RepairPlanBuilder.Build(Snap(
            new RepairObservation("servico:Spooler", "maquina", "parado", "automatico-atrasado", "servicos"),
            new RepairObservation("servico:Audiosrv", "maquina", "parado", "automatico", "servicos"),
            new RepairObservation("processo:explorer.exe", "usuario-atual", "parado", "nao-aplicavel", "processos-usuario")), now);
        Check(eligibleTypes.Itens.All(i => i.Elegivel)
            && eligibleTypes.Itens.Single(i => i.Identidade == "servico:Spooler").TipoInicializacao
                == "automatico-atrasado",
            "closed eligible startup types preserved");
        var disabledExplorer = RepairPlanBuilder.Build(Snap(
            new RepairObservation("processo:explorer.exe", "usuario-atual", "parado", "desabilitado", "processos-usuario")), now);
        Check(disabledExplorer.Itens.Single(i => i.Identidade == "processo:explorer.exe") is
            { Elegivel: false, Motivo: "tipo-inicializacao-incompativel", AcaoProposta: "nenhuma" },
            "explorer disabled startup type incompatible ineligible");
        Console.WriteLine("DESK-16A repair plan: 16 tests passed.");
    }
}
