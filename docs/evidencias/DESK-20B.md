# DESK-20B — Auditoria técnica de release (REL-01)

**Estado:** auditoria documental/testes de fronteira, por leitura de código.
Sem código de produção alterado, sem publicação, sem push, sem assinatura e
sem abertura de gate. Base declarada: cópia local `work-desk14` pós-DESK-20A
(snapshot local `858c36c`, candidata não formalizada, não validada
integralmente no Windows). Plano: `AUDITORIA_PLANO.md` §20B; regra vigente
REL-01 em `docs/PRONTIDAO_RELEASE.md`/`docs/PUBLICACAO_GITHUB.md`: nenhuma
ação incompleta ou simulada apresentada como utilizável no fluxo normal.

**Declaração de limite:** nesta cópia, **nenhuma tela está homologada** para
a beta — homologação exige validação Windows integral na base exata e
revisão sem bloqueador (20D). A classe "somente leitura" abaixo significa
"candidata à homologação nesse escopo", não homologada. Integrado ≠
validado ≠ autorizado para execução real.

## 1. Matriz tela × ação do fluxo público (inventário no código)

Telas reais inventariadas: desktop WPF/WebView2 com 6 páginas
(`dashboard.html`: Dashboard, Diagnóstico, Segurança, Soluções rápidas,
Histórico, Configurações), janelas nativas (`MaintenanceWindow`,
`StartupWindow`, `RepairWindow`, `SecurityInspectionWindow`,
`FileIntegrityWindow`/`ApplicationBatchWindow`, `NetworkProbeWindow`,
`UpdateWindow`, `OperationSimulationWindow`, diálogos de histórico/relatório
em `PortableHistoryWindow.cs`/`MainWindow.xaml.cs`), barra nativa oculta
(botões `Collapsed` em `MainWindow.xaml`, duplicata não visível) e o painel
legado HTTP (`StationCare.ps1`/`src/ui.html`).

Classes: **SL** = somente leitura (candidata à homologação no escopo);
**FX** = fixture/produção recusada, rotulada; **OC** = ocultar/remover da
beta. Nenhuma ação recebe "homologada no escopo" nesta cópia (ver limite).

