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
- `ObserveAll(consent, refresh, progress, token)` consome a sessão uma única
  vez, exige consentimento e observação fresca de política a cada passo,
  adquire a reserva nativa, reobserva cada alvo sequencialmente, reporta
  progresso por alvo e para em bloqueio/cancelamento sem retry. Nenhum
  resultado de observação autoriza ou executa exclusão.
- `ExecuteFixture(...)` existe somente no executável de testes
  (`SENTINELCORE_EXECUTOR_FIXTURE`) e delega à disposição no mesmo handle já
  homologada em fixtures descartáveis.
- `TryOpenProduction(consent, token)` é a única entrada prevista para o
  chamador de produção (DESK-14B) e recusa sempre enquanto
  `MaintenanceAuthority.LoadProduction()` for nulo. Não há fallback para
  política de fixture, consentimento em cache ou lista de alvos do renderer.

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
`ReadReport`, `MaintenanceWindow`, dashboard (rótulo, contagem, barra),
tendências (estado conhecido não adverso) e overview. O legado PowerShell
mantém `ok`/`aviso` para não alterar o score histórico; a barra legada já
ficava âmbar a partir de 70%.

## Critérios de homologação (Windows, DESK-14D)

1. Validação consolidada aprovada com o novo ledger DESK-14A (8 testes C#).
2. RAM em 74/75/84/85% exibe Sem alerta/Elevado/Elevado/Atenção no dashboard
   e no diagnóstico, sem alerta novo na central.
3. Sessão de fixture observa e dispõe somente slots descartáveis criados
   para o teste; recusa, revogação e cancelamento preservam todos os arquivos.
4. Entrada de produção continua recusada sem autoridade provisionada.
5. Regressão desktop e critérios funcionais declarados pelo mantenedor,
   com relatório integral e manifesto do checkpoint.
