"""DESK-09C/D: support cards and terminal read-only triage contracts."""
import sys
import unittest
from pathlib import Path
from html.parser import HTMLParser

ROOT = Path(__file__).resolve().parents[1]
D = ROOT / 'desktop/SentinelCore.Desktop'
sys.path.insert(0, str(ROOT / 'tools'))
import build_desktop


class CardParser(HTMLParser):
    def __init__(self):
        super().__init__()
        self.cards = []
        self.current = None

    def handle_starttag(self, tag, attrs):
        attrs = dict(attrs)
        if tag == 'article' and 'tool' in attrs.get('class', '').split():
            self.current = [attrs['data-category'], []]
        elif tag == 'button' and self.current is not None:
            self.current[1].append(attrs)

    def handle_endtag(self, tag):
        if tag == 'article' and self.current is not None:
            self.cards.append(self.current)
            self.current = None


class SupportTests(unittest.TestCase):
    def setUp(self):
        self.html = build_desktop.render_desktop()
        self.js = (D / 'dashboard.js').read_text(encoding='utf-8')
        self.triage = self.js.split('function renderSupport(item)')[1].split('// DESK-08A/B')[0]
        parser = CardParser()
        parser.feed(self.html)
        self.cards = parser.cards
        self.controls = [button for _, buttons in self.cards for button in buttons]

    def test_four_readonly_cards_and_closed_native_intents(self):
        self.assertEqual(len(self.cards), 4)
        self.assertTrue(all(len(buttons) == 1 for _, buttons in self.cards))
        self.assertEqual([b['data-native-action'] for b in self.controls if 'data-native-action' in b], ['refresh', 'network'])
        self.assertTrue(all('disabled' in b for b in self.controls if 'data-native-action' in b))
        self.assertIn('O alvo e o início do teste dependem de confirmação no diálogo nativo.', self.html)

    def test_rel01_unavailable_and_fixture_flows_absent(self):
        self.assertEqual(sum('disabled' in b and 'data-native-action' not in b for b in self.controls), 0)
        for absent in ('Reiniciar spooler','Reiniciar serviço de áudio','Reiniciar Explorer','Atualizar Defender','Limpar cache DNS','Verificar Windows Update','Verificar horário','Planejado','Atualizações do aplicativo'):
            self.assertNotIn(absent, self.html)
        self.assertIn('Você escolhe e confirma antes de qualquer mudança', self.html)
        maintenance = (D / 'MaintenanceWindow.cs').read_text(encoding='utf-8-sig')
        for absent in ('Preparar limpeza da seleção','Confirmar limpeza destes itens','Inicialização seletiva (somente leitura)','reparos seletivos (somente leitura)'):
            self.assertNotIn(absent, maintenance)

    def test_local_shortcuts_are_navigation_only(self):
        self.assertEqual([b['data-local-page'] for b in self.controls if 'data-local-page' in b], ['seguranca','diagnostico'])
        block = self.js.split('// Navigation shortcuts only.')[1].split('const filterLabels')[0]
        self.assertIn("target !== 'seguranca' && target !== 'diagnostico'", block)
        self.assertIn('navigation.click(); navigation.focus();', block)
        self.assertNotIn('postMessage', block)

    def test_priorities_only_after_correlated_terminal_cycle(self):
        cycle = self.js.split('window.setDesktopCycle=function')[1].split('// Historical files')[0]
        self.assertLess(cycle.index('if (!cyclePending) return;'), cycle.index('renderSupport(item);'))
        self.assertLess(cycle.index('normalizeHistoryCycle(summary)'), cycle.index('renderSupport(item);'))
        self.assertIn('clearSupport(', cycle.split('if (!cyclePending) return;')[0])
        self.assertEqual(self.js.count('renderSupport(item);'), 1)
        self.assertNotIn('renderSupport', self.js.split('window.setDesktopArchive=function')[1])

    def test_inconsistent_or_incomplete_projection_not_advised(self):
        for term in ("if (!item)", "count('pending')", "count('saudavel') !== item.good", "count('atencao') !== item.attention", "count('critico') !== item.critical", "count('desconhecido') !== 14-item.known"):
            self.assertIn(term, self.triage)
        self.assertIn('prioridades indisponíveis', self.triage)

    def test_priority_is_native_severity_and_unknown_separate(self):
        self.assertIn('catalogue.map(ruleData)', self.triage)
        self.assertIn('{critico:0,atencao:1,desconhecido:2}', self.triage)
        self.assertIn('Object.hasOwn(priority,rule.state)', self.triage)
        self.assertIn('priority[a.state]-priority[b.state]', self.triage)
        self.assertIn("rule.state==='desconhecido' ?", self.triage)
        self.assertIn('não presuma falha nem normalidade', self.triage)

    def test_timeout_and_no_alert_never_claim_global_health(self):
        self.assertIn('item.timeout ?', self.triage)
        self.assertIn('não comprova saúde global', self.triage)
        self.assertIn('não diagnóstico de causa nem autorização de reparo', self.html)

    def test_triage_uses_inert_text_and_no_bridge(self):
        self.assertIn('replaceChildren(...selected.map(rule => ruleElement(', self.triage)
        for term in ('innerHTML','outerHTML','eval(','postMessage','fetch(','localStorage','window.open','location.href'):
            self.assertNotIn(term, self.triage)
        self.assertIn('role="status">Aguardando a conclusão de uma coleta local.', self.html)


if __name__ == '__main__':
    unittest.main()