| Tela / ação (arquivo) | Classe | Decisão para a beta |
|---|---|---|
| Dashboard: coleta/atualizar, alertas, recursos, identidade, inventários hardware/software, atividades (`dashboard.html`, `Read*.cs`) | SL | Manter; homologar em 20D |
| Diagnóstico: 14 regras, eventos, inicialização (inventário), rede passiva (`dashboard.html`, `ReadEvents/ReadStartup/ReadNetworkDetails.cs`) | SL | Manter; homologar em 20D |
| Diagnóstico: exportar relatório minimizado HTML/JSON (`ReadReport.cs`) | SL + escrita local consentida | Manter com aviso "revise antes de compartilhar" |
| Diagnóstico/Soluções: testes ativos de rede — ping ao gateway e resolução DNS de nome autorizado (`NetworkProbeWindow.cs`) | SL com tráfego de rede sob demanda | Manter só com confirmação e aviso de tráfego; não é coleta passiva |
| Segurança: proteções do Windows, revisão passiva, detalhes/mudanças do Defender (`dashboard.html`, `ReadSecurity/ReadDefender*.cs`) | SL | Manter; complementar ao Defender, sem detecção própria |
| Segurança: inspeção de aplicativos/arquivos — SHA-256 e assinatura de arquivo local escolhido (`FileIntegrityWindow.cs`, `ApplicationBatchWindow.cs`) | SL | Manter; não é análise de malware/reputação (já rotulado) |
| Segurança (via Manutenção): vistoria somente leitura (`SecurityInspectionWindow.cs`) | SL | Manter; resultado volátil, sem remoção/quarentena |
| Soluções rápidas: consultar proteções/inventários, atualizar diagnóstico (navegação/consulta) | SL | Manter |
| Soluções/Manutenção: análise de temporários e elegibilidade (`MaintenanceWindow.cs`, `MaintenanceRead.cs`) | SL | Manter somente a análise |
| Manutenção: preparar/confirmar limpeza; Inicialização seletiva: preparar/confirmar/Desfazer (`MaintenanceWindow/StartupWindow.cs`) | FX — produção `Unavailable`, rotulado "indisponível nesta versão", mas alcançável no fluxo normal | **OC na beta**: retirar a etapa de execução do fluxo público (ou área de desenvolvimento rotulada, fora do fluxo normal); manter análise/inventário SL |
| Soluções: cartões spooler/áudio/Explorer → reparos seletivos (`RepairWindow.cs`) | FX — produção recusada e rotulada na página e na janela, mas apresentados como soluções no fluxo normal | **OC na beta** até gate de reparo real; não apresentar como recurso |
| Soluções: cartões Atualizar Defender, Limpar cache DNS, Verificar Windows Update, Verificar horário (desabilitados com motivo) | Incompleto exibido no fluxo normal | **OC na beta** (REL-01): recurso indisponível não ocupa a central de soluções |
| Histórico: sessão (≤20), salvar/abrir JSON, salvamento automático por sessão, duração da coleta (`PortableHistory*.cs`) | SL + escrita local consentida; arquivo não autenticado rotulado | Manter com consentimento por abertura |
| Configurações: aparência (tema/efeitos), monitoramento 5/15 min na sessão (`visual_preferences.js`, `PageActions.cs`) | SL/local | Manter; desligado por padrão |
| Configurações: itens "Planejado" (elevação sob demanda, serviço, intervalos, retenção protegida, distribuição) | Incompleto exibido | **OC na beta** ou reduzir a nota de limites sem itens planejados |
| Configurações: Atualizações do aplicativo (`UpdateWindow.cs`, fonte fixture offline) | FX — prévia offline rotulada, mas no fluxo normal | **OC na beta** até versão pública atribuída e gate de rede de produção; fixture não é verificação real |
| Laboratório de operações (`OperationSimulationWindow.cs`) | FX rotulada, só com `--laboratorio` (`PageActions.cs`), fora do fluxo normal | Manter fora do fluxo; **não incluir no pacote beta** |
| Mock legado (`mock.js`, `tools/build_desktop.py: render_mock`) | Fixture de regressão; o HTML embutido é o dashboard (`render_desktop`) | Não embutir no pacote beta; confirmar no inventário fechado (20C) |
| Projetos sem tela: Core/ServiceLab/PolicyProvisioner/ReadTests (`desktop/*.csproj`) | Laboratório/testes | Fora do pacote beta (inventário fechado 20C) |

### Legado HTTP elevado — decisão explícita recomendada

**Recomendação: fora do pacote público da beta** (não "suspenso/rotulado"
dentro dela). O legado (`StationCare.bat`, `StationCare_Automatico.bat`,
`StationCare.ps1`, `src/01–07_*.ps1`, `src/ui.html`) pede elevação
(`-Verb RunAs`), sobe servidor HTTP em localhost com token, executa tarefas
reais (limpeza, otimização, reparos, atualizações, agendamento SYSTEM
documentado no README), lê/grava configuração corporativa (`config.json`:
empresa, técnico, pasta de relatórios, URL de webhook) e pode enviar alerta
por webhook no modo automático. Isso contradiz a definição honesta da beta
(diagnóstico/vistoria somente leitura, sem elevação, sem rede de produção)
e concentra o código herdado do bloqueador SEC-01A (DESK-20A). Código de
desenvolvimento pode permanecer no repositório privado, rotulado como
legado; o pacote beta e o README público não devem oferecê-lo como caminho
de uso. Reintroduzir qualquer parte exige gate próprio, direitos resolvidos
e homologação específica.

## 2. Varredura de segredos e dados pessoais (cópia local)

