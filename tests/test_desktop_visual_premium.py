"""VIS-09: presentation-only premium refinement, no host data or fake results."""
from collections import Counter
from html.parser import HTMLParser
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
HTML = ROOT / "desktop/SentinelCore.Desktop/dashboard.html"


class PremiumTests(unittest.TestCase):
    def setUp(self):
        self.html = HTML.read_text(encoding="utf-8")
        self.dash = self.html.split('<section id="dashboard"', 1)[1].split(
            '<section class="inner-page" id="diagnostico"', 1
        )[0]
        self.diag = self.html.split('<section class="inner-page" id="diagnostico"', 1)[1].split(
            '<section class="inner-page" id="seguranca"', 1
        )[0]

    def test_information_hierarchy_and_inventory_retained(self):
        self.assertLess(self.dash.index("overview-controls"), self.dash.index('class="metrics"'))
        self.assertLess(self.dash.index('class="metrics"'), self.dash.index('id="alert-center-status"'))
        self.assertLess(self.dash.index('id="alert-center-status"'), self.dash.index('class="quick-actions"'))
        for id in ("identity-list", "hardware-list", "hardware-status", "software-list",
                   "software-status", "software-search", "software-scope", "software-page",
                   "trend-overview", "posture-overview", "alert-event-recurrence"):
            self.assertNotIn(f'id="{id}"', self.dash)
            self.assertIn(f'id="{id}"', self.diag)
            self.assertEqual(self.html.count(f'id="{id}"'), 1)
        self.assertIn('data-local-page="diagnostico">Ver diagnóstico</button>', self.dash)

    def test_no_static_chart_or_made_up_resource_values(self):
        self.assertNotIn("Sem série histórica disponível", self.dash)
        self.assertIn('id="session-history-chart"', self.html)
        for key in ("cpu", "ram", "disk"):
            self.assertIn(f'id="metric-{key}">Aguardando', self.dash)
            self.assertIn(f'id="track-{key}" hidden aria-hidden="true"', self.dash)
            self.assertIn(f'id="state-{key}"></p>', self.dash)
        self.assertIn('id="alert-center-status" role="status">Aguardando coleta local.', self.dash)

    def test_quick_action_contracts(self):
        actions = re.findall(r'<button type="button" class="quick-action" data-native-action="([^"]+)" disabled>(.*?)</button>', self.dash)
        self.assertEqual([a for a, _ in actions], ["maintenance", "startup", "antivirus", "advanced"])
        self.assertTrue(all('<svg class="icon" aria-hidden="true">' in content for _, content in actions))
        self.assertIn("var(--line)", self.html.split("/* VIS-09:", 1)[1])

    def test_release_first_fold_bilingual_and_no_fake_capture(self):
        for name, language in (("README.md", "Baixar SentinelCore"), ("README.en.md", "Download SentinelCore")):
            rd = (ROOT / name).read_text(encoding="utf-8")
            self.assertLess(rd.index(language), rd.index("## "))
            for token in ("v0.1.0-rc.7", "SHA256SUMS.txt", "Microsoft Defender",
                          "https://github.com/JoaoL0pez/SentinelCore/releases/tag/v0.1.0-rc.7",
                          "readme-claro.png", "readme-escuro.png"):
                self.assertIn(token, rd)
            self.assertIn("> [!IMPORTANT]", rd)
            self.assertNotIn("Preview_SentinelCore", rd)
            self.assertNotIn("](docs/img/", rd)


if __name__ == "__main__":
    unittest.main()
