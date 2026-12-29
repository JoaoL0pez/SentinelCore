# DESK-63 — Progresso da verificação e logo viva (28/12/2026)

Pedido do Dev ao ver o Dashboard: a faixa “Verificação do PC” parecia
estática durante a análise; a logo da sidebar estava “meio sem graça”.
Base: DESK-60 `939eca1` sobre RC6 `11c3b45`. Sem push/release.

## Desenho

- **Progresso honesto**: a barra LED integrada à faixa preenche conforme
  os itens das 14 regras cujo grupo já respondeu (básico 3, ambiente 5,
  segurança 3, rede 3). Grupo recebido conta mesmo quando o item é
  desconhecido — a barra mede itens verificados, não itens saudáveis.
  Nenhum percentual é inventado por tempo; dentro de um ciclo a contagem
  é monotônica e nova coleta zera para 0 de 14.
- Texto simples durante a análise: “Analisando seu PC… X de 14 itens”,
  com brilho em movimento somente enquanto há item pendente. Ao fim:
  “Verificação concluída.”, “Verificação parcial — alguns itens não
  responderam.” (barra âmbar) ou “Não foi possível verificar agora.”
  (barra vermelha), sem animação residual. Se o ciclo terminar com
  itens ainda pendentes, a faixa fecha como parcial com a barra na
  contagem real, sem fingir conclusão.
- Botões “Verificar agora” ficam desabilitados com rótulo
  “Verificando…” e spinner discreto durante a análise; ao fim o rótulo
  volta e quem reabilita é o host nativo (`page_actions`), nunca a
  página — nenhum clique duplicado e nenhuma semântica de coleta muda.
- **Logo viva, mesma marca**: respiração lenta do núcleo/halo e
  varredura de luz discreta pelo escudo e pela borda da placa em
  intervalos longos (só `opacity`/`transform`/`stroke-dashoffset`, sem
  animar layout nem filtro novo). Durante a análise o pulso fica um
  pouco mais presente; ao concluir, um único pulso suave e volta ao
  repouso. A cor da logo não afirma proteção nem saúde do PC — o estado
  só muda o ritmo do movimento. Geometria placa/escudo/núcleo/detalhe
  idêntica ao asset `Assets/sentinelcore.svg` (teste de marca confere).

## Acessibilidade e efeitos

- `role="progressbar"` com `aria-valuemin/max/now/text`
  (“X de 14 itens verificados”), `aria-busy` na faixa e nos botões.
- O texto visível com a contagem é `aria-hidden`; o anúncio para leitor
  de tela (`role="status"`) muda só no início e no fim, sem anunciar
  cada incremento. Estado final não depende só de cor (texto muda).
- Efeitos: `full` = completo discreto; `balanced` = só núcleo/halo mais
  lento, sem varredura; `static`/desempenho = sem animação.
  `prefers-reduced-motion` e aba oculta (`data-paused`) param tudo;
  `forced-colors`/alto contraste remove halo/varredura/brilho e usa
  cores do sistema (`Highlight`/`CanvasText`), forma legível.
- Temas claro/escuro e layout 820×600 preservados (faixa compacta na
  altura baixa). Cards “Verificando…” não ganharam skeleton: prioridade
  foi faixa + botão, sem prejudicar leitura.

## Testes e limites

- Novo `tests/test_desktop_progresso_verificacao.py` (6 testes):
  estrutura/ARIA, progresso derivado dos itens sem timer, animação só
  enquanto pendente, botão ocupado/restaurado, logo nos três modos de
  efeitos e comportamento executado em Node com a função real extraída
  (inicial 0, monotônico 3→8→11→14, conclusão, reset, parcial, falha,
  terminal parcial 5/14, anúncio contido).
- `tests/test_desktop_brand.py` atualizado: geometria da marca no
  painel idêntica ao asset fonte, com classes do efeito vivo.
- Suíte Python local completa executada (ver nota de entrega do patch).
- **Não validado**: build/testes C#, validação Windows 5/5, captura
  headless (sem navegador utilizável no ambiente Linux de preparo;
  fixture reproduzível em `validacao/desk63/`) e homologação
  interativa. Captura estática, quando feita, não prova o movimento.
- Próximo passo: validar no Windows junto do DESK-60 (e integrar com o
  DESK-62), capturar analisando/parcial/concluído e logo em repouso e
  analisando, e só então empacotar/publicar com o fluxo já autorizado.
