"""DESK-11F/G/H: static contracts for the bounded live trend projection."""
import unittest
from pathlib import Path

D = Path(__file__).resolve().parents[1] / 'desktop/SentinelCore.Desktop'


class TrendTests(unittest.TestCase):
    def setUp(self):
        self.js = (D / 'dashboard.js').read_text(encoding='utf-8')
        self.html = (D / 'dashboard.html').read_text(encoding='utf-8')
        self.block = self.js.split('// DESK-11F/G/H:')[1].split('function renderHistoryChart(')[0]
        self.cycle = self.js.split('window.setDesktopCycle=function')[1].split('// Historical files')[0]

    def test_live_panels_unique_and_archive_separate(self):
        for name in ('trend-overview', 'trend-window-status', 'trend-metric-list', 'trend-condition-list'):
            self.assertEqual(self.html.count(f'id="{name}"'), 1)
        self.assertLess(self.html.index('id="trend-condition-list"'), self.html.index('id="archive-history-panel"'))
        self.assertIn('Se o alerta sumiu, verifique de novo para confirmar.', self.html)
        self.assertNotIn('trendWindow', self.js.split('window.setDesktopArchive=function')[1])

    def test_closed_policy(self):
        self.assertIn('Object.freeze({samples:3,minSpan:5*60000,maxGap:20*60000,minChange:10})', self.block)
        self.assertIn('.slice(-trendPolicy.samples)', self.block)
        self.assertIn('samples[2].at-samples[0].at>=trendPolicy.minSpan', self.block)
        self.assertIn('s.at-samples[i-1].at<=trendPolicy.maxGap', self.block)

    def test_cycle_gating_and_pending(self):
        self.assertLess(self.cycle.index('if (!cyclePending) return;'), self.cycle.index('renderTrendWindow(item,rules);'))
        self.assertLess(self.cycle.index('const rules=renderSupport(item);'), self.cycle.index('renderTrendWindow(item,rules);'))
        self.assertIn('clearTrendDisplay(', self.cycle.split('if (!cyclePending) return;')[0])
        self.assertIn('return rules;', self.js.split('function renderSupport(item)')[1].split('// DESK-08A/B:')[0])

    def test_interruptions_and_gap(self):
        for term in ('!item || item.timeout', '!Array.isArray(rules)', 'rules.length!==14', '!item.known', 'end<=prior.end', 'end-prior.end<=trendPolicy.maxGap ? rows : []'):
            self.assertIn(term, self.block)
        self.assertIn('trendWindow=appendTrendCycle(trendWindow,item,rules);', self.block)
        self.assertNotIn('trendWindow=[]', self.cycle)

    def test_timestamp_and_metric_bounds(self):
        for term in ('ms>=start&&ms<=end', 'start=end-item.duration', 'rule?.at===at', 'rule.state!==null', 'Number.isInteger(value)&&value>=0&&value<=100', 's.at>samples[i-1].at'):
            self.assertIn(term, self.block)
        self.assertIn("metrics.push({label,state:'insufficient'})", self.block)

    def test_direction_and_delta_no_threshold_changes(self):
        for term in ("['cpu','CPU utilizada',1]", "['ram','RAM utilizada',1]", "['disk','Disco livre',-1]", 'direction*(values[1]-values[0])>=0', 'direction*(values[2]-values[1])>=0', 'direction*delta>=trendPolicy.minChange'):
            self.assertIn(term, self.block)
        self.assertNotIn('alertProjection(', self.block)
        self.assertNotIn('priority[', self.block)

    def test_rule_patterns_require_known_three_samples(self):
        for term in ('samples.some(s=>s.state===null)', 'adverse(a)&&adverse(b)&&adverse(c)', "adverse(a)&&adverse(b)&&c==='saudavel'", "adverse(a)&&adverse(b)&&c==='elevado'", "clearedElevated", "uso continua alto", "calm(a)&&adverse(b)&&calm(c)", "calm(a)&&calm(b)&&adverse(c)", "const calm=s=>s==='saudavel'||s==='elevado'"):
            self.assertIn(term, self.block)
        self.assertIn('comparable++', self.block)

    def test_coverage_and_limits_visible(self):
        for term in ('${available}/3 métricas', '${comparable}/14 condições comparáveis', 'Evidência insuficiente', 'Não é previsão nem novo alerta de saúde', 'Não comprova continuidade, causa ou recuperação'):
            self.assertIn(term, self.block)
        self.assertIn('Se o alerta sumiu, verifique de novo para confirmar.', self.html)

    def test_no_effects_or_private_raw_fields(self):
        for term in ('innerHTML','outerHTML','postMessage','fetch(','localStorage','sessionStorage','indexedDB','window.open','setInterval(','eval(','Provedor','Usuario','Estacao','MedicaoOriginal'):
            self.assertNotIn(term, self.block)


if __name__ == '__main__':
    unittest.main()
