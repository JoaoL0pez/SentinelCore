# DESK-14 — Limpeza inteligente funcional

Bloco funcional aprovado pelo mantenedor em 22/12/2026, sobre `main` em
`1b4681c67260d18cd4b7c2b76372e7cb957dd9c9` (checkpoint DESK-13Y/Z, Alpha de
uso pessoal). A validação de 1.668 testes/31/31 etapas/12/12 critérios foi
registrada na base pré-merge `da9e042`; integrado não é sinônimo de validado
nem de autorizado para execução real. A limpeza efetiva continua bloqueada.

## Desenho A–D

| Sub-bloco | Entrega | Reaproveita | Gate de saída |
|---|---|---|---|
| DESK-14A | Integração política + executor | `MaintenanceAuthority` (política assinada), `MaintenancePolicySource`, `MaintenanceNativeAdmission` (reserva), `MaintenanceBoundReview` (seleção física vinculada e disposição de fixture), `MaintenanceRootGuard`, `MaintenancePrincipal` | Composição fechada testável; produção recusada |
| DESK-14B | Interface de confirmação e execução seletiva | Análise somente leitura DESK-13B/C/D, revisão visual DESK-13G/Z, `MaintenanceWindow` | Confirmação explícita única; nenhum alvo sem seleção |
| DESK-14C | Progresso, cancelamento e resultados | Costura `ObserveAll` com progresso por alvo de DESK-14A, resultados DESK-13J | Cancelamento cooperativo; indeterminado interrompe sem retry |
| DESK-14D | Homologação integrada e regressão | `tools/validar_projeto.py`, manifesto de validação, evidências | Validação consolidada Windows + critérios funcionais declarados |

## DESK-14A — o que foi composto

`MaintenanceCleanupSession` é a composição fechada, sem laboratório novo:

- `Prepare(root, names, principal, policy, token)` delega à revisão
  vinculada existente: seleção física fechada (até 32 alvos/64 MiB, primeiro
  nível, aliases/duplicatas/ausentes recusados), política assinada fresca e
  identidade do token próprio.
- `ObserveAll(confirmation, refresh, progress, token)` consome a sessão uma
  única vez, exige confirmação vinculada (sessão, digest da seleção com
  identidade da raiz/nomes/bytes, principal, escopo CurrentUser, validade
  curta de até 2 min, uso único) e observação fresca de política a cada
  passo, adquire a reserva nativa, reobserva cada alvo sequencialmente,
  reporta progresso por alvo e para em bloqueio/cancelamento sem retry.
  Cancelamento é sempre resultado estruturado (nunca exceção) e
  `ObservedBytes` conta somente alvos `Observed`, com `TargetBytes` por alvo
  para reconciliação parcial no 14C. Progresso é chamado fora do lock da
  sessão; o callback pode cancelar/dispor, não pode reentrar na sessão e, se
  lançar, o resultado é `Blocked` preservando os bytes já observados.
  `Dispose` é sincronizado e idempotente. Nenhum resultado de observação
  autoriza ou executa exclusão.
- `ExecuteFixture(...)` existe somente no executável de testes
  (`SENTINELCORE_EXECUTOR_FIXTURE`) e delega à disposição no mesmo handle já
  homologada em fixtures descartáveis.
- `TryOpenProduction(token)` é a única entrada prevista para o chamador de
  produção (DESK-14B) e recusa sempre enquanto
  `MaintenanceAuthority.LoadProduction()` for nulo. Não há fallback para
  política de fixture, consentimento em cache ou lista de alvos do renderer.
  Escopos distintos: a autoridade assinada é provisionada na máquina
  (LocalMachine/HKLM), mas o escopo de limpeza que ela pode autorizar é
  somente `TemporaryScope.CurrentUser`; autoridade de máquina nunca amplia
  o escopo dos alvos por si só.
- Sessão é one-shot por segurança: qualquer apresentação de confirmação
  (válida, estrangeira ou expirada), recusa, bloqueio, cancelamento ou
  conclusão consome a sessão. O fluxo do 14B, diante de qualquer resultado
  que não seja a execução confirmada, reprepara a seleção e pede nova
  confirmação — nunca reusa sessão nem confirmação.

