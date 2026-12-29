import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
SOURCE = ROOT / "desktop/SentinelCore.Desktop/SingleWindowCentralPages.cs"
DOC = ROOT / "docs/UX3_CENTRAL_DECOMPOSTA.md"


class Ux3CentralTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.source = SOURCE.read_text(encoding="utf-8")
        cls.doc = " ".join(DOC.read_text(encoding="utf-8").lower().split())

    def test_contract_executes_nothing(self):
        for forbidden in ("File.Delete", "Process.Start", "runas",
                          "Directory.Delete", "Registry.", "schtasks"):
            self.assertNotIn(forbidden, self.source)

    def test_renderer_never_authorizes(self):
        self.assertIn("renderer NEVER authorizes", self.source)
        self.assertIn("OpaqueItemId", self.source)
        self.assertIn("PendingConfirmation", self.source)

    def test_deposit_decomposed_named_destinations(self):
        for page in ("limpar", "espaco", "otimizar", "reparar",
                     "historico", "agendamentos"):
            self.assertIn(f'"{page}"', self.source)
            self.assertIn(f"`{page}`", self.doc)
        self.assertIn("deposit dies", self.source)
        self.assertIn("SingleWindowFlag.IsEnabled", self.source)

    def test_native_consent_for_mutating_pages(self):
        self.assertIn("Consent is ALWAYS native", self.source)
        self.assertIn("RequiresNativeConsent", self.source)
        self.assertIn("CentralPageKind.Action or CentralPageKind.Schedule",
                      self.source)
        self.assertIn("consentimento sempre nativo", self.doc)

    def test_schedule_report_only(self):
        self.assertIn("ReportOnly = true", self.source)
        self.assertIn("report-only", self.source)
        self.assertIn("somente relatório", self.doc)
        self.assertIn("desligado por padrão", self.doc)

    def test_next_run_never_invented(self):
        self.assertIn("enabled ? nextRun : null", self.source)
        self.assertIn("NextRunUnknown", self.source)
        self.assertIn("SingleWindowContract.Schema", self.source)

    def test_doc_preserves_gates(self):
        for phrase in ("desligada por padrão", "homologação interativa",
                       "rollback", "one-shot"):
            self.assertIn(phrase, self.doc)


if __name__ == "__main__":
    unittest.main()
