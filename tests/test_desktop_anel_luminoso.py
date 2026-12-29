import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
HTML = (ROOT / "desktop/SentinelCore.Desktop/dashboard.html").read_text(encoding="utf-8")
JS = (ROOT / "desktop/SentinelCore.Desktop/dashboard.js").read_text(encoding="utf-8")


class AnelLuminosoTests(unittest.TestCase):
    def test_ring_compact_in_collection_notice_no_banner(self):
        self.assertIn('class="collection-ring" aria-hidden="true"', HTML)
        self.assertIn('id="collection-ring-arc"', HTML)
        self.assertIn('id="collection-ring-count">0/14<', HTML)
        self.assertNotIn("hero-ring", HTML)

    def test_real_progress_same_source_as_bar(self):
        self.assertIn("150.8 * (1 - (total ? done / total : 0))", JS)
        self.assertIn("done + '/' + total", JS)
        self.assertIn("aria-valuenow", JS)  # progressbar remains source of a11y

    def test_result_colors_no_health_score(self):
        for token in ('data-result="attention"', 'data-result="critical"',
                      'data-state="partial"', 'data-state="failed"'):
            self.assertIn(token, HTML)
        self.assertIn("rule.state === 'critico'", JS)
        for banned in ("score", "pontuação de saúde", "/100"):
            self.assertNotIn(banned, HTML.split("collection-ring")[1].split("</style>")[0])

    def test_accessibility_themes_motion(self):
        for token in ("prefers-reduced-motion", "forced-colors", 'data-effects="static"',
                      "var(--accent)", "var(--success)", "var(--warn)", "var(--danger)"):
            self.assertIn(token, HTML)
        self.assertIn("ring-orbit", HTML)  # orbital identity, discrete


if __name__ == "__main__":
    unittest.main()
