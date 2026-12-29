"""VIS-03–08 presentation: preserve page intent capabilities and honest states."""
from collections import Counter
from html.parser import HTMLParser
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
HTML = ROOT / "desktop/SentinelCore.Desktop/dashboard.html"
PAGES = {
    "dashboard": {"refresh", "maintenance", "startup", "antivirus", "advanced"},
    "diagnostico": {"refresh", "maintenance", "startup", "repairs", "export", "network"},
    "seguranca": {"refresh", "integrity", "antivirus"},
    "solucoes": {"maintenance", "startup", "repairs", "antivirus", "advanced", "refresh", "network"},
    "historico": {"save-history", "open-history", "timing", "auto-history"},
    "configuracoes": {"monitor-off", "monitor-5", "monitor-15", "updates"},
}


class VisualParser(HTMLParser):
    VOID = {"area", "base", "br", "col", "embed", "hr", "img", "input", "link",
            "meta", "param", "source", "track", "wbr"}

    def __init__(self):
        super().__init__()
        self.stack = []
        self.actions = Counter()
        self.errors = []
        self.page = None

    def handle_starttag(self, tag, attrs):
        attrs = dict(attrs)
        if tag == "section" and attrs.get("id") in PAGES:
            self.page = attrs["id"]
        if tag == "button" and "data-native-action" in attrs:
            self.actions[(self.page, attrs["data-native-action"])] += 1
            if "disabled" not in attrs:
                self.errors.append("native action enabled before host state")
        if "details" in self.stack and ("id" in attrs or tag in {"button", "input", "select"}):
            self.errors.append("operational data/control inside folded explanation")
        if tag not in self.VOID:
            self.stack.append(tag)

    def handle_startendtag(self, tag, attrs):
        pass

    def handle_endtag(self, tag):
        if not self.stack or self.stack[-1] != tag:
            self.errors.append(f"unbalanced end tag {tag}")
        else:
            self.stack.pop()


class VisualFinalTests(unittest.TestCase):
    def setUp(self):
        self.html = HTML.read_text(encoding="utf-8")
        self.parser = VisualParser()
        self.parser.feed(self.html)

    def test_page_capabilities_exactly_once_initially_disabled(self):
        expected = Counter({(page, a): 1 for page, actions in PAGES.items() for a in actions})
        self.assertEqual(self.parser.actions, expected)
        self.assertFalse(self.parser.errors)
        self.assertFalse(self.parser.stack)

    def test_unknown_and_protection_scope(self):
        self.assertIn('Pendente / não confirmado</span><strong class="unknown" id="count-unknown">', self.html)
        self.assertIn("Não substitui o Microsoft Defender.", self.html)
        self.assertEqual(self.html.count('<details class="scope-note">'), 3)
        self.assertIn('id="count-unknown">14', self.html)

    def test_preferences_static_and_high_contrast(self):
        block = self.html.split("/* VIS-03–06:", 1)[1].split("</style>", 1)[0]
        self.assertIn('html[data-effects="static"] .page-action[data-busy="true"]::before', block)
        self.assertIn('html[data-paused="true"] .tag.good::before', block)
        self.assertIn("animation:none !important", block)
        self.assertIn("scope-note>summary:focus-visible", block)
        self.assertIn("settings-column", block)

    def test_readme_release_guard_and_local_assets(self):
        for name in ("README.md", "README.en.md"):
            doc = (ROOT / name).read_text(encoding="utf-8")
            for target in ("desktop/SentinelCore.Desktop/Assets/readme-claro.png",
                           "desktop/SentinelCore.Desktop/Assets/readme-escuro.png",
                           "LICENSE", "NOTICE", "AUTHORS.md", "ROADMAP.md"):
                self.assertIn(target, doc)
                self.assertTrue((ROOT / target).exists())
            self.assertIn("SHA256SUMS.txt", doc)
            self.assertIn("v0.1.0-rc.7", doc)
            self.assertNotIn("](docs/img/", doc)
        self.assertIn("não autentica o publicador", (ROOT / "README.md").read_text(encoding='utf-8'))
