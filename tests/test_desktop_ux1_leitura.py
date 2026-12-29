import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
SOURCE = ROOT / "desktop/SentinelCore.Desktop/SingleWindowReadPages.cs"
DOC = ROOT / "docs/UX1_LEITURA_JANELA_UNICA.md"


class Ux1LeituraTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.source = SOURCE.read_text(encoding="utf-8")
        cls.doc = DOC.read_text(encoding="utf-8")

    def test_read_only_no_action_surface(self):
        for forbidden in ("File.Delete", "Process.Start", "runas",
                          "PendingConfirmation", "TryConsume"):
            self.assertNotIn(forbidden, self.source)

    def test_unknown_explicit_never_healthy(self):
        self.assertIn("Unknown", self.source)
        self.assertIn("UnknownCount", self.source)
        self.assertIn("never rendered as healthy", self.source)

    def test_truncation_declared_with_counts(self):
        self.assertIn("MaxItems = 200", self.source)
        self.assertIn("TotalAvailable", self.source)
        self.assertIn("Truncated", self.source)

    def test_generation_and_schema_bound(self):
        self.assertIn("Generation", self.source)
        self.assertIn("SingleWindowContract.Schema", self.source)

    def test_flag_gated_pages_only(self):
        for page in ("diagnostico", "historico", "espaco"):
            self.assertIn(page, self.source)
        self.assertIn("SingleWindowFlag.IsEnabled", self.source)

    def test_doc_preserves_gates(self):
        for phrase in ("desligada por padrão", "somente leitura",
                       "homologação interativa", "rollback"):
            self.assertIn(phrase, " ".join(self.doc.lower().split()))


if __name__ == "__main__":
    unittest.main()
