# UX-4a — Quarentena integrada na janela única (atrás de flag)

Estado: contrato de apresentação preparado, **desligada por padrão**, sem
mudança de comportamento e sem página virando padrão antes de homologação
interativa (teclado, Narrator, temas claro/escuro/alto contraste,
1280×800 e 820×600, DPI 100–200%). A janela antiga de quarentena
gerenciável permanece como rollback por um ciclo, com a mesma regra de
negócio nas duas apresentações.

## Escopo

A página `quarentena` (Quarentena) integra à janela principal a
quarentena gerenciável existente: itens do antivírus, da limpeza do
usuário e da limpeza do sistema, com as três ações já existentes e
nenhuma regra nova:

| Ação | Contrato |
|---|---|
| Restaurar | desfazer consentido existente; item do antivírus avisa que pode trazer de volta arquivo perigoso (só falso positivo confirmado); sistema mantém o UAC atual |
| Excluir permanentemente | irreversível, consentimento nativo quantificado (itens + bytes), identidade reconferida pelo gerenciador atual (SHA-256 no antivírus, só arquivos do manifesto na limpeza) |
| Retenção 30+ dias | prévia do host (itens, bytes, idade) e só então consentimento nativo; idade desconhecida nunca conta como antiga |

Uma ação principal por etapa, no máximo 3 cliques até a ação e 5 até o
consentimento. A página pede; o host lista a quarentena, prepara o
plano, recalcula o resumo exato e executa pelas mesmas regras e
controladores atuais (quarentena gerenciável DESK-53, retenção DESK-54,
desfazer do antivírus/limpeza/profunda/sistema). Exclusões do antivírus
seguem no plano (UX-4b) e não voltam para um depósito.

## Contrato de segurança

- O renderer nunca autoriza: nenhum caminho, id de sessão, script,
  comando, argumento, idade de retenção ou flag "confirmado" vem da
  página; seleção só por IDs opacos emitidos pelo host, de uso único e
  com expiração. O caminho de origem é detalhe de exibição formatado
  pelo host, nunca entrada.
- **Consentimento sempre nativo** para restaurar, excluir
  permanentemente e aplicar a retenção, com resumo quantificado
  recalculado pelo host e padrão seguro (Enter nunca confirma); UAC
  somente onde o fluxo atual já exige (desfazer da quarentena do
  sistema). Exclusão permanente nunca eleva a partir desta superfície:
  sessão do sistema protegida que não puder ser excluída sem elevação é
  declarada recusada ou parcial, nunca contornada.
- Exclusão permanente é irreversível e nunca acontece por padrão, ao
  abrir a página ou só pela idade. Retenção é prévia + consentimento
  explícito; sem candidatos, nenhum consentimento é oferecido.
- Preparar → consentimento nativo → executar é one-shot: confirmação
  pendente de uso único, expirável e vinculada a geração+digest; troca
  de página/seleção ou expiração invalida; seleção restaurada nunca
  restaura autorização.
- Resultado estruturado honesto: parcial/recusado/cancelado declarados
  com contagens e motivo, sem `ex.Message` cru e sem sucesso por
  ausência de erro; item recusado ou parcial continua em quarentena e é
  declarado assim. Truncamento da lista e teto de listagem do
  gerenciador são declarados com contagens; item além do teto é
  desconhecido, nunca exibido como ausente. Idade desconhecida é
  explícita e contada à parte.
- Quarentena no mesmo disco não libera espaço até a exclusão
  permanente, e a página nunca promete o contrário.
- Navegar não cancela listagem em andamento; execução irreversível
  bloqueia navegação; cancelamento idempotente.
- Flag `SENTINELCORE_UX_JANELA_UNICA` por página habilita só
  apresentação; nunca relaxa consentimento, validação ou autorização.

## Critérios de fechamento

Validação Windows 5/5 na base exata, capturas antes/depois nos temas e
resoluções acima, foco/aria conferidos, consentimento nativo provado
com resumo quantificado exato (restaurar, excluir e retenção, inclusive
padrão seguro e item do sistema), revisão cruzada sem bloqueador. Sem
isso, UX-4a não integra na main nem vira padrão. Push/merge somente
após revisão cruzada de UX-3 e UX-4a sem bloqueador.
