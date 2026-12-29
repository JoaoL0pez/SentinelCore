# UX-4d — Atualizações integradas na janela única (atrás de flag)

Estado: contrato de apresentação preparado, **desligada por padrão**, sem
mudança de comportamento e sem página virando padrão antes de homologação
interativa (teclado, Narrator, temas claro/escuro/alto contraste,
1280×800 e 820×600, DPI 100–200%). A janela antiga de atualização
permanece como rollback por um ciclo, com a mesma regra de negócio nas
duas apresentações. UX-4d fecha a sequência UX-4 (quarentena, antivírus,
backup, atualizações); nada volta para um depósito.

## Escopo

A página `atualizacoes` (Atualizações) integra à janela principal as
ações já existentes do atualizador real (DESK-26) e do aviso opcional
(DESK-50), nenhuma regra nova:

| Ação | Contrato |
|---|---|
| Verificar atualizações | gesto do usuário, consulta somente às releases oficiais, sem token, sem telemetria, nenhum dado do usuário enviado |
| Baixar e instalar | consentimento nativo próprio com resumo recalculado pelo host, download conferido por SHA-256 contra `SHA256SUMS.txt` e digest do asset da mesma release, divergência apaga o parcial e nada é executado |
| Aviso opcional | desligado por padrão, no máximo uma consulta por dia com aceite, versão dispensada não volta a avisar, desligar nunca exige consentimento |
| Dispensar versão | somente preferência local, nunca baixa nem instala nada |

Uma ação principal por etapa, no máximo 3 cliques até a ação e 5 até o
consentimento. A página pede; o host detecta a versão instalada,
seleciona a candidata, recalcula o resumo exato e executa pelas mesmas
regras e controladores atuais. Nada é baixado ou instalado
automaticamente, em nenhuma superfície.

## Contrato de segurança

- O renderer nunca autoriza: nenhuma URL, versão, nome de asset, hash,
  caminho, script, comando, argumento ou flag "confirmado" vem da
  página; a candidata só por IDs opacos emitidos pelo host, de uso
  único e com expiração. Versão e notas exibidas são detalhe formatado
  pelo host, nunca entrada. A origem oficial fixa continua compilada
  no host; origem vinda da página nunca é aceita.
- **Consentimento sempre nativo** nas duas etapas existentes:
  verificar (sai da máquina por gesto do usuário) e baixar/instalar
  (escreve e executa o instalador), com resumo quantificado
  recalculado pelo host — versão candidata, canal prerelease ou
  estável declarado, tamanho do instalador quando conhecido e build
  não assinada declarada enquanto a assinatura estiver pendente.
  Padrão seguro (Enter nunca confirma). Ativar o aviso opcional exige
  aceite; desativar e dispensar versão nunca exigem consentimento.
  Nenhuma ação desta superfície eleva; o instalador mantém o fluxo
  por usuário fora desta página.
- Estado honesto: **Atualizado** só quando uma verificação realmente
  completou contra as releases oficiais e não achou nada estritamente
  mais novo. Verificação que falhou, offline ou nunca executada é
  desconhecido, nunca "em dia". Versão instalada desconhecida é
  declarada e bloqueia alegação de candidata ou de atualizado. Sem
  downgrade e sem reinstalação da mesma versão; candidata prerelease
  é declarada prerelease, nunca apresentada como estável. O SHA-256
  prova que os bytes conferem com a release; não autentica o
  publicador, e a página nunca afirma o contrário enquanto as builds
  forem não assinadas.
- Limites fechados atuais preservados (tamanho máximo do instalador,
  tamanho máximo da resposta, URLs somente do repositório oficial);
  lista de releases ambígua ou malformada é indisponível, nunca um
  palpite. Cancelamento do download idempotente, sem instalador
  parcial apresentado como pronto; navegar não cancela download em
  andamento silenciosamente.
- Preparar → consentimento nativo → executar é one-shot: confirmação
  pendente de uso único, expirável e vinculada a geração+digest; troca
  de página/seleção ou expiração invalida; seleção restaurada nunca
  restaura autorização. Candidata de geração antiga é reverificada
  pelo host antes do download, nunca confiada da página.
- Resultado estruturado honesto: parcial/recusado/cancelado declarados
  com contagens e motivo, sem `ex.Message` cru e sem sucesso por
  ausência de erro.
- Flag `SENTINELCORE_UX_JANELA_UNICA` por página habilita só
  apresentação; nunca relaxa consentimento, validação ou autorização.

## Critérios de fechamento

Validação Windows 5/5 na base exata, capturas antes/depois nos temas e
resoluções acima, foco/aria conferidos, consentimento nativo provado
nas duas etapas com resumo exato (prerelease declarada, tamanho
desconhecido declarado, build não assinada declarada, padrão seguro),
estado Atualizado/Disponível/Desconhecido provado inclusive offline e
versão instalada desconhecida, cancelamento do download provado sem
parcial pronto, revisão cruzada sem bloqueador. Sem isso, UX-4d não
integra na main nem vira padrão. Push/merge somente após revisão
cruzada sem bloqueador.
