# DESK-20-FIX5 — Corretivo da fixture de histórico truncado (candidato)

Base: cópia pós-DESK-20-FIX4 (snapshot local `f97d426`, candidata não
formalizada). Origem: relatório de validação Windows
`validacao/validacao-desk20fix4.json` (notebook, HEAD reconstruído
`2a1040b` pós-DESK-20-FIX4) — 30/31 etapas aprovadas, 1 falhou
(`desktop_read_tests`), 0 bloqueadas; PowerShell 325 e Python 718/718
aprovados, `service_lab_build` aprovado e testes C# executados (873
casos PASS) até o caso 14/25 do `SecurityInspectionFlowTests`, que
abortou a suíte com `FAIL: truncated history partial explicit limit`;
os casos C# posteriores não executaram. Nenhum comportamento alterado
neste corretivo: nenhuma alteração em código de produção, só teste
C#, teste Python e documentação.

## Correção

- Fixture incoerente em `SecurityInspectionFlowTests.cs`: o caso
  declarava histórico `parcial` com motivo `limite-de-itens` e
  `truncado: true`, mas com apenas 1 item. A regra de coerência
  (`HistoryConsistent` em `SecurityInspectionFlow.cs`) exige
  exatamente `ReadDefenderHistory.Limit` (50) itens quando truncado;
  o snapshot era rebaixado para inconsistente, os itens não eram
  exibidos como fato e a linha "Lista truncada no limite de 50 itens
  mais recentes." nunca aparecia. A regra está correta e não foi
  relaxada: truncado com menos itens que o limite é snapshot
  impossível do coletor real.
- Fixture corrigida para 50 itens determinísticos, distintos e
  ordenados do mais recente ao mais antigo dentro da janela de 30
  dias (`Enumerable.Range(0, ReadDefenderHistory.Limit)`, horários
  `now.AddHours(-(i + 1))`, nomes `Trojan:Win32/Exemplo00` a
  `Exemplo49`, severidade/estado/ação fechados conhecidos), no mesmo
  padrão já usado por `DefenderHistoryTests`. O caso passa a provar
  também a contagem exata do limite e a presença do primeiro e do
  último item na apresentação. O caso de snapshot inconsistente
  (`consultada` com truncado) permanece como está.

## Não executado

Compilação C#/WPF, testes C# e validação Windows integral não
executadas nesta entrega (Linux, sem SDK .NET); a prova é a
revalidação Windows sobre a base exata, incluindo os casos C#
posteriores ao 14/25 que ainda não executaram. Sem homologação real
declarada, nenhum gate aberto.