**Método (somente leitura, valores nunca registrados):** padrões de classe
— cabeçalho de chave privada, formatos de token GitHub/AWS/JWT/Bearer,
atribuição literal de senha/token/secret, e-mail, caminho Windows de
usuário, caminho `/home/`, UNC, IP privado, credencial embutida em URL —
sobre (a) 655 arquivos rastreados no HEAD (646 de texto varridos, 9
binários não varridos no conteúdo), (b) histórico local `git log --all`
(1 referência, 36 commits, 933 blobs únicos nomeados; 924 de texto), (c)
ignorados relevantes fora de `bin/obj/__pycache__` (3 arquivos em
`relatorios/`) e texto de `obj/` (49 arquivos). Nomes de arquivo também
classificados (`.env`, credencial/chave, log, relatório, config).

| Classe | Rastreados | Histórico `--all` | Ignorados relevantes | Interpretação |
|---|---|---|---|---|
| Chave privada / token GitHub / AWS / JWT / Bearer / senha literal / credencial em URL | 0 | 0 | 0 | Nenhum segredo em formato reconhecível |
| Atribuição token/secret literal | 1 (`desktop/`) | 1 | 0 | Valor com marcador de fixture; não é credencial real identificada |
| E-mail | 3 (`tests/`, 2 arquivos) | 3 | 0 | Todos com marcadores fixture/example/invalid |
| Caminho Windows de usuário | 6 (`desktop/`, 3 arquivos) | 13 | 0 | Marcadores user/fixture (exemplos de recusa/teste) |
| UNC | 32 (raiz 4, `desktop/` 24, `src/` 2, `docs/` 1, `tests/` 1) | 38 | 1 (`relatorios/`) | Predominantemente namespaces WMI/pipe locais, exemplos genéricos de servidor e fixtures de recusa; nenhum servidor corporativo real identificado |
| IP privado | 3 (`desktop/`, 1 arquivo) | 3 | 0 | Contexto de laboratório/teste de pipe |
| Arquivo `.env`/chave por nome | 0 | 0 | 0 | — |
| Log por nome | 0 | 0 | 0 | `logs/`, `backup/`, `historico/` e `config.json` ausentes nesta cópia |
| Relatório/config por nome | 2 / 1 | 3 / 1 | 3 / 16 (inclui `obj/`) | Ignorados incluem ZIP de transferência em `relatorios/` (10 entradas binárias: DLL/EXE/PDB/JSON) — artefato não publicável, conteúdo binário não varrido |

Metadados de autoria do histórico local: e-mails de autor/committer em
classe "outro" (5 distintos, valores não expostos) — dado pessoal de
metadado a decidir na base canônica (identidade pública pretendida ou
reescrita), não um segredo.

**Ação de revogação:** nenhum segredo real foi identificado nesta cópia,
logo revogação/rotação **não se aplica** a estes achados. Regra permanente:
se a varredura definitiva encontrar segredo exposto, revogar/rotacionar
primeiro — remover do histórico não basta. `.gitignore` não é sanitização:
`relatorios/`, `backup/`, `logs/`, `historico/` e `config.json` estão
ignorados, mas um arquivo já rastreado ou um `config.json` real com webhook
continuaria sensível.

**Limite declarado:** esta cópia local **não é o histórico canônico
destinado à publicação** (snapshots locais, sem remoto configurado). A
**varredura definitiva continua pendente na base canônica** (todas as
branches/tags/artefatos que forem publicados), incluindo binários e o ZIP
ignorado, antes de qualquer push/publicação.

## 3. SBOM / inventário de dependências

Fontes: `*.csproj` rastreados e `project.assets.json`/`*.deps.json`
disponíveis localmente em `obj/`/`bin/` (**ignorados, não rastreados** —
resolução observada nesta máquina, a confirmar no restore canônico/pacote).

