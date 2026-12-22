"""DESK-11C/D/E: bounded terminal investigation projection, no Node dependency."""
import unittest
from pathlib import Path

D = Path(__file__).resolve().parents[1] / 'desktop/SentinelCore.Desktop'


class InvestigationTests(unittest.TestCase):
    def setUp(self):
        self.js = (D / 'dashboard.js').read_text(encoding='utf-8')
        self.html = (D / 'dashboard.html').read_text(encoding='utf-8')
        self.block = self.js.split('// DESK-11C/D/E:')[1].split('// DESK-08A/B:')[0]

    def test_panels(self):
        for name in ('investigation-overview', 'investigation-status', 'investigation-list'):
            self.assertEqual(self.html.count(f'id="{name}"'), 1)
        self.assertIn('Resumo de investigação', self.html)

    def test_terminal_only_and_clear(self):
        self.assertEqual(self.js.count('renderInvestigation(item,selected,context);'), 1)
        self.assertIn('clearInvestigation(status);', self.block)
        self.assertIn("byId('investigation-list').replaceChildren();", self.block)
        self.assertLess(self.block.index("count('pending')"), self.block.index('const context=investigationProjection('))
        self.assertNotIn('investigationProjection', self.js.split('window.setDesktopArchive=function')[1])

    def test_sample_bounds_and_timeout(self):
        for term in ('!item.timeout&&sample', 'eventEnd>=cycleStart', 'eventEnd<=end', 'eventStart===eventEnd-7*86400000', 'at<cycleStart||at>end'):
            self.assertIn(term, self.block)
        self.assertIn('eventRecurrences(sample.Eventos)', self.block)
        self.assertIn('eventCoverage(sample)', self.block)

    def test_closed_thematic_matches(self):
        for term in ("g.channel==='System'", "['SVC-001','SVC-002','SVC-003'].includes(rule.id)", "g.provider==='Service Control Manager'", "rule.id==='NET-004'", "g.provider==='Microsoft-Windows-DNS-Client'&&g.id===1014", 'rules.filter(adverse)'):
            self.assertIn(term, self.block)

    def test_consecutive_before_observation_update(self):
        self.assertIn('!item.timeout ? compareObservations(previous,current) : null', self.block)
        self.assertLess(self.block.index('const context=investigationProjection('), self.block.index('renderObservation(item,rules)'))
        self.assertIn('before.id===rule.id&&adverse(before)', self.block)

    def test_order_native_severity_then_context(self):
        order = self.block.split('.sort((a,b) => priority[a.state]')[1].split('renderInvestigation')[0]
        self.assertLess(order.index('priority[b.state]'), order.index('context.repeated'))
        self.assertLess(order.index('context.repeated'), order.index('context.related'))

    def test_bounded_display_and_no_cause(self):
        for term in ('selected.slice(0,3)', 'groups.slice(0,3)', 'não comprova a mesma causa', 'não exclui relação com eventos', 'não comprova saúde global'):
            self.assertIn(term, self.block)

    def test_unknown_and_timeout_explicit(self):
        self.assertIn("rule.state==='desconhecido'?'Verifique a disponibilidade", self.block)
        self.assertIn('Coleta com tempo limite; contexto adicional não comparado.', self.block)
        self.assertIn('não confirmada(s)', self.block)
        self.assertIn('Primeira prioridade:', self.block)

    def test_no_effects(self):
        for forbidden in ('innerHTML', 'outerHTML', 'postMessage', 'fetch(', 'localStorage', 'sessionStorage', 'indexedDB', 'window.open', 'setInterval(', 'eval('):
            self.assertNotIn(forbidden, self.block)


if __name__ == '__main__':
    unittest.main()
