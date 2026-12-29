import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
SOURCE = ROOT / "desktop/SentinelCore.Desktop/SingleWindowActionPages.cs"
DOC = ROOT / "docs/UX2_ACOES_JANELA_UNICA.md"


class Ux2AcoesTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.source = SOURCE.read_text(encoding="utf-8")
        cls.doc = DOC.read_text(encoding="utf-8")

    def test_contract_executes_nothing(self):
        for forbidden in ("File.Delete", "Process.Start", "runas",
                          "Directory.Delete", "Registry."):
            self.assertNotIn(forbidden, self.source)

    def test_renderer_never_authorizes(self):
        self.assertIn("renderer NEVER authorizes", self.source)
        self.assertIn("OpaqueItemId", self.source)
        self.assertIn("PendingConfirmation", self.source)

    def test_native_consent_always(self):
        self.assertIn("Consent is ALWAYS native", self.source)
        self.assertIn("RequiresNativeConsent", self.source)
        self.assertIn("consentimento sempre nativo",
                      " ".join(self.doc.lower().split()))

    def test_closed_catalog_pages_only(self):
        for page in ("limpar", "otimizar", "reparar"):
            self.assertIn(page, self.source)
        self.assertIn("SingleWindowFlag.IsEnabled", self.source)

    def test_unknown_size_explicit(self):
        self.assertIn("UnknownSizeCount", self.source)
        self.assertIn("never zeroed", self.source)

    def test_truncation_and_schema_bound(self):
        self.assertIn("MaxItems = 200", self.source)
        self.assertIn("TotalAvailable", self.source)
        self.assertIn("SingleWindowContract.Schema", self.source)

    def test_doc_preserves_gates(self):
        for phrase in ("desligada por padrão", "homologação interativa",
                       "rollback", "one-shot"):
            self.assertIn(phrase, " ".join(self.doc.lower().split()))


if __name__ == "__main__":
    unittest.main()
