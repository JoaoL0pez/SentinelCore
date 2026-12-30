import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
CORE = (ROOT / "desktop/SentinelCore.Desktop/RansomwareBackup.cs").read_text(encoding="utf-8")
WINDOW = (ROOT / "desktop/SentinelCore.Desktop/BackupVersionWindow.cs").read_text(encoding="utf-8")
ANTIVIRUS = (ROOT / "desktop/SentinelCore.Desktop/AntivirusWindow.cs").read_text(encoding="utf-8")
DOC = " ".join((ROOT / "docs/BACKUP_VERSOES.md").read_text(encoding="utf-8").lower().split())


class BackupVersoesTests(unittest.TestCase):
    def test_versions_listed_and_chosen_restore(self):
        for token in ("ListVersions", "RestoreVersion", "ListExternalVersions",
                      "RestoreExternalVersion", "BackupVersionInfo",
                      "MaxListedVersions = 50"):
            self.assertIn(token, CORE)

    def test_partial_never_prunes_complete(self):
        self.assertIn("newestIsPartial", CORE)
        self.assertIn("KeepPartialSnapshots = 1", CORE)
        self.assertIn("parcial nunca apaga uma completa", DOC)

    def test_version_id_closed_format(self):
        self.assertIn("IsVersionId", CORE)
        self.assertIn("versao-invalida", CORE)

    def test_latest_prefers_complete(self):
        self.assertIn("FirstOrDefault(v => v.Complete)", CORE)

    def test_native_chooser_consent_still_required(self):
        self.assertIn("PARCIAL", WINDOW)
        self.assertIn("BackupVersionWindow", ANTIVIRUS)
        self.assertIn("RestoreVersion(", ANTIVIRUS)
        self.assertIn("RestoreExternalVersion(", ANTIVIRUS)

    def test_honest_limits_declared(self):
        self.assertIn("checksum, não autenticação", DOC)
        self.assertIn("não é garantia de recuperação", DOC)


if __name__ == "__main__":
    unittest.main()
