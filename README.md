<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="desktop/SentinelCore.Desktop/Assets/readme-escuro.png">
  <img alt="SentinelCore — cubo facetado em hexágono ciano, com diamante luminoso e órbita turquesa" src="desktop/SentinelCore.Desktop/Assets/readme-claro.png" width="640">
</picture>

**Entenda o estado do seu PC. Cuide dele com controle.**

Diagnóstico, manutenção, otimização e segurança complementar para Windows.

Local por padrão, sem conta, sem telemetria e com confirmação antes de agir.

[**Baixar SentinelCore — v0.1.0-rc.7**](https://github.com/JoaoL0pez/SentinelCore/releases/tag/v0.1.0-rc.7) · [Como instalar](#instalação-atualização-e-o-aviso-do-smartscreen) · [English](README.en.md)

Windows 10 / 11 · x64 · [Apache-2.0](LICENSE)

</div>

> [!IMPORTANT]
> **Release candidate (RC7)** — ainda não é uma versão estável e os binários não são assinados.
> Confira o SHA-256 da release antes de executar. **Não substitui o Microsoft Defender.**
> [Histórico de versões](CHANGELOG.md).

## Conheça o SentinelCore

| Diagnóstico | Manutenção | Segurança complementar |
| :--- | :--- | :--- |
| Verifique CPU, RAM, disco, rede e condições do Windows. | Revise a estimativa de limpeza, a inicialização e os reparos guiados. | Consulte proteções e verifique arquivos com limites declarados. |

**Você permanece no controle:** diagnóstico local, histórico, revisão de ações e quarentena/desfazer onde disponíveis. Consulte [funcionalidades e limites](#o-que-funciona--e-o-que-não-funciona).

## Download

| Opção | Indicação |
| :--- | :--- |
| [Instalador por usuário](https://github.com/JoaoL0pez/SentinelCore/releases/tag/v0.1.0-rc.7) | Recomendado. Selecione `SentinelCore-v0.1.0-rc.7-Setup-PerUser.exe` na página oficial. |
| [ZIP portátil](https://github.com/JoaoL0pez/SentinelCore/releases/tag/v0.1.0-rc.7) | Selecione `SentinelCore-v0.1.0-rc.7-Portable-x64.zip`. Extraia a pasta inteira antes de abrir o executável. |

**Requisitos:** Windows 10 ou 11 (64 bits) e Microsoft Edge WebView2 Runtime.
O aplicativo não baixa o runtime por conta própria.

**Antes de executar:** baixe o arquivo `SHA256SUMS.txt` da mesma release e siga a
[verificação de integridade](#instalação-atualização-e-o-aviso-do-smartscreen).
O instalador é por usuário, sem elevação para instalar. Não copie apenas o executável da versão portátil.

## O que funciona — e o que não funciona

### Funciona hoje

<details>
<summary>Escopo detalhado da versão publicada</summary>

- **Verificação do PC** — diagnóstico de saúde e de segurança em linguagem
  direta (Protegido / Atenção necessária), com o detalhe técnico a um clique
  para quem quiser. Rede mostra conectado ou não, o IP e a velocidade do link
  da placa ("conexão de até X Mbps" — é a velocidade do link, não medição da
  sua internet).
- **Limpeza reversível** — rápida e profunda, em níveis: caches conhecidos de
  navegadores fechados, aplicativos e ferramentas de desenvolvimento e, numa
  etapa separada com confirmação do Windows (UAC), áreas do sistema. Nada é
  apagado de imediato: tudo vai para uma **quarentena** com estimativa por
  categoria, de onde dá para restaurar ou excluir depois, com confirmação.
- **Analisador de espaço** — mostra o que ocupa o disco, só para revisão;
  ele não apaga nada sozinho.
- **Inicialização inteligente** — recomenda o que pode sair da inicialização
  do Windows, explicando o motivo, e desativa de forma reversível (só itens
  do seu usuário).
- **Reparos guiados** — catálogo fechado de reparos rápidos, cada um com
  confirmação antes e registro depois. Nada roda escondido.
- **Verificação de arquivos (antivírus em evolução)** — vistoria de arquivos,
  pastas e do sistema com limites declarados, assinaturas e regras locais,
  monitoramento opcional da pasta Downloads, varredura agendada opcional,
  menu "Analisar com SentinelCore" no Explorador de Arquivos, quarentena
  gerenciável, backup versionado opcional contra ransomware (local ou num
  destino externo que você escolhe), checagem local de URLs e de e-mail/anexos
  e exclusões auditáveis com data de expiração.
- **Histórico local** — registro neste computador das ações (limpeza,
  quarentena, reparos, varreduras), exportável em JSON/CSV para um arquivo
  novo escolhido por você. É um registro local comum, não um cofre: outros
  programas do seu usuário podem alterá-lo.
- **Manutenção agendada só de relatório** (opcional, desligada por padrão) —
  estima a limpeza e resume a quarentena; **nunca limpa automaticamente**.
  Agir continua exigindo a sua confirmação no aplicativo.
- **Atualizador pelo GitHub** — só quando você clica: consulta as releases
  oficiais, baixa o instalador, confere tamanho e SHA-256 e só então abre a
  instalação. Não faz downgrade. O aviso de nova versão é opcional e vem
  desligado.
- **Acessibilidade** — detalhe técnico por botão clicável (mouse, toque e
  teclado, Esc fecha o detalhe sem cancelar nada), foco de teclado visível,
  contraste medido nos temas claro e escuro, alto contraste do Windows sem
  efeitos competindo, opção de texto grande e layout que cabe em 820×600.

</details>

### Não funciona / não é

- **Não é um antivírus completo e não substitui o Microsoft Defender.**
  Use os dois juntos: o Defender continua sendo a proteção principal, e o
  SentinelCore entra como camada complementar de vistoria e manutenção.
- **O tempo real é parcial e opcional (desligado por padrão).** Ele observa
  pastas escolhidas, mas **não intercepta a execução** de programas. Não
  conte com ele para barrar um arquivo malicioso no clique.
- **O feed de assinaturas ainda é pequeno.** "Sem sinais encontrados" quer
  dizer apenas que nada foi detectado naquela vistoria — **nunca é garantia
  de que o computador está limpo ou seguro**.
- **Não é um serviço residente** nem painel web: é um aplicativo que você
  abre, com tarefas agendadas opcionais e limitadas. Fechou, parou (exceto o
  que você agendou explicitamente).
- **Não conserta hardware, não recupera arquivo apagado de verdade** (a
  quarentena só protege o que o próprio SentinelCore moveu) e **não promete
  deixar o PC "X% mais rápido"** — qualquer ganho depende do que for
  encontrado e do que você aprovar.
- **Os binários ainda não são assinados digitalmente** (veja
  [Code signing policy](#code-signing-policy)). Por isso o SmartScreen pode
  avisar na primeira abertura, e conferir o hash é parte do download, não
  um extra.

## Segurança e privacidade

- **Sem telemetria, sem conta, sem rastreamento.** O diagnóstico, o histórico
  e as configurações ficam neste computador.
- **Nada sai da máquina sem um gesto seu.** As únicas saídas de rede do
  produto são estas, todas nomeadas:
  1. **Atualizador** — ao clicar em verificar atualização, consulta as
     releases oficiais no GitHub e, com a sua confirmação, baixa o instalador.
  2. **Feed de assinaturas** — só ao clicar em atualizar: baixa o arquivo
     de assinaturas assinado digitalmente do repositório oficial;
     assinatura inválida é recusada e nenhum dado seu é enviado.
  3. **Reputação de arquivo** — só quando você pede, sobre um arquivo
     específico, e envia **somente o SHA-256** dele. O arquivo, o nome e o
     caminho nunca são enviados.
  4. **Teste de rede** — só no diálogo próprio: ping ao gateway da sua
     rede local e resolução DNS do nome que você digitar.
  Inventário completo (o que fica onde, por quanto tempo e como apagar):
  [`docs/PRIVACIDADE.md`](docs/PRIVACIDADE.md). Relatar falha de segurança:
  [`SECURITY.md`](SECURITY.md).
- **Confirmação antes de agir.** Limpar, reparar, restaurar, excluir da
  quarentena e atualizar pedem confirmação mostrando o que vai acontecer.
  Elevação (UAC) só aparece nas etapas que mexem em áreas do sistema.
- **Reversível por padrão.** Limpeza vai para quarentena; desativar item de
  inicialização pode ser desfeito; exclusão definitiva é uma ação separada e
  confirmada.
- **Código aberto e auditável.** Todo o código está neste repositório, com
  histórico de versões, evidências de validação e decisões registradas em
  [`docs/`](docs/) e no [`CHANGELOG.md`](CHANGELOG.md).

## Instalação, atualização e o aviso do SmartScreen

1. Baixe o instalador da release e o arquivo `SHA256SUMS.txt` da mesma release.
2. Confira o hash: abra o PowerShell na pasta do download e rode

   ```powershell
   Get-FileHash .\SentinelCore-*-Setup-PerUser.exe -Algorithm SHA256
   ```

   O valor exibido tem de ser **idêntico** ao da linha correspondente no
   `SHA256SUMS.txt`. Se não bater, apague o arquivo e baixe de novo só da
   página oficial de Releases — não execute.
3. Como os binários ainda não são assinados, o Windows SmartScreen pode
   mostrar um aviso na primeira execução. Se você baixou da página oficial
   de Releases e o hash conferiu no passo anterior, clique em
   **Mais informações → Executar assim mesmo**. O hash confirma a
   integridade em relação ao manifesto da release, mas não autentica o publicador nem prova que o arquivo é seguro. Não desative o SmartScreen
   nem contorne políticas corporativas; se a origem ou o hash não
   conferirem, não execute.
4. O instalador é por usuário (pasta do seu perfil, atalho no Menu Iniciar,
   desinstalador normal do Windows). Não instala serviço, não pede
   administrador para instalar e não baixa nada durante a instalação.

**Atualizar:** dentro do aplicativo, em Configurações, ou baixando o
instalador novo da página de Releases e instalando por cima. O atualizador
confere o hash antes de abrir qualquer instalador e recusa voltar para uma
versão mais antiga.

**Desinstalar:** pelo "Aplicativos instalados" do Windows. A quarentena e o
histórico local ficam na pasta do aplicativo no seu perfil — se quiser
apagar tudo, exclua essa pasta depois de desinstalar (itens em quarentena
excluídos assim não têm restauração).

## Uso rápido

1. Abra o SentinelCore e clique em **Verificar agora**. A faixa de
   verificação mostra o progresso real da análise, item a item.
2. Leia o resumo: **Protegido** ou **Atenção necessária**, com a sugestão do
   que fazer em seguida. "Ver detalhes" abre a parte técnica, se quiser.
3. **Limpar** mostra a estimativa por categoria antes de mover qualquer
   coisa para a quarentena. **Otimizar** cuida da inicialização.
   **Reparar** lista os reparos guiados disponíveis. **Verificar arquivos**
   faz a vistoria de segurança.
4. Nada é aplicado sem a sua confirmação — e o que foi feito fica no
   Histórico, com desfazer onde ele existe.

## Suporte e como relatar um problema

- **Problema ou sugestão:** abra uma
  [issue](https://github.com/JoaoL0pez/SentinelCore/issues) contando a versão
  do SentinelCore, a versão do Windows, o que você clicou, o que esperava e o
  que aconteceu. Captura de tela da mensagem ajuda.
- **Nunca anexe** arquivo pessoal, documento, senha ou o conteúdo da
  quarentena. Hash (SHA-256) de um arquivo suspeito pode ser colado como
  texto; o arquivo em si, não.
- **Falha de segurança:** não abra issue pública com detalhe que permita
  explorar a falha. Abra uma issue curta pedindo um canal privado de
  contato, sem o detalhe técnico, e aguarde a correção antes de divulgar.
- Este é um projeto mantido por uma pessoa, sem suporte comercial nem prazo
  garantido de resposta. Relatos claros e reproduzíveis são os que andam
  mais rápido.

## Code signing policy

Binaries are **not yet code-signed**; Windows SmartScreen may warn on first
run, and the `SHA256SUMS.txt` published with each release must be checked
before executing any download (see the installation section above). An
application for free code signing through the SignPath Foundation was
submitted on 2026-12-25 and is awaiting a response; nothing is signed yet
(see `docs/ASSINATURA_SIGNPATH.md`). Once approved, this section will state:
"Free code signing provided by SignPath.io, certificate by SignPath
Foundation". Code signing identifies the publisher; it does not by itself
prove that software is safe.

## Licença e créditos

O SentinelCore é distribuído sob a licença **Apache-2.0**
([`LICENSE`](LICENSE), [`NOTICE`](NOTICE)). Os componentes de terceiros
redistribuídos no pacote (WebView2 SDK, runtime .NET etc.) e suas
licenças estão inventariados em
[`docs/LICENCAS_TERCEIROS.md`](docs/LICENCAS_TERCEIROS.md), com os textos
integrais também no `AVISOS-DE-TERCEIROS.txt` dentro do ZIP/instalador.

O aplicativo desktop atual é desenvolvimento do mantenedor. Dois projetos
anteriores de terceiros foram consultados como referência de ideia e
permanecem creditados em [`AUTHORS.md`](AUTHORS.md): *Otimizador Empresarial*
(PedroJcodificador) e *StationCare Enterprise* (Davi de Souza Freitas). O
painel legado histórico foi removido da árvore atual e nunca fez parte do
instalador nem do ZIP portátil; o histórico Git anterior ainda contém esse
material. A auditoria de proveniência e o estado dessa questão estão em
[`docs/SEC-01A.md`](docs/SEC-01A.md) — os créditos são mantidos e nada aqui
transfere ou relicencia direitos de terceiros.

## Documentação, governança e auditoria

[Roadmap](ROADMAP.md) · [Guia do técnico](docs/GUIA_DO_TECNICO.md) · [Arquitetura](docs/ARQUITETURA.md) · [Changelog](CHANGELOG.md)

- **Versões:** [`CHANGELOG.md`](CHANGELOG.md) registra o que entrou em cada
  versão, incluindo o que ficou de fora e por quê.
- **Estado e evidências:** [`docs/ESTADO_ATUAL.md`](docs/ESTADO_ATUAL.md) e a proveniência da marca em [`docs/MARCA_E_CAPTURAS.md`](docs/MARCA_E_CAPTURAS.md) e
  [`docs/evidencias/`](docs/evidencias/) guardam validações, critérios e
  limitações de cada bloco. Neste projeto, "integrado" não significa
  "validado", e "validado" não significa "autorizado para execução real" —
  cada estado só é declarado com a evidência correspondente.
- **Decisões:** arquitetura e decisões técnicas em
  [`docs/ARQUITETURA.md`](docs/ARQUITETURA.md) e [`docs/adr/`](docs/adr/).
- **Revisão:** mudanças passam por revisão cruzada antes de entrar na
  `main`; publicação de release é uma decisão separada e registrada.

## Contribuição

Relatos, correções e melhorias são bem-vindos pelas
[issues](https://github.com/JoaoL0pez/SentinelCore/issues) e por pull
requests. Antes de codar, leia [`AGENTS.md`](AGENTS.md) — ele traz as regras
do projeto (privilégio mínimo, confirmação antes de agir, nada de operação
destrutiva por padrão, evidência antes de declarar algo pronto).

Build do desktop a partir da raiz do repositório:

```sh
python tools/build_desktop.py
```

A validação consolidada é `python tools/validar_projeto.py` (exige Windows
para as etapas completas). Mudanças que mexem em limpeza, quarentena,
elevação, atualizador ou antivírus precisam vir com testes e com a limitação
declarada no texto — neste projeto, prometer menos e provar é o padrão.
