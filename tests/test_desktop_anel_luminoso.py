"""Anel luminoso compacto + DESK-74 (prova de acessibilidade do anel).

Residuo da revisao do anel (PR #4): os testes originais so conferiam
tokens em qualquer lugar do HTML (passariam mesmo sem as regras do
anel). A DESK-74 escopa as provas ao bloco CSS do anel e ao
comportamento real de renderCollectionProgress (Node):

- reduced-motion / efeitos estatico / pausa param orbita e transicao;
  orbita so anima em loading com efeitos full/balanced;
- forced-colors (alto contraste do Windows) usa cores do sistema,
  sem brilho e SEM giro da orbita (defeito corrigido na DESK-74: a
  orbita seguia girando em forced-colors) e sem forced-color-adjust;
- prefers-contrast:more remove brilho e giro do anel;
- temas claro/escuro: variaveis finais da cascata definidas nos dois
  temas, contraste WCAG calculado dos tokens do arco (>= 3:1, objeto
  grafico) e da contagem (>= 4,5:1, texto) contra surface/bg;
- aria: anel decorativo aria-hidden sem foco/papel, progressbar e
  anuncio role=status como fonte para leitor de tela;
- progresso honesto done/14: contagem, dashoffset e aria derivam dos
  itens respondidos, sem percentual/score, cor de resultado so no fim.

Isto e prova de contrato/comportamento em fixture; NAO e homologacao
interativa (Narrator, alto contraste ao vivo, DPI) -- segue pendente.
"""
import json
import pathlib
import re
import shutil
import subprocess
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
HTML = (ROOT / "desktop/SentinelCore.Desktop/dashboard.html").read_text(encoding="utf-8")
JS = (ROOT / "desktop/SentinelCore.Desktop/dashboard.js").read_text(encoding="utf-8")

# Bloco CSS exclusivo do anel (entre o comentario do anel e o da logo).
RING_CSS = HTML.split("/* Anel luminoso compacto", 1)[1].split(
    "/* DESK-63 logo viva", 1)[0]
# Faixa "Verificacao do PC" no corpo (anel + barra + anuncio).
NOTICE = HTML.split('id="collection-notice"', 1)[1].split(
    '<section id="dashboard"', 1)[0]
RING_HTML = NOTICE.split('class="collection-ring"', 1)[1].split(
    'class="collection-body"', 1)[0]


def _final_theme_vars():
    """Variaveis finais da cascata: ultimo :root (escuro) e ultimo
    html[data-theme="light"] vencem, na ordem do documento."""
    dark, light = {}, {}
    for selector, body in re.findall(
            r'(?m)^(:root|html\[data-theme="light"\])\s*\{([^}]*)\}', HTML):
        target = dark if selector == ":root" else light
        for name, value in re.findall(r'(--[\w-]+)\s*:\s*(#[0-9a-fA-F]{6})', body):
            target[name] = value
    return dark, light


def _contrast(hex_a, hex_b):
    def lum(h):
        channels = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
        linear = [c / 12.92 if c <= 0.03928 else ((c + 0.055) / 1.055) ** 2.4
                  for c in channels]
        return 0.2126 * linear[0] + 0.7152 * linear[1] + 0.0722 * linear[2]
    hi, lo = sorted((lum(hex_a), lum(hex_b)), reverse=True)
    return (hi + 0.05) / (lo + 0.05)


