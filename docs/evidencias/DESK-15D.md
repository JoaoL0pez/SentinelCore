# DESK-15D — Homologação integrada limitada e regressão (candidato)

Base: candidato DESK-15C sobre 15B+01/15A. Produção `Unavailable` sem
fallback; escrita real em registro continua gate. Nenhum gate aberto.

## Ressalvas obrigatórias da revisão 15C incorporadas

- Resumo de confirmação por item: painel mostra nome, estado atual e
  ação proposta (desabilitar/reabilitar) de cada item selecionado
  (`ConfirmationSummaryLines`), não só os nomes.
- Desfazer com painel confirmado próprio: abrir o painel não executa,
  recusar mantém o Desfazer disponível, `Undo()` sem painel confirmado
  recusa sem tocar a sessão; resumo por item aplicado com estado
  original a restaurar (`UndoSummaryLines`).
- Aviso ao perder Desfazer: mudar seleção ou plano após aplicar descarta
  a sessão e a UI mostra aviso explícito de que o Desfazer não está
  mais disponível (`UndoLostWarning`), nunca perda silenciosa.
- Dispose durante execução com teste: store bloqueante, Dispose
  concorrente durante `RunConfirmed` sela o fluxo, resultado reconcilia,
  sem Desfazer após Dispose e fim determinístico (`WaitForRunEnd`).

## A — Homologável com fixtures (fluxo com fixtures e produção recusada)

- [x] 15A: elegibilidade somente leitura — só CurrentUser com estado
  conhecido e fonte consultada; máquina/desconhecido/parcial/duplicado
  inelegíveis com motivo; seleção vazia, 1–32, sem escrita.
- [x] 15B+01: sessão one-shot, confirmação vinculada/expirável, prova
  HKCU Run, snapshot/rollback byte a byte em fixture incluindo ausência
  original, Undo relê estado atual e bloqueia divergência, Dispose
  concorrente determinístico (ledger sessão 17 casos).
- [x] 15C: UI seletiva honesta, confirmação opaca só por gesto, recusa/
  fechar/perda de foco/timeout sem executar, subconjunto confirmado,
  progresso monotônico, contagens antes/depois de entradas apenas,
  Desfazer próprio (ledger fluxo ampliado no 15D para 18 casos).
- [x] 15D: ressalvas acima com testes no ledger de fluxo.
- [x] Produção recusada/`Unavailable` honesto em todo o fluxo, sem
  painel sobre sessão inexistente, sem recomendação automática, sem
  promessa de desempenho ou tempo de boot.
- [ ] UI temas/larguras: homologação visual separada, não executada
  nesta consolidação; requer inspeção visual no Windows (temas
  claro/escuro/alto contraste e larguras). Não declarada aqui.

## B — Fora da homologação (gates de produção, nunca declarar)

- Escrita real em registro, mesmo CurrentUser: gate, não executada.
- Entradas de máquina, serviços, processos, plano de energia e tarefas
  agendadas: fora do escopo, gates separados.
- Backup persistido validado do snapshot (hoje fixture em memória):
  pré-requisito do gate de produção.
- Recomendação automática e métricas de ganho/desempenho: não existem.
- Publicação, push, release, licenciamento e assinatura: gates do
  mantenedor, fora deste bloco.

## C — Regressão obrigatória

- Ledgers C# do bloco: plano 10, sessão 17, fluxo 18; validador exige
  ledger nativo completo (855 linhas) na execução corrente.
- Testes reais desta consolidação (Linux): ver nota de entrega
  DESK-15D (Python, fixtures JS e build check com contagens reais).
- Não executado aqui: C#/PowerShell/WPF (sem SDK no Linux); validação
  Windows integral do 15D pendente na base exata aplicada, terminal não
  elevado. Previsão Windows: 1.772 testes (325 PowerShell + 674 Python
  + 773 C#), 31 etapas — previsão, não resultado.

## D — Aceite (declaração limitada)

Declaração permitida após validação Windows integral do 15D e revisão
cruzada sem bloqueador: **"fluxo com fixtures e produção recusada"**
homologado no escopo do DESK-15 (15A+15B+01+15C+15D integrados).

Nunca declarar: escrita real homologada, produção liberada,
homologação visual sem inspeção, ganho de desempenho, ou qualquer item
da seção B. Homologação visual/funcional não executada nesta entrega.

## Riscos sem VM descartável

Sem VM descartável (máquina principal e segunda máquina pessoal).
Mitigações: branch dedicada, validação não elevada, somente fixtures
descartáveis, nenhum arquivo pessoal preexistente como alvo, produção
recusada sem fallback e merge reversível registrado. Ensaio de
produção exige autorização específica e, preferencialmente, ambiente
isolado.
