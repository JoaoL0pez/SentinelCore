"""DESK-68 / ARC-005 (AUD-15): instancia unica da janela principal e
fim dos temporarios de nome fixo na escrita de configuracao/ancora."""
import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
DESKTOP = ROOT / "desktop" / "SentinelCore.Desktop"


def read(name):
    return (DESKTOP / name).read_text(encoding="utf-8-sig")


class InstanciaUnicaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.app = read("App.xaml.cs")
        cls.guard = read("SingleInstance.cs")

    def test_helpers_e_agendados_nao_passam_pela_guarda(self):
        guard_at = self.app.index("SingleInstanceGuard.TryAcquire")
        for flag in ("RepairProduction.HelperFlag", "DeepCleanup.SystemFlag",
                     "GuidedRepairs.HelperFlag",
                     "AntivirusRulesSchedule.ScheduledFlag",
                     "ScheduledMaintenance.ScheduledFlag",
                     "RealtimeMonitor.AgentFlag",
                     "AntivirusExtras.ScanFlag"):
            self.assertLess(self.app.index(flag), guard_at, flag)

    def test_segunda_abertura_encerra_sem_janela(self):
        self.assertIn("if (_singleInstance is null)", self.app)
        bloco = self.app[self.app.index("if (_singleInstance is null)"):]
        self.assertIn("Shutdown(0)", bloco[:200])
        self.assertIn("main.Activate()", self.app)
        self.assertIn("WindowState.Normal", self.app)

    def test_mutex_local_por_sessao_e_sinal_sem_dado(self):
        self.assertIn(r'@"Local\SentinelCore-UI-v1"', self.guard)
        self.assertIn("AbandonedMutexException", self.guard)
        self.assertIn("activate.Set()", self.guard)

    def test_falha_da_guarda_nao_impede_abrir(self):
        self.assertIn("isActive: false", self.guard)

    def test_sem_temporario_de_nome_fixo_na_producao(self):
        for path in DESKTOP.glob("*.cs"):
            text = path.read_text(encoding="utf-8-sig")
            self.assertNotIn('path + ".tmp"', text, path.name)

    def test_escrita_atomica_create_new_guid(self):
        self.assertIn("FileMode.CreateNew", self.guard)
        self.assertIn("Guid.NewGuid()", self.guard)
        self.assertIn("flushToDisk: true", self.guard)
        for name in ("AntivirusExtras.cs", "UpdateNotice.cs",
                     "UpdateProduction.cs"):
            self.assertIn("AtomicTextFile.WriteAllText", read(name), name)


if __name__ == "__main__":
    unittest.main()
