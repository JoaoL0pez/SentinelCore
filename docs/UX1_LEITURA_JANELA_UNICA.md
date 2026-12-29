# UX-1 — Páginas de leitura na janela única (atrás de flag)

Estado: contrato de apresentação preparado, **desligada por padrão**, sem
mudança de comportamento e sem página virando padrão antes de homologação
interativa (teclado, Narrator, temas claro/escuro/alto contraste,
1280×800 e 820×600, DPI 100–200%).

## Escopo

Somente leitura integrada para `diagnostico`, `historico` e `espaco`:
o host coleta e formata cada valor; a página apenas apresenta o snapshot.
Nenhuma ação, seleção, consentimento ou execução nasce nesta etapa —
Limpar/Otimizar/Reparar são UX-2, com consentimento nativo preservado.

## Contrato

- Snapshot com geração e schema v2; geração nova substitui, nunca mescla
  linhas antigas.
- Desconhecido explícito e contado à parte; nunca exibido como saudável.
- Truncamento declarado com contagens (máx. 200 itens exibidos,
  total disponível sempre presente).
- Detalhe expansível só por ID opaco emitido pelo host; nenhum caminho,
  comando ou argumento vem da página. Sem `ex.Message` cru na superfície.
- Flag `SENTINELCORE_UX_JANELA_UNICA` por página habilita só apresentação;
  janela antiga permanece como rollback por um ciclo, mesma regra de
  negócio nas duas apresentações.

## Critérios de fechamento

Validação Windows 5/5 na base exata, capturas antes/depois nos temas e
resoluções acima, foco/aria conferidos, revisão cruzada sem bloqueador.
Sem isso, UX-1 não integra na main nem vira padrão.
