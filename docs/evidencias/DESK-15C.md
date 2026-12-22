# DESK-15C — UI seletiva e medição antes/depois honesta (candidato)

Base: candidato DESK-15B + corretivo 15B-01 (sessão one-shot com
confirmação vinculada e rollback exato somente em fixture; produção
`Unavailable`, escrita real em registro continua gate).

## Entrega

- `StartupFlow.cs` (sem WPF): máquina de estados fechada espelhando o
  DESK-14B/C — seleção inicialmente vazia sem pré-marcação nem
  recomendação automática; somente itens elegíveis do plano 15A
  (CurrentUser, estado conhecido, fonte consultada), 1–32, identidade
  exata (máquina/alias/duplicado/desconhecido recusados antes de existir
  sessão); mudança de seleção/plano invalida preparação e confirmação.
- Confirmação vinculada opaca: vive só em campo privado, emitida apenas
  pelo gesto `Confirm()`, prazo fixado ao abrir o painel (≤ 2 min, sem
  clonagem com nova validade), nunca exibida/serializada/logada.
  Recusa, fechar, perda de foco e timeout significam não executar;
  repreparar + reconfirmar com sessão nova (one-shot).
- Execução somente do subconjunto confirmado via sessão 15B, progresso
  monotônico de itens aplicados, cancelamento preservando aplicados e
  reconciliando o restante (parcial nunca é conclusão), indeterminado
  sem retry automático. `Apply`/`Undo` existem somente em fixture
  (`SENTINELCORE_EXECUTOR_FIXTURE`); sem o símbolo, recusam.
- Desfazer próprio: disponível somente após execução com itens
  aplicados, one-shot, restaura byte a byte via sessão (15B-01 relê o
  estado atual e bloqueia divergência sem escrever).
- Medição honesta antes/depois: contagens por origem/estado do plano
  (antes) e derivadas somente dos itens aplicados e verificados
  (depois); após Desfazer concluído, voltam às de antes. É contagem de
  entradas apenas — sem medição de tempo de inicialização, sem promessa
  de desempenho, sem recomendação automática.
- `StartupWindow.cs`: coleta somente leitura (`ReadStartup`, sem ler
  comandos), inelegíveis visíveis desabilitados com motivo, painel de
  confirmação com prazo, progresso, resultado reconciliado, contagens
  antes/depois e botão Desfazer. Produção cai em `Unavailable` honesto
  ("escrita real em registro continua bloqueada"), sem painel de
  confirmação sobre sessão inexistente. Entrada pela seção de
  otimização da janela de manutenção.
- Produção `Unavailable` sem fallback; escrita real, entradas de
  máquina, serviços, processos, plano de energia e tarefas agendadas
  continuam gates separados. Homologação visual separada, não declarada.

## Testes

- Ledger C# novo `StartupFlowTests`: 13 casos (seleção vazia, produção
  indisponível, seleção inelegível recusada, prazo/confirmação,
  subconjunto confirmado com progresso, contagens honestas, Desfazer,
  recusa, timeout, mudança de seleção, cancelamento parcial, Dispose).
- Validador: ledger nativo 836 → 850 linhas; contagem C# 755 → 768.
- Python: 2 testes novos (ledger e fronteira sem escrita real).
- Previsão Windows: 1.766 testes (325 PowerShell + 673 Python + 768
  C#), 31 etapas — previsão, não resultado.
- Não executado: C#/PowerShell/WPF e validação Windows integral
  (ambiente Linux); homologação visual/funcional não executadas.
