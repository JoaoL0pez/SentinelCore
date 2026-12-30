"""Pipeline unico: validacao em main/PR/tags e artefatos do mesmo commit."""
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
VALIDATE = (ROOT / ".github/workflows/validate-windows.yml").read_text(encoding="utf-8")
BUILD = (ROOT / ".github/workflows/build-windows.yml").read_text(encoding="utf-8")


class PipelineUnicoTest(unittest.TestCase):
    def test_validate_triggers(self):
        self.assertIn("branches: [main]", VALIDATE)
        self.assertIn('tags: ["v*"]', VALIDATE)
        self.assertIn("pull_request:", VALIDATE)
        self.assertIn("workflow_dispatch:", VALIDATE)
        self.assertNotIn("bloco1-estabilizacao", VALIDATE)
        self.assertIn("ref: ${{ github.head_ref || github.ref }}", VALIDATE)

    def test_validate_least_privilege_and_pinned(self):
        self.assertIn("permissions:\n  contents: read", VALIDATE)
        self.assertIn("cancel-in-progress: ${{ github.event_name == 'pull_request' }}", VALIDATE)
        for line in VALIDATE.splitlines():
            if "uses:" in line:
                self.assertRegex(line, r"@[0-9a-f]{40}\b")

    def test_build_same_commit_artifacts(self):
        self.assertIn("tools/installer_user.py --gerar-local", BUILD)
        self.assertIn("SHA256SUMS.txt", BUILD)
        self.assertIn("SentinelCore.iss", BUILD)
        self.assertIn("MANIFESTO-INSTALADOR.json", BUILD)
        self.assertIn("if-no-files-found: error", BUILD)
        # Nada publica release a partir do build.
        self.assertNotIn("gh release", BUILD)
        self.assertNotIn("contents: write", BUILD)


if __name__ == "__main__":
    unittest.main()
