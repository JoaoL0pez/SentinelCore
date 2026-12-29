# UX-4b — Antivírus integrado na janela única (atrás de flag)

Estado: contrato de apresentação preparado, **desligada por padrão**, sem
mudança de comportamento e sem página virando padrão antes de homologação
interativa (teclado, Narrator, temas claro/escuro/alto contraste,
1280×800 e 820×600, DPI 100–200%). A janela antiga do antivírus
permanece como rollback por um ciclo, com a mesma regra de negócio nas
duas apresentações. Quarentena gerenciável segue UX-4a e backup segue
UX-4c; nada volta para um depósito.

## Escopo

A página `antivirus` (Antivírus) integra à janela principal as ações já
existentes, nenhuma regra nova:

| Ação | Contrato |
|---|---|
| Verificar arquivos / pasta | seletor nativo, varredura somente leitura com limites atuais (pasta 2.048 arquivos) |
| Varredura do sistema | escolhida, com limites atuais (20.000 arquivos / 500.000 entradas), progresso honesto e cancelamento |
| Quarentena dos sinalizados / processo ativo | consentimento nativo quantificado, padrão seguro, reversível pelo desfazer existente |
| Monitorar Downloads / tempo real / varredura agendada | opcionais e desligados por padrão; ligar exige consentimento nativo, desligar nunca exige |
| Feed de assinaturas | só por gesto, assinado e fail-closed; inválido não muda nada |
| Reputação de rede | só por gesto e só o SHA-256 sai da máquina |
| Exclusões | expiram em 30 dias, hash preferido, caminho avisa que pode esconder malware, nunca renovam em silêncio |

Uma ação principal por etapa, no máximo 3 cliques até a ação e 5 até o
consentimento. A página pede; o host seleciona, prepara o plano,
recalcula o resumo exato e executa pelas mesmas regras e controladores
atuais.

## Contrato de segurança

- O renderer nunca autoriza: nenhum caminho, id de processo, URL, hash,
  script, comando, argumento ou flag "confirmado" vem da página;
  arquivos e pastas vêm de seletores nativos e achados só por IDs
  opacos emitidos pelo host, de uso único e com expiração. Nome e
  caminho exibidos são detalhe formatado pelo host, nunca entrada.
- **Consentimento sempre nativo** para quarentena, processo ativo,
  ligar monitor/agendamento, feed, reputação e exclusões, com resumo
  recalculado pelo host e padrão seguro (Enter nunca confirma).
  Nenhuma ação desta superfície eleva; UAC só onde o fluxo atual já
  exige, fora desta página.
- Estado honesto: **Protegido** só quando todos os sinais coletados
  concordam; sinal adverso do Defender, monitor que o usuário ligou e
  está desligado, ou qualquer desconhecido vira **Atenção necessária**
  ou desconhecido explícito, nunca saudável por ausência de dado. Sem
  sinais não é limpo nem seguro; hash conhecido não é seguro e hash
  desconhecido não é malicioso nem limpo. Não é antivírus completo,
  não substitui o Defender e o tempo real não intercepta execução — a
  página nunca promete o contrário.
- Truncamento de varredura declarado com contagens; o restante não
  varrido é desconhecido, nunca exibido como verificado. Idade do
  monitor desconhecida é explícita e contada à parte.
- Preparar → consentimento nativo → executar é one-shot: confirmação
  pendente de uso único, expirável e vinculada a geração+digest; troca
  de página/seleção ou expiração invalida; seleção restaurada nunca
  restaura autorização.
- Resultado estruturado honesto: parcial/recusado/cancelado declarados
  com contagens e motivo, sem `ex.Message` cru e sem sucesso por
  ausência de erro.
- Navegar não cancela varredura em andamento; cancelamento idempotente.
- Flag `SENTINELCORE_UX_JANELA_UNICA` por página habilita só
  apresentação; nunca relaxa consentimento, validação ou autorização.

## Critérios de fechamento

Validação Windows 5/5 na base exata, capturas antes/depois nos temas e
resoluções acima, foco/aria conferidos, consentimento nativo provado
com resumo exato (quarentena, processo, monitores, feed, reputação e
exclusões, inclusive padrão seguro), estado Protegido/Atenção provado
com sinal adverso e desconhecido, revisão cruzada sem bloqueador. Sem
isso, UX-4b não integra na main nem vira padrão. Push/merge somente
após revisão cruzada sem bloqueador.
