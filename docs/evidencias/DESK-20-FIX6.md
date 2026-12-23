# DESK-20-FIX6 — Corretivo da fixture de detecção ativa com ação desconhecida (candidato)

Base: cópia pós-DESK-20-FIX5 (snapshot local `e819c95`, candidata não
formalizada). Origem: relatório de validação Windows
`validacao/validacao-desk20fix5.json` (notebook, HEAD reconstruído
`0f6fbf2` pós-DESK-20-FIX5) — 30/31 etapas aprovadas, 1 falhou
(`desktop_read_tests`), 0 bloqueadas; PowerShell 325 e Python 719/719
aprovados, testes C# executados (877 casos PASS) até o caso 18/25 do
`SecurityInspectionFlowTests`, que abortou a suíte com
`FAIL: active history detection alerts summary coverage never complete unknown action`;
os casos C# posteriores não executaram. Nenhum comportamento alterado
neste corretivo: nenhuma alteração em código de produção, só teste
C#, teste Python e documentação.

## Diagnóstico: fixture, não produção

- O caso declarava, pelo padrão do helper `History()`, fonte
  `consultada` contendo item `detectada` com acao desconhecida
  (`AcaoDefender == "desconhecida"`, sucesso não confirmado).
- O coletor real (`ReadDefenderHistory.Collect`) nunca produz esse
  snapshot: estado desconhecido, acao desconhecida ou sucesso ausente
  marcam a fonte `parcial` com motivo
  `linhas-invalidas-ou-catalogo-parcial`, mantendo o item descrito.
- A regra de coerência (`HistoryConsistent`) exige que fonte
  `consultada` contenha só itens totalmente conhecidos
  (`HistoryItemKnown`); o snapshot impossível era rebaixado pelo fluxo
  para `parcial`/`historico-inconsistente-nao-exibido` com itens
  ocultos, então o alerta do item nunca aparecia. A regra está correta
  e não foi relaxada: desconhecido nunca vira fato completo.

## Correção

- Fixture corrigida para declarar a fonte que o coletor produz:
  `parcial` com motivo `linhas-invalidas-ou-catalogo-parcial`, item
  ativo com acao desconhecida mantido e exibido como alerta com
  orientação para a Segurança do Windows, histórico descrito com
  "acao anterior nao informada" e "sucesso nao confirmado".
- Contagem coerente com a apresentação: 2 alerta(s) de historico —
  o item ativo/desconhecido mais a fonte parcial não confirmada
  (`HistoryAlertCount` soma 1 por fonte não consultada, e `AlertLines`
  emite as duas linhas). Cobertura efetiva permanece `parcial`, nunca
  completa, como o rótulo do caso exige.

## Não executado

Compilação C#/WPF, testes C# e validação Windows integral não
executadas nesta entrega (Linux, sem SDK .NET); a prova é a
revalidação Windows sobre a base exata, incluindo os casos C#
posteriores ao 18/25 que ainda não executaram. Sem homologação real
declarada, nenhum gate aberto.