| Projeto | TFM / RID | Diretas (csproj) | Resolvidas nos assets locais |
|---|---|---|---|
| SentinelCore.Desktop (WinExe, WPF, `SelfContained=false`, `asInvoker`) | net10.0-windows / win-x64 | Microsoft.Web.WebView2 1.0.4314.35; System.Management 10.0.15 | As duas diretas; nenhuma transitiva listada nos assets do Desktop |
| SentinelCore.ReadTests (testes) | net10.0-windows / win-x64 | System.Management 10.0.15 (+ projetos Core/ServiceLab/PolicyProvisioner) | System.Management 10.0.15; nenhuma transitiva listada |
| SentinelCore.ServiceLab (laboratório) | net10.0-windows / win-x64 | System.Management 10.0.15 (+ Core) | System.Management 10.0.15 **e transitiva System.CodeDom 10.0.15** |
| SentinelCore.Core | net10.0 | Nenhuma | Nenhuma |
| SentinelCore.PolicyProvisioner | net10.0-windows / win-x64 | Nenhuma (só Core) | Nenhuma de pacote |

- **Divergência a confirmar:** System.CodeDom aparece como transitiva só
  nos assets do ServiceLab, não nos do Desktop/ReadTests. Não se inventa
  transitiva ausente nem se presume a causa; confirmar no restore canônico
  e no pacote gerado (20C).
- **Fonte NuGet efetiva nos assets:** somente o feed público padrão
  (`api.nuget.org`) nos cinco projetos; **não há `nuget.config`** no
  repositório, logo a fonte depende da configuração da máquina de build —
  fixar fonte no repositório é pendência de reprodutibilidade (20C).
- **SDK/lockfile:** sem `global.json`, sem `packages.lock.json`, sem
  `Directory.Build.props`/`Directory.Packages.props`. Os assets registram
  `SdkAnalysisLevel 10.0.400` e auditoria NuGet habilitada
  (`enableAudit`, nível baixo, modo all) — observação local, **não** SDK
  fixado nem resultado de auditoria de vulnerabilidades.
- **Arquitetura/runtime:** win-x64, framework-dependent; frameworks
  Microsoft.NETCore.App 10.0.0 e Microsoft.WindowsDesktop.App 10.0.0
  (runtimeconfig local); WebView2 Evergreen é pré-requisito externo do
  usuário (não empacotado/baixado pelo pacote, conforme DESK-19A). Se o
  pacote final for autocontido, o runtime .NET entra no SBOM com seus
  avisos.
- **Avisos de terceiros:** nenhum `LICENSE`, `NOTICE`,
  `THIRD-PARTY-NOTICES` ou `.nuspec` na cópia (nem em `bin/` local).
  Estado: **pendente** — preservar/conferir avisos do WebView2,
  System.Management/System.CodeDom e do runtime no pacote real (20C),
  junto da decisão de licença (20A). Hash prova integridade, não
  identidade nem licença.
- **Fora do .NET:** ferramentas Python (`tools/`, `tests/`) usam só
  biblioteca padrão e módulos locais; sem `package.json`/dependências JS
  (scripts do dashboard são arquivos locais); Inno Setup é ferramenta de
  build do instalador (script gerado, compilador não redistribuído).

## 4. Privacidade

**Desktop (fluxo candidato à beta):**

- **Coletado (local, somente leitura):** identidade da estação/usuário/
  domínio exibidos na tela (`ReadStatus.cs`), hardware, software instalado
  (nome/versão/fabricante/data/origem), eventos do Windows (amostra),
  inicialização, configuração de rede (adaptadores, MAC, IPv4, gateway,
  DNS), estado do Defender/firewall/BitLocker/UAC e histórico de detecções
  do Defender projetado sem caminho pessoal. Coleta ao abrir/atualizar;
  monitoramento opcional 5/15 min só com janela ativa, desligado por
  padrão.
- **Persistido:** preferências visuais (tema/efeitos) em `localStorage` do
  perfil WebView2 local (`%LOCALAPPDATA%\SentinelCore\DesktopMockWebView2`);
  histórico somente em arquivo JSON escolhido pelo usuário (≤20 coletas,
  ≤32 KiB, resumos minimizados sem identificadores diretos, não
  autenticado). Sem serviço, sem armazenamento protegido, sem gravação
  silenciosa de diagnóstico.
- **Exportado:** relatório HTML/JSON minimizado por projeção explícita
  (`ReadReport.cs`: sem identidade, caminhos, linhas de comando ou payload
  de eventos; inclui ID de coleta e horários — correlação possível) e
  histórico JSON minimizado; ambos só por ação do usuário, em unidade fixa
  local, com aviso para revisar antes de compartilhar. Nenhum envio de
  arquivos pessoais por padrão.
