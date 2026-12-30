import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
SOURCE = ROOT / "desktop/SentinelCore.Desktop/SingleWindowBackupPages.cs"
DOC = ROOT / "docs/UX4C_BACKUP_JANELA_UNICA.md"


class Ux4cBackupTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.source = SOURCE.read_text(encoding="utf-8")
        cls.doc = " ".join(DOC.read_text(encoding="utf-8").lower().split())

    def test_contract_executes_nothing(self):
        for forbidden in ("File.Delete", "File.Copy", "Process.Start",
                          "runas", "Directory.Delete", "Registry.",
                          "schtasks", "HttpClient", "RansomwareBackup.",
                          "CreateSnapshot", "RestoreSnapshot",
                          "PruneSnapshots"):
            self.assertNotIn(forbidden, self.source)

    def test_renderer_never_authorizes(self):
        self.assertIn("renderer NEVER authorizes", self.source)
        self.assertIn("OpaqueItemId", self.source)
        self.assertIn("PendingConfirmation", self.source)
        self.assertIn('"backup"', self.source)
        self.assertIn("SingleWindowFlag.IsEnabled", self.source)
        self.assertIn("RequiresNativeSelector", self.source)

    def test_native_consent_writing_safe_default(self):
        self.assertIn("Consent is ALWAYS native", self.source)
        self.assertIn("RequiresNativeConsent", self.source)
        for action in ("CriarBackupLocal", "CriarBackupExterno",
                       "RestaurarUltimoLocal", "RestaurarUltimoExterno",
                       "RestaurarVersaoLocal", "RestaurarVersaoExterna"):
            self.assertIn(f"BackupActionKind.{action}", self.source)
        self.assertIn("EnterConfirms = false", self.source)
        self.assertIn("consentimento sempre nativo", self.doc)
        self.assertIn("enter nunca confirma", self.doc)
        self.assertIn("somente leitura e não exige consentimento", self.doc)

    def test_no_elevation_or_upload_from_surface(self):
        self.assertIn("RequiresElevation", self.source)
        self.assertIn("LeavesMachine", self.source)
        self.assertIn("nenhuma ação desta superfície eleva", self.doc)
        self.assertIn("nada é enviado para fora da máquina", self.doc)

    def test_honest_backup_state(self):
        self.assertIn("ClaimsCurrent", self.source)
        self.assertIn("SemBackup", self.source)
        self.assertIn("not protection", self.source)
        self.assertIn("snapshot existir não é proteção garantida", self.doc)
        self.assertIn("mesmo disco não protege", self.doc)
        self.assertIn("idade desconhecida", self.doc)

    def test_limits_retention_and_truncation_declared(self):
        self.assertIn("MaxFiles = 512", self.source)
        self.assertIn("KeepSnapshots = 5", self.source)
        self.assertIn("Truncated", self.source)
        self.assertIn("UnknownAgeCount", self.source)
        self.assertIn("retenção apaga snapshots antigos", self.doc)
        self.assertIn("nunca exibido como protegido", self.doc)

    def test_current_limitations_declared_no_new_promise(self):
        self.assertIn("chosen", self.source)
        self.assertIn("not authentication", self.source)
        self.assertIn("escolher a versão", self.doc)
        self.assertIn("parcial nunca apaga uma completa", self.doc)
        self.assertIn("manifesto é registro de checksum, não autenticação",
                      self.doc)
        self.assertIn("preservados antes de substituir", self.doc)

    def test_doc_preserves_gates(self):
        for phrase in ("desligada por padrão", "homologação interativa",
                       "rollback", "one-shot", "revisão cruzada",
                       "ux-4d"):
            self.assertIn(phrase, self.doc)


if __name__ == "__main__":
    unittest.main()
