# DESK-57 — histórico/exportação de ações e manutenção agendada somente relatório

Base: `7e0601d` (DESK-56, documentação sobre a RC5 `2e7899c`),
árvore limpa conferida no notebook antes do bloco.

## Auditoria do existente (sem duplicar)

- O histórico existente (`PortableHistory`) cobre só ciclos de
  monitoramento da sessão (até 20 resumos, JSON escolhido), não ações.
- Ações ficavam dispersas: manifestos de quarentena, logs de reparos
  guiados e relatório da varredura agendada, sem visão/exportação única.
- Agendamento existente é só a varredura antivírus (DESK-32/54),
  somente relatório. Não havia manutenção agendada.

## O que foi implementado

- `ActionHistory`: registro local auditável em
  `%LOCALAPPDATA%\SentinelCore\historico-acoes.jsonl` (últimos 1.000
  eventos / 1 MiB, categorias fechadas: limpeza, quarentena, reparo,
  varredura, manutenção agendada). Registra limpeza profunda/sistema e
  desfazer, restauração/exclusão permanente/retenção de quarentena,
  reparos guiados, agendamento/remoção da varredura, varredura agendada
  executada, quarentena do tempo real consentida e manutenção agendada.
  Registrar é melhor esforço e nunca bloqueia a ação consentida.
- Central avançada, seção 8: ver últimos 50 eventos e exportar JSON ou
  CSV para arquivo novo escolhido pelo usuário (nunca sobrescreve,
  unidade local fixa, CSV com proteção contra injeção de fórmula).
- `ScheduledMaintenance`: manutenção agendada opcional, desligada por
  padrão, diária/semanal em tarefa limitada sem elevação
  (`--manutencao-agendada`). Gera só relatório local
  (`ultima-manutencao-agendada.json`) com estimativas de limpeza
  profunda/sistema e resumo da quarentena, mais entrada no histórico.
  Botões para ativar, desativar e gerar relatório agora na seção 8.

## Limites honestos

- Histórico é registro local não autenticado: processos do mesmo
  usuário podem editá-lo, linhas inválidas são contadas e ignoradas, e
  ausência de item não prova que a ação não ocorreu. Detalhes podem
  conter nomes/caminhos; a exportação avisa para revisar antes de
  compartilhar. Nada é enviado para fora do computador.
- Manutenção agendada nunca limpa, move, quarentena, repara, desativa
  ou exclui automaticamente. Estimativas têm os limites das análises
  existentes; Lixeira e Windows.old seguem somente relatório. Agir
  exige confirmação posterior no aplicativo.
- Configuração ausente ou inválida significa desligado, nunca um
  agendamento implícito.

## Testes e homologação

- 16 testes novos (`ActionHistoryTests`, ledger do validador
  atualizado): append/load, linhas inválidas, sanitização, exportação
  JSON/CSV, não sobrescrever, extensão recusada, desligado por padrão,
  config inválida cai para desligado, argumentos da tarefa limitados,
  relatório somente estimativa com arquivo fixture intacto.
- Homologação em fixtures descartáveis (`--desk57-homolog`), sessão
  não elevada via `runas /trustlevel:0x20000`: 9/9 — histórico das
  quatro categorias, exportação JSON/CSV, recusa de sobrescrever,
  relatório de manutenção com estimativa e arquivo intacto, registro
  no histórico, desligado por padrão e tarefa limitada. Nenhum arquivo
  pessoal foi alvo, nenhuma tarefa real foi criada e nenhuma limpeza,
  quarentena ou reparo real foi executado na homologação.
- Validação Windows integral não elevada 5/5 na base exata commitada,
  com relatório preservado fora do repositório.

## Não executado / pendente

- Homologação visual da seção 8 não executada neste bloco.
- Feedback visual do Dev (formas de luz/LED no fundo e diálogos
  simples no tema do SentinelCore em vez de janela branca) fica para o
  DESK-58 imediatamente após, com capturas de homologação, para não
  misturar consentimentos/diálogos com este bloco bounded.
- Release/estável não publicados neste bloco; assets RC6 preparados
  fora do repositório, binários não assinados.
