"""DESK-60: detalhe clicavel, foco, contraste medido, alto contraste,
fonte maior e layout 820x600. Sem mudar consentimento ou acao real."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DESKTOP = ROOT / 'desktop' / 'SentinelCore.Desktop'


def _lum(hex_color):
    h = hex_color.lstrip('#')
    rgb = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    rgb = [c / 12.92 if c <= 0.03928 else ((c + 0.055) / 1.055) ** 2.4
           for c in rgb]
    return 0.2126 * rgb[0] + 0.7152 * rgb[1] + 0.0722 * rgb[2]


def ratio(fg, bg):
    hi, lo = sorted((_lum(fg), _lum(bg)), reverse=True)
    return (hi + 0.05) / (lo + 0.05)


# Pares principais finais (tokens DESK-54/58 + linha DESK-60).
# Texto normal exige >= 4.5; UI/foco/grande exige >= 3.0 (WCAG 2.x).
TEXT_PAIRS = [
    ('#F0EEE8', '#171B20'), ('#F0EEE8', '#22282F'), ('#F0EEE8', '#262D35'),
    ('#B7BCC2', '#171B20'), ('#B7BCC2', '#22282F'), ('#B7BCC2', '#262D35'),
    ('#B7BCC2', '#1C2127'), ('#43B8A6', '#22282F'), ('#7FA8C9', '#22282F'),
    ('#D8A24A', '#22282F'), ('#6FBF8F', '#22282F'), ('#D97A7A', '#22282F'),
    ('#10201C', '#43B8A6'), ('#43EFBB', '#22282F'), ('#FFD98A', '#22282F'),
    ('#F1C16B', '#22282F'), ('#FF8C99', '#22282F'), ('#B3C1CE', '#22282F'),
    ('#20242A', '#F3F1EC'), ('#20242A', '#FBFAF7'), ('#20242A', '#F4F2ED'),
    ('#59616B', '#F3F1EC'), ('#59616B', '#FBFAF7'), ('#59616B', '#F4F2ED'),
    ('#59616B', '#E9E6DE'), ('#08776D', '#FBFAF7'), ('#245F8F', '#FBFAF7'),
    ('#8A5A12', '#FBFAF7'), ('#2E7D4F', '#FBFAF7'), ('#A33B3B', '#FBFAF7'),
    ('#FFFFFF', '#08776D'), ('#08734F', '#F4F2ED'), ('#7A5B00', '#F4F2ED'),
    ('#885800', '#F4F2ED'), ('#A82A45', '#F4F2ED'), ('#526575', '#F4F2ED'),
    ('#EEF6FA', '#0D1B28'), ('#EEF6FA', '#1D2F41'),
    ('#F0FAFF', '#183B50'),
]
UI_PAIRS = [
    ('#E5C07B', '#171B20'), ('#E5C07B', '#22282F'),   # foco escuro
    ('#8A5A12', '#F3F1EC'), ('#8A5A12', '#FBFAF7'),   # foco claro
    ('#6B7A86', '#22282F'), ('#6B7A86', '#171B20'),   # linha escura
    ('#6B7A86', '#262D35'),
    ('#857D6B', '#FBFAF7'), ('#857D6B', '#F3F1EC'),   # linha clara
    ('#857D6B', '#F4F2ED'),
    ('#42E8D2', '#0D1B28'),                            # acento nativo
]


class UxAcessibilidadeTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.html = (DESKTOP / 'dashboard.html').read_text(encoding='utf-8')
        cls.js = (DESKTOP / 'dashboard.js').read_text(encoding='utf-8')
        cls.theme = (DESKTOP / 'SentinelTheme.cs').read_text(encoding='utf-8')
        cls.block = cls.html.split('/* DESK-60 UX/acessibilidade:', 1)[1]

    def test_contraste_texto_normal_minimo_45(self):
        for fg, bg in TEXT_PAIRS:
            self.assertGreaterEqual(ratio(fg, bg), 4.5, f'{fg} sobre {bg}')

    def test_contraste_ui_foco_minimo_30(self):
        for fg, bg in UI_PAIRS:
            self.assertGreaterEqual(ratio(fg, bg), 3.0, f'{fg} sobre {bg}')
        self.assertIn('--line:#6B7A86', self.block)
        self.assertIn('--line:#857D6B', self.block)

    def test_detalhe_clicavel_sem_hover(self):
        self.assertNotIn('.title=', self.js)
        self.assertIn("'Ver detalhes'", self.js)
        self.assertIn("setAttribute('aria-expanded'", self.js)
        self.assertIn("setAttribute('aria-controls'", self.js)
        self.assertIn('detailBlock(rule.id', self.js)
        self.assertIn("detailBlock('Tipo: '", self.js)
        self.assertIn('aria-controls="hero-detail"', self.html)
        self.assertIn('>Ver detalhes</button>', self.html)

    def test_esc_fecha_detalhe_sem_cancelar(self):
        self.assertIn("event.key !== 'Escape'", self.js)
        self.assertIn('.detail-toggle[aria-expanded="true"]', self.js)
        self.assertIn('open[open.length - 1].focus()', self.js)
        esc = self.js.split("event.key !== 'Escape'")[1].split('});')[0]
        for forbidden in ('postMessage', 'data-native-action', 'click()'):
            self.assertNotIn(forbidden, esc)

    def test_foco_visivel_e_alvos(self):
        self.assertIn('outline:3px solid var(--focus)', self.block)
        self.assertIn('min-height:44px', self.block)
        self.assertIn('FocusVisualStyle', self.theme)

    def test_alto_contraste_sem_led(self):
        forced = self.block.split('@media(forced-colors:active)')[1]
        for term in ('display:none !important', 'background:Canvas !important',
                     'color:CanvasText !important', 'ButtonFace',
                     'Highlight', 'GrayText', 'box-shadow:none !important'):
            self.assertIn(term, forced)
        self.assertIn('if (SystemParameters.HighContrast) return;', self.theme)

    def test_fonte_maior_e_texto_grande(self):
        self.assertIn('body { font-size:15px;', self.block)
        self.assertIn('html[data-text="large"] body { font-size:17px; }',
                      self.block)
        self.assertIn('name="text-size" value="large"', self.html)
        self.assertIn("dataset.text = choice.value", self.js)

    def test_layout_820x600(self):
        self.assertIn('@media(max-width:900px)', self.block)
        self.assertIn('@media(max-width:900px) and (max-height:640px)',
                      self.block)
        self.assertIn('grid-template-columns:176px minmax(0,1fr)', self.block)
        main = (DESKTOP / 'MainWindow.xaml').read_text(encoding='utf-8')
        self.assertIn('MinWidth="820"', main)


if __name__ == '__main__':
    unittest.main()