class AnelLuminosoTests(unittest.TestCase):
    def test_ring_compact_in_collection_notice_no_banner(self):
        self.assertIn('class="collection-ring" aria-hidden="true"', HTML)
        self.assertIn('id="collection-ring-arc"', HTML)
        self.assertIn('id="collection-ring-count">0/14<', HTML)
        self.assertNotIn("hero-ring", HTML)

    def test_real_progress_same_source_as_bar(self):
        self.assertIn("150.8 * (1 - (total ? done / total : 0))", JS)
        self.assertIn("done + '/' + total", JS)
        self.assertIn("aria-valuenow", JS)  # progressbar remains source of a11y

    def test_result_colors_no_health_score(self):
        for token in ('data-result="attention"', 'data-result="critical"',
                      'data-state="partial"', 'data-state="failed"'):
            self.assertIn(token, RING_CSS)
        self.assertIn("rule.state === 'critico'", JS)
        for banned in ("score", "pontuação de saúde", "/100", "%"):
            self.assertNotIn(banned, RING_HTML)

    def test_accessibility_themes_motion(self):
        for token in ("prefers-reduced-motion", "forced-colors", 'data-effects="static"',
                      "var(--accent)", "var(--success)", "var(--warn)", "var(--danger)"):
            self.assertIn(token, RING_CSS)
        self.assertIn("ring-orbit", RING_CSS)  # orbital identity, discrete

    # --- DESK-74: provas escopadas ao anel ---

    def test_reduced_motion_static_paused_stop_ring(self):
        reduced = RING_CSS.split("@media(prefers-reduced-motion:reduce)", 1)[1]
        self.assertIn(".ring-orbit { animation:none !important; }", reduced)
        self.assertIn(".collection-ring .ring-arc { transition:none !important; }",
                      reduced)
        self.assertIn('html[data-effects="static"] .ring-orbit', RING_CSS)
        self.assertIn('html[data-paused="true"] .ring-orbit', RING_CSS)
        self.assertIn("animation:none !important", RING_CSS.split(
            'html[data-effects="static"] .ring-orbit', 1)[1])

    def test_orbit_animates_only_while_loading(self):
        animated = [line for line in RING_CSS.splitlines()
                    if "animation:ring-orbit" in line]
        self.assertEqual(len(animated), 2, animated)  # full + balanced
        for line in animated:
            self.assertIn('[data-state="loading"]', line)
            self.assertTrue('data-effects="full"' in line
                            or 'data-effects="balanced"' in line, line)
        for state in ("done", "partial", "failed"):
            self.assertNotIn(
                f'[data-state="{state}"] .ring-orbit {{ animation', RING_CSS)

    def test_forced_colors_system_colors_no_spin_no_glow(self):
        forced = RING_CSS.split("@media(forced-colors:active)", 1)[1]
        self.assertIn(".collection-ring .ring-track { stroke:CanvasText; }", forced)
        self.assertIn(".collection-ring .ring-arc { stroke:Highlight; filter:none; }",
                      forced)
        # Defeito DESK-74: a orbita girava em alto contraste.
        self.assertIn(".collection-ring .ring-orbit { animation:none !important; }",
                      forced)
        self.assertIn("background:CanvasText; box-shadow:none;", forced)
        self.assertIn(".collection-ring .ring-count { color:CanvasText; }", forced)
        # Nada de derrotar o alto contraste nem cor fixa no bloco forced.
        self.assertNotIn("forced-color-adjust", RING_CSS)
        self.assertIsNone(re.search(r"#[0-9a-fA-F]{3,8}\b", forced))

    def test_prefers_contrast_more_no_glow_no_spin(self):
        self.assertIn("@media(prefers-contrast:more)", RING_CSS)
        block = RING_CSS.split("@media(prefers-contrast:more)", 1)[1]
        self.assertIn(".collection-ring .ring-arc { filter:none; }", block)
        self.assertIn(".collection-ring .ring-orbit { animation:none !important; }",
                      block)

    def test_themes_vars_defined_and_contrast_measured(self):
        dark, light = _final_theme_vars()
        # O anel nao usa cor fixa: tudo vem das variaveis de tema.
        self.assertIsNone(re.search(r"#[0-9a-fA-F]{3,8}\b", RING_CSS), RING_CSS)
        for var in ("--accent", "--success", "--warn", "--danger",
                    "--text", "--line", "--surface", "--bg"):
            self.assertIn(var, dark, f"escuro sem {var}")
            self.assertIn(var, light, f"claro sem {var}")
        for theme, tokens in (("escuro", dark), ("claro", light)):
            # Arco = objeto grafico essencial: >= 3:1 (WCAG 1.4.11)
            # contra as superficies onde a faixa pode assentar.
            for var in ("--accent", "--success", "--warn", "--danger"):
                for surface in ("--surface", "--bg"):
                    ratio = _contrast(tokens[var], tokens[surface])
                    self.assertGreaterEqual(
                        ratio, 3.0,
                        f"{theme} {var} sobre {surface}: {ratio:.2f}:1")
            # Contagem done/14 = texto: >= 4,5:1 (WCAG 1.4.3).
            for surface in ("--surface", "--bg"):
                ratio = _contrast(tokens["--text"], tokens[surface])
                self.assertGreaterEqual(
                    ratio, 4.5, f"{theme} --text sobre {surface}: {ratio:.2f}:1")
        # Estados do arco amarrados as variaveis (nao a cor fixa).
        self.assertIn('.collection-notice[data-state="done"] .ring-arc '
                      '{ stroke:var(--success); }', RING_CSS)
        self.assertIn('.collection-notice[data-result="attention"] .ring-arc '
                      '{ stroke:var(--warn); }', RING_CSS)
        self.assertIn('.collection-notice[data-state="partial"] .ring-arc '
                      '{ stroke:var(--warn); }', RING_CSS)
        self.assertIn("color:var(--text)", RING_CSS)  # contagem

    def test_aria_ring_decorative_progressbar_is_source(self):
        self.assertIn('aria-hidden="true"', 'class="collection-ring" ' + RING_HTML)
        for banned in ("tabindex", "role=", "<button", "<a ", "aria-label",
                       "focusable"):
            self.assertNotIn(banned, RING_HTML)
        # Progressbar fora do anel decorativo, com faixa honesta 0..14.
        self.assertIn('role="progressbar"', NOTICE)
        self.assertIn('aria-label="Progresso da verificação do PC"', NOTICE)
        self.assertIn('aria-valuemin="0" aria-valuemax="14"', NOTICE)
        self.assertIn('aria-valuenow="0" aria-valuetext="0 de 14 itens verificados"',
                      NOTICE)
        # Anuncio contido (inicio/fim) e status visual fora da arvore
        # acessivel para nao duplicar; faixa ocupada durante a coleta.
        self.assertIn('id="collection-announcer" role="status"', NOTICE)
        self.assertIn('id="collection-status" aria-hidden="true"', NOTICE)
        self.assertIn('data-state="loading" aria-busy="true"',
                      'id="collection-notice" ' + NOTICE)
        self.assertNotIn("%", NOTICE)

    def test_node_ring_honest_done_of_14(self):
        node = shutil.which("node")
        if not node:
            self.skipTest("node indisponivel")
        start = JS.index("let collectionPhase")
        end = JS.index("\nfunction renderRules")
        harness = """
const elements = {};
function el(id) { return elements[id] ??= {dataset:{}, style:{}, attrs:{},
  textContent:'', setAttribute(k,v){this.attrs[k]=v;},
  removeAttribute(k){delete this.attrs[k];}}; }
const buttons = [{dataset:{}, attrs:{}, disabled:false,
  textContent:'Verificar agora',
  setAttribute(k,v){this.attrs[k]=v;}, removeAttribute(k){delete this.attrs[k];}}];
const document = {documentElement:{dataset:{}},
  querySelectorAll: () => buttons};
const byId = id => el(id);
function text(id, value) { el(id).textContent = value; }
""" + JS[start:end] + """
const mk = states => states.map(state => ({state}));
const fill = (done, state='saudavel', rest='pending') =>
  mk(Array.from({length:14}, (_,i) => i < done ? state : rest));
const snap = () => ({state: el('collection-notice').dataset.state,
  result: el('collection-notice').dataset.result,
  busy: el('collection-notice').attrs['aria-busy'],
  count: el('collection-ring-count').textContent,
  offset: Number(el('collection-ring-arc').style.strokeDashoffset),
  now: el('collection-progress').attrs['aria-valuenow'],
  max: el('collection-progress').attrs['aria-valuemax'],
  valuetext: el('collection-progress').attrs['aria-valuetext'],
  status: el('collection-status').textContent,
  announcer: el('collection-announcer').textContent});
const out = [];
renderCollectionProgress(fill(0)); out.push(snap());
renderCollectionProgress(fill(3)); out.push(snap());
renderCollectionProgress(fill(14)); out.push(snap());
collectionTerminal = false;
renderCollectionProgress(fill(0)); out.push(snap());
renderCollectionProgress(mk([...Array(13).fill('saudavel'), 'atencao']));
out.push(snap());
collectionTerminal = false;
renderCollectionProgress(mk([...Array(13).fill('saudavel'), 'critico']));
out.push(snap());
collectionTerminal = false;
renderCollectionProgress(mk([...Array(13).fill('saudavel'), 'elevado']));
out.push(snap());
collectionTerminal = false;
renderCollectionProgress(fill(12, 'saudavel', 'desconhecido')); out.push(snap());
collectionTerminal = false;
renderCollectionProgress(fill(14, 'desconhecido')); out.push(snap());
collectionTerminal = false;
renderCollectionProgress(fill(5)); out.push(snap());
collectionTerminal = true;
renderCollectionProgress(fill(5)); out.push(snap());
console.log(JSON.stringify(out));
"""
        result = subprocess.run([node, "-e", harness], capture_output=True,
                                text=True, encoding="utf-8", timeout=30)
        self.assertEqual(result.returncode, 0, result.stderr)
        out = json.loads(result.stdout)

        # Contagem e arco derivam so dos respondidos; aria acompanha.
        self.assertEqual([o["count"] for o in out[:3]], ["0/14", "3/14", "14/14"])
        for entry, done in zip(out[:3], (0, 3, 14)):
            self.assertAlmostEqual(entry["offset"], 150.8 * (1 - done / 14))
            self.assertEqual(entry["now"], str(done))
            self.assertEqual(entry["max"], "14")
            self.assertEqual(entry["valuetext"],
                             f"{done} de 14 itens verificados")
        offsets = [o["offset"] for o in out[:3]]
        self.assertEqual(offsets, sorted(offsets, reverse=True))
        # Sem percentual inventado em nenhuma superficie da faixa.
        for entry in out:
            for field in ("count", "status", "valuetext", "announcer"):
                self.assertNotIn("%", entry[field], entry)
        # Cor de resultado so quando conclui; durante, result vazio.
        self.assertEqual(out[0]["result"], "")
        self.assertEqual(out[1]["result"], "")
        self.assertEqual((out[2]["state"], out[2]["result"]), ("done", "ok"))
        self.assertEqual(out[3]["count"], "0/14")  # nova coleta reseta
        self.assertEqual((out[4]["state"], out[4]["result"]),
                         ("done", "attention"))
        self.assertEqual((out[5]["state"], out[5]["result"]),
                         ("done", "critical"))
        self.assertEqual(out[6]["result"], "attention")  # elevado
        # Parcial/falha honestos: contagem real, sem fingir conclusao.
        self.assertEqual((out[7]["state"], out[7]["count"], out[7]["result"]),
                         ("partial", "14/14", ""))
        self.assertEqual((out[8]["state"], out[8]["result"]), ("failed", ""))
        self.assertEqual(out[8]["busy"], "false")
        # Terminal com pendentes: para em 5/14 parcial, arco honesto.
        self.assertEqual((out[9]["state"], out[9]["count"]), ("loading", "5/14"))
        self.assertEqual((out[10]["state"], out[10]["count"], out[10]["result"]),
                         ("partial", "5/14", ""))
        self.assertAlmostEqual(out[10]["offset"], 150.8 * (1 - 5 / 14))
        # Anuncio so muda em transicao de fase, nao a cada item.
        self.assertEqual(out[0]["announcer"], out[1]["announcer"])
        self.assertEqual(out[2]["announcer"], "Verificação concluída.")


if __name__ == "__main__":
    unittest.main()
