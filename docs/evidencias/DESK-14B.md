# Evidência DESK-14B — interface de confirmação e execução seletiva (candidato)

Base declarada: `main` pós-merge do DESK-14A em `164103e` (validação
Windows 31/31 etapas, 1.681 testes reais — 325 PowerShell, 660 Python,
696 C# —, relatório SHA-256
`617e0551331422bbf02c159377612a037d1e87d68cf0d06b65cd24e56fc4f820`,
revisão cruzada sem bloqueador, homologação funcional não executada,
limpeza real bloqueada).

## O que foi implementado

- `MaintenanceCleanupFlow.cs` (novo, sem WPF): máquina de estados fechada
  `Idle → Selected → Prepared → AwaitingConfirmation → Running →
  Completed | Blocked | Cancelled | Refused | Expired | Unavailable`,
  costura de abertura injetável (produção: `TryOpenProduction`, sempre
  recusa hoje; testes: fixture descartável) e relógio injetável.
- Seleção inicial vazia, sem pré-marcação; limites visíveis e validados
  antes de qualquer sessão (1–32 itens, primeiro nível, somente
  `CurrentUser`, até 64 MiB, sem duplicatas nem nomes com caminho).
  Escopo Windows recusado; autoridade LocalMachine nunca amplia o escopo.
- Confirmação opaca: emitida só pelo gesto explícito da UI, em campo
  privado, nunca exibida/serializada/logada nem enviada ao renderer (sem
  digest, sem identificador de sessão, sem expiração absoluta copiável;
  só contagem regressiva relativa). Sem clonagem com nova validade: o
  prazo do painel (≤ 2 min) é fixado ao abrir e o gesto vincula a
  confirmação ao tempo restante.
- Recusa, fechar janela/painel e timeout = não executa, sessão descartada;
  repreparar + reconfirmar one-shot após qualquer desfecho que não seja
  conclusão. Mudança de seleção invalida preparação/confirmação.
- Execução só do subconjunto confirmado via `ObserveAll` (reobservação
  vinculada, progresso simples x de N/bytes; reconciliação é do 14C).
  Exceções na fronteira viram `Blocked` estruturado preservando bytes já
  observados, sem detalhe interno na UI.
- Corrida de Dispose: dono único, sessão disposta uma vez após a tarefa
  terminar; fechar durante a execução só cancela; contador de geração
  ignora callbacks antigos; progresso fora do lock, marshaled ao
  Dispatcher pela janela sem reentrar no fluxo.
- Produção recusada sem provisionamento/antirrollback homologados, sem
  fallback: UI em `Unavailable` honesto ("Execução de limpeza
  indisponível nesta versão… Nenhum arquivo foi excluído."), sem painel de
  confirmação sobre sessão inexistente e sem promessa de disponibilidade.
- Fronteira `ExecuteFixture`/`Prepare`: fluxo e janela não referenciam
  nenhum dos dois; constante `SENTINELCORE_EXECUTOR_FIXTURE` só no
  ReadTests. Somente fixtures descartáveis criadas pelos testes; nenhum
  arquivo pessoal preexistente como alvo.
- Follow-ups do merge 14A cobertos: confirmação opaca, corrida de
  Dispose, exceções estruturadas vs. defeitos, testes isolados de
  confirmação (principal/escopo/digest/tamanhos distintos), fronteira
  ExecuteFixture/Prepare, RAM/`ReadReport` (teste de compatibilidade
  `elevado` Schema 1) e validador (ledgers novos registrados).

## Testes

Novos ledgers C# (não executados no Linux, sem SDK .NET):

- `MaintenanceCleanupFlowTests` — 12 casos: seleção inicial vazia;
  produção Unavailable sem painel/fallback; subconjunto confirmado com
  bytes distintos por alvo; recusa sem executar; repreparação após
  recusa; timeout expirado; sem clonagem com nova validade; mudança de
  seleção invalida; escopo Windows/duplicatas/limites recusados;
  exceção de refresh como Blocked preservando bytes; cancelamento
  estruturado; Dispose durante execução sem deadlock/exceção.
- `MaintenanceConfirmationTests` — 8 casos isolados: estrangeira com
  tamanho de seleção distinto, digest divergente, principal divergente,
  escopo Windows, expirada consumindo a sessão, reusada, teto de
  validade clampado em 2 min, total exato de bytes distintos.
- Ledger 13/13 do DESK-14A intacto. Validador atualizado (ledgers e
  contagem de linhas 772 → 785 → 794, com `allow_previous`).

Executados de verdade no Linux (22/12/2026):

- Python: **664/664 OK** (`unittest discover`), incluindo validador
  116/116 com 4 testes novos (ledgers 14B, fronteira de fixture,
  opacidade/seleção inicial, compatibilidade RAM/ReadReport).
- JS: fixtures **6/6 OK**; `node --check` em dashboard/overview OK.
- `tools/build.py --check`: `BUILD_CHECK_OK`.

Não executado: C# e PowerShell (sem SDK/pwsh no ambiente Linux) — os
ledgers novos e a integração WPF foram revisados por inspeção. Previsão
Windows: **1.705 testes** (325 PowerShell + 664 Python + 716 C#),
31 etapas. Previsão não é resultado nem homologação; só o relatório
integral da base exata, em terminal não elevado, confirma.

## Gates e próximo passo

Produção, disposição real, provisionamento e antirrollback continuam
bloqueados; nenhum gate aberto por este bloco. Próximo: revisão cruzada
contra o plano e as ressalvas, validação Windows integral e merge
autônomo somente com todos os critérios aprovados. Homologação funcional
não declarada (DESK-14D).
