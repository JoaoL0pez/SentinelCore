"""DESK-71: retencao de logs-reparos amarrada ao codigo e aos docs.

Nome fechado, teto previsivel preservando recentes/atual, reparse
recusado, falha honesta sem bloquear nem mudar o resultado do reparo.
A prova comportamental e a fixture C# RepairLogRetentionTests (10).
"""
import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
DESKTOP = ROOT / "desktop" / "SentinelCore.Desktop"


def read(path):
    return path.read_text(encoding="utf-8-sig")


class LogsReparosTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.retention = read(DESKTOP / "RepairLogRetention.cs")
        cls.repairs = read(DESKTOP / "GuidedRepairs.cs")
        cls.window = read(DESKTOP / "AdvancedMaintenanceWindow.cs")
        cls.privacy = read(ROOT / "docs" / "PRIVACIDADE.md")
        cls.changelog = read(ROOT / "CHANGELOG.md")
        cls.fixture = read(ROOT / "desktop" / "SentinelCore.ReadTests"
                           / "RepairLogRetentionTests.cs")

    def test_teto_e_nome_fechado(self):
        self.assertIn("MaxLogs = 20", self.retention)
        self.assertIn("MaxBytes = 8L * 1024 * 1024", self.retention)
        self.assertIn("GuidedRepairs.Catalog", self.retention)
        self.assertIn('"yyyyMMddHHmmss"', self.retention)
        self.assertIn("FileMode.CreateNew", self.retention)
        self.assertNotIn("WriteAllText(logPath", self.repairs)

    def test_reparse_recusado_e_atual_preservado(self):
        self.assertIn("FileAttributes.ReparsePoint", self.retention)
        self.assertIn('"recusada-reparse"', self.retention)
        self.assertIn("PrepareDirectory(logDir)", self.repairs)
        self.assertIn("indisponivel-log-redirecionado", self.repairs)
        self.assertIn("Apply(logDir, logPath)", self.repairs)
        # sem glob seguindo nome plantado no retorno do helper elevado
        self.assertNotIn('GetFiles(logDir, repair.Id', self.repairs)

    def test_falha_honesta_sem_mudar_reparo(self):
        for state in ('"ok"', '"parcial"', '"falhou"',
                      '"recusada-reparse"'):
            self.assertIn(state, self.retention)
        self.assertIn("Retention: retention.State", self.repairs)
        self.assertIn("O reparo não foi afetado", self.retention)
        self.assertIn("RepairLogRetention.Describe", self.window)

    def test_docs_e_fixture(self):
        self.assertIn("últimos 20 logs / 8 MiB", self.privacy)
        self.assertIn("DESK-71", self.changelog)
        self.assertIn("junction log directory refused", self.fixture)
        self.assertIn("current log never deleted", self.fixture)
        self.assertIn("readonly overflow partial honest", self.fixture)


if __name__ == "__main__":
    unittest.main()
