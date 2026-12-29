# UX-2 — Limpar/Otimizar/Reparar na janela única (atrás de flag)

Estado: contrato de apresentação preparado, **desligada por padrão**, sem
mudança de comportamento e sem página virando padrão antes de homologação
interativa (teclado, Narrator, temas claro/escuro/alto contraste,
1280×800 e 820×600, DPI 100–200%).

## Escopo

Apresentação integrada de `limpar`, `otimizar` e `reparar` na janela
principal, uma ação principal por etapa e no máximo 3 cliques até a ação
e 5 até o consentimento. A página pede; o host prepara o plano a partir
dos catálogos fechados existentes, recalcula o resumo exato e executa
pelas mesmas regras de negócio/controladores atuais (limpeza reversível
em quarentena com desfazer, otimização de inicialização reversível,
reparos guiados de catálogo fechado). Nenhuma regra nova nasce aqui.

## Contrato de segurança

- O renderer nunca autoriza: nenhum caminho, script, comando, argumento,
  nome de categoria ou flag "confirmado" vem da página; seleção só por
  IDs opacos emitidos pelo host, de uso único e com expiração.
- **Consentimento sempre nativo**, com resumo recalculado pelo host e
  padrão seguro (Enter nunca confirma ação destrutiva); UAC somente onde
  o fluxo atual já exige (limpeza do sistema, reparo elevado). A página
  integrada nunca substitui, pré-responde ou enfraquece esse consentimento.
- Preparar → consentimento nativo → executar é one-shot: confirmação
  pendente de uso único, expirável e vinculada a geração+digest; troca de
  página/seleção ou expiração invalida; seleção restaurada nunca restaura
  autorização.
- Resultado estruturado honesto: parcial/recusado/cancelado declarados com
  contagens e motivo, sem `ex.Message` cru e sem sucesso por ausência de
  erro. Tamanho desconhecido é explícito, nunca promessa de espaço liberado.
- Navegar não cancela análise; execução irreversível bloqueia navegação;
  cancelamento idempotente. Truncamento declarado (máx. 200 itens).
- Flag `SENTINELCORE_UX_JANELA_UNICA` por página habilita só apresentação;
  janela antiga permanece como rollback por um ciclo, mesma regra de
  negócio nas duas apresentações.

## Critérios de fechamento

Validação Windows 5/5 na base exata, capturas antes/depois nos temas e
resoluções acima, foco/aria conferidos, consentimento nativo provado com
resumo exato, revisão cruzada sem bloqueador. Sem isso, UX-2 não integra
na main nem vira padrão.
