# Privacidade — inventário de dados

O SentinelCore é **local por padrão: sem conta, sem telemetria, sem
rastreamento e sem relatório de falhas automático**. Este documento
inventaria, conferido contra o código do desktop, **que dado fica onde,
por quanto tempo, como apagar e o que pode sair da máquina**. Se um dia o
código mudar uma dessas respostas, este inventário tem de mudar junto —
há teste de contrato (`tests/test_desktop_seguranca_privacidade.py`)
amarrando os caminhos e destinos abaixo ao código.

Pasta de dados do usuário citada como `%LOCALAPPDATA%\SentinelCore\`
(ex.: `C:\Users\<você>\AppData\Local\SentinelCore\`). Arquivos ali são
legíveis por qualquer programa rodando como o seu usuário: é dado local
comum, **não é cofre nem é criptografado pelo SentinelCore**.

## O que fica na máquina

| Dado | Onde | Prazo / limite | Como apagar |
| --- | --- | --- | --- |
| Histórico de ações (data/hora, categoria, ação, estado, detalhe curto, bytes/contagem de limpeza, quarentena, reparos, varreduras e manutenção agendada) | `%LOCALAPPDATA%\SentinelCore\historico-acoes.jsonl` | Últimos 1.000 eventos / 1 MiB (rotação ao exceder). Registro local **não autenticado**: outro programa do seu usuário pode editá-lo e a ausência de um item não prova que a ação não ocorreu | Excluir o arquivo (exporte antes em JSON/CSV pelo app, se quiser guardar) |
| Arquivos movidos pela limpeza + manifesto (origem, hash) | `%LOCALAPPDATA%\SentinelCore\QuarentenaLimpeza\` | Sem expiração automática. Teto de 8 GiB por raiz de quarentena | Gerenciador de quarentena no app: restaurar ou excluir (definitivo, com confirmação); retenção manual de itens com 30+ dias, também confirmada |
| Arquivos sinalizados pelo antivírus + manifesto | `%LOCALAPPDATA%\SentinelCore\QuarentenaAntivirus\` | Sem expiração automática | Idem: gerenciador de quarentena (restaurar/excluir) |
| Arquivos movidos da limpeza de áreas do sistema + manifesto | `%ProgramData%\SentinelCore\QuarentenaSistema\` (ACL: escrita só Administradores/SYSTEM, leitura para usuários) | Sem expiração automática | Expurgo pelo app com confirmação do Windows (UAC); apagar a pasta na mão exige administrador e destrói a restauração |
| Backup contra ransomware (cópias dos arquivos escolhidos + `manifesto-backup.json`) | `%LOCALAPPDATA%\SentinelCore\BackupRansomware\` ou, se você escolher destino externo, `SentinelCore-BackupRansomware\` nesse destino | Retenção: 5 versões completas + 1 parcial por pasta; versão parcial nunca apaga uma completa | Excluir a pasta de backup (local e/ou externa) |
| Assinaturas suas e feed baixado | `assinaturas.json`, `assinaturas-feed.json` na pasta de dados | Até você apagar ou atualizar o feed (feed inválido/mais antigo é recusado e o anterior fica) | Excluir os arquivos |
| Regras, exclusões do antivírus (hash ou caminho + motivo + expiração) | `regras.json`, `exclusoes-antivirus.json` | Exclusão expira (padrão 30 dias, de 1 a 365) e deixa de ser aplicada; o registro continua no arquivo até ser removido | Remover no app ou excluir os arquivos |
| Agendamentos e últimos relatórios (varredura, manutenção só-relatório, tempo real e alertas) | `varredura-agendada.json`, `ultima-varredura-agendada.json`, `manutencao-agendada.json`, `ultima-manutencao-agendada.json`, `tempo-real.json`, `tempo-real-status.json`, `tempo-real-alertas.json` (alertas: últimos 50) | Até desligar o recurso/apagar; relatórios guardam só o último resultado | Desligar o recurso no app (remove também a tarefa agendada) e/ou excluir os arquivos |
| Preferência de aviso de atualização (ligado/desligado, última consulta, versão dispensada) | `aviso-atualizacao.json` | Até apagar; desligado por padrão | Desligar no app ou excluir o arquivo |
| Âncora anti-replay do atualizador (só um número de versão) | `atualizador-ancora.txt` | Monotônica (só sobe); apagar enfraquece a proteção contra voltar a versão antiga ofertada | Excluir o arquivo (não recomendado) |
| Instalador baixado pelo atualizador | `%LOCALAPPDATA%\SentinelCore\Atualizacoes\<versão>\` | Retenção de 1 instalador nessa pasta | Excluir a pasta `Atualizacoes` |
| Logs de reparos guiados (comando, data/hora e saída da ferramenta do Windows) | `%LOCALAPPDATA%\SentinelCore\logs-reparos\*.log` | Retenção automática ao fim de cada reparo: últimos 20 logs / 8 MiB no total (o log do reparo atual e o mais recente nunca são apagados pela retenção, mesmo se um deles sozinho passar do teto; arquivo fora do padrão de nome ou redirecionado nunca é apagado) | Excluir os arquivos (a retenção só limita os logs de reparo no padrão do app) |
| Perfil do WebView2 da janela (inclui preferências visuais salvas pela interface) | `%LOCALAPPDATA%\SentinelCore\DesktopMockWebView2\` | Até apagar; recriado ao abrir | Excluir a pasta com o app fechado |
| Menu de contexto "Analisar com SentinelCore" (só se você instalar) | Registro `HKCU\Software\Classes\*\shell\SentinelCoreScan` e `…\Directory\shell\SentinelCoreScan` | Até remover | Remover pelo app (mesmo botão que instala) |
| Tarefas agendadas (só as que você ligar) | Agendador do Windows: `SentinelCore-ManutencaoAgendada`, `SentinelCore-VarreduraSemanal`, `SentinelCore-TempoReal` | Até desligar o recurso | Desligar o recurso no app |
| Instalação por usuário e atalhos | `%LOCALAPPDATA%\Programs\SentinelCore\` + Menu Iniciar | Até desinstalar | "Aplicativos instalados" do Windows |

Diagnóstico (hardware, rede, programas, eventos, estado do Defender) é
lido na hora e exibido; relatório/histórico exportado só vai para um
**arquivo novo escolhido por você** — revise antes de compartilhar,
porque pode conter caminhos e nomes da sua máquina.

**Desinstalar não apaga os dados acima.** Quarentena, histórico, backup e
configurações ficam na pasta de dados do perfil (e a quarentena de
sistema, em `%ProgramData%`) para você decidir: excluir a pasta depois de
desinstalar apaga tudo de uma vez — inclusive itens em quarentena, que
assim perdem a restauração.

## O que pode sair da máquina

Nada sai sem um gesto seu (ou sem um recurso opcional que você ligou).
Não há telemetria, conta, analytics nem envio automático de falhas.
As saídas de rede do produto são somente estas:

1. **Atualizador** — ao clicar em verificar atualização: consulta
   `api.github.com/repos/JoaoL0pez/SentinelCore/releases` e, com a sua
   confirmação, baixa o instalador de `github.com/JoaoL0pez/SentinelCore`
   (releases oficiais), conferindo tamanho e SHA-256 antes de abrir.
   User-Agent `SentinelCore-Updater/1.0`; sem token, sem cookies, sem
   dado do usuário no pedido. O **aviso de nova versão é opcional e vem
   desligado**; se você ligar, é no máximo uma consulta por dia ao abrir,
   sem baixar nem instalar nada sozinho.
2. **Feed de assinaturas** — só ao clicar em atualizar: baixa
   `raw.githubusercontent.com/JoaoL0pez/SentinelCore/main/assinaturas/feed.json`
   (User-Agent `SentinelCore-Feed/1.0`). É só download: nenhum arquivo,
   hash ou dado pessoal é enviado. O feed é assinado digitalmente
   (ECDSA) e assinatura inválida é recusada.
3. **Reputação de arquivo** — só quando você pede, sobre um arquivo
   específico, após confirmação que mostra o destino e o hash: envia
   **somente o SHA-256** na URL para `hashlookup.circl.lu`
   (User-Agent `SentinelCore-Reputation/1.0`). O arquivo, o nome e o
   caminho nunca são enviados. Atenção honesta: um hash pode identificar
   um arquivo conhecido e o serviço pode registrar a consulta — não
   consulte arquivo confidencial.
4. **Teste de rede** — só no diálogo próprio: ping (ICMP, 4 tentativas)
   ao gateway da sua rede local e, se você digitar um nome, resolução
   desse nome pelo resolvedor DNS configurado no Windows (o nome digitado
   sai para esse resolvedor). Nada mais é enviado.
5. **Abrir um endereço** — quando você manda abrir uma URL verificada, o
   SentinelCore entrega o endereço ao seu navegador padrão; a navegação
   é do navegador, com as regras dele.

Como em qualquer conexão, o destino vê o seu endereço IP e o horário da
conexão, e as requisições respeitam o proxy configurado no Windows.
GitHub, CIRCL e o seu resolvedor DNS têm políticas próprias para esses
registros — o SentinelCore não controla nem recebe cópia deles.

## Limites desta declaração

- Inventário conferido no código do desktop nesta versão; recurso novo
  que guarde ou envie dado tem de entrar aqui antes de ser publicado.
- "Sem telemetria" descreve o SentinelCore, não o Windows, o Defender, o
  navegador ou outros programas da máquina.
- Falha de segurança se relata pelo caminho de
  [`SECURITY.md`](../SECURITY.md) — sem anexar arquivo pessoal nem
  conteúdo de quarentena.
