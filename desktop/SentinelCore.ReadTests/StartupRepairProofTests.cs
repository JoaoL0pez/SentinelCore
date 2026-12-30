using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-66/AUD-54+56+58: startup protegido nao desativavel no plano nem
// em sessao forjada; reparo so "verificado" com pos-condicao confirmada,
// exit 0 sozinho e "concluido-sem-prova".
internal static class StartupRepairProofTests
{
    private sealed class FakeStore : IStartupApprovalFixtureStore
    {
        internal Dictionary<string, byte[]?> Approvals = new();
        internal HashSet<string> Run = new();
        internal int Writes;
        public string ScopeProof => StartupSession.HkcuRunScope;
        public bool RunEntryExists(string exactName) => Run.Contains(exactName);
        public bool TryReadApproval(string exactName, out byte[]? bytes)
        {
            if (Approvals.TryGetValue(exactName, out bytes))
            {
                bytes = bytes?.ToArray();
                return bytes is not null;
            }
            bytes = null;
            return false;
        }
        public void WriteApproval(string exactName, byte[] bytes)
        { Writes++; Approvals[exactName] = bytes.ToArray(); }
        public void DeleteApproval(string exactName)
        { Writes++; Approvals.Remove(exactName); }
    }

    private static StartupSnapshot Snapshot(params StartupEntry[] entries) => new(
        1, DateTimeOffset.UtcNow,
        [new("user", "consultada"), new("machine64", "consultada")], entries);

    internal static void Run()
    {
        int n = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++n:00}/12 {label}");
        }

        var plan = StartupPlanBuilder.Build(Snapshot(
            new StartupEntry("MeuAntivirus", "user", "habilitado"),
            new StartupEntry("OneDrive", "user", "habilitado"),
            new StartupEntry("Steam", "user", "habilitado"),
            new StartupEntry("MeuAntivirus", "machine64", "habilitado")));
        var av = plan.Itens.Single(i => i.Nome == "MeuAntivirus" && i.Origem == "user");
        Check(!av.Elegivel && av.Motivo == "protegido-catalogo" && av.AcaoProposta == "nenhuma",
            "protected antivirus HKCU disable blocked in plan");
        Check(!plan.Itens.Single(i => i.Nome == "OneDrive").Elegivel,
            "protected sync HKCU disable blocked in plan");
        Check(plan.Itens.Single(i => i.Nome == "Steam").Elegivel,
            "unprotected HKCU entry remains eligible");

        var planOff = StartupPlanBuilder.Build(Snapshot(
            new StartupEntry("MeuAntivirus", "user", "desabilitado")));
        Check(planOff.Itens[0].Elegivel && planOff.Itens[0].AcaoProposta == "reabilitar",
            "protected entry re-enable remains eligible");

        // Plano forjado: elegivel marcado a mao nao desativa protegido.
        var forged = new StartupPlan(
            [new("MeuAntivirus", "user", "habilitado", "desabilitar", true,
                "elegivel", "user\nMeuAntivirus")], [], []);
        var store = new FakeStore();
        store.Run.Add("MeuAntivirus");
        Check(StartupSession.Prepare(forged, ["MeuAntivirus"], "sid", store) is null
                && store.Writes == 0,
            "forged plan protected disable refused session nothing written");

        Check(StartupIntelligence.IsProtected("Bitwarden")
                && StartupIntelligence.IsProtected("Realtek Audio")
                && !StartupIntelligence.IsProtected("Steam")
                && StartupIntelligence.Describe(StartupIntelligence.Classify(
                    "Steam", "user", "habilitado")).Contains("nao medido"),
            "protected catalog and impact labelled category not measured");

        Check(GuidedRepairs.OutcomeFor("dns-flush", 0, "ok", null)
                == ("concluido-sem-prova", "sem-pos-condicao")
            && GuidedRepairs.OutcomeFor("store-cache", 0, "", null).State
                == "concluido-sem-prova",
            "repair exit zero alone completed without proof never verified");
        Check(GuidedRepairs.OutcomeFor("network-reset", 0, "", null)
                == ("concluido-sem-prova", "aguarda-reinicio"),
            "network reset awaits restart declared");
        Check(GuidedRepairs.OutcomeFor("sfc", 0,
                "Windows Resource Protection did not find any integrity violations.", null).State
                == "verificado"
            && GuidedRepairs.OutcomeFor("sfc", 0, "saida desconhecida", null).State
                == "concluido-sem-prova"
            && GuidedRepairs.OutcomeFor("sfc", 0,
                "found corrupt files but was unable to fix some of them", null).State
                == "falhou",
            "sfc verified only on tool verdict phrase unknown stays unproven");
        Check(GuidedRepairs.OutcomeFor("dism-check", 0,
                "No component store corruption detected.", null).State == "verificado"
            && GuidedRepairs.OutcomeFor("dism-check", 0,
                "The component store is repairable.", null).State == "concluido-sem-prova",
            "dism check verified only no corruption phrase");
        Check(GuidedRepairs.OutcomeFor("print-queue", 0, "", true).State == "verificado"
            && GuidedRepairs.OutcomeFor("print-queue", 0, "", false)
                == ("falhou", "pos-condicao-nao-confirmada")
            && GuidedRepairs.OutcomeFor("windows-update-cache", 1, "", true).State == "falhou",
            "service repair post condition confirmed or failure");
        Check(GuidedRepairs.HelperExitCode("verificado") == 0
            && GuidedRepairs.HelperExitCode("concluido-sem-prova") == 2
            && GuidedRepairs.HelperExitCode("falhou") == 1
            && GuidedRepairs.FromHelperExit(2).State == "concluido-sem-prova"
            && GuidedRepairs.FromHelperExit(99).State == "falhou"
            && GuidedRepairs.ServiceStateCode("STATE              : 4  RUNNING") == 4
            && GuidedRepairs.ServiceStateCode("STATE : 1 STOPPED") == 1
            && GuidedRepairs.ServiceStateCode("sem estado") is null,
            "helper exit codes and locale independent service state");

        Console.WriteLine("DESK-66 startup protected repair proof: 12 tests passed.");
    }
}
