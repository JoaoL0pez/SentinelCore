# DESK-20-FIX2 — Corretivo de compilação dos testes e do console do validador (candidato)

Base: cópia pós-DESK-20B (snapshot local `6047185`, candidata não
formalizada; corretivo iniciado sobre o pós-DESK-20A `858c36c` e
rebaseado sobre o 20B para aplicar na cópia atual). Origem: relatório de validação Windows
`validacao/validacao-desk20fix1.json` (notebook, HEAD reconstruído
`6e86043` pós-DESK-20-FIX1) — 29/31 etapas aprovadas, 1 falhou
(`service_lab_build`), 1 bloqueada (`desktop_read_tests`); testes C#
não executados. Nenhum comportamento alterado neste corretivo.

## Correções

- CS0549/CS0509/CS0115 `StartupSessionTests.cs`: `FixtureStore` era
  `sealed` mas declarava `WriteApproval` virtual e `BlockingStore`
  derivava dela com override — removido apenas o `sealed` da classe
  base de teste; `BlockingStore` continua `sealed`, virtual/override e
  a semântica de bloqueio dos casos de Dispose/concorrência inalterados.
- `UnicodeEncodeError` no validador: após gravar o relatório, imprimir
  o motivo da falha (saída capturada decodificada com
  `errors="replace"`, contendo U+FFFD) quebrava num console Windows
  cp1252, mascarando o código de saída. Novo `safe_print` em
  `tools/validar_projeto.py` substitui só no console os caracteres não
  codificáveis na codificação do fluxo (viram `?`); o relatório JSON
  integral preserva o texto completo e os códigos de saída
  (0 aprovado, 1 falhou, 2 bloqueado) não mudam.

## Não executado

Compilação C#/WPF, testes C# e validação Windows integral não
executadas nesta entrega (Linux, sem SDK .NET); a prova é a
revalidação Windows sobre a base exata. Sem homologação real
declarada, nenhum gate aberto.
