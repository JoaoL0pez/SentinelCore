import sys
import tempfile
import unittest
from pathlib import Path
import xml.etree.ElementTree as ET
sys.path.insert(0, str(Path(__file__).resolve().parents[1]/'tools'))
import build_desktop as d
from contexto_integridade import fingerprint

class DesktopMockTests(unittest.TestCase):
    def test_deterministic_and_no_http_transport(self):
        text=d.render_mock()
        self.assertEqual(text,d.render_mock())
        for term in ('fetch(', 'X-Token', 'location.hash =', 'navigator.clipboard', 'schtasks /Create'):
            self.assertNotIn(term,text)
        self.assertIn("connect-src 'none'",text)
        self.assertNotIn('USUARIO-FICTICIO',text)
        self.assertIn("Coleta real de leitura", text)

    def test_identity_compatible_with_historical_and_current_renderers(self):
        old = d.render_mock()
        self.assertIn('<title>SentinelCore — DESK-03E</title>', old)
        self.assertIn('<b>SentinelCore</b><span>DESK-03E · LEITURA</span>', old)
        current = d.render_desktop()
        self.assertIn('<title>SentinelCore | Diagnóstico local</title>', current)
        self.assertNotIn('<title>StationCare Enterprise</title>', current)

    def test_missing_or_duplicate_anchor_fails(self):
        for text in ('', 'a a'):
            with self.assertRaises(ValueError): d.replace_once(text,'a','b')

    def test_manifest_as_invoker(self):
        root=ET.parse(d.ROOT/d.PROJECT/'app.manifest').getroot()
        levels=[e for e in root.iter() if e.tag.endswith('requestedExecutionLevel')]
        self.assertEqual(len(levels),1)
        self.assertEqual(levels[0].attrib,{'level':'asInvoker','uiAccess':'false'})

    def test_desktop_source_hashed_generated_ignored(self):
        with tempfile.TemporaryDirectory() as td:
            root=Path(td); p=root/d.PROJECT; p.mkdir(parents=True)
            a=fingerprint(root); (p/'App.xaml.cs').write_text('source'); b=fingerprint(root)
            self.assertNotEqual(a,b)
            (p/'obj').mkdir(); (p/'obj/Generated.cs').write_text('build')
            (p/'bin').mkdir(); (p/'bin/config.json').write_text('generated')
            self.assertEqual(b,fingerprint(root))

    def test_mock_no_privileged_bridge(self):
        cs=(d.ROOT/d.PROJECT/'MainWindow.xaml.cs').read_text(encoding='utf-8')
        self.assertIn('PreparePageActions(core);', cs)
        self.assertIn('AreHostObjectsAllowed = false',cs)
        self.assertNotIn('Process.Start',cs)
        self.assertIn('args.Cancel = true',cs)

    def test_bootstrap_uses_exact_embedded_document(self):
        cs=(d.ROOT/d.PROJECT/'MainWindow.xaml.cs').read_text(encoding='utf-8')
        self.assertNotIn('NavigateToString(',cs)
        self.assertIn('https://sentinelcore.invalid/index.html',cs)
        self.assertIn('core.Navigate(PanelUri)',cs)
        self.assertIn('!args.IsRedirected',cs)
        self.assertIn('args.ResourceContext == CoreWebView2WebResourceContext.Document',cs)
        self.assertIn('string.Equals(args.Request.Method, "GET", StringComparison.Ordinal)',cs)
        self.assertIn('string.Equals(args.Request.Uri, PanelUri, StringComparison.Ordinal)',cs)
        self.assertIn('!documentServed',cs)
        self.assertIn('CoreWebView2WebResourceRequestSourceKinds.All',cs)
        self.assertIn('403, "Blocked"',cs)

    def test_startup_completion_is_correlated_and_checks_render(self):
        cs=(d.ROOT/d.PROJECT/'MainWindow.xaml.cs').read_text(encoding='utf-8')
        self.assertIn('initialNavigationId = args.NavigationId',cs)
        self.assertIn('args.NavigationId != initialNavigationId',cs)
        self.assertIn('!args.IsSuccess || !documentServed',cs)
        self.assertIn('core.ExecuteScriptAsync',cs)
        self.assertIn('ready == "true"',cs)
