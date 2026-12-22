# DESK-14A — candidato

Base declarada pelo mantenedor: `main` em
`1b4681c67260d18cd4b7c2b76372e7cb957dd9c9`, checkpoint DESK-13Y/Z, Alpha de
uso pessoal. A validação de 1.668 testes/31/31 etapas/12/12 critérios foi
registrada na base pré-merge `da9e042` e não se transfere automaticamente ao
merge. Este candidato foi preparado sobre cópia extraída sem `.git`; não é
prova de igualdade com o checkout Windows.

## Escopo

- Metodologia de blocos funcionais incorporada a `AGENTS.md`, `ROADMAP.md`
  (seção DESK-14A–D e prioridades da beta) e `docs/FLUXO_OPERACIONAL.md`
  (seção compacta, dentro do limite do gerador de contexto).
- RAM: novo estado informativo `elevado` para 75–84% em
  `MachineMetricRules`, diagnóstico, relatório, janela de manutenção,
  dashboard (rótulo/contagem/barra), tendências e overview. ≥85% continua
  `atencao`; CPU e disco inalterados; `elevado` não alerta, não penaliza
  score e não mascara estados adversos. Legado PowerShell inalterado para
  preservar o score histórico.
- `MaintenanceCleanupSession`: composição fechada de política assinada,
  admissão/reserva nativa e revisão vinculada existentes, com progresso e
  cancelamento por alvo (`ObserveAll`) e disposição somente de fixtures
  descartáveis no ReadTests. Entrada de produção recusa sempre enquanto
  `LoadProduction()` for nulo. Ver `docs/DESK-14.md`.

## Testes executados neste ambiente (Linux, 22/12/2026)

- `python3 -m unittest discover -s tests -p 'test_*.py'`: **660 testes, OK**
  (inclui 112 do validador com o novo ledger DESK-14A e 30 de manutenção).
- Fixtures JS com Node: alertas, recorrência, investigação, postura de
  proteção, tendências e preferências visuais — todas OK.
- `python3 tools/build.py --check`: `BUILD_CHECK_OK`.

## Não executado / limitações

- Sem SDK .NET nem PowerShell Windows neste ambiente: os 8 novos casos C#
  do DESK-14A e os ajustes de fronteira de RAM estão preparados, não
  compilados nem executados aqui. Previsão Windows: 1.676 testes
  (325 PowerShell, 660 Python, 691 C#), 31 etapas — previsão, não resultado.
- Sem validação consolidada, homologação visual/funcional, provisionamento
  real, leitura administrativa real, antirrollback durável, limpeza efetiva,
  otimização ativa, rede de produto, pacote ou release.
- Nenhum arquivo pessoal preexistente foi alvo de teste; fixtures C# criam
  slots descartáveis próprios em pasta temporária.

## Critérios de homologação (Windows)

1. Aplicar o patch em branch dedicada sobre base limpa e conferir o diff.
2. Validação consolidada aprovada, com o ledger DESK-14A (8/8) no
   `desktop_read_tests` e relatório integral preservado.
3. RAM em 74/75/84/85% exibe Sem alerta/Elevado/Elevado/Atenção, sem alerta
   novo na central e sem mudança de score legado.
4. Fixtures de sessão: observação completa com progresso, recusa/revogação/
   cancelamento preservando arquivos e disposição somente dos slots criados.
5. Entrada de produção continua recusada; regressão desktop e critérios
   funcionais declarados pelo mantenedor antes de qualquer merge.
