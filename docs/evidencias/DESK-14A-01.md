# DESK-14A corretivo 01 — candidato (revisão cruzada)

Patch incremental sobre o estado pós-DESK-14A (base `main` em
`1b4681c67260d18cd4b7c2b76372e7cb957dd9c9` + DESK-14A). Direção e gates do
DESK-14A foram aprovados na revisão cruzada; merge ainda não. Este corretivo
incorpora os 8 pontos da revisão da sessão e as 7 correções de RAM, e volta
para nova revisão cruzada antes de qualquer merge. Produção continua
bloqueada (`LoadProduction()` nulo); nenhuma limpeza efetiva.

## Sessão (pontos 1–8)

1. Cancelamento sempre estruturado: `ObserveAll` nunca lança
   `OperationCanceledException`; teste ajustado (antes esperava exceção).
2. Bytes sem ambiguidade: `TargetBytes` por alvo e `ObservedBytes` contando
   somente alvos `Observed`; cancelamento/bloqueio no meio preservam os
   bytes já confirmados (antes retornava 0).
3. Sessão one-shot mantida por segurança; repreparo + reconfirmação
   documentados como fluxo do 14B em `docs/DESK-14.md`.
4. Consentimento `bool` substituído por `CleanupConfirmation` vinculada e
   expirável: sessão, digest da seleção (identidade da raiz, nomes, bytes),
   principal, escopo `CurrentUser`, validade de até 2 min, uso único.
   Confirmação estrangeira/expirada/reusada é recusada e consome a sessão.
5. Fronteiras de `Prepare` reforçadas em teste: seleção vazia, alias,
   duplicata, ausente, subpasta, nome vazio, 33 alvos, política nula e
   principal divergente.
6. Progresso chamado fora do lock da sessão, com contrato de callback
   documentado (pode cancelar/dispor; não reentra; exceção vira `Blocked`
   preservando bytes). `Dispose` sincronizado e idempotente.
7. Limpeza da fixture: sessões dispostas pelos `using` e guarda da raiz
   liberada explicitamente antes de apagar a árvore temporária.
   Verificação no Windows continua pendente.
8. `AGENTS.md` só com metodologia permanente (checkpoint removido para
   `docs/ESTADO_ATUAL.md`/evidências); distinção escopo de limpeza
   `CurrentUser` vs autoridade provisionada na máquina (LocalMachine/HKLM)
   esclarecida em `ROADMAP.md` e `docs/DESK-14.md`.

Ledger C# do DESK-14A: 8 → 13 casos; validador atualizado (labels, total de
linhas do ledger nativo 767 → 772, contagem C# prevista 691 → 696).

## RAM 75/85 (correções 1–7)

1. Overview: "Elevado (sem alerta)" com classe própria `t-elevado`
   (informativa), não mais `t-aviso`.
2. Grade de resumo: 5 colunas para 5 tiles (3 em ≤1100px; 2 em ≤760px com
   último tile ocupando a linha).
3. Cobertura parcial exibida à parte, sem mascarar nem ser mascarada pelo
   estado elevado (teste de `Evaluate(null, 77, 20)` =
   parcial + elevado).
4. Tendência: transição adverso→elevado é `clearedElevated` com texto
   qualificado ("uso ainda elevado (sem alerta)"), nunca "resolvido";
   `cleared` só para retorno a `saudavel`.
5. Teste explícito de que `elevado` não é `atencao`/`critico` (sem alerta
   nem penalidade de score nos consumidores desktop) e divergência com o
   legado PowerShell registrada (legado só alerta ≥85%, score histórico
   preservado).
6. `ReadReport` Schema 1 carrega `elevado` sem quebra (teste com relatório
   Schema 1, regra RAM-001 `elevado`/77 e JSON contendo o estado).
7. Mapeamento JS `elevado` → classe CSS `elevated` consistente em tiles,
   tags, barras e temas claro/escuro; rótulo unificado "Elevado (sem
   alerta)".

## Testes executados neste ambiente (Linux, 22/12/2026)

- `python3 -m unittest discover -s tests -p 'test_*.py'`: **660 testes, OK**
  (inclui 112 do validador com o novo ledger de 13 casos/696 C# previstos).
- Fixtures JS com Node (alertas, recorrência, investigação, postura,
  tendências, preferências visuais): todas OK; `node --check` em
  `dashboard.js` e `overview.js`: OK.
- `python3 tools/build.py` regenerou `StationCare.ps1` (classe `t-elevado`
  em `src/ui.html`); `python3 tools/build.py --check`: `BUILD_CHECK_OK`.

## Não executado / limitações

- Sem SDK .NET nem PowerShell Windows neste ambiente: os 13 casos C# do
  DESK-14A, os ajustes em `MachineMetricRulesTests` e a ordem de limpeza da
  fixture estão preparados e revisados por inspeção, não compilados nem
  executados aqui.
- Previsão Windows após o corretivo: **1.681 testes** (325 PowerShell,
  660 Python, 696 C#), 31 etapas. A previsão anterior de 1.676 só viraria
  resultado com o relatório integral da base exata; o mesmo vale para
  1.681 — previsão não é resultado, evidência nem homologação.
- Sem validação consolidada, homologação visual/funcional, provisionamento
  real, leitura administrativa real, antirrollback durável, limpeza
  efetiva, otimização ativa, rede de produto, pacote ou release.
- Nenhum arquivo pessoal preexistente foi alvo de teste.

## Checklist de regressão 14D (incorporado)

1. Aplicar DESK-14A + corretivo 01 em branch dedicada sobre base limpa e
   conferir o diff completo antes de validar.
2. Validação consolidada Windows aprovada na base exata aplicada, com
   relatório integral preservado; só então a contagem prevista (1.681)
   pode ser citada como resultado, com SHA-256 do relatório.
3. Ledger DESK-14A 13/13 no `desktop_read_tests`, incluindo confirmação
   estrangeira/expirada recusada, cancelamento estruturado, bytes parciais
   preservados e dispose idempotente.
4. RAM em 74/75/84/85% exibe Sem alerta/Elevado (sem alerta)/Elevado
   (sem alerta)/Atenção no dashboard, overview e diagnóstico, sem alerta
   novo na central, sem penalidade de score e sem mudança no legado.
5. Grade de resumo com 5 tiles sem quebra 4+1; cobertura parcial visível
   junto ao estado elevado; tendência adverso→elevado qualificada.
6. Fixtures de sessão: observação completa com progresso, recusa,
   revogação e cancelamento preservando arquivos; disposição somente dos
   slots descartáveis criados para o teste; limpeza da árvore temporária
   sem erro de handle aberto.
7. Entrada de produção continua recusada sem autoridade provisionada;
   regressão desktop e critérios funcionais declarados pelo mantenedor
   antes de qualquer merge ou declaração de homologação.