## O que falta para a limpeza efetiva (não fingir conclusão)

1. Provisionamento protegido da autoridade em máquina real homologado
   (DESK-13Y preparou o provisionador; publicação real não executada).
2. Estado durável antirrollback (piso de geração) e leitura administrativa
   real da política homologados.
3. Vínculo da seleção visual (DESK-13Z) à sessão, com confirmação única na
   interface (DESK-14B) e resultados/progresso na UI (DESK-14C).
4. Homologação integrada em ambiente autorizado, primeiro com slots
   descartáveis criados para o teste, nunca arquivos pessoais preexistentes
   (DESK-14D). Sem VM descartável hoje: máquina principal da Alpha e segunda
   máquina pessoal, com autorização específica por ensaio.

## RAM "elevado" (75–84%)

Uso cotidiano de 77% aparecia como "Sem alerta" porque só ≥85% alertava.
Novo estado informativo `elevado` para RAM entre 75% e 84%: não é alerta,
não entra na central de alertas, não penaliza score e não mascara
`atencao`/`critico`. ≥85% continua `atencao`; CPU e disco inalterados.
Consumidores atualizados: `MachineMetricRules`, `ReadDiagnosis`,
`ReadReport` (Schema 1 carrega `elevado` sem quebra de schema),
`MaintenanceWindow`, dashboard (rótulo "Elevado (sem alerta)", classe CSS
`elevated` consistente em tiles, tags, barras e temas; grade de resumo com
5 colunas), tendências (estado conhecido não adverso; transição para
`elevado` é qualificada, nunca "resolvido") e overview (classe própria
`t-elevado`, sem aparência de aviso). Cobertura parcial continua exibida à
parte e não é mascarada pelo estado elevado, nem o mascara. Divergência
registrada: o legado PowerShell mantém `ok`/`aviso` e só alerta a partir de
85% para não alterar o score histórico; a barra legada já ficava âmbar a
partir de 70%. Desktop e legado divergem de propósito até decisão de
unificação.

## Critérios de homologação (Windows, DESK-14D)

