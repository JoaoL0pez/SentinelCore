# DESK-16D — Homologação integrada limitada e regressão (candidato)

Base: candidato DESK-16C sobre 16B/16A+01/16A, cópia pós-DESK-15D
(snapshot local `dcd0c66`, base candidata não formalizada, **não
validada no Windows**, sem reconciliação com HEAD canônico). Produção
`Unavailable` sem fallback; execução real de reparo continua gate
pós-16D, item a item. Nenhum gate aberto nesta consolidação
documental/regressão; nenhum código de produção alterado.

## A — Homologável com fixtures (fluxo com fixtures e produção recusada)

- [x] 16A+01: elegibilidade somente leitura — catálogo fechado
  spooler/áudio/Explorer, identidade exata, estados e tipos de
  inicialização fechados (desabilitado nunca elegível), snapshot
  ≤ 2 min, seleção vazia 1–3, sem escrita/execução (ledger plano
  16 casos).
- [x] 16B: sessão one-shot em fixture, confirmação vinculada/expirável,
  snapshot exato, identidade Explorer completa, dependências ou
  ausência declarada, verificação por releitura, Desfazer de serviço
  com verificação de estado atual, Explorer sem Desfazer exato,
  Dispose determinístico (ledger sessão 15 casos).
- [x] 16C: UI seletiva honesta pela Central de Soluções Rápidas,
  seleção vazia, inelegíveis com motivo, confirmação vinculada com
  resumo ação/estado/avisos/dependências, progresso monotônico,
  resultado antes/depois sem alegação de correção, Desfazer com painel
  confirmado, demais cartões indisponíveis com motivo (ledger fluxo
  17 casos).
- [x] Produção recusada/`Unavailable` honesto em todo o fluxo, sem
  painel sobre sessão inexistente, sem recomendação automática, sem
  promessa de correção ou de causa comprovada.
- [x] Sem coletor de estado: catálogo inelegível `nao-observado`,
  ausência de dados nunca vira elegibilidade.
- [ ] UI temas/larguras: homologação visual separada, não executada
  nesta consolidação; requer inspeção visual no Windows (temas
  claro/escuro/alto contraste e larguras). Não declarada aqui.

## B — Fora da homologação (gates, nunca declarar)

- Execução real de qualquer reparo (iniciar/reiniciar serviço ou
  Explorer), mesmo spooler: gate pós-16D, item a item, com autorização
  específica, snapshot persistido validado e homologação própria.
- **Coletor somente leitura de estado** (serviços/processo, tipo de
  inicialização, dependências, identidade Explorer): pré-requisito
  registrado para elegibilidade real futura; sem ele, o fluxo real
  permanece inelegível `nao-observado`. Coletor não autoriza execução.
- Defender/Windows Update (rede + administrativo), DNS (irreversível),
  horário (sem Desfazer honesto), serviços fora do catálogo, alteração
  de tipo de inicialização, parada definitiva, SFC/DISM, reset de
  rede: fora do escopo, gates separados.
- Recomendação automática a partir de alerta e alegação de correção:
  não existem.
- Publicação, push, release, licenciamento e assinatura: gates do
  mantenedor, fora deste bloco.

## C — Regressão obrigatória

- Ledgers C# do bloco: plano 16, sessão 15, fluxo 17; validador exige
  ledger nativo completo (906 linhas) na execução corrente.
- Testes reais desta consolidação (Linux): ver nota de entrega
  DESK-16D (Python, fixtures JS e build check com contagens reais).
- Não executado aqui: C#/PowerShell/WPF (sem SDK no Linux); validação
  Windows integral do conjunto DESK-16 pendente na base exata aplicada,
  terminal não elevado. Previsão Windows: 1.826 testes (325 PowerShell
  + 680 Python + 821 C#), 31 etapas — previsão, não resultado.

## D — Aceite (declaração limitada)

Declaração permitida após validação Windows integral do conjunto
DESK-16 e revisão cruzada sem bloqueador: **"fluxo com fixtures, produção recusada e sem coletor de estado"** homologado no escopo do
DESK-16 (16A+01+16B+16C+16D integrados).

Nunca declarar: reparo real homologado, produção liberada,
elegibilidade real sem coletor, homologação visual sem inspeção,
correção/causa comprovada, ou qualquer item da seção B. Homologação
visual/funcional não executada nesta entrega.

## Riscos sem VM descartável

Sem VM descartável (máquina principal e segunda máquina pessoal).
Mitigações: branch dedicada, validação não elevada, somente fixtures
descartáveis, nenhum arquivo pessoal preexistente como alvo, produção
recusada sem fallback e merge reversível registrado. Ensaio de
produção exige autorização específica e, preferencialmente, ambiente
isolado.
