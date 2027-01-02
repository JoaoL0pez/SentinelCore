# Anel luminoso de diagnóstico (compacto)

Refinamento visual aprovado por Dev (2026-12-29), sem restaurar o banner
anterior e sem pontuação artificial de saúde.

- Anel SVG de 54 px (44 px em janela estreita) integrado à faixa
  "Verificação do PC", ao lado da barra LED existente.
- Preenchimento e contagem central (`10/14`) derivam somente dos itens
  das 14 regras já respondidos — mesma fonte honesta do DESK-63, nunca
  por tempo.
- Cor pelo andamento/resultado real: analisando = acento orbital;
  concluído sem atenção = sucesso; atenção/elevado = âmbar; crítico ou
  falha = vermelho; parcial = âmbar. Concluído não afirma PC saudável.
- Ponto orbital discreto gira só durante a análise, respeitando efeitos
  completo/equilibrado/estático, pausa, `prefers-reduced-motion` e
  `forced-colors`; temas claro/escuro pelas variáveis existentes.
- Acessibilidade: anel é decorativo (`aria-hidden`); o `progressbar`
  com `aria-valuenow/valuetext` e o anúncio de início/fim seguem como
  fonte para leitor de tela. Sem nova dependência nem animação de layout.

Homologação interativa/alto contraste ao vivo seguem pendentes e
declaradas; captura headless não é homologação nem captura de README.

## DESK-74 — prova de acessibilidade do anel (resíduo da revisão do PR #4)

Auditoria da base DESK-73: os 4 testes originais do anel conferiam
tokens em qualquer lugar do HTML (passariam mesmo sem as regras do
anel). A DESK-74 escopa a prova ao bloco CSS do anel e ao
comportamento real de `renderCollectionProgress` (fixture Node),
em `tests/test_desktop_anel_luminoso.py` (4 → 11 testes):

- `prefers-reduced-motion`, efeitos estático e pausa param a órbita
  e a transição do arco; a órbita só anima em `loading` com efeitos
  completo/equilibrado (nunca em concluído/parcial/falha).
- `forced-colors` (alto contraste do Windows): trilha `CanvasText`,
  arco `Highlight` sem brilho, ponto e contagem `CanvasText`, sem
  `forced-color-adjust` e sem cor fixa. **Defeito real corrigido:**
  a órbita seguia girando em `forced-colors`; agora
  `animation:none !important`. `prefers-contrast:more` também
  remove brilho e giro do anel.
- Temas claro/escuro: o anel não usa cor fixa; variáveis finais da
  cascata definidas nos dois temas, contraste WCAG calculado dos
  tokens — arco (acento/sucesso/âmbar/vermelho) ≥ 3:1 contra
  `surface`/`bg` e contagem `done/14` ≥ 4,5:1. A trilha é decorativa
  (`color-mix` com transparência) e não é declarada ≥ 3:1.
- ARIA: anel decorativo `aria-hidden` sem foco/papel/rótulo;
  `progressbar` (0–14, `valuetext` "X de 14 itens verificados") e
  anúncio `role=status` só em transição de fase são a fonte para
  leitor de tela; status visual fora da árvore acessível.
- Progresso honesto: contagem, `stroke-dashoffset` e ARIA derivam
  só dos itens respondidos (0/14 → 14/14, reset, parcial, falha e
  terminal em 5/14), sem percentual nem score; cor de resultado
  (ok/atenção/crítico) só ao concluir.

Limite honesto: isto é prova de contrato/comportamento em fixture e
contraste calculado de tokens — **não** é homologação interativa.
Narrator, alto contraste ao vivo, DPI e temas na janela real seguem
pendentes, como já declarado acima.
