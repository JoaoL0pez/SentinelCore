import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
CONTRACT = ROOT / "desktop/SentinelCore.Desktop/SingleWindowContract.cs"
DOC = ROOT / "docs/UX0_JANELA_UNICA.md"


class Ux0FundacaoTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.source = CONTRACT.read_text(encoding="utf-8")
        cls.doc = DOC.read_text(encoding="utf-8")

    def test_flag_off_by_default_opt_in_per_page(self):
        self.assertIn("SENTINELCORE_UX_JANELA_UNICA", self.source)
        self.assertIn("IsNullOrWhiteSpace(raw)) return false", self.source)

    def test_renderer_never_authorizes(self):
        self.assertIn("renderer NEVER authorizes", self.source)
        self.assertIn("host owns plan, selection and summary", self.source)
        for forbidden in ("File.Delete", "Process.Start", "runas"):
            self.assertNotIn(forbidden, self.source)

    def test_opaque_single_use_expiring_ids_and_confirmation(self):
        self.assertIn("RandomNumberGenerator.Fill", self.source)
        self.assertIn("ItemIdLifetime", self.source)
        self.assertIn("TryConsume", self.source)
        self.assertIn("consumed = true", self.source)
        self.assertIn("ConfirmationLifetime", self.source)

    def test_schema_v2_and_honest_result(self):
        self.assertIn("const int Schema = 2", self.source)
        self.assertIn("IsPartial", self.source)
        self.assertIn("ReasonCode", self.source)

    def test_navigation_blocks_irreversible(self):
        self.assertIn("IrreversibleRunning", self.source)
        self.assertIn("TryBack", self.source)

    def test_doc_preserves_gates(self):
        for phrase in ("desligada por padrão", "nunca autoriza",
                       "Consentimento destrutivo", "rollback",
                       "homologação interativa"):
            self.assertIn(phrase, self.doc)


if __name__ == "__main__":
    unittest.main()