- **Consentimento:** salvamento automático de histórico exige escolha por
  abertura e termina ao fechar; exportações e testes ativos de rede são
  gestos explícitos; vistoria/atualizações têm confirmação de escopo.
- **Telemetria/rede:** **telemetria ausente** no desktop — nenhum envio
  automático identificado; rede apenas nos testes ativos sob demanda
  (ping/DNS do destino autorizado) e nenhuma rede na verificação de
  versão (fixture offline; candidato HTTPS de laboratório não é chamado
  pelo fluxo). Navegação WebView2 restrita ao documento local embutido,
  downloads/permissões negados, sem autofill/senha.

**Legado (fora da beta, ver §1):** coleta mais ampla com elevação, grava
`config.json` (empresa/técnico/pasta de relatórios/webhook), logs,
histórico, backups e relatórios HTML/JSON/CSV com estação/técnico/empresa,
e pode postar alerta em webhook configurado. É o principal risco de
privacidade/configuração corporativa se fosse distribuído — reforça a
exclusão do pacote beta e a varredura de `config.json`/relatórios reais na
base canônica.

## 5. Textos públicos honestos — achados com arquivo

- **Desktop (`dashboard.html`/`dashboard.js`):** sem "computador
  limpo/protegido", sem score de segurança e sem promessa de desempenho;
  declara "sem índice global", "não substitui o antivírus", "nenhuma
  correção executada" e produção bloqueada onde aplicável. "Proteção em
  tempo real" (`dashboard.js`) é o estado informado do Defender, não
  recurso próprio — manter essa atribuição explícita. Título "Saúde da
  estação" deve continuar acompanhado dos estados por regra/desconhecido,
  nunca virar selo de saúde integral.
- **README histórico (`README.md`):** descreve o legado como produto
  (índice de saúde 0–100, otimização, correções automáticas, agendamento
  SYSTEM, capturas `docs/img/`) — para a beta pública exige reescrita
  orientada ao usuário final (20C), separando histórico de instruções
  vigentes; não reutilizar essas promessas para o desktop somente leitura.
- **Legado (`StationCare.ps1`, `src/ui.html`):** "Índice heurístico
  (legado)"/score 0–100, "Otimização para trabalho", "limpeza segura" e
  ganho implícito de desempenho (ex.: dual channel "mais rápido") —
  inaceitáveis como texto da beta; mais um motivo para fora do pacote.
- **Assinatura/SmartScreen:** nenhum texto público atual promete
  assinatura; `dashboard.html` declara "Licença e assinatura pendentes" e
  os LEIA-ME do DESK-19 comunicam "editor desconhecido"/SmartScreen sem
  instruir desativar proteções. Manter: assinatura ≠ segurança, hash ≠
  identidade; nenhuma instrução para contornar SmartScreen/UAC.
- **Atualizações:** texto da prévia offline está honesto ("consulta real,
  download e instalação ainda indisponíveis"); o problema é REL-01
  (presença no fluxo), não a redação.

## 6. Pendências que esta auditoria não fecha

1. Ocultar/remover da beta os itens OC da matriz (mudança de UI futura,
   fora desta entrega documental) e homologar os SL em 20D.
2. Varredura definitiva de segredos/dados pessoais na base canônica
   destinada à publicação (histórico, artefatos, binários, metadados de
   autoria, `config.json`/relatórios reais se existirem).
3. SBOM final a partir do restore/pacote canônicos: confirmar transitivas,
   fixar fonte NuGet e SDK (`global.json`/lockfile avaliados), incluir
   avisos de terceiros e runtime se autocontido.
4. Direitos/licença (SEC-01A, DESK-20A) e decisão de assinatura continuam
   gates do mantenedor; nada aqui autoriza publicar.

Não executado: C#/PowerShell/WPF, validação Windows integral, homologação
visual/funcional, restore/publish e varredura da base canônica.
