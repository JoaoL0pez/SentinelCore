"""DESK-22-MARCA: README must not present legacy screenshots as current beta."""
import hashlib
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]

class BrandScreenshotsTests(unittest.TestCase):
    def test_readme_uses_current_icon_not_legacy_screenshots(self):
        readme = (ROOT / 'README.md').read_text(encoding='utf-8')
        self.assertIn('desktop/SentinelCore.Desktop/Assets/readme-escuro.png', readme)
        self.assertIn('desktop/SentinelCore.Desktop/Assets/readme-claro.png', readme)
        self.assertNotIn('](docs/img/', readme)
        self.assertIn('docs/MARCA_E_CAPTURAS.md', readme)

    def test_provenance_register_hashes_and_limits(self):
        register = (ROOT / 'docs/MARCA_E_CAPTURAS.md').read_text(encoding='utf-8')
        for rel in [
            'desktop/SentinelCore.Desktop/Assets/sentinelcore.svg',
            'desktop/SentinelCore.Desktop/Assets/sentinelcore.png',
            'desktop/SentinelCore.Desktop/Assets/sentinelcore.ico',
        ]:
            digest = hashlib.sha256((ROOT / rel).read_bytes()).hexdigest()
            self.assertIn(digest, register)
        self.assertIn('quarentena documental', register)
        self.assertIn('não verificados', register)
        self.assertIn('item 9 fechado', register)

    def test_legacy_screenshots_quarantine_notice(self):
        notice = (ROOT / 'docs/img/README.md').read_text(encoding='utf-8')
        self.assertIn('removidas', notice)
        self.assertIn('Não reutilizar', notice)

if __name__ == '__main__':
    unittest.main()
