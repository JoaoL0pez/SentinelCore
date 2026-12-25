# SentinelCore v0.1.0 — notas da versão estável (RASCUNHO)

> Rascunho preparado no DESK-55 aguardando assinatura. Não é uma
> release: nenhuma tag `v0.1.0` foi criada. Publicar somente após
> assinatura conferida ou decisão expressa do mantenedor de lançar
> sem ela, ajustando a seção de assinatura abaixo para o fato real.

Diagnóstico, manutenção, otimização e segurança complementar para
Windows 10/11 x64, para usuários pessoais e profissionais de TI.
Requer Microsoft Edge WebView2 Runtime (externo, não baixado pelo
SentinelCore).

## Baixar

- Instalador por usuário (`.exe`) ou ZIP portátil em Releases.
- Confira o `SHA256SUMS.txt` da release antes de executar.

## Assinatura (ajustar ao fato na publicação)

- Se assinado: "Free code signing provided by SignPath.io,
  certificate by SignPath Foundation". Assinatura identifica o
  publicador; não prova que o software é seguro.
- Se não assinado por decisão expressa do mantenedor: declarar que
  os binários não são assinados digitalmente, que o Windows
  SmartScreen pode avisar e que a candidatura à SignPath Foundation
  foi submetida em 2026-12-25 e aguarda resposta.

## O que funciona

Diagnóstico e vistoria de segurança ao lado do Defender; limpeza
rápida e profunda em níveis para quarentena reversível com
estimativa por categoria (sistema separado com UAC); analisador de
espaço somente revisão; inicialização inteligente com recomendações
explicadas e desativação reversível do usuário; diagnóstico e
auditoria avançados somente leitura; reparos rápidos e guiados de
catálogo fechado com confirmação e log; atualizador pelo GitHub
somente por gesto, com conferência de hash e sem downgrade;
antivírus em evolução com vistoria de arquivos/pastas/sistema com
limites, assinaturas e regras locais, monitoramento opcional de
Downloads, tempo real opcional desligado por padrão, quarentena
gerenciável, menu do Explorador, exclusões auditáveis com
expiração, feed assinado e reputação de rede somente por gesto
(envia só o SHA-256, nunca o arquivo).

## Limites honestos

Não é antivírus completo e não substitui o Defender; o tempo real
não intercepta execução e tem cobertura parcial; "sem sinais" nunca
é garantia de limpo/seguro. Licença Apache-2.0. O painel legado foi
removido da árvore atual no DESK-52 e os créditos de Pedro e Davi
são mantidos; os contatos aos autores foram enviados em 2026-12-25
e aguardam resposta como cortesia, o histórico Git anterior ainda
contém o material removido, silêncio não é autorização e não há
fechamento jurídico do SEC-01A declarado (ver `docs/SEC-01A.md`).
