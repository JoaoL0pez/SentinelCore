# Evidência DESK-14C — progresso, cancelamento e resultados (candidato)

Base declarada: `main` pós-merge do DESK-14B em `9de29d2` (validação
Windows 31/31 etapas, 1.705 testes reais — 325 PowerShell, 664 Python,
716 C# —, relatório SHA-256
`90732cb60c6472a4d2a41878c53243f39767c88e4978155bc37173704b3056d5`,
revisão cruzada sem bloqueador, homologação funcional não executada,
limpeza real bloqueada).

## O que foi implementado

- `MaintenanceCleanupProgress.cs` (novo, sem WPF): snapshot de progresso
  e resumo reconciliado. Contagem e bytes sempre reconciliam:
  total = observados + bloqueados + cancelados + pendentes. Bytes são
  observados/confirmados lógicos, nunca "liberados" — produção continua
  recusada, então nada promete espaço recuperado. Parcial nunca é
  apresentado como conclusão; bloqueado/indeterminado interrompe sem
  retry; resultado por alvo com rótulo fechado.
- Progresso monotônico por alvo no fluxo: callbacks nunca reportam para
  trás, valores são limitados aos totais confirmados e a janela mostra
  barra de progresso + x de N + bytes observados/confirmados.
- Cancelamento determinístico antes (nada observado, sessão descartada),
  durante (bytes observados preservados, restante pendente/cancelado
  reconciliado) e depois da conclusão (não reescreve resultado concluído).
  Fechar a janela durante a execução só cancela e aguarda a tarefa; a
  janela fecha sozinha quando a tarefa termina.
- Follow-ups do 14B incorporados: defeito distinguido de bloqueio comum
  no resumo (catch-all não mascara mais), `WaitForRunEnd`/`IsDisposed`
  para desfecho determinístico do Dispose, `Prepare` assíncrono fora do
  clique, perda de foco recusa confirmação pendente (não só timeout),
  docs de estado atualizadas (14A/14B mergeados). Opacidade continua só
  de fluxo/UI (não assembly) e RAM/ReadReport segue com teste textual —
  ambos registrados para antes de produção.
- Produção recusada/`Unavailable` sem fallback; só fixtures descartáveis
  nos testes; homologação visual separada e não declarada (14D).

## Testes

- Linux (reais): Python 666/666 OK (validador 118/118, +2 testes novos
  do 14C), fixtures JS 6/6 OK, `node --check` dashboard/overview OK,
  `tools/build.py --check` OK.
- Não executado: C# e PowerShell (sem SDK/pwsh no Linux); ledger novo de
  progresso/cancelamento/resultados (12 casos) e integração WPF revisados
  por inspeção.
- Previsão Windows: 728 C# e 666 Python, total previsto 1.719
  (325 PowerShell + 666 Python + 728 C#), 31 etapas — previsão, não
  resultado; só o relatório integral da base exata confirma. Validação
  em terminal não elevado, revisão cruzada e merge só nos critérios
  aprovados. Sem homologação declarada no 14C (é do 14D).
