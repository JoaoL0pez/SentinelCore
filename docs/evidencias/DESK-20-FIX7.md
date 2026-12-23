# DESK-20-FIX7 — Corretivo da fixture sem página terminal vazia (candidato)

Base: cópia pós-DESK-20-FIX6 (snapshot local `6c0d21b`, candidata não
formalizada). Origem: relatório de validação Windows
`validacao/validacao-desk20fix6.json` (notebook, HEAD reconstruído
`0f42821` pós-DESK-20-FIX6) — 30/31 etapas aprovadas, 1 falhou
(`desktop_read_tests`), 0 bloqueadas; PowerShell 325 e Python 720/720
aprovados, testes C# executados (900 casos PASS) até o caso 02/12 do
`UpdateFixtureSourceTests`, que abortou a suíte com
`FAIL: sem pagina terminal vazia cobertura parcial nunca completa`;
os casos C# posteriores não executaram. Nenhum comportamento alterado
neste corretivo: nenhuma alteração em código de produção, só teste
C#, teste Python e documentação.

## Diagnóstico: fixture, não produção

- O caso montava páginas fixture de 25, 24 e 1 itens (sem página
  terminal vazia) e esperava o motivo `PaginationInvalid`
  (`paginacao-invalida-ou-sem-terminal`).
- A fonte (`UpdateFixtureSource.Collect`) detecta antes a
  instabilidade: página curta (24 < 25) seguida de página não vazia
  é snapshot instavel (`SnapshotUnstable`), mesma regra já provada
  pelo caso 7 do mesmo arquivo. A precedência está correta e não foi
  relaxada: snapshot que muda entre páginas nunca afirma cobertura.
- O ramo final sem-terminal (`PaginationInvalid` ao esgotar as
  3 páginas) é inalcançável sob os tetos atuais (25×3 páginas,
  50 entradas): terceira página não vazia ou segue página curta
  (instavel) ou estoura o limite de entradas (`SizeLimit`, caso 3);
  `PaginationInvalid` continua provado pela página acima do tamanho
  (caso 12).

## Correção

- Expectativa do caso 2 corrigida para o motivo que a regra estrita
  produz: `Complete: false` com `SnapshotUnstable`; o rótulo e a
  garantia do caso permanecem — sem pagina terminal vazia, cobertura
  parcial, nunca completa. O cenário completo com terminal na
  terceira página (25+25+[]) segue provado no mesmo caso.

## Não executado

Compilação C#/WPF, testes C# e validação Windows integral não
executadas nesta entrega (Linux, sem SDK .NET); a prova é a
revalidação Windows sobre a base exata, incluindo os casos C#
posteriores ao 02/12 que ainda não executaram. Sem homologação real
declarada, nenhum gate aberto.
