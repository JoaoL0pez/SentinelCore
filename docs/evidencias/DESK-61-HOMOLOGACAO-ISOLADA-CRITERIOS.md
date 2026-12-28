# DESK-61 — desenho e critérios de homologação isolada (somente desenho)

Este documento é **somente desenho e critérios**. Nenhum código de
ação real foi criado, nenhuma tarefa foi criada e nenhum gate foi
aberto neste bloco. A execução futura depende dos gates nomeados
abaixo, um a um.

## Objetivo

Homologar, em ambiente isolado e descartável, o ciclo completo das
ações que hoje só têm evidência em fixtures: manutenção agendada
(somente relatório), histórico local de ações e os caminhos de
criar/conferir/remover artefatos do próprio aplicativo — sem tocar
arquivos pessoais, sem ação destrutiva real e sem elevar privilégio
além do gate específico.

## Ambiente isolado

- **Conta de usuário descartável** do Windows, criada só para a
  homologação, sem arquivos pessoais, sem sincronização e sem
  credenciais reais; removida ao final (perfil incluído) somente com
  o gate de remoção abaixo.
- Alternativa preferível quando disponível: VM descartável com
  snapshot, restaurada ao final em vez de apagar perfil.
- Build exato identificado por commit + SHA-256 dos assets; árvore
  limpa; validação não elevada 5/5 na base exata antes de começar.
- Rede desligada ou restrita ao necessário; nenhum envio de dados,
  nenhum feed/reputação real durante a homologação.

## Roteiro criar / conferir / remover

1. **Criar**: na conta descartável, ativar a manutenção agendada
   somente relatório (diária ou semanal) pelo aplicativo, com o
   consentimento normal da interface.
2. **Conferir**: verificar a tarefa registrada (nome, gatilho,
   comando e usuário) por leitura; disparar uma execução manual da
   tarefa e conferir que ela gera apenas o relatório local esperado,
   sem limpar, mover, quarentenar, reparar ou excluir nada.
3. **Histórico mínimo**: conferir que o histórico local registrou
   somente os eventos do roteiro (ativação, execução do relatório,
   desativação), sem conteúdo de arquivos pessoais — na conta
   descartável não há nenhum.
4. **Remover**: desativar a manutenção pelo aplicativo e conferir
   que a tarefa some; apagar o relatório e o histórico gerados pelo
   roteiro pelos caminhos do próprio aplicativo quando existirem.
5. **Repetir o ciclo uma segunda vez** para provar idempotência
   (criar de novo não duplica tarefa; remover de novo não falha).

## Retenção curta e apagar fácil

- Artefatos da homologação (relatórios, histórico, capturas e logs)
  ficam só na conta/VM descartável, com retenção máxima de 7 dias
  após o veredito, salvo o relatório de evidência preservado fora da
  máquina (sem dados pessoais).
- Apagar é um passo do roteiro, não um favor: cada artefato criado
  tem o caminho de remoção nomeado antes de ser criado, e a
  conferência final lista o que restou (esperado: nada além do
  aplicativo instalado, se a instalação fizer parte do roteiro).

## Gates nomeados (nenhum aberto neste bloco)

| Gate | O que autoriza | Quem autoriza |
|---|---|---|
| G1 conta descartável | criar a conta/VM de homologação | Dev |
| G2 tarefa real | criar a tarefa agendada real na conta descartável | Dev |
| G3 execução da tarefa | disparar a tarefa manualmente uma vez | Dev |
| G4 remoção | remover tarefa, artefatos e conta/perfil ou restaurar snapshot | Dev |
| G5 elevação | qualquer passo que peça UAC/admin (fora do roteiro padrão) | Dev, específico |
| G6 publicação | publicar release/tag/estável a partir da homologação | Dev |

Sem o gate correspondente, o passo não acontece: desenho aprovado
não é execução autorizada, e homologação em fixture não é
homologação em conta real.

## Critérios de aceite do roteiro futuro

- Tarefa criada exatamente como o aplicativo declara (nome, gatilho,
  comando, usuário sem elevação), conferida por leitura independente.
- Execução gera só relatório; nenhuma mutação fora dos artefatos do
  próprio aplicativo na conta descartável.
- Histórico mínimo confere com o roteiro, evento a evento.
- Remoção completa conferida; segunda volta do ciclo idempotente.
- Relatório de evidência com commit, hashes, capturas e o que não
  foi executado; veredito de revisão cruzada antes de declarar a
  homologação fechada.
