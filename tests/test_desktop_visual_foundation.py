"""VIS-01: lightweight presentation contract; Windows visual validation is separate."""
from pathlib import Path
import re
import unittest

HTML = Path(__file__).resolve().parents[1] / "desktop/SentinelCore.Desktop/dashboard.html"


class VisualFoundationTests(unittest.TestCase):
    def setUp(self):
        self.html = HTML.read_text(encoding="utf-8")
        self.dashboard = self.html.split('<section id="dashboard"', 1)[1].split(
            '<section class="inner-page" id="diagnostico"', 1
        )[0]

    def test_real_progress_only_and_single_primary(self):
        self.assertNotIn('14 itens verificados', self.dashboard)
        self.assertNotIn('class="ring"', self.dashboard)
        self.assertIn('id="collection-status"', self.html)
        self.assertEqual(self.dashboard.count('data-native-action="refresh"'), 1)
        self.assertIn('class="page-action primary" data-native-action="refresh" disabled', self.dashboard)

    def test_original_native_actions_and_dom_order(self):
        buttons = re.findall(r'<button\b[^>]*data-native-action="([^"]+)"[^>]*>', self.dashboard)
        self.assertEqual(buttons, ["refresh", "maintenance", "startup", "antivirus", "advanced"])
        self.assertLess(self.dashboard.index('overview-controls'), self.dashboard.index('class="metrics"'))
        self.assertLess(self.dashboard.index('class="metrics"'), self.dashboard.index('class="quick-actions"'))
        self.assertIn('aria-controls="hero-detail"', self.dashboard)
        self.assertIn('id="hero-detail" hidden', self.dashboard)
        self.assertIn('Nada é corrigido sem a sua confirmação.', self.dashboard)


if __name__ == "__main__":
    unittest.main()