1. Validação consolidada aprovada com o novo ledger DESK-14A (13 testes C#
   após o corretivo 01). A previsão de 1.676 testes do candidato original
   (1.681 com o corretivo 01: 325 PowerShell, 660 Python, 696 C#) só vira
   resultado com o relatório integral da base exata aplicada; previsão não
   é evidência nem homologação.
2. RAM em 74/75/84/85% exibe Sem alerta/Elevado/Elevado/Atenção no dashboard
   e no diagnóstico, sem alerta novo na central.
3. Sessão de fixture observa e dispõe somente slots descartáveis criados
   para o teste; recusa, revogação e cancelamento preservam todos os arquivos.
4. Entrada de produção continua recusada sem autoridade provisionada.
5. Regressão desktop e critérios funcionais declarados pelo mantenedor,
   com relatório integral e manifesto do checkpoint.

## DESK-14B — interface de confirmação e execução seletiva (mergeado)

Sobre a `main` pós-merge do 14A (`164103e`, validação Windows 31/31,
1.681 testes reais, revisão cruzada sem bloqueador; homologação funcional
não executada e limpeza real bloqueada):

- `MaintenanceCleanupFlow` (sem WPF) é a máquina de estados fechada
  `Idle → Selected → Prepared → AwaitingConfirmation → Running →
  Completed | Blocked | Cancelled | Refused | Expired | Unavailable`.
  A `MaintenanceWindow` apenas renderiza: seleção inicial vazia, sem
  pré-marcação; botão "Preparar limpeza da seleção" só com seleção
  elegível (1–32 itens, primeiro nível, somente usuário atual, até
  64 MiB), com limites visíveis e explicação quando fora da elegibilidade.
- Confirmação opaca: emitida só pelo gesto explícito na UI, guardada em
  campo privado do fluxo, nunca exibida/serializada/logada nem enviada ao
  renderer (sem digest, sem identificador de sessão, sem expiração
  absoluta copiável — só contagem regressiva relativa). Nunca clonada nem
  reemitida com nova validade: o prazo do painel (≤ 2 min) é fixado ao
  abrir a confirmação e o gesto vincula a confirmação ao tempo restante.
- Recusa, fechar a janela/painel e timeout significam não executar e
  descartam a sessão; qualquer desfecho que não seja conclusão exige
  repreparar + reconfirmar com sessão nova. Mudança de seleção invalida
  preparação e confirmação pendentes.
- Execução somente do subconjunto confirmado, pela reobservação vinculada
  `ObserveAll` com progresso simples (x de N, bytes observados);
  reconciliação de resultados é do 14C. Exceções na fronteira do fluxo
  viram estado fechado `Blocked` preservando bytes já observados, sem
  detalhe interno na UI. Dono único do Dispose: a sessão é disposta uma
  vez, após a tarefa terminar; fechar durante a execução só cancela, e
  callbacks de geração antiga são ignorados.
- Produção continua recusada: `TryOpenProduction` nulo sem
  provisionamento/antirrollback homologados, sem fallback; a UI cai em
  `Unavailable` com texto honesto e sem painel de confirmação sobre
  sessão inexistente. Escopo CurrentUser nunca é ampliado pela autoridade
  LocalMachine. Fixtures descartáveis só nos testes; nenhum alvo pessoal.
- Ledgers novos: fluxo 12 casos e confirmação isolada 8 casos (estrangeira
  com tamanho distinto, digest, principal, escopo Windows, expirada,
  reusada, teto de validade, total exato), sem inflar o ledger 13/13 do
  14A. Previsão Windows: 716 C# e 664 Python, total previsto 1.705
  (325 PowerShell + 664 Python + 716 C#), 31 etapas — previsão, não
  resultado; só o relatório integral da base exata confirma. Sem
  homologação declarada no 14B (é do 14D).

## DESK-14C — progresso, cancelamento e resultados (mergeado)

Sobre a `main` pós-merge do 14B (`9de29d2`, validação Windows 31/31,
1.705 testes reais, revisão cruzada sem bloqueador; homologação funcional
não executada e limpeza real bloqueada):

- Progresso monotônico por alvo (barra + x de N + bytes
  observados/confirmados), nunca bytes "liberados": produção recusada não
  promete espaço recuperado.
- Resultado reconciliado em contagem e bytes (total = observados +
  bloqueados + cancelados + pendentes), por alvo, com parcial nunca
  apresentado como conclusão e indeterminado interrompendo sem retry.
- Cancelamento determinístico antes/durante/depois; fechar a janela só
  cancela e aguarda a tarefa terminar.
- Follow-ups do 14B: defeito distinguido de bloqueio, Dispose com
  desfecho determinístico, Prepare assíncrono, perda de foco recusa
  confirmação, docs atualizadas. Opacidade só fluxo/UI e RAM/ReadReport
  textual seguem registrados para antes de produção.
- Ledger novo de 12 casos. Mergeado na `main` em `5acf0ef` após
  validação Windows integral 31/31 (progresso 12/12, relatório
  SHA-256 `647331ca9dae2c6426e7d45f85c78019d5f6a69f49e75bf71d58e594152cdcd0`)
  e revisão cruzada sem bloqueador. Homologação visual separada, no
  14D. Ver `docs/evidencias/DESK-14C.md`.

## DESK-14D — homologação integrada e regressão (candidato)

Consolidação documental e checklist de aceite do bloco completo
(14A+14B+14C), sem alteração de código de produção e sem abrir gate:
A homologável com fixtures, B gates de produção fora da homologação,
C regressão obrigatória com contagens/ledgers, D aceite com
declaração limitada "fluxo com fixtures e produção recusada" — nunca
limpeza real homologada. Homologação visual (temas/larguras) separada
e não declarada sem inspeção. Ver `docs/evidencias/DESK-14D.md`.
