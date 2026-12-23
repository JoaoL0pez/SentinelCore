# DESK-20-FIX8 — Corretivo do ledger DESK-16B do validador (candidato)

Base: cópia pós-DESK-20-FIX7 (snapshot local `3ac2423`, candidata não
formalizada). Origem: relatório de validação Windows
`validacao/validacao-desk20fix7.json` (notebook, HEAD reconstruído
`c9bb44e` pós-DESK-20-FIX7) — 30/31 etapas aprovadas, 1 falhou
(`desktop_read_tests`), 0 bloqueadas; PowerShell 325 e Python 721/721
aprovados e todos os 921 casos C# executaram com PASS
(`desktop_read_tests` saiu com código 0 e stderr vazio), mas a etapa
foi marcada `falhou` pelo ledger do validador.
Nenhum comportamento alterado neste corretivo: nenhuma alteração em
código de produção,
só o ledger do validador, a fixture Python correspondente, teste
Python e documentação.

## Diagnóstico: ledger, não código nem testes

- A saída real do bloco DESK-16B (`RepairSessionTests.cs`) são
  15 casos impressos como `PASS: i/15` seguidos do resumo
  `DESK-16B repair session fixture: 15 tests passed.` — conferido no
  relatório Windows e na fonte C# (`++n:00}/15`).
- O ledger em `tools/validar_projeto.py` (`native_read_tests_ok`,
  bloco DESK-16B) esperava as mesmas 15 linhas com denominador 18
  (`PASS: i/18`), desencontro que reprovava a etapa mesmo com a
  suíte C# inteira verde. A fixture Python `native_output` repetia o
  mesmo denominador errado, por isso os testes Linux não pegaram.
- Auditoria dos demais blocos do ledger (denominador × resumo
  `N tests passed`): o DESK-16B era o único desencontro real.

## Correção

- Denominador 18 corrigido para 15 no bloco DESK-16B do ledger e na
  fixture `native_output`; rótulos, contagem de linhas, resumo e
  offsets inalterados. O ledger continua estrito: saída com `/18`
  nesse bloco segue recusada (provado no teste novo).

## Não executado

Compilação C#/WPF, testes C# e validação Windows integral não
executadas nesta entrega (Linux, sem SDK .NET); a prova é a
revalidação Windows sobre a base exata. Sem homologação real
declarada, nenhum gate aberto.
