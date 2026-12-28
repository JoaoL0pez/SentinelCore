# DESK-60 — UX e acessibilidade (detalhe clicável, foco, contraste)

Base exata DESK-59/RC6 `11c3b45`. Responde às ressalvas da revisão
cruzada DESK-57–59: detalhe técnico só em hover (fraco para teclado e
toque), contraste/foco/alto contraste sem captura direta e UX não
fechada sem homologação interativa. Identidade luz/LED preservada;
nenhum consentimento, padrão de segurança ou ação real muda.

## O que mudou

- **Resumo simples + “Ver detalhes” clicável**: o detalhe técnico que
  vivia no título ao passar o mouse (linhas de regra do Diagnóstico/
  Segurança: id, categoria, valor medido e horário; adaptadores de
  rede: tipo e MAC) agora abre por botão “Ver detalhes”/“Ocultar
  detalhes”, com `aria-expanded` e `aria-controls`, utilizável por
  mouse, toque e teclado. O cartão principal do Dashboard ganhou o
  mesmo botão explicando o escopo da verificação. Não resta nenhum
  `row.title` de detalhe no dashboard.
- **Esc fecha o detalhe, não cancela nada**: com um detalhe aberto,
  Esc fecha, devolve o foco ao botão e não chama o host nativo, não
  cancela operação e não altera consentimento.
- **Foco visível de teclado**: anel de 3px na cor de foco + halo no
  dashboard (botões, campos, seletores) e `FocusVisualStyle` de 2px
  nas janelas nativas temáticas; botão da barra principal com borda
  de foco de 3px. Alvos principais com altura mínima de 44px
  (dashboard) e botões nativos de 36px.
- **Contraste medido (WCAG 2.x)**: razões calculadas dos pares
  principais claro/escuro (tabela abaixo, travada em teste). Texto
  normal mínimo medido 4,83:1 (exigido 4,5); UI/foco mínimo 3,15:1
  (exigido 3,0). Correção aplicada onde faltava: a linha/borda de
  controle subiu de `#39434D`/`#C9C4B8` (1,48/1,67:1) para
  `#6B7A86`/`#857D6B` (3,15–3,92:1) no dashboard e nas janelas
  nativas; texto desabilitado com opacidade maior (0,85).
- **Alto contraste sem LED competindo**: em `forced-colors:active`
  somem facetas, ambiente, feixes e brilho; superfícies e texto usam
  cores do sistema (`Canvas`/`CanvasText`/`ButtonFace`/`Highlight`/
  `GrayText`), foco em `Highlight` e animações desligadas. Nas
  janelas nativas, `SystemParameters.HighContrast` já retornava antes
  de aplicar paleta/LED/legenda — mantido e documentado. Em
  `prefers-contrast:more`, LED reduzido e sem animação.
- **Fonte maior e escala**: base do dashboard de 14px para 15px,
  textos pequenos de 11–12px para 12–13px e nova preferência
  “Tamanho do texto: Normal/Grande” em Configurações (17px de base),
  salva junto das preferências visuais (schema 2; schema 1 anterior
  migra sem perder tema/efeitos). Janelas nativas com fonte base
  mínima de 14. O zoom/escala do Windows continua valendo.
- **Layout 820×600 sem corte**: faixa até 900px de largura com menu
  de 176px, métricas em 3 colunas, ações rápidas em 2 e painéis
  empilhados; com altura até 640px, compactação adicional do menu e
  dos painéis. Conferido em captura headless 820×600 (evidência fora
  do repositório), separado da homologação interativa.

## Contraste medido

Texto normal (mínimo 4,5:1) — pares principais, razão calculada:

| Frente | Fundo | Razão |
|---|---|---|
| `#F0EEE8` | `#171B20` | 14,91 |
| `#F0EEE8` | `#22282F` | 12,81 |
| `#B7BCC2` | `#22282F` | 7,78 |
| `#B7BCC2` | `#262D35` | 7,28 |
| `#43B8A6` | `#22282F` | 6,12 |
| `#7FA8C9` | `#22282F` | 5,91 |
| `#D8A24A` | `#22282F` | 6,50 |
| `#6FBF8F` | `#22282F` | 6,74 |
| `#D97A7A` | `#22282F` | 4,97 |
| `#10201C` | `#43B8A6` | 6,94 |
| `#43EFBB`/`#FFD98A`/`#F1C16B`/`#FF8C99`/`#B3C1CE` | `#22282F` | 10,13 / 11,00 / 8,91 / 6,70 / 8,10 |
| `#20242A` | `#F3F1EC` / `#FBFAF7` | 13,81 / 14,93 |
| `#59616B` | `#F3F1EC` / `#FBFAF7` / `#E9E6DE` | 5,56 / 6,01 / 5,03 |
| `#08776D` | `#FBFAF7` | 5,20 |
| `#245F8F` | `#FBFAF7` | 6,47 |
| `#8A5A12` | `#FBFAF7` | 5,66 |
| `#2E7D4F` | `#FBFAF7` | 4,83 |
| `#A33B3B` | `#FBFAF7` | 6,20 |
| `#FFFFFF` | `#08776D` | 5,43 |
| `#08734F`/`#7A5B00`/`#885800`/`#A82A45`/`#526575` | `#F4F2ED` | 5,25 / 5,65 / 5,45 / 6,09 / 5,40 |
| `#EEF6FA` | `#0D1B28` / `#1D2F41` | 15,94 / 12,51 |
| `#F0FAFF` | `#183B50` | 11,14 |

UI, foco e texto grande (mínimo 3,0:1):

| Frente | Fundo | Razão |
|---|---|---|
| `#E5C07B` (foco escuro) | `#171B20` / `#22282F` | 10,01 / 8,61 |
| `#8A5A12` (foco claro) | `#F3F1EC` / `#FBFAF7` | 5,24 / 5,66 |
| `#6B7A86` (linha escura, corrigida) | `#22282F` / `#262D35` / `#171B20` | 3,36 / 3,15 / 3,92 |
| `#857D6B` (linha clara, corrigida) | `#FBFAF7` / `#F3F1EC` / `#F4F2ED` | 3,91 / 3,62 / 3,65 |
| `#42E8D2` (acento nativo) | `#0D1B28` | 11,38 |

A tabela completa de pares é travada por
`tests/test_desktop_ux_acessibilidade.py`, que recalcula as razões.

## Limites e não executado

- Capturas são headless sobre o dashboard renderizado pelo build,
  sem host de dados; não substituem a homologação interativa com
  dados reais nem o teste do Dev no notebook. UX não é declarada
  fechada sem essa homologação.
- Alto contraste capturado por emulação `forced-colors` no navegador
  headless; o tema de alto contraste real do Windows e leitores de
  tela não foram executados neste bloco.
- Nenhuma ação real (limpeza, quarentena, reparo, tarefa) foi
  executada; consentimentos intactos.
