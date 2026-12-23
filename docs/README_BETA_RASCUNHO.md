<!-- RASCUNHO DESK-20C — não publicar. Substituir o README histórico somente
após direitos/licença resolvidos (20A), validação Windows integral e
homologação limitada (20D) e autorização expressa de publicação.
Preencher <...> apenas com fatos validados; remover este comentário. -->

# SentinelCore

Diagnóstico e vistoria de segurança **somente leitura** para Windows,
complementar ao Microsoft Defender. O SentinelCore mostra o estado do
computador e explica achados com fonte e horário de coleta; ele **não**
é um antivírus, não remove nem coloca malware em quarentena e não
substitui o Defender.

> **Beta.** Versão `<vX.Y.Z-beta.N>`. Limitações declaradas abaixo fazem
> parte do produto nesta etapa — leia antes de instalar.

## O que esta beta faz

- Diagnóstico e inventários somente leitura (hardware, software,
  inicialização, eventos, rede passiva) com exportação de relatório
  minimizado — revise o relatório antes de compartilhá-lo.
- Vistoria de segurança somente leitura: estado do Defender, Central de
  Segurança, BitLocker e UAC, e histórico de detecções que o **Defender**
  já registrou (janela e limites declarados na tela). Alertas indicam
  motivo, fonte e orientação para a Segurança do Windows.
- Testes ativos de rede somente sob demanda e confirmação (ping ao
  gateway e resolução DNS de nome autorizado), com aviso de tráfego.

## O que esta beta não faz

- Não é antivírus: sem motor próprio, sem proteção em tempo real, sem
  remoção ou quarentena de malware.
- Limpeza, otimização de inicialização e reparos reais **não estão
  habilitados**: os fluxos existentes são de demonstração com dados de
  fixture e a produção é recusada. Nenhuma tela promete computador
  "limpo" ou "protegido", nota de segurança ou ganho de desempenho.
- Sem serviço residente, sem elevação de privilégio, sem telemetria.
- Verificação de nova versão não baixa nem instala nada nesta beta.

## Requisitos

- Windows 10 ou 11, 64-bit, conta comum (sem administrador).
- Microsoft Edge WebView2 Evergreen (pré-requisito externo; o
  SentinelCore não o baixa nem o instala silenciosamente).

## Instalação

<!-- Só preencher com release autorizada e link oficial. -->

1. Baixe `<pacote>` da página oficial de releases: `<URL canônica>`.
2. Confira o SHA-256 publicado ao lado do pacote. O hash prova que o
   arquivo é o mesmo que foi publicado; não prova quem o publicou nem
   que ele é seguro.
3. Portátil: extraia o ZIP e execute `SentinelCore.exe`.
   Instalador por usuário: execute o instalador; ele instala em
   `%LOCALAPPDATA%\Programs\SentinelCore`, sem administrador, sem
   serviço e sem tarefa agendada.

### Aviso do SmartScreen (pacote não assinado)

<!-- Manter somente se a decisão de assinatura for "não assinado". -->

Esta beta **não é assinada digitalmente**. O Windows SmartScreen pode
avisar "editor desconhecido" e, conforme a política do computador,
bloquear a execução. Isso é esperado para software novo sem reputação.
Não desative o SmartScreen nem o Defender para instalar; se o aviso
impedir o uso, aguarde uma versão assinada ou compile do código-fonte.

## Remoção

- Portátil: apague a pasta extraída.
- Instalador: desinstale pelas Configurações do Windows; seus dados e
  preferências em `%LOCALAPPDATA%\SentinelCore` são preservados por
  padrão — apague essa pasta manualmente se quiser removê-los também.

## Privacidade

Sem telemetria e sem envio de arquivos pessoais. Coleta local somente
leitura; persistência apenas de preferências visuais e, com seu
consentimento, histórico local minimizado. Relatórios exportados devem
ser revisados antes de compartilhar.

## Código-fonte e contribuição

O código-fonte fica neste repositório sob a licença em `LICENSE`
(avisos em `NOTICE`, créditos em `AUTHORS.md`). Veja `CONTRIBUTING.md`
para contribuir e `SECURITY.md` para relatar vulnerabilidades por
canal privado — não abra issue pública com dados pessoais ou relatórios
reais anexados.

## Suporte

Beta com suporte de melhor esforço pelas issues do GitHub, sem garantia
de prazo. Atualizações são manuais nesta etapa: baixe a nova versão da
página oficial e confira o hash; downgrade nunca é silencioso.
