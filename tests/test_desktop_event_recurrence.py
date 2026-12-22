"""DESK-11A/B: read-only recurrence projection contracts (no Node dependency)."""
import unittest
from pathlib import Path

D = Path(__file__).resolve().parents[1] / 'desktop/SentinelCore.Desktop'


class EventRecurrenceTests(unittest.TestCase):
    def setUp(self):
        self.html = (D / 'dashboard.html').read_text(encoding='utf-8')
        self.js = (D / 'dashboard.js').read_text(encoding='utf-8')
        self.block = self.js.split('// DESK-11A/B:')[1].split('const startupStates=')[0]

    def test_panels(self):
        for name in ('events-recurrence-list', 'events-recurrence-status', 'alert-event-recurrence'):
            self.assertEqual(self.html.count(f'id="{name}"'), 1)
        self.assertIn('Contagem separada das 14 condições', self.block)

    def test_group_key_and_distinct_times(self):
        self.assertIn('JSON.stringify([entry.Canal,entry.Provedor,entry.Id])', self.block)
        self.assertIn('group.times.add(Date.parse(entry.HorarioUtc))', self.block)
        self.assertIn('g.times.size>=2', self.block)

    def test_priority_and_limit(self):
        self.assertIn('Math.min(group.level,entry.Nivel)', self.block)
        self.assertIn('a.level-b.level||b.count-a.count||b.last-a.last', self.block)
        self.assertIn('groups.slice(0,10)', self.block)

    def test_filters_not_pages(self):
        self.assertIn('renderEventRecurrences(eventsSnapshot,filtered,eventsFailure)', self.block)
        self.assertIn('eventRecurrences(sample.Eventos)', self.block)
        self.assertIn('antes da paginação', self.html)

    def test_clear_on_new_cycle_and_failure(self):
        self.assertIn("['Hardware','Software','Events','Startup','NetworkDetails','Defender']", self.js)
        self.assertIn("window['setDesktop'+name](null,'pending')", self.js)
        self.assertIn('eventsSnapshot=bounded?value:null', self.block)
        self.assertIn('list.replaceChildren(); return;', self.block)
        self.assertIn('failure==null', self.block)

    def test_partial_and_no_causal_claim(self):
        self.assertIn('Cobertura incompleta', self.block)
        self.assertIn('Não comprova ausência de falhas nem causa comum', self.block)
        self.assertIn('grupos podem representar aplicativos ou serviços diferentes', self.html)

    def test_guidance_bound_to_provider_channel_id(self):
        self.assertIn("channel==='System' && provider==='Service Control Manager'", self.block)
        self.assertIn("channel==='Application' && ((provider==='Application Error' && id===1000)", self.block)
        self.assertIn('A repetição não confirma a causa', self.block)

    def test_bounded_input(self):
        self.assertIn('entries.length<=200', self.block)
        self.assertIn('entries.filter(x=>x.Canal===s.Canal).length<=100', self.block)
        self.assertIn('x.Provedor.trim()', self.block)
        self.assertIn('Date.parse(x.HorarioUtc)<=end', self.block)

    def test_no_new_effects(self):
        for forbidden in ('innerHTML', 'postMessage', 'fetch(', 'localStorage', 'sessionStorage', 'indexedDB', 'window.open', 'setInterval(', 'renderRules('):
            self.assertNotIn(forbidden, self.block)
        self.assertNotIn('eventRecurrences', self.js.split('window.setDesktopArchive=function')[1])


if __name__ == '__main__':
    unittest.main()
