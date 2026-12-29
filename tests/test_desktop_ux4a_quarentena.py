import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
SOURCE = ROOT / "desktop/SentinelCore.Desktop/SingleWindowQuarantinePages.cs"
DOC = ROOT / "docs/UX4A_QUARENTENA_JANELA_UNICA.md"


class Ux4aQuarantineTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.source = SOURCE.read_text(encoding="utf-8")
        cls.doc = " ".join(DOC.read_text(encoding="utf-8").lower().split())

    def test_contract_executes_nothing(self):
        for forbidden in ("File.Delete", "Process.Start", "runas",
                          "Directory.Delete", "Registry.", "schtasks",
                          "QuarantineManager.", "DeleteProduction",
                          "RestoreProduction", "DeleteOlderThan"):
            self.assertNotIn(forbidden, self.source)

    def test_renderer_never_authorizes(self):
        self.assertIn("renderer NEVER authorizes", self.source)
        self.assertIn("OpaqueItemId", self.source)
        self.assertIn("PendingConfirmation", self.source)
        self.assertIn('"quarentena"', self.source)
        self.assertIn("SingleWindowFlag.IsEnabled", self.source)

    def test_native_consent_all_actions_safe_default(self):
        self.assertIn("Consent is ALWAYS native", self.source)
        self.assertIn("RequiresNativeConsent", self.source)
        for action in ("Restaurar", "ExcluirPermanente", "RetencaoAntigos"):
            self.assertIn(f"QuarantineActionKind.{action}", self.source)
        self.assertIn("EnterConfirms = false", self.source)
        self.assertIn("consentimento sempre nativo", self.doc)
        self.assertIn("enter nunca confirma", self.doc)

    def test_irreversible_only_delete_and_retention(self):
        self.assertIn("IsIrreversible", self.source)
        self.assertIn("never happens by default, on", self.source)
        self.assertIn("irreversível", self.doc)
        self.assertIn("nunca acontece por padrão", self.doc)

    def test_elevation_only_system_restore(self):
        self.assertIn("RequiresElevation", self.source)
        self.assertIn("QuarantineEntryKind.Sistema", self.source)
        self.assertIn("never elevates from this surface", self.source)
        self.assertIn("nunca contornada", self.doc)

    def test_retention_preview_host_owned(self):
        self.assertIn("RetentionDays = 30", self.source)
        self.assertIn("QuarantineRetentionPreview", self.source)
        self.assertIn("HasCandidates", self.source)
        self.assertIn("UnknownAgeCount", self.source)
        self.assertIn("idade desconhecida nunca conta como antiga", self.doc)

    def test_snapshot_honest_counts_and_caps(self):
        self.assertIn("ListingCapReached", self.source)
        self.assertIn("Truncated", self.source)
        self.assertIn("SingleWindowContract.Schema", self.source)
        self.assertIn("AntivirusCount", self.source)
        self.assertIn("desconhecido, nunca exibido como ausente", self.doc)

    def test_doc_preserves_gates(self):
        for phrase in ("desligada por padrão", "homologação interativa",
                       "rollback", "one-shot", "revisão cruzada"):
            self.assertIn(phrase, self.doc)


if __name__ == "__main__":
    unittest.main()
