"""DESK-09G/H: contracts for terminal alert and Defender projections."""
import unittest
from pathlib import Path

D = Path(__file__).resolve().parents[1] / 'desktop/SentinelCore.Desktop'


class AlertCenterTests(unittest.TestCase):
    def setUp(self):
        self.html = (D / 'dashboard.html').read_text(encoding='utf-8')
        self.js = (D / 'dashboard.js').read_text(encoding='utf-8')
        self.block = self.js.split('// DESK-09G/H:')[1].split('// DESK-09D:')[0]
        self.triage = self.js.split('function renderSupport(item)')[1].split('// DESK-08A/B:')[0]
        self.begin = self.js.split('window.setDesktopCycle=function')[1].split('if (!cyclePending)')[0]

    def test_panels_in_context(self):
        dashboard = self.html.split('id="dashboard"')[1].split('id="diagnostico"')[0]
        security = self.html.split('id="seguranca"')[1].split('id="solucoes"')[0]
        self.assertIn('id="alert-center-status" role="status"', dashboard)
        self.assertIn('id="alert-center-list"', dashboard)
        self.assertNotIn('Recursos planejados · indisponíveis nesta versão', dashboard)
        self.assertIn('id="defender-guidance" role="status"', security)
        self.assertIn('id="defender-changes-status" role="status"', security)
        self.assertIn('id="defender-changes-list"', security)

    def test_terminal_only_and_no_archive(self):
        for call in ('renderAlertCenter(item,rules);', 'renderDefenderObservation(item);'):
            self.assertEqual(self.js.count(call), 1)
            self.assertLess(self.triage.index("count('desconhecido') !== 14-item.known"), self.triage.index(call))
        archive = self.js.split('window.setDesktopArchive=function')[1]
        self.assertNotIn('Defender', archive)
        self.assertNotIn('AlertCenter', archive)

    def test_begin_clears_display_and_current_sample(self):
        self.assertIn('clearAlertCenter(', self.begin)
        self.assertIn('clearDefenderObservation(', self.begin)
        self.assertIn('currentDefender=null;', self.block)
        self.assertIn('if (breakSequence) previousDefender=null;', self.block)
        self.assertNotIn('previousDefender=null', self.begin)

    def test_invalid_summary_or_inconsistent_counts_break_sequence(self):
        self.assertIn("clearDefenderObservation('Resumo inválido; comparação interrompida.',true)", self.triage)
        self.assertIn("clearDefenderObservation('Evidência inconsistente; comparação interrompida.',true)", self.triage)
        self.assertEqual(self.triage.count('clearAlertCenter('), 2)

    def test_alert_projection_preserves_native_states(self):
        self.assertIn('const severity={critico:0,atencao:1,desconhecido:2}', self.block)
        self.assertIn('severity[a.state]-severity[b.state]', self.block)
        self.assertIn("rule.state==='desconhecido'?'Não confirmado':label", self.block)
        self.assertIn('não comprova saúde global', self.block)
        self.assertIn('Coleta com tempo limite', self.block)

    def test_defender_sample_is_minimized_and_current(self):
        self.assertIn('currentDefender=cyclePending && failure==null ? projectDefender(s) : null;', self.js)
        self.assertIn('return {at:s.ColetaUtc,mode,flags};', self.block)
        self.assertIn("typeof s[key]==='boolean'?s[key]:null", self.block)
        self.assertIn('mode===null && flags.every(v=>v===null)', self.block)
        self.assertIn('Number.isFinite(Date.parse(s.ColetaUtc))', self.block)

    def test_guidance_is_mode_aware(self):
        self.assertIn("if (!sample || sample.mode===null)", self.block)
        self.assertIn("if (sample.mode!=='Normal')", self.block)
        self.assertIn('Pode ser legítimo', self.block)
        self.assertIn('sample.flags[i]===false', self.block)
        self.assertIn('sample.flags[i]===null', self.block)
        self.assertIn('não altere a proteção por este resultado', self.block)

    def test_comparison_requires_order_and_labels_unknown(self):
        self.assertIn('Date.parse(after.at)<=Date.parse(before.at)', self.block)
        self.assertIn('a===null||b===null?', self.block)
        self.assertIn('não confirma perda ou recuperação', self.block)
        self.assertIn('não comprova incidente, reparo ou causa', self.block)
        self.assertIn('não comprova ausência de ameaça', self.block)

    def test_missing_or_timed_out_defender_breaks_sequence(self):
        self.assertLess(self.block.index('if (item.timeout || !currentDefender)'), self.block.index('compareDefender(previousDefender,sample)'))
        self.assertIn("'Amostra suplementar indisponível; comparação interrompida.',true", self.block)

    def test_no_new_effects_or_privileged_actions(self):
        for forbidden in ('innerHTML', 'postMessage', 'fetch(', 'localStorage', 'sessionStorage', 'indexedDB', 'window.open', 'renderRules(', 'setInterval('):
            self.assertNotIn(forbidden, self.block)
        self.assertIn('não é detecção de ameaças', self.html)


if __name__ == '__main__':
    unittest.main()
