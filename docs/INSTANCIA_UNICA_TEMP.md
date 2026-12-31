# DESK-68 — Instância única e temporários imprevisíveis (AUD-15)

Frente de estabilização da matriz v5 (`ARC-005`, P1, AUD-15: "Sem
instância única e temp fixo"), sobre a base DESK-67. Candidato, não
publicado; revisão cruzada e homologação interativa pendentes.

## Instância única da janela principal

- Abrir o SentinelCore de novo (atalho, menu Iniciar, duplo clique)
  não cria uma segunda janela: a nova abertura sinaliza a janela
  existente, que volta do minimizado e vem para a frente, e o
  processo novo encerra com código 0.
- A guarda é um mutex nomeado `Local\SentinelCore-UI-v1` (por sessão
  do usuário) segurado pela vida do processo, mais um evento nomeado
  de ativação. Mutex abandonado por queda do processo anterior é
  adquirido normalmente — o app nunca fica travado por instância
  morta. Se os objetos nomeados não puderem ser criados, o app abre
  sem a guarda (como antes), nunca deixa de abrir por causa dela.
- O sinal de ativação não carrega dado nenhum e não autoriza nada: um
  processo do mesmo usuário na mesma sessão pode, no máximo, trazer
  a janela para a frente.
- Fora da guarda, de propósito: helpers elevados de catálogo fechado,
  varredura/manutenção agendadas, agente de tempo real e a janela de
  análise `--analisar` (menu de contexto) — são processos de
  finalidade distinta e bloquear a análise perderia a pasta pedida.
  A recusa de abrir elevado continua antes da guarda.
- Motivo: duas janelas operando ao mesmo tempo sobre a mesma
  quarentena, backup e histórico geravam corrida e estado divergente
  entre as telas.

## Temporários de escrita

- Os três últimos temporários de nome fixo (`destino + ".tmp"`) —
  exclusões do antivírus, preferências de aviso de atualização e
  âncora anti-replay do atualizador — passaram para
  `AtomicTextFile.WriteAllText`: temporário com nome GUID no mesmo
  diretório, criado com `CREATE_NEW` (nunca usa nem sobrescreve
  arquivo plantado com o nome previsível), flush em disco e move por
  cima; falha remove o temporário. Escritas concorrentes usam
  temporários distintos e o destino final é sempre um conteúdo
  inteiro, nunca mistura.
- Os demais temporários da produção já usavam GUID e não mudaram.

## Limites honestos

- A guarda é por sessão: outro usuário logado na mesma máquina abre
  a própria janela (com os próprios dados por usuário). A janela de
  análise `--analisar` pode coexistir com a principal — declarado,
  não é instância única total.
- A âncora do atualizador continua leitura-confere-escreve sem trava
  entre processos; o temporário imprevisível elimina a colisão de
  nome, não torna a sequência transacional. A monotonicidade segue
  conferida na leitura.
- Homologação interativa (abrir duas vezes, minimizado, bandeja,
  foco) não executada; testes são de contrato e de fixture.
