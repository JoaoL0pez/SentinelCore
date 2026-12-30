# Política de segurança

O SentinelCore é um aplicativo Windows de diagnóstico, manutenção e
segurança complementar, mantido por uma pessoa e distribuído como código
aberto (Apache-2.0). Ele **não substitui o Microsoft Defender** e ainda
não lançou uma versão estável: a versão publicada mais recente é uma
release candidate, com binários **não assinados digitalmente** (confira o
`SHA256SUMS.txt` da release antes de executar; o hash confirma
integridade em relação ao manifesto, mas não autentica o publicador).

## Versões com suporte

Somente a **release publicada mais recente** recebe correções de
segurança. Betas e release candidates anteriores não têm suporte: se você
encontrar uma falha numa versão antiga, confirme primeiro se ela continua
na release atual antes de relatar. Não há suporte comercial nem prazo
garantido de resposta ou de correção.

## Como relatar uma falha de segurança

**Ainda não há um canal privado confirmado.** O recurso *Private
Vulnerability Reporting* do GitHub **não está confirmado como ativado**
neste repositório e nenhum e-mail de segurança é publicado aqui — não
presuma que um canal privado exista só porque este arquivo existe.

Enquanto isso, o caminho honesto é:

1. **Não abra issue pública com detalhe explorável** (passos de
   reprodução, prova de conceito, caminhos/arquivos afetados).
2. Abra uma [issue curta](https://github.com/JoaoL0pez/SentinelCore/issues)
   dizendo apenas que você encontrou uma possível falha de segurança na
   versão X e pedindo um canal privado de contato — **sem o detalhe
   técnico**.
3. O mantenedor responde nessa issue com o canal para receber o detalhe.
   Se, ao abrir a aba *Security* do repositório, o botão de relato
   privado (*Report a vulnerability*) estiver visível para você, prefira
   esse caminho: ele é privado por desenho do GitHub.
4. Envie o detalhe só pelo canal combinado e, se possível, aguarde a
   correção ser publicada antes de divulgar publicamente. Se a falha já
   estiver sendo explorada ou houver risco imediato para usuários,
   diga isso já na issue curta (sem o detalhe) para priorizar.

Depois que o canal privado estiver combinado, um bom relato inclui:
versão do SentinelCore e do Windows, componente afetado (janela,
atualizador, feed de assinaturas, quarentena, instalador…), impacto que
você observou, passos mínimos de reprodução **na sua própria máquina** e
hashes (SHA-256) como texto, se relevantes.

**Nunca anexe** arquivo pessoal, documento, senha, conteúdo da
quarentena ou o arquivo suspeito em si — nem em issue pública, nem no
canal privado. Hash como texto basta.

## O que esperar

- Confirmação de recebimento quando o mantenedor vir o relato — sem SLA:
  é um projeto de uma pessoa, e prometer prazo seria desonesto.
- Correção publicada numa nova release quando a falha se confirmar,
  com registro no [`CHANGELOG.md`](CHANGELOG.md). Se uma versão publicada
  tiver falha de segurança confirmada, conter a distribuição dela vem
  antes de defender a release.
- Crédito público ao relator, se ele quiser, depois da correção.
- Se o relato não se confirmar, a resposta diz o porquê com base no
  código/versão testados — "não confirmado" não é "impossível".

## Escopo

Dentro do escopo: o aplicativo desktop, o atualizador, o feed de
assinaturas, a quarentena/desfazer, os helpers elevados e agendados, o
instalador/ZIP publicados e este repositório.

Fora do escopo: o Microsoft Defender e outros produtos de terceiros, os
serviços externos que o aplicativo consulta por gesto do usuário (GitHub,
CIRCL hashlookup — ver [`docs/PRIVACIDADE.md`](docs/PRIVACIDADE.md)),
engenharia social contra o mantenedor ou usuários, e negação de serviço
contra infraestrutura de terceiros.

Pesquisa de boa-fé na sua própria máquina e nos binários publicados é
bem-vinda. Este arquivo não concede autorização para acessar dados,
contas ou máquinas de outras pessoas, e não é uma promessa jurídica de
imunidade — é o compromisso do mantenedor de tratar relatos honestos
como ajuda, não como ataque.

## Privacidade

O que o SentinelCore guarda na máquina, por quanto tempo, como apagar e
o que pode sair da máquina (feed, reputação por SHA-256, atualizador e
teste de rede — sempre por gesto, sem telemetria) está inventariado em
[`docs/PRIVACIDADE.md`](docs/PRIVACIDADE.md), conferido contra o código.
