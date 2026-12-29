import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
PROD = ROOT / "desktop/SentinelCore.Desktop/UpdateProduction.cs"
WINDOW = ROOT / "desktop/SentinelCore.Desktop/UpdateRealWindow.cs"
DOC = ROOT / "docs/ATUALIZADOR_ESTAVEL.md"


class UpdaterStableTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.prod = PROD.read_text(encoding="utf-8")
        cls.window = WINDOW.read_text(encoding="utf-8")
        cls.doc = " ".join(DOC.read_text(encoding="utf-8").lower().split())

    def test_stable_channel_never_prerelease(self):
        self.assertIn("if (!current.Beta.HasValue && version.Beta.HasValue) continue;",
                      self.prod)
        self.assertIn("instalada estável só recebe estável", self.doc)

    def test_anchor_anti_replay_fail_closed(self):
        self.assertIn("anti-replay", self.prod)
        self.assertIn("RecordAnchor", self.prod)
        self.assertIn('"invalida"', self.prod)
        self.assertIn("âncora", self.doc)

    def test_stable_installed_version_recognized(self):
        self.assertIn("hasBuildMetadata", self.prod)
        self.assertIn("build de desenvolvimento", self.doc)

    def test_rehash_before_execute(self):
        self.assertIn("ReverifySetup", self.prod)
        self.assertIn("VerifiedSetup", self.prod)
        # Re-verification happens before Process.Start in the window.
        self.assertLess(self.window.index("ReverifySetup"),
                        self.window.index("Process.Start"))
        self.assertIn("re-hash", self.doc)

    def test_no_automatic_no_downgrade_preserved(self):
        self.assertIn("sem downgrade", self.prod.lower())
        self.assertIn("nada automático", self.doc)


if __name__ == "__main__":
    unittest.main()
