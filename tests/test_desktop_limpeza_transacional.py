import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
DESKTOP = ROOT / "desktop/SentinelCore.Desktop"


def read(name):
    return (DESKTOP / name).read_text(encoding="utf-8-sig")


class LimpezaTransacionalTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.journal = read("CleanupJournal.cs")
        cls.deep = read("DeepCleanup.cs")
        cls.safe = read("SafeCleanup.cs")
        cls.cache = read("CacheCleanup.cs")
        cls.manager = read("QuarantineManager.cs")
        cls.app = read("App.xaml.cs")
        cls.doc = " ".join(
            (ROOT / "docs/LIMPEZA_TRANSACIONAL.md")
            .read_text(encoding="utf-8").lower().split())

    def test_journal_before_any_move_all_flows(self):
        for source in (self.deep, self.safe, self.cache):
            self.assertIn("CleanupJournal.WritePrepared", source)
            self.assertIn("CleanupJournal.TryCapture", source)
            # Journal creation precedes the first File.Move of the flow.
            self.assertLess(source.index("WritePrepared"),
                            source.index("File.Move(source, target)"))
        self.assertIn("FileMode.CreateNew", self.journal)
        self.assertIn("Flush(flushToDisk: true)", self.journal)

    def test_no_orphan_recovery_and_divergence_refusal(self):
        for source in (self.deep, self.safe, self.cache):
            self.assertIn("journal-divergiu", source)
        self.assertIn("interrompida", self.manager)
        self.assertIn("orfa", self.manager)
        self.assertIn("sem órfãos invisíveis", self.doc)

    def test_hardlink_identity_toctou(self):
        self.assertIn("info.Links == 1", self.journal)
        self.assertIn("hardlink-ou-em-uso", self.deep)
        self.assertIn("hardlink-ou-em-uso", self.safe)
        self.assertIn("hardlink-ou-em-uso", self.cache)
        self.assertIn("VerifyStored(source", self.deep)
        self.assertIn("identity", self.deep)

    def test_quota_and_space_accounting(self):
        self.assertIn("MaxQuarantineBytes = 8L << 30", self.journal)
        for source in (self.deep, self.safe, self.cache):
            self.assertIn("quarentena-cheia", source)
            self.assertIn("BytesLiberados", source)
        self.assertIn("Espaço liberado agora: 0", self.journal)

    def test_visibility_beyond_512_declared(self):
        self.assertIn("ListProductionDetailed", self.manager)
        self.assertIn("TotalSessions", self.manager)
        self.assertIn("Truncated", self.manager)
        window = read("QuarantineWindow.cs")
        self.assertIn("ListProductionDetailed", window)
        self.assertIn("além do limite", window)

    def test_elevated_purge_legacy_delete_only(self):
        self.assertIn('"--expurgar-limpeza-sistema"', self.deep)
        self.assertIn("SystemPurgeFlag", self.app)
        self.assertIn("ValidLegacySystemSessionId", self.deep)
        self.assertIn("legada-so-expurgo", self.manager)
        self.assertIn("LaunchSystemPurgeElevated", self.manager)
        # Legacy restore stays refused elevated (DESK-62 preserved).
        self.assertIn("manifesto-legado-recusado", self.deep)
        self.assertIn("legacy **só deleta, nunca restaura elevado**",
                      (ROOT / "docs/LIMPEZA_TRANSACIONAL.md")
                      .read_text(encoding="utf-8"))

    def test_system_session_id_generation_matches_validator(self):
        self.assertIn("RandomNumberGenerator.GetBytes(16)", self.deep)
        self.assertNotIn(
            '"system-" + now.UtcDateTime.ToString("yyyyMMddHHmmss") + "-" +\n'
            "            Convert.ToHexString(RandomNumberGenerator.GetBytes(4))",
            self.deep)

    def test_partial_purge_preserves_manifest(self):
        self.assertIn('"parcial"', self.manager)
        self.assertIn("extras", self.manager)
        # Manifest deleted only after the partial check.
        self.assertLess(self.manager.index('return new(false, "parcial"'),
                        self.manager.index("File.Delete(manifestPath)"))

    def test_structured_ui_outcome(self):
        for name in ("AdvancedMaintenanceWindow.cs", "MaintenanceWindow.cs"):
            self.assertIn("CleanupJournal.DescribeOutcome", read(name))
        self.assertIn("Expurgar última sessão do sistema",
                      read("AdvancedMaintenanceWindow.cs"))

    def test_retention_never_ages_interrupted_orphan_legacy(self):
        self.assertIn('e.State == "pronta"', self.manager)


if __name__ == "__main__":
    unittest.main()
