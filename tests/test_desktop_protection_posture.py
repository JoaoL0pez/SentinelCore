"""PROT-04B/05B/06B: bounded, read-only presentation contracts."""
import unittest
from pathlib import Path

D = Path(__file__).resolve().parents[1] / 'desktop/SentinelCore.Desktop'


class ProtectionPostureTests(unittest.TestCase):
    def setUp(self):
        self.js = (D / 'dashboard.js').read_text(encoding='utf-8')
        self.html = (D / 'dashboard.html').read_text(encoding='utf-8')
        self.block = self.js.split('// PROT-04B/05B/06B:')[1].split('// Supplemental Defender status')[0]
        self.cycle = self.js.split('window.setDesktopCycle=function')[1].split('// Historical files')[0]

    def test_unique_panels(self):
        for name in ('posture-overview', 'posture-status', 'posture-list'):
            self.assertEqual(self.html.count(f'id="{name}"'), 1)
        self.assertIn('sem inspeção de arquivos, detecção de malware', self.html)

    def test_terminal_and_pending(self):
        self.assertLess(self.cycle.index('const rules=renderSupport(item);'), self.cycle.index('renderProtectionPosture(item,rules,currentDefender);'))
        self.assertIn('clearProtectionPosture(', self.cycle.split('if (!cyclePending) return;')[0])
        self.assertIn('!item || item.timeout || !Array.isArray(rules) || rules.length!==14', self.block)
        self.assertIn('byId(\'posture-list\').replaceChildren();', self.block)

    def test_native_scope_and_time(self):
        self.assertIn("Object.freeze(['SEC-001','SEC-002','SEC-003','SEC-004'])", self.block)
        self.assertIn('matches.length===1', self.block)
        self.assertIn('inCycle(rule.at)', self.block)
        self.assertIn('start=end-item.duration', self.block)

    def test_supplemental_time_after_report(self):
        self.assertIn('defenderAt>=end&&defenderAt<=end+item.duration', self.block)
        self.assertIn('defender.flags.length===4', self.block)
        self.assertIn("typeof defender.flags[i]==='boolean'", self.block)
        self.assertIn('defenderModes.includes(defender.mode)', self.block)

    def test_review_only_known_adverse(self):
        self.assertIn("r.state==='atencao'||r.state==='critico'", self.block)
        self.assertIn('r.state===null', self.block)
        self.assertIn("mode==='Normal'?defenderFlags.filter", self.block)
        self.assertIn('não identifica o produto principal', self.block)

    def test_coverage_separate(self):
        self.assertIn('${p.nativeKnown}/4 condições nativas e ${p.supplementalKnown}/5 indicadores', self.block)
        self.assertIn('não são um índice de proteção', self.block)
        self.assertIn('Não comprova proteção integral nem ausência de ameaças', self.block)

    def test_no_effects_or_archive(self):
        for term in ('innerHTML','outerHTML','postMessage','fetch(','localStorage','sessionStorage','indexedDB','window.open','setInterval(','eval(','renderRules('):
            self.assertNotIn(term, self.block)
        self.assertNotIn('ProtectionPosture', self.js.split('window.setDesktopArchive=function')[1])


if __name__ == '__main__':
    unittest.main()
