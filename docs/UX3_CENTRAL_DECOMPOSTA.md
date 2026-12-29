# UX-3 — Central avançada decomposta na janela única (atrás de flag)

Estado: contrato de apresentação preparado, **desligada por padrão**, sem
mudança de comportamento e sem página virando padrão antes de homologação
interativa (teclado, Narrator, temas claro/escuro/alto contraste,
1280×800 e 820×600, DPI 100–200%).

## Escopo

A janela-depósito "Central avançada" é decomposta em destinos nomeados
integrados à janela principal, um por seção, sem sobrar balde genérico:

| Página | Título | Contrato |
|---|---|---|
| `limpar` | Limpar | UX-2 ação (preparar → consentimento nativo → executar) |
| `espaco` | Espaço | UX-1 leitura (snapshot do host, só exibição) |
| `otimizar` | Otimizar | UX-2 ação |
| `reparar` | Reparar | UX-2 ação |
| `historico` | Histórico | UX-1 leitura |
| `agendamentos` | Agendamentos | definição do host, somente relatório |

Uma ação principal por etapa, no máximo 3 cliques até a ação e 5 até o
consentimento. A página pede; o host prepara o plano a partir dos
catálogos fechados existentes, recalcula o resumo exato e executa pelas
mesmas regras de negócio/controladores atuais (limpeza reversível em
quarentena com desfazer, análise de espaço somente revisão, otimização
de inicialização reversível, reparos guiados de catálogo fechado,
histórico local, manutenção agendada somente relatório). Nenhuma regra
nova nasce aqui. Exclusões e quarentena/retenção seguem no plano
(UX-4a/UX-4b) e não voltam para um depósito.

## Contrato de segurança

- O renderer nunca autoriza: nenhum caminho, script, comando, argumento,
  nome de categoria, nome de tarefa ou flag "confirmado" vem da página;
  seleção só por IDs opacos emitidos pelo host, de uso único e com
  expiração.
- **Consentimento sempre nativo** para tudo que muda a máquina — limpar,
  otimizar, reparar e criar/remover agendamento — com resumo recalculado
  pelo host e padrão seguro (Enter nunca confirma ação destrutiva); UAC
  somente onde o fluxo atual já exige (limpeza do sistema, reparo
  elevado). Páginas de leitura nunca mutam e nunca pedem consentimento.
- Agendamento é somente relatório, desligado por padrão: nunca limpa,
  move, coloca em quarentena, repara ou apaga automaticamente, e a
  página integrada não consegue transformá-lo em ação automática.
  Próxima execução é explícita; desconhecida nunca vira promessa, e
  agendamento desligado não tem próxima execução inventada.
- Preparar → consentimento nativo → executar é one-shot: confirmação
  pendente de uso único, expirável e vinculada a geração+digest; troca de
  página/seleção ou expiração invalida; seleção restaurada nunca restaura
  autorização.
- Resultado estruturado honesto: parcial/recusado/cancelado declarados com
  contagens e motivo, sem `ex.Message` cru e sem sucesso por ausência de
  erro.
- Navegar não cancela análise; execução irreversível bloqueia navegação;
  cancelamento idempotente.
- Flag `SENTINELCORE_UX_JANELA_UNICA` por página habilita só apresentação;
  janela antiga permanece como rollback por um ciclo, mesma regra de
  negócio nas duas apresentações.

## Critérios de fechamento

Validação Windows 5/5 na base exata, capturas antes/depois nos temas e
resoluções acima, foco/aria conferidos, consentimento nativo provado com
resumo exato (inclusive criar/remover agendamento), revisão cruzada sem
bloqueador. Sem isso, UX-3 não integra na main nem vira padrão.
