# SentinelCore

**Diagnóstico, manutenção, otimização e segurança complementar para Windows.**
Para usuários pessoais e profissionais de TI. Baixe o instalador pronto ou o ZIP portátil em [Releases](https://github.com/JoaoL0pez/SentinelCore/releases) — não é preciso compilar. Requer Windows 10/11 x64 e Microsoft Edge WebView2 Runtime (externo, não baixado pelo SentinelCore). Binários ainda não assinados digitalmente: o Windows SmartScreen pode avisar; confira o `SHA256SUMS.txt` da release.

O que funciona nas betas públicas: diagnóstico e vistoria de segurança ao lado do Defender; limpeza real reversível (quarentena com Desfazer, nada excluído) de temporários/caches fechados; otimização de inicialização do usuário reversível; reparos rápidos de catálogo fechado com confirmação; atualizador pelo GitHub somente por gesto, com conferência de hash e sem downgrade; antivírus em evolução — vistoria de arquivos/pastas/sistema com limites, assinaturas e regras locais, monitoramento opcional de Downloads e tempo real opcional desligado por padrão, processo ativo com consentimento, varredura agendada opcional, backup versionado opcional contra ransomware, navegação segura de URLs, proteção local de e-mail/anexos, feed de assinaturas e reputação de rede somente por gesto (reputação envia só o SHA-256, nunca o arquivo).

Limites honestos: não é antivírus completo, não substitui o Defender, o tempo real não intercepta execução e tem cobertura parcial, e “sem sinais” nunca é garantia de limpo/seguro. Licença Apache-2.0 com ressalva no `NOTICE` sobre código herdado (SEC-01A).

## Code signing policy

Os binários atuais **não são assinados digitalmente**; o Windows
SmartScreen pode avisar e o `SHA256SUMS.txt` de cada release deve ser
conferido. A assinatura gratuita via SignPath Foundation está
preparada e ainda não submetida (ver `docs/ASSINATURA_SIGNPATH.md`);
quando aprovada, esta seção passará a declarar: "Free code signing
provided by SignPath.io, certificate by SignPath Foundation".
Assinatura identifica o publicador; não prova que o software é seguro.

O restante deste README descreve o painel HTTP legado histórico; ele não é o roteiro de uso da beta desktop. Consulte [estado atual](docs/ESTADO_ATUAL.md) e [créditos](AUTHORS.md).

![Ícone do SentinelCore](desktop/SentinelCore.Desktop/Assets/sentinelcore.png)

> Versão empresarial do [Otimizador Empresarial](https://github.com/PedroJcodificador/otimizador-pc-windows), reescrita com painel interativo, correções de bugs e novos módulos. A análise técnica do projeto original está em [`docs/ANALISE_SISTEMA_ORIGINAL.md`](docs/ANALISE_SISTEMA_ORIGINAL.md).

---

## Sumário

- [Início rápido](#início-rápido)
- [Telas](#telas)
- [Módulos](#módulos)
- [Modo automático (GPO, RMM, tarefa agendada)](#modo-automático)
- [Segurança](#segurança)
- [Estrutura do repositório](#estrutura-do-repositório)
- [Desenvolvimento](#desenvolvimento)
- [Documentação](#documentação)

## Início rápido

**Referência histórica do painel legado.** Para a regressão local autorizada, use o desktop já compilado (`SentinelCore.exe`); não inicie o motor elevado nem agende comandos legados para testar a identidade.

> **FND-05A — estado de desenvolvimento:** limpeza real, manutenção completa e modo automático temporariamente bloqueados. A auditoria de temporários não exclui arquivos e não estima espaço recuperável. O modo automático retorna 3 antes da elevação. As descrições e imagens históricas de outros módulos não significam autorização ou homologação de remediações reais. Não publicar nem implantar sem os gates do projeto.

1. Baixe o repositório (**Code › Download ZIP**) e extraia em uma pasta da estação, por exemplo `C:\TI\StationCare`.
2. Dê dois cliques em **`StationCare.bat`**.
3. Aceite a permissão de administrador (UAC). O painel abre no navegador padrão.

Requisitos: Windows 10 ou 11, PowerShell 5.1 (nativo do Windows), conta com permissão de administrador e um navegador (o Edge já vem instalado). Não é preciso instalar nada nem baixar dependências.

| Arquivo | Função |
|---|---|
| `StationCare.bat` | Abre o painel interativo (1 clique) |
| `StationCare_Automatico.bat` | Suspenso em FND-05A (código 3) |
| `StationCare.ps1` | O sistema completo: motor, servidor local e interface embutida |

Pastas criadas na primeira execução, ao lado do script: `relatorios\`, `backup\`, `logs\`, `historico\`.

## Telas

As capturas históricas em `docs/img/` mostram o painel legado StationCare,
com dados de demonstração, índice de saúde e ações administrativas que não
representam a beta SentinelCore somente leitura. Elas foram retiradas da
apresentação deste README e ficam em quarentena documental; ver
[marca, ícone e capturas](docs/MARCA_E_CAPTURAS.md).

Novas capturas públicas do SentinelCore só devem ser adicionadas com dados
sintéticos ou sanitizados, sem nome de máquina, usuário, rede, histórico ou
estado real de segurança, e sem prometer limpeza, reparo, proteção ou ganho
de desempenho que a beta não entrega.

## Módulos

Cada módulo mostra, antes de executar, **o que faz**, **o que não faz**, **o tempo estimado** e **o nível de risco** (somente leitura, baixo/reversível ou moderado).

| Grupo | Módulo | O que entrega |
|---|---|---|
| — | **Visão geral** | Índice de saúde (0–100), RAM, CPU, disco, tempo ligado, último desligamento (inesperado em destaque), alertas em tempo real e últimas execuções |
| Diagnóstico | **Diagnóstico completo** | Identificação, hardware (SMART, pentes de RAM, bateria), segurança (antivírus, firewall, BitLocker, UAC), atualizações, rede e desempenho. Relatório **HTML imprimível + JSON**, com nº do chamado, técnico e empresa |
| Diagnóstico | **Análise de problemas** | Mede CPU, memória e disco por 5 s e cruza com o histórico do Windows para explicar lentidão, telas azuis (15 códigos traduzidos), desligamentos inesperados, câmera, microfone, áudio, rede e impressão. Mostra evidência e recomendação |
| Diagnóstico | **Correções automáticas** | Reiniciar (com aviso de 2 min e botão para cancelar), reiniciar dispositivo, reativar câmera, liberar privacidade, iniciar serviços, renovar IP, limpar DNS, destravar fila de impressão, teste de memória. Só executa o que o técnico marcar |
| Manutenção | **Auditoria de limpeza** | Tamanho lógico observado de temporários do Windows e do perfil do processo, sem exclusão, com cobertura explícita |
| Manutenção | **Otimização** | Ponto de restauração, alto desempenho (só em desktop), sem sugestões e apps patrocinados, sem atraso de inicialização, TRIM/desfragmentação. Animações e apps em segundo plano são opcionais |
| Manutenção | **Inicialização** | Lista por usuário com estado e recomendação (Manter / Avaliar / Pode desativar). **Ativa e desativa no próprio painel**, com backup |
| Manutenção | **Manutenção completa** | Suspensa em FND-05A |
| Reparo | **Rede** | IP e velocidade do link, latência do gateway, tempo do DNS, HTTPS, proxy WinHTTP, fonte de horário, sinal do Wi-Fi. Reset de Winsock/TCP-IP opcional |
| Reparo | **Reparo do Windows** | DISM RestoreHealth, SFC e CHKDSK com saída ao vivo e interpretação do resultado |
| Reparo | **Atualizações** | Consulta WSUS, Intune ou Windows Update e instala só as selecionadas, com ponto de restauração |
| Gestão | **Inventário de software** | Programas da máquina (32/64 bits) e dos perfis, com filtro e exportação **CSV** |
| Gestão | **Relatórios e histórico** | Arquivos gerados e o histórico de execuções da estação |
| Gestão | **Backups e desfazer** | Mostra cada valor alterado e restaura tudo de uma vez |
| Gestão | **Configurações** | Empresa, técnico, pasta de rede dos relatórios e webhook de alerta |

O **painel de atividade** (lateral) mostra a fase, a etapa atual, a barra de progresso, o tempo decorrido e o log colorido de tudo que está sendo feito, com solicitação de cancelamento cooperativo apenas para consultas classificadas. A parada forçada pelo painel foi retirada. A FND-06B exige confirmação de risco nas tarefas legadas classificadas, inclusive rede e busca de atualizações; não substitui autorização corporativa nem libera remediações do desktop.

## Modo automático

```bat
StationCare_Automatico.bat -PastaRelatorio "\\servidor\ti\relatorios" -Empresa "Minha Empresa" -WebhookUrl "https://..."
```

Comando histórico: não executar/agendar nesta etapa. Retorna código 3 sem iniciar manutenção. Os códigos abaixo representam o contrato histórico, não uma execução disponível.

| Código de saída | Significado |
|---|---|
| `0` | Estação saudável |
| `1` | Pontos de atenção |
| `2` | Problema crítico |
| `3` | Falha na execução |

Com `-WebhookUrl` (Teams via Workflows/Power Automate), envia um cartão adaptável quando houver problema crítico ou saúde abaixo de 85.

Agendar toda sexta às 18h (prompt como administrador):

```bat
schtasks /Create /TN "StationCare Manutencao" /SC WEEKLY /D FRI /ST 18:00 /RU SYSTEM /RL HIGHEST /TR "powershell.exe -NoProfile -ExecutionPolicy Bypass -File C:\TI\StationCare\StationCare.ps1 -Automatico"
```

## Segurança

- O painel escuta **somente em `localhost`**, numa porta aleatória, e toda chamada de dados ou ação exige um **token** em cabeçalho, gerado a cada abertura. A página estática não contém a credencial. A expiração por atividade real será revisada na FND-04B.
- O navegador abre com o usuário comum. Só o motor roda como administrador.
- Todo valor de registro alterado é salvo em `backup\registro.json` **antes** da mudança, e a tela **Backups e desfazer** restaura tudo. Otimização e atualizações criam ponto de restauração do Windows.
- As correções automáticas são dados validados (tipo + parâmetro) executados por um despachante fixo. Nenhum código é montado a partir de nomes de dispositivos.
- Nunca apaga Documentos, Downloads, Área de Trabalho, histórico, senhas, cookies ou logins. Temporários com menos de 1 dia e arquivos em uso são preservados.
- PowerShell puro, sem binários nem downloads de terceiros: todo o código pode ser auditado.

Detalhes em [`docs/ARQUITETURA.md`](docs/ARQUITETURA.md#segurança-do-painel).

## Estrutura do repositório

```
StationCare.ps1              Sistema completo (gerado a partir de src/)
StationCare.bat              Lançador do painel (1 clique)
StationCare_Automatico.bat   Lançador do modo automático
src/                         Código-fonte dividido por módulo
  01_base.ps1                Parâmetros, lançador, configuração, log, registro com backup, status ao vivo
  02_diagnostico.ps1         Diagnóstico completo e relatório HTML/JSON
  03_analise.ps1             Análise de causas prováveis e correções automáticas
  04_limpeza_otimizacao.ps1  Limpeza (com simulação), otimização e inicialização
  05_rede_reparo_updates.ps1 Rede, reparo, atualizações, inventário, manutenção completa, desfazer
  06_tarefas.ps1             Histórico, webhook, despachante de tarefas e modo automático
  07_servidor.ps1            Servidor HTTP local e runspace de tarefas
  ui.html                    Interface do painel (HTML/CSS/JS sem dependências)
tools/
  build.py                   Monta o StationCare.ps1 (UTF-8 com BOM + CRLF)
  pscheck.py                 Verificação de balanceamento de delimitadores do .ps1
  mock_server.py             API simulada para desenvolver a interface fora do Windows
docs/
  ANALISE_SISTEMA_ORIGINAL.md
  ARQUITETURA.md
  GUIA_DO_TECNICO.md
  img/                       Prints do painel
```

## Desenvolvimento

Edite os arquivos em `src/` e gere o script final:

```bash
python tools/build.py          # gera StationCare.ps1 e os dois BATs na raiz
python tools/build.py --check  # confere os três artefatos, sem gravá-los
python tools/pscheck.py StationCare.ps1
```

Para trabalhar na interface sem Windows, use a API simulada:

```bash
python tools/mock_server.py 8765 5    # porta, duração da tarefa simulada (s)
# abra a URL com #t= exibida pelo mock (credencial fictícia)
```

Não edite o `StationCare.ps1` diretamente: ele é sobrescrito pelo build.

No Windows com SDK .NET 10, `python tools/check_desktop_build.py` compara dois builds limpos do desktop no mesmo caminho temporário. O validador consolidado também executa essa conferência após o build habitual. Não é garantia de reprodutibilidade entre computadores ou SDKs; não altera o aplicativo existente.

## Documentação

- [Guia do técnico](docs/GUIA_DO_TECNICO.md): fluxo de atendimento, interpretação do índice de saúde e solução de problemas do próprio painel.
- [Arquitetura](docs/ARQUITETURA.md): lançador, servidor, runspace, API, formato dos relatórios e backups.
- [Análise do sistema original](docs/ANALISE_SISTEMA_ORIGINAL.md): funcionalidades, pontos fortes e os 12 problemas corrigidos.
- [Homologação em VM isolada](docs/HOMOLOGACAO_VM.md): matriz, critérios, evidências e gates; procedimento ainda não executado em VM.
- [Identidade e compatibilidade](docs/IDENTIDADE_COMPATIBILIDADE.md): nomes exibidos, artefatos legados, migração futura e créditos.
- [Histórico de versões](CHANGELOG.md).

---

Davi de Souza Freitas · [github.com/davifreitax](https://github.com/davifreitax) · [linkedin.com/in/davifreitax](https://linkedin.com/in/davifreitax)

### FND-06C — estado terminal do legado

No painel HTTP legado, apenas sucesso reportado após finalização do pipeline atinge 100%; parcial, falha e cancelado permanecem abaixo desse limite. Pedido de cancelamento não garante interrupção nem rollback. O desktop permanece separado e nenhuma operação administrativa real foi habilitada por este incremento.

## Atualização portátil e histórico da sessão (candidato DESK-08A/B)
O desktop permite iniciar nova coleta de leitura pelo botão nativo Atualizar diagnóstico. A exportação continua restrita à coleta atual consolidada; a tela Histórico reúne até 20 resumos da abertura atual, sem gravação em disco. Não representa monitoramento em segundo plano, histórico protegido, intervenção ou serviço instalado. Ver estado e limites em docs/ESTADO_ATUAL.md.

## Monitoramento portátil opcional (candidato DESK-08C/D)
O botão Auto permite desligar ou selecionar 5/15 minutos após a conclusão de cada diagnóstico. Desligado por padrão a cada abertura; somente janela ativa, sem serviço, sem persistência. Histórico inclui CPU/RAM utilizados, disco livre, horário da amostra, duração e variação entre as duas últimas coletas. Timeout bloqueia repetição até reabrir; zero regras conhecidas desliga o automático. Candidato condicionado a aceite prático e medição de recursos no Windows.

## Arquivo histórico e gráficos (candidato DESK-08E/F)
Histórico na barra superior permite salvar um JSON novo com até 20 coletas da sessão ou abrir um arquivo salvo, em unidade fixa local. A sessão continua volátil; a persistência depende da exportação explícita. Arquivo aberto aparece separado, não autenticado e não altera diagnóstico atual. Gráficos por ordem de coleta com CPU/RAM utilizados e disco livre; lacunas são desconhecidas. Não é armazenamento protegido do serviço.

## Observação portátil de recursos (SVC-07C/D e DESK-08G candidato)
Ferramentas opcionais de desenvolvimento para observar o host principal e resumir arquivo histórico exportado, sem serviço, elevação ou aprovação de desempenho. Consulte [ensaio de recursos](docs/ENSAIO_RECURSOS.md).


## SVC-07E/F — observação parcial da coorte WebView2

SVC-07E/F (candidato): ferramenta separada `tools/medir_arvore_portatil.py` para coorte fixa de host Release e descendentes WebView2 observados por metadados Toolhelp. Somente leitura, PID raiz explícito e caminho exato; filhos por nome, ancestralidade e ordem de criação, handles vivos e coorte igual antes/depois de cada amostra. Nenhuma autenticação de fornecedor/exclusividade, identificação de processo no JSON, contagem de ciclos, persistência automática ou aprovação de gate. Mudança de coorte, erro ou regressão individual invalida a janela. 14 novos testes Python de fixtures aprovados localmente; previsão 1069 testes; Windows pendente. Serviço, ACL, WMI de laboratório, SVC-G05 e publicação permanecem bloqueados. Ver [procedimento de ensaio](docs/ENSAIO_RECURSOS.md).


SVC-07G/H: `tools/medir_arvore_portatil.py --details --progress` permite detalhamento anônimo e progresso opcional em ensaios de leitura. Consulte [ensaio de recursos](docs/ENSAIO_RECURSOS.md); não constitui homologação integral.

DESK-08H/I (candidato): duração da última coleta por fonte no menu Histórico, somente leitura e em memória; sem persistência automática. Consulte [ensaio de recursos](docs/ENSAIO_RECURSOS.md).

## DESK-08J — observação interna da segurança

O relatório local de duração (Histórico > Duração da última coleta) passa a detalhar as três consultas de segurança, sem modificar o diagnóstico.


### Central de soluções rápidas (candidato DESK-09C/D)

Consultas locais e triagem das condições do diagnóstico atual. As remediações administrativas ainda estão indisponíveis; veja o guia técnico e as restrições de segurança.

## DESK-09E/F — observações locais consecutivas

DESK-09E/F (candidato): Segurança apresenta mudanças das quatro regras SEC entre duas coletas locais consecutivas, e Soluções rápidas lista condições de atenção/críticas repetidas nas duas amostras. Desconhecido é disponibilidade de evidência, não perda/recuperação; ausência de mudança não comprova ausência de ameaça. Comparação somente após resumo terminal coerente, em ordem temporal; timeout, resumo inválido ou contagens divergentes interrompem a sequência. Nova coleta oculta comparações anteriores; histórico importado não participa. Apenas projeção volátil de IDs/estados e horário, sem nova coleta, novos limiares, persistência, rede, ação administrativa, inferência causal ou alteração do Defender. ADR-0009 continua proposta. 9 novos testes Python estáticos, 133 testes Python desktop e fixtures JS em Node aprovados localmente; previsão 1128 testes Windows (325 PS, 460 Python, 343 C#).


## DESK-09G/H — central de alertas e observações Defender

DESK-09G/H (candidato): Central de alertas no Dashboard substitui quatro cartões provisórios duplicados; apresenta crítico, atenção e não confirmado em ordem de prioridade a partir das 14 regras existentes, somente após resumo terminal coerente. Timeout explicitado; nova coleta e inconsistência ocultam evidência anterior. Segurança acrescenta orientação conforme modo do Defender, sem tratar modos diferentes de Normal como falha automática, e compara modo e quatro indicadores booleanos (serviço, antivírus, tempo real, adulteração) entre amostras consecutivas válidas em memória. Distingue desconhecido de falso; lacuna ou timeout interrompe comparação, mudança não demonstra incidente ou reparo. Sem novos coletores, novas regras nativas, limiares, persistência, comandos, rede, elevação, alteração do Defender ou alegação de eficácia. 10 novos testes Python de contrato; 143 testes Python desktop e fixtures JS em Node aprovados localmente (DOM fictício, `node tests/desktop_alert_fixtures.js` a partir da raiz). Previsão 1138 testes Windows (325 PS, 470 Python, 343 C#). Windows e homologação real pendentes; armazenamento protegido, serviço e remediações continuam bloqueados pelos gates; ADR-0009 segue proposta.

DESK-10A (candidato): Histórico oferece salvamento automático por sessão, com seleção nativa de arquivo local e limite de 20 resumos. Arquivo não autenticado, separado do diagnóstico atual; não é auditoria protegida. Homologação Windows pendente.

DESK-10B/C (candidato): Configurações permite salvar ou restaurar tema e efeitos no perfil local WebView2; não reativa monitoramento nem histórico automático. Painel de armazenamento informa estado da sessão e limites, sem auditoria protegida.


Fechamento DESK-10C-CHECKPOINT (07/12/2026): validacao tecnica Windows de 1159 testes (325 PowerShell, 483 Python, 351 C#), 30 etapas e 61 arquivos antes do registro; homologacoes declaradas em seis blocos (38 criterios no total). Consulte `docs/validacoes/DESK-10C-CHECKPOINT.json` e a evidencia gerada pelo registrador. Os registros de candidato anteriores sao historicos; o aceite aplica-se apenas aos cenarios declarados. Integracao Git pendente. Sem novo aceite de gates de servico, ACL, protecao, remediacao ou desempenho de producao.

## SVC-03C/05I/01F — composição do serviço de leitura (candidato)

Os componentes de laboratório de leitura, identidade, histórico e retomada passam a ser compostos no processo de testes. Não há serviço residente ou instalação; o modo portátil permanece independente. A validação consolidada exige Windows e o relatório integral; gates de WMI, IPC, ACL e instalação exigem VM autorizada. Ver `docs/evidencias/SVC-03C_05I_01F.md`.

## SVC-01G/02H — executável dedicado e ensaio de máquina (candidato)

O projeto separado `SentinelCore.ServiceLab` prepara o binário de laboratório para o futuro serviço, não é um serviço SCM. A validação consolidada exercita somente o modo fictício. A coleta única de máquina é reservada a VM autorizada; ver `docs/evidencias/SVC-01G_02H.md`. Nenhuma alteração no modo portátil.

## Fechamento da fase de laboratório — 07/12/2026

Relatório Windows UTC 2026-12-07T20:06:25.549097+00:00, SHA-256 `2d7a09e08ca61015b7e8c421fae6f741f6b84b16ca19da2bd174d7bf1757da2e`: 1230 testes (325 PowerShell, 505 Python, 400 C#), 30/30 etapas, 46 arquivos antes do fechamento, entradas e Git estáveis, build desktop sem erros/avisos e reproduzível (SDK 10.0.404). Oito casos físicos SVC-05J aprovados. Integração Git pendente. Aprovação restrita a fixtures e processo finito de laboratório. Sem WMI real, token dedicado, sessão 0, transporte autenticado, ACL de produção, âncora durável, crash real, SCM, remediação ou publicação. Gates SVC-G02 a G07 permanecem abertos. O hash do bundle desktop não cobre ServiceLab. Consulte `docs/validacoes/SVC-05J-CHECKPOINT.json`. Registrar manifesto no Windows original e integrar na main local sem push. Gerar ZIP e contexto pós-merge. Retomar SVC-02G/H em VM autorizada com snapshot e conta padrão, antes de identidade dedicada, IPC, ACL, consumo e instalação; não executar ensaio WMI na estação real.


## DESK-11A/B — recorrências de eventos e orientação de investigação (candidato)

Reutiliza a amostra local DESK-05C1 dos últimos sete dias (até 100 eventos por canal Sistema/Aplicativo). Agrupa por canal, provedor e ID, exige pelo menos dois horários distintos na precisão de milissegundos; sem unir amostras sobrepostas. Ordena pelo nível mais grave, quantidade de horários e horário recente. Diagnóstico mostra até dez grupos antes da paginação, respeitando filtros; Central de alertas resume a amostra completa independentemente dos filtros. Orientações fixas para reinicializações inesperadas, relato de erro do sistema, falhas de serviço e aplicativo, com alternativa genérica. Cobertura parcial, indisponibilidade e nova coleta explicitadas; não preserva grupos anteriores. Recorrência não comprova mesma causa, aplicativo, serviço ou incidente; zero não comprova ausência de falhas. Sem novas consultas, novas regras de saúde, persistência, rede, IPC, comandos, alteração de serviços ou remediação. Mantém as 14 condições e gates de VM.

## DESK-11C/D/E — contexto temático, prioridades e resumo de investigação (candidato)

DESK-11C: associação exclusivamente temática de grupos recorrentes do canal System com alertas nativos atuais: Service Control Manager (IDs 7000, 7001, 7009, 7011, 7023, 7024, 7031, 7034) com SVC-001/002/003; Microsoft-Windows-DNS-Client 1014 com NET-004. Não confirma o serviço, incidente, falha de resolução atual ou causa. Reutiliza a amostra DESK-11A/B já validada, sem filtros da tela e sem agregar eventos de ciclos diferentes. Só no fechamento de ciclo consistente, sem timeout; horário da amostra e da regra dentro do limite temporal conservador [consolidado menos duração, consolidado], não prova início exato nem simultaneidade. Cobertura parcial explícita; ausência de associação não exclui relação. DESK-11D: ordena Soluções rápidas pela gravidade nativa (crítico, atenção, desconhecido), depois recorrência nas duas últimas coletas válidas em ordem temporal, depois presença de contexto temático; empates mantêm ordem do catálogo. Nenhum peso altera as 14 regras nem suas contagens. DESK-11E: resumo na Central de alertas com total de alertas, não confirmadas e primeira prioridade; painel de até três prioridades com evidência, horário, recorrência, até três grupos temáticos por regra e orientação existente. Lista completa preservada. Limpa ao iniciar nova coleta ou resumo inválido/inconsistente. Timeout não compara contexto; desconhecido não recebe associação nem conselho de reparo. Sem nova consulta, comando, intenção nativa, exportação, persistência, rede, IPC, elevação ou remediação. Gates de VM permanecem abertos.


## DESK-11F/G/H — tendências e condições em três coletas locais (candidato)

DESK-11F: reutiliza o fechamento de ciclo consistente do DESK-11C/D/E; uma janela separada e volátil retém somente as três últimas coletas locais consecutivas, com percentuais minimizados e estados das 14 regras. Não altera o histórico existente de 20 registros, exportações, arquivo importado ou relatório. Ciclo inválido, inconsistente, sem regras conhecidas, com timeout ou horário de conclusão não crescente interrompe a sequência; intervalo de conclusão superior a 20 min inicia nova janela. Cada observação exige horário dentro do limite conservador [consolidado menos duração, consolidado], ordem estritamente crescente, pelo menos 5 min da primeira à última e até 20 min entre adjacentes; valor/estado desconhecido ou horário inválido impede comparação daquela métrica/regra. Percentuais inteiros 0–100 e horário coincidente com a regra básica. Não comprova simultaneidade, cobertura contínua ou causa.

DESK-11G: CPU/RAM crescentes ou disco livre decrescente em três medições monotônicas (igualdade intermediária permitida) e variação total desfavorável de pelo menos 10 pontos percentuais recebem indicador informativo. Exibe valores, variação e período; não calcula previsão, taxa por hora, média ou nova severidade. Mantém os limiares das 14 regras e ordem das recomendações. DESK-11H: compara estados conhecidos de cada regra na mesma janela: três alertas; sem alerta após dois alertas; alerta apenas no meio; alerta apenas na última amostra. Outros padrões não classificados; não equivale a reparo, causa ou persistência contínua. Central de alertas resume contagens e cobertura; Histórico mostra detalhes separados. Oculta durante nova coleta; não usa arquivo importado. Nenhuma consulta adicional, timer, intenção nativa, rede, privilégio, nova persistência ou remediação. Gates de VM permanecem abertos.

Nove testes Python estáticos adicionais; 198 testes Python desktop e três fixtures Node locais (recorrência, investigação e tendência) com DOM fictício aprovados. Node não é dependência nova da validação Windows. Previsão: 1284 testes (325 PS, 559 Python, 400 C#), 31 etapas. Build .NET e homologação funcional pendentes. Otimização de coletores não incluída: requer evidências de duração antes de alterar consultas.

## Fechamento DESK-11A/H (08/12/2026)

DESK-11A/H: relatorio Windows UTC 2026-12-08T18:22:07.616595+00:00, SHA-256 78c530c0ce096d5854b255dcb81b195818c3b8ac76df15c6c368820ba1f3cf46; branch feature/inteligencia-diagnostico, base 23acb9061f3fd9c2ea35dd7edbce1681d16207cc. 1284 testes (325 PowerShell, 559 Python, 400 C#), 31/31 etapas, 23 arquivos consistentes, entradas estaveis, compilacao sem avisos/erros. Mantenedor confirmou 15/15 criterios funcionais em tres grupos de cinco, incluindo os casos condicionais quando aplicaveis; nao forneceu valores ou exemplos especificos de tendencias ou eventos. Suites cumulativas: 1266, 1275 e 1284, nao somar. Sem novas consultas, remediacao, servico instalado, assinatura ou publicacao. Integracao Git pendente. Consulte `docs/validacoes/DESK-11H-CHECKPOINT.json` e `docs/evidencias/DESK-11H-CHECKPOINT.md` (registro pelo registrador no Windows).


## DESK-12A/B/C/D — desempenho (candidato)

DESK-12A/B: três ciclos manuais na estação do mantenedor (5954/5906/5976 ms), BitLocker 5014/5029/5010 ms com falha (84,4% agregado); dois eventos 5858 com 0x80041003, associação temporal sem identificação confirmada do PID. DESK-12C/D (candidato): espera local de 15 min após negativa explícita da própria consulta BitLocker, manual/periódica, sem armazenar saúde; SEC-004 desconhecido, tentativa no próximo ciclo após expiração ou reabertura; demais consultas intactas. Duração local schema 3, distingue `acesso_negado` e `adiada_acesso_negado` só no detalhe BitLocker. Sem elevação, persistência, mudança de ACL, serviço ou remediação. Não promete cobertura equivalente durante a espera nem ganho no primeiro ciclo; custo de CPU/RAM/I/O não medido. 8 novos C# preparados e 1 Python de ledger; previsão 1293 testes, 31 etapas. Homologação e comparação DESK-12E pendentes. Ver `docs/evidencias/DESK-12A_B_C_D.md`.

## Fechamento DESK-12A/E (08/12/2026)

DESK-12A/E: relatorio Windows UTC 2026-12-08T18:49:22.401702+00:00, SHA-256 1bd372aeb1458dc88f0d8091f1fcd30ceb6a78da9cfdbeeb2f929d66c4b00726; branch feature/otimizacao-desempenho, base b6ce991bd35f7226fbf6da5b7f9a01c3bd2a8b09. 1293 testes (325 PowerShell, 560 Python, 408 C#), 31/31 etapas, 20 arquivos consistentes, entradas estaveis, compilacao sem erros/avisos. Mantenedor confirmou 5/5 criterios funcionais. Meta exploratoria de latencia abaixo de 2 s atingida em duas coletas com adiamento (908 e 1336 ms; media 1122 ms contra 5945,33 ms em tres ciclos anteriores; reducao 81,13%). Nova tentativa: 6800 ms, BitLocker acesso_negado 5015 ms. Integracao Git pendente.

Comparacao de latencia de uma estacao, tres amostras antes e duas adiadas depois; nao representa todos os ciclos, CPU, memoria, I/O ou outras estacoes. Primeira tentativa e nova tentativa apos expirar podem permanecer lentas. SEC-004 desconhecido durante negativa/adiamento; 14 regras mantidas, cobertura BitLocker indisponivel. Sem nova prova de protecao, servico, remediacao ou gate de VM. Consulte `docs/validacoes/DESK-12E-CHECKPOINT.json` e `docs/evidencias/DESK-12E-CHECKPOINT.md` (registro pelo registrador no Windows).

## PROT-04B/05B/06B — revisão passiva de proteção

PROT-04B/05B/06B (candidato, 08/12/2026): revisão passiva da postura de proteção, sem scanner ou monitoramento comportamental de produção. PROT-04B apresenta cobertura separada de quatro regras SEC e cinco indicadores suplementares Defender (modo e quatro flags); só usa fechamento local consistente, sem timeout, com horários válidos. Regras SEC exigem horário entre consolidado menos duração e consolidado; Defender é consultado depois de report.ConsolidadoUtc e antes da mensagem terminal, exigindo horário entre consolidado e consolidado mais duração. São limites conservadores, não horários exatos de início/fim nem simultaneidade. PROT-05B destaca condições nativas adversas e lacunas separadamente; indicadores falsos no modo Normal recebem revisão, modo não Normal pode ser legítimo e WSC sem alerta não identifica o antivírus principal. Nenhum novo alerta nativo, limiar, suspeita de malware ou inferência causal. PROT-06B orientações fixas de revisão com TI, sem alteração de perfil/política, notificações de SO ou resposta. Dashboard resume cobertura; Segurança mostra motivos; oculta na nova coleta e invalidação; arquivo importado não participa. Sem nova consulta, scanner, rede, timer, persistência, permissão, alteração do Defender ou ações reais. ADR-0009 segue proposta; perfis e sinais anteriores continuam inertes; PROT-02/03 (fontes, direitos e cadeia de confiança), PROT-04/05 (inspeção e comportamento reais), PROT-06 (perfis efetivos), PROT-07/08 e gates de VM não encerrados. 7 novos testes Python de contrato, 205 testes Python desktop aprovados localmente; fixture Node com DOM fictício aprovada. Previsão Windows: 1300 testes (325 PS, 567 Python, 408 C#), 31 etapas; build .NET e homologação Windows pendentes. Node não é dependência nova da validação consolidada.

Ver `docs/evidencias/PROT-04B_05B_06B.md`.

## PROT-06B-CHECKPOINT — aceite registrado (08/12/2026)

PROT-04B/05B/06B: relatorio Windows UTC 2026-12-08T19:07:24.422659+00:00, SHA-256 8b0bbea426f54712c5baa937e5206aaf3471a365c3bec1b8c31df8d2aba8d124; branch feature/protecao-complementar, base 933daf576e66c01b1d258e8216afb855db825a7d. 1300 testes (325 PowerShell, 567 Python, 408 C#), 31/31 etapas, 17 arquivos consistentes, entradas estaveis, compilacao sem erros/avisos. Mantenedor confirmou 5/5 criterios funcionais. Revisao passiva de postura, sem novas consultas ou motor de deteccao; integracao pendente. Consulte `docs/validacoes/PROT-06B-CHECKPOINT.json` e `docs/evidencias/PROT-06B-CHECKPOINT.md`. O registro acima de candidato é histórico. ADR-0009 continua proposta; sem inspeção de arquivos, coleta comportamental real, perfil efetivo, inteligencia de ameacas ativa, eficacia antivirus, notificacoes do SO, resposta, quarentena, elevacao ou gate de VM. Cobertura conhecida nao significa protecao integral.

## PROT-04C/D - integridade de arquivo sob demanda

PROT-04C/D (candidato, 08/12/2026; base 503a5a8): PROT-06B integrado conforme Git/contexto do mantenedor, 1300 testes historicos e 5/5 criterios funcionais; impressao tecnica e bundles iguais ao relatorio segundo contexto Windows. PROT-04C adiciona leitura de um arquivo benigno e autorizado, caminho absoluto digitado/colado na janela nativa (sem dialogo de navegacao, argumentos do renderer ou selecao automatica). Recusa lexica de UNC, dispositivos, ADS, segmentos ambiguos, nomes DOS e caminho maior que 259 caracteres; exige DriveType.Fixed, verifica atributos da raiz, ancestrais e alvo (recusa reparse, offline, device e flags de recall observados), tamanho maximo 16 MiB, FileMode.Open/FileAccess.Read/FileShare.Read. Reconfere caminho, comprimento e mtime; verificacoes por caminho sao best effort, nao garantem identidade por handle, ausencia de corridas, redirecionamentos SUBST ou isolamento contra arquivos hostis. Leitura pode gerar efeitos normais do SO/antivirus. PROT-04D calcula SHA-256 incremental em blocos de ate 64 KiB, sem publicar hash parcial; comparacao opcional com 64 hex de referencia informada pelo usuario (sem autenticacao da referencia, sem veredito). Modal exclusivo pausa monitoramento e bloqueia fechamento enquanto worker ativo; prazo de 20 s e cancelamento cooperativos, nao hard timeout. Resultados somente no modal, limpam ao alterar entrada ou repetir; sem armazenamento, exportacao, rede intencional, execucao, elevacao, alteracao do alvo, scanner, reputacao, assinatura digital ou resposta. Diagnostico e 14 regras preservados; sem nova coleta automatica. ADR-0009 segue proposta; confianca de assinatura, cadeia/revogacao, fontes, comportamento, perfis, resposta, homologacao VM e distribuicao pendentes. 4 novos testes Python de contrato, 1 novo teste do ledger e 8 novos casos C# deterministas (nao executados localmente). 209 testes Python desktop e 88 do validador aprovados localmente; build legado --check e pscheck aprovados. Previsao Windows 1313 testes (325 PS, 572 Python, 416 C#), 31 etapas. Compilacao C# e homologacao Windows pendentes. Ver docs/evidencias/PROT-04C_D.md.

## PROT-04D-CHECKPOINT — aceite registrado (08/12/2026)

PROT-04C/04D: relatorio Windows UTC 2026-12-08T19:25:52.109349+00:00, SHA-256 982705d89c6e9ccbd0f321c20a6c0ff2028a5abf253a8b3e49f2b25b4e6379dd; branch feature/inspecao-integridade, base 503a5a8f724dba2226903c76647b3d6555301586. 1313 testes (325 PowerShell, 572 Python, 416 C#), 31/31 etapas, 27 caminhos conferidos e consistentes, entradas estaveis, compilacao desktop sem erros/avisos. Mantenedor confirmou 5/5 criterios funcionais. Inspecao local de arquivo benigno e comparacao SHA-256; integracao pendente. PROT-06B integrado na main 503a5a8 segundo contexto Windows. Consulte `docs/validacoes/PROT-04D-CHECKPOINT.json` e `docs/evidencias/PROT-04D-CHECKPOINT.md`. O registro de candidato e historico. Escopo: um arquivo benigno autorizado, caminho absoluto local digitado/colado, 16 MiB, prazo cooperativo de 20 s. Verificacoes de caminho e atributos best effort; nao comprovam identidade por handle, ausencia de corridas, redirecionamento SUBST ou isolamento hostil. Leitura pode gerar efeitos normais do SO/antivirus; cancelamento real nao foi declarado separadamente. Referencia SHA-256 nao autenticada; igualdade nao demonstra seguranca. ADR-0009 continua proposta. Sem veredito de malware, assinatura digital, reputacao, inteligencia ativa, comportamento real, perfis efetivos, resposta, quarentena, elevacao ou homologacao VM. Nenhuma nova medicao de CPU/RAM/I/O ou latencia.

## PROT-04E/F - avaliacao Authenticode local (candidato)

PROT-04E/F (candidato, 08/12/2026; base 6de250ce074c69d75d3425b07684195965bbd559): PROT-04D integrado na main conforme Git/contexto do mantenedor; 1313 testes historicos e 5/5 criterios; impressao tecnica e bundles iguais ao relatorio segundo contexto Windows. PROT-04E integra chamada opcional WinVerifyTrust, WINTRUST_ACTION_GENERIC_VERIFY_V2, WTD_CHOICE_FILE, UI_NONE e HWND -1, WTD_STATEACTION_IGNORE, CACHE_ONLY_URL_RETRIEVAL, REVOCATION_CHECK_NONE e DISABLE_MD2_MD4. Apenas extensoes .exe/.dll, um arquivo benigno e autorizado, mesmo handle aberto somente leitura para SHA-256, caminho completo requerido pela API, controles e limite de 16 MiB preservados. Nao garante identidade contra corridas de caminho, isolamento hostil, ausencia de trafego de terceiros/OS ou revogacao atual; nao pesquisa catalogos explicitamente. PROT-04F projeta retorno zero como aceita pela politica local, nao localizada pelo provedor, digest invalido, rejeitada em codigos explicitos e indeterminada nos demais; formato fora do escopo e nao solicitada distintos. Codigo de retorno hex quando disponivel. Nao extrai publicador/certificado, nao comprova cadeia independente, carimbo de tempo, todas as assinaturas ou ausencia de malware. Opt-in desmarcado por padrao em nova janela, mudanca de entrada limpa resultado, cancelamento e prazo de 20 s cooperativos; chamada nativa sincrona pode exceder prazo, resultado tardio descartado e modal permanece bloqueando sobreposicao ate retorno. Sem nova coleta automatica, persistencia, envio intencional, elevacao, execucao do alvo ou remediacao. Sem mudanca em regras, IPC ou servico. 3 novos testes Python desktop e 1 de ledger, 8 novos casos C# deterministas preparados. Testes locais: 212 desktop Python, 89 validador, 18 registrador, 45 contexto aprovados; build legado --check e pscheck OK. Previsao Windows: 1325 testes (325 PS, 576 Python, 424 C#), 31 etapas. Sem SDK .NET neste ambiente; compilacao, chamada nativa Windows e homologacao pendentes. ADR-0009 segue proposta; publicador, cadeia/revogacao, catalogos, inteligencia, eficacia, isolamento hostil, VM e distribuicao pendentes. Ver docs/evidencias/PROT-04E_F.md.

## PROT-04F-CHECKPOINT — aceite registrado (08/12/2026)

PROT-04E/F: relatorio Windows UTC 2026-12-08T19:40:30.722267+00:00, SHA-256 dc132324c1f93db5ddf9ddeb07a7d83586f44b631e84a9392d33f6768b14ab91; branch feature/assinatura-authenticode, base 6de250ce074c69d75d3425b07684195965bbd559. 1325 testes (325 PowerShell, 576 Python, 424 C#), 31/31 etapas, 23 caminhos conferidos e consistentes, entradas estaveis, compilacao desktop sem erros/avisos. Mantenedor confirmou 5/5 criterios funcionais e enviou tres capturas de consultas benignas. Integracao pendente. PROT-04D integrado na main 6de250c segundo contexto Windows. Consulte `docs/validacoes/PROT-04F-CHECKPOINT.json` e `docs/evidencias/PROT-04F-CHECKPOINT.md`. O registro de candidato e historico. Escopo benigno: um arquivo local, EXE/DLL opt-in, 16 MiB, prazo cooperativo 20 s. WinVerifyTrust pode bloquear ate retornar; nao foi medido trafego do SO ou testado cancelamento real separadamente. Sem garantia de identidade contra corridas de caminho ou isolamento hostil. ADR-0009 permanece proposta. Sem revogacao atual, pesquisa explicita de catalogos, extracao de publicador/certificado, avaliacao independente de cadeia, timestamp individual ou todas as assinaturas. Aceite local nao e veredito de seguranca. Sem inteligencia ativa, comportamento real, perfis efetivos, quarentena, remediacao, VM ou distribuicao. Nenhuma nova medicao de CPU/RAM/I/O.
