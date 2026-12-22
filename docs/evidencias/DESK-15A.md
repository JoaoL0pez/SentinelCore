# DESK-15A — Elegibilidade e plano de inicialização somente leitura

Base: main pós-DESK-14 (`f25137d`). Candidato; sem homologação declarada.

- Classificação fechada sobre o snapshot existente: elegível apenas
  `origem=user`, estado conhecido (`habilitado`/`desabilitado`) e fonte
  `consultada`. Máquina (`origem-maquina`), desconhecido
  (`estado-desconhecido`) e fonte parcial/indisponível são inelegíveis com
  motivo explícito e ação `nenhuma`.
- Plano somente leitura: itens fechados (nome, origem, estado atual, ação
  proposta desabilitar/reabilitar), contagens antes por fonte/estado,
  seleção inicialmente vazia, limites 1–32, duplicados e inelegíveis
  rejeitados.
- Nenhuma escrita, nenhuma recomendação automática do que desativar,
  nenhuma promessa de desempenho; `OPT-STARTUP` aponta para o plano real.
  Produção sem ação neste bloco.
- Ledger C# novo de 10 casos; validador 807 → 818 linhas nativas.
- Testes Linux e previsão Windows na nota de entrega; C#/PowerShell não
  executados no Linux.
