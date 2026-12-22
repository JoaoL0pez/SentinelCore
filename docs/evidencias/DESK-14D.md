# DESK-14D — Homologação integrada e regressão (candidato)

Base: `main` pós-merge do DESK-14C em `5acf0ef` (commit `935ed99`,
validação Windows integral 31/31 etapas, progresso 12/12, relatório
SHA-256 `647331ca9dae2c6426e7d45f85c78019d5f6a69f49e75bf71d58e594152cdcd0`,
revisão cruzada sem bloqueador). Sub-blocos anteriores: 14A mergeado em
`164103e` (31/31, 1.681 testes reais) e 14B mergeado em `9de29d2`
(31/31, 1.705 testes reais), ambos com revisão cruzada sem bloqueador.

Este sub-bloco é consolidação documental e checklist de aceite. Nenhum
código de produção é alterado; nenhum gate é aberto.

## A — Homologável com fixtures (fluxo com fixtures e produção recusada)

- [x] 14A: sessão de limpeza vinculada one-shot, confirmação
  vinculada/expirável, cancelamento estruturado preservando bytes,
  Dispose sincronizado/idempotente, disposição somente de fixtures
  descartáveis no ReadTests (ledger 13/13 na validação do 14A).
- [x] 14B: seleção inicial vazia sem pré-marcação, limites visíveis
  (1–32, CurrentUser, ≤64 MiB), confirmação opaca só por gesto da UI
  sem clonagem com nova validade, recusa/fechar/timeout sem executar,
  repreparar + reconfirmar, execução só do subconjunto confirmado
  (ledgers fluxo 12/12 e confirmação 8/8 na validação do 14B).
- [x] 14C: progresso monotônico por alvo, bytes
  observados/confirmados nunca "liberados", resultado reconciliado em
  contagem e bytes, parcial nunca como conclusão, indeterminado
  interrompe sem retry, cancelamento determinístico
  antes/durante/depois, fechar janela só cancela e aguarda
  (ledger progresso 12/12 na validação do 14C).
- [x] RAM "elevado" 75–84% informativo, sem alerta nem penalidade de
  score; ≥85% continua atenção; fronteiras 74/75/84/85 cobertas por
  teste (DESK-03B) e consumidores consistentes (dashboard, overview,
  tendências, ReadReport Schema 1).
- [x] Produção recusada/`Unavailable` honesto sem fallback em todo o
  fluxo: sem painel de confirmação sobre sessão inexistente, sem
  promessa de espaço recuperado, escopo CurrentUser nunca ampliado
  pela autoridade LocalMachine.
- [ ] UI temas/larguras: homologação visual separada, não executada
  nesta consolidação; requer inspeção visual no Windows (temas
  claro/escuro/alto contraste e larguras) antes de qualquer
  declaração visual. Não declarada aqui.

## B — Fora da homologação (gates de produção, nunca declarar)

- Provisionamento protegido da autoridade em máquina real (publicação
  no Registro não executada).
- Estado durável antirrollback (piso de geração) e leitura
  administrativa real da política homologados.
- Limpeza real / remoção de dados preexistentes: bloqueada, sem
  autorização; nenhum alvo pessoal foi usado em testes.
- Opacidade da confirmação em nível de assembly (hoje só fluxo/UI).
- RAM/ReadReport com leitura real homologada (hoje cobertura textual
  e de fixtures).
- Defeito de callback ainda pode cair em `Blocked` sem `Defect=true`
  em caminho residual registrado; snapshot ao vivo só marca
  observados. Follow-ups pré-produção registrados.
- Publicação, push, release, licenciamento e assinatura: gates do
  mantenedor, fora deste bloco.

## C — Regressão obrigatória

- Validações integrais Windows já registradas por sub-bloco, cada uma
  na base exata: 14A 31/31 (1.681 testes), 14B 31/31 (1.705 testes),
  14C 31/31 (progresso 12/12, relatório com hash acima).
- Ledgers C# do bloco: sessão 13, fluxo 12, confirmação 8, progresso
  12; validador exige ledger nativo completo (807 linhas) na execução
  corrente.
- Testes reais desta consolidação (Linux, 22/12/2026): Python
  666/666 OK; fixtures JS 6/6 OK; `node --check` dashboard/overview
  OK; `tools/build.py --check` BUILD_CHECK_OK.
- Não executado aqui: C# e PowerShell (sem SDK/pwsh no Linux);
  validação Windows integral do 14D pendente na base exata aplicada,
  em terminal não elevado. Previsão Windows: 1.719 testes
  (325 PowerShell + 666 Python + 728 C#), 31 etapas — previsão, não
  resultado (consolidação só documental, sem mudança de contagens).

## D — Aceite (declaração limitada)

Declaração permitida após validação Windows integral do 14D e revisão
cruzada sem bloqueador: **"fluxo com fixtures e produção recusada"**
homologado no escopo do DESK-14 (14A+14B+14C integrados).

Nunca declarar: limpeza real homologada, produção liberada,
homologação visual sem inspeção, ou qualquer item da seção B.

## Riscos sem VM descartável

Sem VM descartável hoje (máquina principal da Alpha e segunda máquina
pessoal). Mitigações vigentes: branch dedicada por bloco, validação
não elevada, somente fixtures/slots descartáveis criados para o
teste, nenhum arquivo pessoal preexistente como alvo, produção
recusada sem fallback e merge reversível registrado. Risco residual:
validação compartilha a máquina de uso diário; ensaio de produção
exige autorização específica e, preferencialmente, ambiente isolado.
