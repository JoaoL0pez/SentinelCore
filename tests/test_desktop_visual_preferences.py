"""DESK-10B/C: cosmetic storage and independent history state contracts."""
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
D = ROOT / 'desktop/SentinelCore.Desktop'
sys.path.insert(0, str(ROOT/'tools'))
import build_desktop

class VisualPreferencesTests(unittest.TestCase):
    def setUp(self):
        self.js = (D/'visual_preferences.js').read_text()
        self.html = build_desktop.render_desktop()
        self.actions = (D/'page_actions.js').read_text()

    def test_embedded_and_fixed_origin(self):
        self.assertIn(self.js,self.html)
        self.assertNotIn('/* VISUAL_PREFERENCES_SCRIPT */',self.html)
        self.assertIn("location.href !== 'https://sentinelcore.invalid/index.html' || !window.chrome?.webview",self.js)
        self.assertIn("const key = 'sentinelcore.visual.v1'",self.js)

    def test_closed_cosmetic_schema(self):
        self.assertIn("{schema:2,theme:'dark',effects:'full',text:'normal'}",self.js)
        self.assertIn("['normal','large'].includes(p.text)",self.js)
        # DESK-60: schema 1 anterior migra sem perder tema/efeitos.
        self.assertIn("p.schema === 1",self.js)
        self.assertIn("text:'normal'} : null",self.js)
        self.assertIn("['dark','light'].includes(p.theme)",self.js)
        self.assertIn("['full','balanced','static'].includes(p.effects)",self.js)
        self.assertIn('raw.length > 128',self.js)
        self.assertIn('raw === encode(p)',self.js)

    def test_save_and_reset_explicit(self):
        self.assertEqual(self.js.count('localStorage.setItem('),1)
        self.assertEqual(self.js.count('localStorage.removeItem('),1)
        for name,operation in [('save','setItem'),('reset','removeItem')]:
            block=self.js.split(name+".addEventListener('click'")[1]
            self.assertLess(block.index('!event.isTrusted'),block.index('localStorage.'+operation))
            self.assertIn(name+".closest('[hidden]')",block)
        self.assertIn('localStorage.getItem(key) !== raw',self.js)
        self.assertIn('localStorage.getItem(key) !== null',self.js)

    def test_restore_and_safe_fallback(self):
        self.assertIn('if (p) { apply(p);',self.js)
        self.assertIn('else if (raw !== null)',self.js)
        self.assertIn('apply(defaults)',self.js)
        self.assertIn('updateEffectsStatus();',self.js)
        self.assertIn('choice.checked = choice.value === p.theme',self.js)
        self.assertIn('choice.checked = choice.value === p.effects',self.js)
        self.assertIn('choice.checked = choice.value === p.text',self.js)
        self.assertIn('catch { return null; }',self.js)

    def test_no_authority_or_activation(self):
        for term in ('postMessage','fetch(','innerHTML','eval(','setInterval(','monitorMinutes','autoHistory','setDesktopCycle','indexedDB','sessionStorage'):
            self.assertNotIn(term,self.js)
        self.assertNotIn('localStorage',(D/'dashboard.js').read_text()+self.actions)
        self.assertIn('private int monitorMinutes;', (D/'PortableMonitoring.cs').read_text())
        self.assertIn('private PortableAutoHistoryFile? autoHistory;', (D/'PortableHistoryWindow.cs').read_text())

    def test_storage_panel_is_projection_only(self):
        self.assertIn('id="storage-history-state"',self.html)
        self.assertIn('20 coletas / 32 KiB',self.html)
        self.assertIn("getElementById('storage-history-state').textContent = !valid",self.actions)
        self.assertIn('state.autoHistoryState',self.actions)
        self.assertIn('id="visual-preferences-status"',self.html)
        self.assertIn('id="visual-preferences-save"',self.html)
        self.assertIn('id="visual-preferences-reset"',self.html)
