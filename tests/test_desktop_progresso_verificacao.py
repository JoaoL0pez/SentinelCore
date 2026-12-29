"""DESK-63: progresso honesto da verificacao + logo viva.

A faixa "Verificacao do PC" mostra barra LED cujo preenchimento deriva
somente dos itens das 14 regras ja respondidos (sem percentual por
tempo), botao "Verificar agora" ocupado durante a analise e logo da
sidebar com respiro/varredura discretos no mesmo ciclo. Sem mudar
coleta, consentimento ou acao real.
"""
import json
import re
import shutil
import subprocess
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DESKTOP = ROOT / 'desktop' / 'SentinelCore.Desktop'


class ProgressoVerificacaoTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.html = (DESKTOP / 'dashboard.html').read_text(encoding='utf-8')
        cls.js = (DESKTOP / 'dashboard.js').read_text(encoding='utf-8')
        cls.block = cls.html.split('/* DESK-63 progresso da verificacao:', 1)[1]
        cls.logo = cls.html.split('/* DESK-63 logo viva:', 1)[1]

    def test_faixa_com_barra_e_anuncio_contido(self):
        for term in ('id="collection-notice" data-state="loading" aria-busy="true"',
                     'id="collection-status" aria-hidden="true">Analisando seu PC… 0 de 14 itens',
                     'id="collection-announcer" role="status">Analisando seu PC…',
                     'role="progressbar"',
                     'aria-label="Progresso da verificação do PC"',
                     'aria-valuemin="0" aria-valuemax="14"',
                     'aria-valuenow="0" aria-valuetext="0 de 14 itens verificados"',
                     'id="collection-progress-fill"'):
            self.assertIn(term, self.html)

    def test_progresso_deriva_dos_itens_sem_tempo(self):
        fn = self.js.split('function renderCollectionProgress')[1].split(
            '\nfunction renderRules')[0]
        self.assertIn("rule.state !== 'pending'", fn)
        self.assertIn('done * 100 / total', fn)
        for forbidden in ('setInterval', 'setTimeout', 'Date.now',
                          'requestAnimationFrame', 'postMessage'):
            self.assertNotIn(forbidden, fn)
        self.assertIn('renderCollectionProgress(rules);', self.js)
        self.assertIn('collectionTerminal = true;', self.js)
        self.assertIn('collectionTerminal = false;', self.js)
        self.assertIn('document.documentElement.dataset.collection = phase;',
                      fn)

    def test_animacao_so_enquanto_pendente(self):
        self.assertIn('.collection-notice[data-state="loading"] '
                      '.collection-progress::after', self.block)
        self.assertIn('@keyframes collection-shimmer', self.block)
        self.assertIn('.collection-notice[data-state="partial"]', self.block)
        self.assertIn('.collection-notice[data-state="failed"]', self.block)
        self.assertIn('html[data-effects="static"] .collection-progress::after',
                      self.block)
        self.assertIn('html[data-paused="true"] .collection-progress::after',
                      self.block)
        reduced = self.block.split('@media(prefers-reduced-motion:reduce)')[1]
        self.assertIn('animation:none !important', reduced)
        self.assertIn('transition:none !important', reduced)
        forced = self.block.split('@media(forced-colors:active)')[1]
        self.assertIn('background:Highlight !important', forced)
        self.assertIn('border:1px solid CanvasText', forced)

    def test_botao_ocupado_e_spinner(self):
        self.assertIn('.page-action[data-busy="true"]::before', self.block)
        self.assertIn('@keyframes collection-spin', self.block)
        fn = self.js.split('function renderCollectionProgress')[1].split(
            '\nfunction renderRules')[0]
        self.assertIn("'[data-native-action=\"refresh\"]'", fn)
        self.assertIn('button.disabled = true', fn)
        self.assertIn("button.textContent = 'Verificando…'", fn)
        self.assertIn("button.textContent = 'Verificar agora'", fn)
        # Quem reabilita e o host nativo; a pagina nao forca enabled.
        self.assertNotIn('button.disabled = false', fn)

    def test_logo_viva_respeita_efeitos(self):
        for cls in ('brand-logo', 'logo-plate', 'logo-shield', 'logo-core',
                    'logo-halo', 'logo-shield-sweep', 'logo-plate-sweep'):
            self.assertIn('class="' + cls + '"', self.html)
        self.assertIn('html[data-effects="full"] .brand-logo .logo-core',
                      self.logo)
        self.assertIn('html[data-effects="full"] .brand-logo .logo-shield-sweep',
                      self.logo)
        self.assertIn('html[data-effects="balanced"] .brand-logo .logo-core',
                      self.logo)
        # balanced nao tem varredura; static nao anima a logo.
        self.assertNotIn('data-effects="balanced"] .brand-logo .logo-shield-sweep',
                         self.logo)
        self.assertNotIn('data-effects="static"] .brand-logo .logo-core { animation',
                         self.logo)
        self.assertIn('html[data-collection="loading"][data-effects="full"]',
                      self.logo)
        self.assertIn('html[data-collection="done"][data-effects="full"] '
                      '.brand-logo', self.logo)
        self.assertIn('animation:logo-settle 1.2s ease-out 1', self.logo)
        self.assertIn('html[data-paused="true"] .brand-logo', self.logo)
        reduced = self.logo.split('@media(prefers-reduced-motion:reduce)')[1]
        self.assertIn('.brand-logo,.brand-logo * { animation:none !important; }',
                      reduced)
        forced = self.logo.split('@media(forced-colors:active)')[1]
        self.assertIn('.logo-halo,.brand-logo .logo-shield-sweep', forced)
        self.assertIn('display:none !important', forced)
        self.assertIn('stroke:CanvasText !important', forced)

    def test_comportamento_progresso_node(self):
        node = shutil.which('node')
        if not node:
            self.skipTest('node indisponivel')
        start = self.js.index('let collectionPhase')
        end = self.js.index('\nfunction renderRules')
        fn = self.js[start:end]
        harness = """
const elements = {};
function el(id) { return elements[id] ??= {dataset:{}, style:{}, attrs:{},
  textContent:'', setAttribute(k,v){this.attrs[k]=v;},
  removeAttribute(k){delete this.attrs[k];}}; }
const buttons = [0,1].map(() => ({dataset:{}, attrs:{}, disabled:false,
  textContent:'Verificar agora',
  setAttribute(k,v){this.attrs[k]=v;}, removeAttribute(k){delete this.attrs[k];}}));
const document = {documentElement:{dataset:{}},
  querySelectorAll: () => buttons};
const byId = id => el(id);
function text(id, value) { el(id).textContent = value; }
""" + fn + """
const rules = (done, unknown=0) => Array.from({length:14}, (_,i) => ({
  state: i < done - unknown ? 'saudavel' : i < done ? 'desconhecido' : 'pending'}));
const snap = () => ({state: el('collection-notice').dataset.state,
  busy: el('collection-notice').attrs['aria-busy'],
  now: el('collection-progress').attrs['aria-valuenow'],
  valuetext: el('collection-progress').attrs['aria-valuetext'],
  width: el('collection-progress-fill').style.width,
  status: el('collection-status').textContent,
  announcer: el('collection-announcer').textContent,
  collection: document.documentElement.dataset.collection,
  button: buttons[0].textContent, buttonDisabled: buttons[0].disabled,
  buttonBusy: buttons[0].attrs['aria-busy'] ?? null});
const out = [];
renderCollectionProgress(rules(0)); out.push(snap());
renderCollectionProgress(rules(3)); out.push(snap());
renderCollectionProgress(rules(8)); out.push(snap());
renderCollectionProgress(rules(11)); out.push(snap());
renderCollectionProgress(rules(14)); out.push(snap());
collectionTerminal = false;
renderCollectionProgress(rules(0)); out.push(snap());
renderCollectionProgress(rules(14, 2)); out.push(snap());
collectionTerminal = false;
renderCollectionProgress(rules(14, 14)); out.push(snap());
collectionTerminal = false;
renderCollectionProgress(rules(5)); out.push(snap());
collectionTerminal = true;
renderCollectionProgress(rules(5)); out.push(snap());
console.log(JSON.stringify(out));
"""
        # Node emite stdout em UTF-8; sem encoding explicito, text=True
        # decodifica pelo locale (cp1252 no runner Windows) e corrompe
        # caracteres como as reticencias. Fixar UTF-8 nos dois sentidos.
        result = subprocess.run([node, '-e', harness], capture_output=True,
                                text=True, encoding='utf-8', timeout=30)
        self.assertEqual(result.returncode, 0, result.stderr)
        out = json.loads(result.stdout)

        # Inicial pendente e progresso monotonico conforme grupos chegam.
        self.assertEqual([o['now'] for o in out[:5]],
                         ['0', '3', '8', '11', '14'])
        widths = [float(o['width'].rstrip('%')) for o in out[:5]]
        self.assertEqual(widths, sorted(widths))
        self.assertAlmostEqual(widths[1], 3 * 100 / 14)
        self.assertEqual(out[0]['status'], 'Analisando seu PC… 0 de 14 itens')
        self.assertEqual(out[1]['status'], 'Analisando seu PC… 3 de 14 itens')
        self.assertEqual(out[1]['valuetext'], '3 de 14 itens verificados')
        # Anuncio nao muda a cada incremento; so no fim.
        self.assertEqual(out[0]['announcer'], out[3]['announcer'])
        self.assertEqual(out[4]['announcer'], 'Verificação concluída.')
        # Botao ocupado durante, rotulo restaurado ao fim.
        self.assertEqual(out[1]['button'], 'Verificando…')
        self.assertTrue(out[1]['buttonDisabled'])
        self.assertEqual(out[1]['buttonBusy'], 'true')
        self.assertEqual(out[4]['button'], 'Verificar agora')
        self.assertIsNone(out[4]['buttonBusy'])
        self.assertEqual(out[4]['state'], 'done')
        self.assertEqual(out[4]['busy'], 'false')
        self.assertEqual(out[4]['collection'], 'done')
        # Nova coleta reseta.
        self.assertEqual(out[5]['now'], '0')
        self.assertEqual(out[5]['state'], 'loading')
        self.assertEqual(out[5]['announcer'], 'Analisando seu PC…')
        # Parcial (ambar via data-state) e falha total.
        self.assertEqual(out[6]['state'], 'partial')
        self.assertIn('Verificação parcial', out[6]['status'])
        self.assertEqual(out[7]['state'], 'failed')
        self.assertIn('Não foi possível verificar', out[7]['status'])
        # Terminal com itens pendentes: para de animar como parcial,
        # barra honesta em 5/14, sem fingir conclusao.
        self.assertEqual(out[8]['state'], 'loading')
        self.assertEqual(out[9]['state'], 'partial')
        self.assertEqual(out[9]['now'], '5')
        self.assertEqual(out[9]['busy'], 'false')
        self.assertEqual(out[9]['button'], 'Verificar agora')


if __name__ == '__main__':
    unittest.main()
