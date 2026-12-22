"""DESK-09E/F: static contracts for adjacent local observations."""
import unittest
from pathlib import Path

D = Path(__file__).resolve().parents[1] / 'desktop/SentinelCore.Desktop'


class ObservationTests(unittest.TestCase):
    def setUp(self):
        self.js = (D / 'dashboard.js').read_text(encoding='utf-8')
        self.html = (D / 'dashboard.html').read_text(encoding='utf-8')
        self.block = self.js.split('// DESK-09E/F:')[1].split('// DESK-09D:')[0]
        self.triage = self.js.split('function renderSupport(item)')[1].split('// DESK-08A/B:')[0]

    def test_contextual_panels(self):
        for page, end, name in [('seguranca', 'solucoes', 'protection-changes'), ('solucoes', 'historico', 'support-recurrence')]:
            section = self.html.split(f'id="{page}"')[1].split(f'id="{end}"')[0]
            self.assertIn(f'id="{name}-status" role="status"', section)
            self.assertIn(f'id="{name}-list"', section)

    def test_only_terminal_validated_projection(self):
        self.assertEqual(self.js.count('renderObservation(item,rules);'), 1)
        self.assertLess(self.triage.index("count('desconhecido') !== 14-item.known"), self.triage.index('renderObservation(item,rules);'))
        self.assertNotIn('renderObservation', self.js.split('window.setDesktopArchive=function')[1])

    def test_invalid_summary_or_counts_break_sequence(self):
        self.assertEqual(self.triage.count('previousObservation=null;'), 2)
        self.assertIn('Resumo inválido; sequência', self.triage)
        self.assertIn('Evidência inconsistente; sequência', self.triage)

    def test_timeout_breaks_sequence_before_comparison(self):
        self.assertLess(self.block.index('if (item.timeout)'), self.block.index('const comparison=compareObservations'))
        self.assertIn('previousObservation=null;', self.block)
        self.assertIn('sequência de comparação interrompida', self.block)

    def test_requires_two_ordered_observations(self):
        self.assertIn('!previous || Date.parse(current.at) <= Date.parse(previous.at)', self.block)
        self.assertIn('previousObservation=current;', self.block)
        self.assertIn('let previousObservation = null;', self.block)

    def test_unknown_changes_do_not_imply_recovery(self):
        self.assertIn("rule.category==='Segurança' && before.state!==rule.state", self.block)
        self.assertIn("before.state==='desconhecido'||rule.state==='desconhecido'", self.block)
        self.assertIn('não confirma perda ou recuperação', self.block)

    def test_recurrence_requires_adverse_both_times(self):
        self.assertIn("['atencao','critico'].includes(before.state) && ['atencao','critico'].includes(rule.state)", self.block)
        self.assertIn('não demonstra condição contínua ou causa', self.block)

    def test_minimized_and_inert(self):
        self.assertIn('rules.map(({id,title,category,state})=>({id,title,category,state}))', self.block)
        for term in ('innerHTML','postMessage','fetch(','localStorage','sessionStorage','indexedDB','window.open'):
            self.assertNotIn(term, self.block)
        self.assertIn('não comprova ausência de ameaças', self.block)
        self.assertIn('não comprova saúde global', self.block)

    def test_pending_hides_previous_comparison(self):
        begin = self.js.split('window.setDesktopCycle=function')[1].split('if (!cyclePending)')[0]
        self.assertIn('clearObservation(', begin)
        self.assertNotIn('previousObservation=null', begin)


if __name__ == '__main__':
    unittest.main()
