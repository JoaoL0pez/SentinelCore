"""VIS-02 component contracts; not a browser or Windows visual test."""
from pathlib import Path
import re
import unittest
from test_desktop_ux_acessibilidade import ratio

HTML = Path(__file__).resolve().parents[1] / "desktop/SentinelCore.Desktop/dashboard.html"


class VisualComponentTests(unittest.TestCase):
    def setUp(self):
        self.html = HTML.read_text(encoding="utf-8")
        self.css = self.html.split("/* VIS-02:", 1)[1].split("</style>", 1)[0]

    def test_primary_ink_contrast_dark_and_light(self):
        # Derive the selected colors from the theme definitions, not from a mock.
        matte = self.html.split("/* DESK-54 matte identity:", 1)[1].split(
            "/* DESK-58 LED identity", 1)[0]
        accents = re.findall(r"--accent:(#[0-9a-fA-F]{6})", matte)
        inks = re.findall(r"--vis-control-ink:(#[0-9a-fA-F]{6})", self.css)
        self.assertEqual(len(accents), 2)
        self.assertEqual(len(inks), 2)
        for accent, ink in zip(accents, inks):
            self.assertGreaterEqual(ratio(ink, accent), 4.5)
        self.assertIn("color:var(--vis-control-ink)", self.css)

    def test_component_density_and_long_text(self):
        for token in ("--vis-control-height:44px", "--vis-radius-card:10px",
                      "overflow-wrap:anywhere", "white-space:normal",
                      "html[data-text=\"large\"] { --vis-panel-title:20px; }"):
            self.assertIn(token, self.css)

    def test_identity_and_accessibility(self):
        self.assertIn(".sidebar .facets { opacity:.85; }", self.html)
        self.assertIn(".shell>.ambient { opacity:.50; }", self.html)
        self.assertIn("animation:logo-orbit 60s linear infinite", self.html)
        self.assertIn("html[data-effects=\"static\"]", self.html)
        forced = self.css.split("@media(forced-colors:active)", 1)[1]
        for token in ("display:none !important", "HighlightText", "GrayText"):
            self.assertIn(token, forced)

    def test_selected_and_disabled_variants_are_explicit(self):
        for token in ('.filter[aria-pressed="true"]',
                      "box-shadow:inset 0 -3px var(--accent)",
                      ".page-action:disabled", "color:var(--muted); opacity:1"):
            self.assertIn(token, self.css)


if __name__ == "__main__":
    unittest.main()
