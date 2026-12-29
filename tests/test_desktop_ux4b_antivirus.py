import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
SOURCE = ROOT / "desktop/SentinelCore.Desktop/SingleWindowAntivirusPages.cs"
DOC = ROOT / "docs/UX4B_ANTIVIRUS_JANELA_UNICA.md"


class Ux4bAntivirusTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.source = SOURCE.read_text(encoding="utf-8")
        cls.doc = " ".join(DOC.read_text(encoding="utf-8").lower().split())

    def test_contract_executes_nothing(self):
        for forbidden in ("File.Delete", "Process.Start", "runas",
                          "Directory.Delete", "Registry.", "schtasks",
                          "HttpClient", "AntivirusScan.", "Quarantine(",
                          "DownloadsMonitor.", "RealtimeMonitor."):
            self.assertNotIn(forbidden, self.source)

    def test_renderer_never_authorizes(self):
        self.assertIn("renderer NEVER authorizes", self.source)
        self.assertIn("OpaqueItemId", self.source)
        self.assertIn("PendingConfirmation", self.source)
        self.assertIn('"antivirus"', self.source)
        self.assertIn("SingleWindowFlag.IsEnabled", self.source)
        self.assertIn("RequiresNativeSelector", self.source)

    def test_native_consent_mutating_safe_default(self):
        self.assertIn("Consent is ALWAYS native", self.source)
        self.assertIn("RequiresNativeConsent", self.source)
        for action in ("QuarentenaSinalizados", "ProcessoAtivo",
                       "MonitorDownloads", "TempoReal", "FeedAssinaturas",
                       "ReputacaoRede", "Exclusoes"):
            self.assertIn(f"AntivirusActionKind.{action}", self.source)
        self.assertIn("EnterConfirms = false", self.source)
        self.assertIn("consentimento sempre nativo", self.doc)
        self.assertIn("enter nunca confirma", self.doc)
        self.assertIn("desligar nunca exige", self.doc)

    def test_no_elevation_from_surface(self):
        self.assertIn("RequiresElevation", self.source)
        self.assertIn("=> false", self.source)
        self.assertIn("nenhuma ação desta superfície eleva", self.doc)

    def test_honest_protection_state(self):
        self.assertIn("ClaimsProtected", self.source)
        self.assertIn("AtencaoNecessaria", self.source)
        self.assertIn("never healthy by absence of data", self.source)
        self.assertIn("não substitui o defender", self.doc)
        self.assertIn("tempo real não intercepta execução", self.doc)
        self.assertIn("sem sinais não é limpo nem seguro", self.doc)

    def test_scan_limits_and_truncation_declared(self):
        self.assertIn("2048", self.source)
        self.assertIn("20000", self.source)
        self.assertIn("Truncated", self.source)
        self.assertIn("UnknownCount", self.source)
        self.assertIn("nunca exibido como verificado", self.doc)

    def test_network_and_exclusions_contract(self):
        self.assertIn("LeavesMachine", self.source)
        self.assertIn("only the SHA-256", self.source)
        self.assertIn("ExclusionExpiryDays = 30", self.source)
        self.assertIn("só o sha-256 sai da máquina", self.doc)
        self.assertIn("pode esconder malware", self.doc)
        self.assertIn("fail-closed", self.doc)

    def test_doc_preserves_gates(self):
        for phrase in ("desligada por padrão", "homologação interativa",
                       "rollback", "one-shot", "revisão cruzada",
                       "ux-4a", "ux-4c"):
            self.assertIn(phrase, self.doc)


if __name__ == "__main__":
    unittest.main()
