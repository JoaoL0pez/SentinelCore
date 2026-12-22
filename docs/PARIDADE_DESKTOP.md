# DESK-05A — Matriz de paridade funcional

Estado: proposta documental para revisão do mantenedor. Base de integração informada: `d25242c` (DOC-03A); inspeção dos fontes da cópia enviada durante DESK-06B1. Contexto posterior confirma os merges, não substitui inspeção da árvore atual. Nenhuma nova funcionalidade ou homologação nesta entrega.

## Fronteiras preservadas

Desktop V5 mantém 14 regras nativas e coleta pontual. O host envia dados ao renderer; `MainWindow.xaml.cs` desabilita WebMessage, objetos host, navegação externa e downloads. Não transformar o HTTP legado em ponte privilegiada. Os laboratórios DESK-04 não constituem transporte ou autorização de produção. ADR-0003, 0004, 0005, 0006 e 0007 permanecem aplicáveis.

## Matriz de migração

| Capacidade | Fonte legada | Desktop V5 e lacuna | Destino proposto |
|---|---|---|---|
| Identificação e hardware | `02_diagnostico.ps1:Diagnostico`, `01_base.ps1:Get-StatusPC` | Identificação, RAM, CPU e disco do sistema parcialmente cobertos por `ReadStatus.cs`; faltam detalhes de inventário | 05B1: inventário de hardware em leitura |
| Software instalado | `05_rede_reparo_updates.ps1:Inventario` | Não integrado; legado lê Uninstall de máquina e perfis carregados e grava CSV | 05B2: coleta de máquina e usuário atual; exportação separada |
| Diagnóstico e análise | `02_diagnostico.ps1:Diagnostico`, `03_analise.ps1:Analisar-Problemas` | 14 regras em `ReadDiagnosis.cs`, `ReadEnvironment.cs`, `ReadSecurity.cs`, `ReadNetwork.cs`; lacunas em eventos, dispositivos, desempenho e bateria | 05C: leituras limitadas por categoria; score global em FND-07 |
| Inicialização | `04_limpeza_otimizacao.ps1:Get-ItensInicializacao`, `Inicializacao`, `Alterar-Inicializacao` | Não integrada | 05C: leitura; alteração bloqueada até autorização, backup e verificação |
| Rede | `05_rede_reparo_updates.ps1:Rede` | IPv4/gateway/DNS passivos; legado inclui sondas e limpa DNS por padrão | 05C: separar configuração de sondas explícitas; mutações bloqueadas |
| Segurança e atualização | `02_diagnostico.ps1:Coletar-SegurancaDiag`, `05_rede_reparo_updates.ps1:Buscar-Atualizacoes`, `Instalar-Atualizacoes` | WSC agregado e BitLocker; não comprova assinaturas Defender | FND-07: Defender detalhado; busca Windows Update avaliada separadamente; instalação bloqueada |
| Relatórios e arquivos | `02_diagnostico.ps1:Exportar-Relatorio`, `07_servidor.ps1:Listar-Arquivos` | Exportação não integrada | 05D: formato tipado, escrita explícita pelo técnico, minimização; FND-08 para esquema e histórico |
| Histórico e modo automático | `06_tarefas.ps1:Add-Historico`, `Get-Historico`, `Get-CodigoSaidaAutomatico`, `Enviar-Alerta` | Histórico V5 indisponível; modo legado preservado | 05D/FND-08: retenção, ACL, resultados; preservar códigos e webhook opcional legado |
| Limpeza e otimização | `04_limpeza_otimizacao.ps1:Limpeza`, `Otimizar` | Não integradas | FND-05/06 e 05E: prévia não mutante verificada, reparse points, concorrência, backup e estado original; sem execução real agora |
| Correções e reparo | `03_analise.ps1:Executar-Correcoes`, `05_rede_reparo_updates.ps1:Reparo` | Catálogo visual inativo | 05E: catálogo fechado e simulação; execução real depende dos gates |
| Manutenção e desfazer | `05_rede_reparo_updates.ps1:ManutencaoCompleta`, `Desfazer` | Motor legado separado | 05E/05F: manter legado, validar rollback real (FND-03E) antes de habilitar operações aplicáveis |
| Configuração | `01_base.ps1:Get-Config`, `Save-Config` | Tema e efeitos por sessão no V5 | Persistência e políticas em etapa própria; não introduzir ajustes administrativos |

## Primeiro incremento funcional: DESK-05B1 (proposto)

Inventário nativo de hardware somente de leitura, integrado à seção de identificação existente. Sem nova tela obrigatória. Reaproveitar o snapshot atual sem mudar seu contrato schema 1; preferir resultado tipado independente, consultas locais fixas e projeção de campos explícitos. Fabricante, modelo, domínio/workgroup, edição/build do Windows, CPU (nome e contagens), RAM instalada quando acessível, BIOS (versão) e volumes locais (capacidade e espaço livre) são candidatos. Número de série é dado identificável: apenas exibição local, sem exportação automática. Não coletar chaves, credenciais ou conteúdo de arquivos. Não confundir RAM visível com instalada nem volume lógico com disco físico. Inventário de software fica em 05B2; não usar Win32_Product, carregar perfis alheios ou ler comandos de desinstalação.

Critérios propostos para 05B1:

1. Consultas locais de leitura, sem elevação, scripts externos, IPC novo ou ponte de comandos do renderer.
2. Resultado tipado, com campos desconhecidos/indisponíveis explícitos, zero válido distinguido de ausência e limites de tamanho/quantidade.
3. Falhas isoladas por fonte, timeout e cancelamento cooperativo; não bloquear a janela nem repetir consultas continuamente. Não prometer cancelamento instantâneo de WMI.
4. Preservar os 14 IDs de regras, contrato anterior, temas, modos e as seis telas; renderizar texto como texto, não HTML arbitrário.
5. Testes de fixtures: resultado válido, ausência, acesso negado, valores inválidos, múltiplos resultados e limites; regressão completa Windows e comparação local com ferramentas de leitura.
6. Sem persistência ou exportação nova, sem tráfego externo e sem remediação; não declarar inventário completo quando fontes não estiverem acessíveis.

## Aceite da DESK-05A

Revisar a matriz contra fontes e contrato desktop; confirmar a ordem 05B1/05B2, 05C, 05D, 05E e 05F e a preservação do legado. Nenhuma ação real autorizada. A retirada do HTTP legado exige paridade comprovada, avaliação de dependências e aceite explícito. Gates DESK-04, ISO-08, confiança de implantação, auditoria protegida, Foundation, SEC e laboratório autorizado continuam pendentes conforme aplicabilidade. Validação técnica de referência: DOC-03A, 419 testes e 18 etapas antes do merge; não é nova execução desta entrega.

## Continuidade — DESK-05B1

Implementação candidata do inventário somente de leitura em `ReadHardware.cs`, integrada à identificação do Dashboard V5. Contrato de diagnóstico e motor legado preservados; escopo, limites e roteiro em `docs/evidencias/DESK-05B1.md`. Validação Windows e aceite pendentes. Não confundir coleta de volumes lógicos com inventário físico de discos.

## Continuidade — DESK-05B2

Implementação candidata de inventário de software em `ReadSoftware.cs`: registros Uninstall da máquina (visões 64/32 bits aplicáveis) e usuário atual, sem acessar outros perfis. Pesquisa, filtro de origem e paginação locais; registros distintos são preservados, não equivalem a instalações únicas. Sem exportação, execução ou remediação. Escopo e aceite em `docs/evidencias/DESK-05B2.md`; validação Windows e homologação pendentes.

## Continuidade — DESK-05C1

Implementação candidata de amostra local de eventos em `ReadEvents.cs`, na tela Diagnóstico: System e Application, níveis 1/2/3, sete dias, até 100 por canal; filtros e paginação da amostra. Metadados e orientações por canal/provedor/ID, sem leitura de mensagens ou payload, sem inferir causa raiz. Não substitui a análise completa de eventos e desempenho do legado. Escopo e aceite em `docs/evidencias/DESK-05C1.md`; validação Windows e homologação pendentes.

## Continuidade — DESK-05C2

Implementação candidata em `ReadStartup.cs`: inventário somente de leitura das entradas Run da máquina (visões 64/32 aplicáveis) e usuário atual. Estado registrado conservador em StartupApproved, sem inferir estado quando ausente ou não reconhecido. Não abrange pastas, RunOnce, tarefas, serviços ou outros mecanismos; não mede impacto de inicialização. Sem comandos, alteração ou autorização de operação. Escopo e aceite em `docs/evidencias/DESK-05C2.md`; validação Windows e homologação pendentes.

## Continuidade — DESK-05C3

Configuração de rede local em `ReadNetworkDetails.cs`, independente das 14 regras passivas. `NetworkProbe.cs` e `NetworkProbeWindow.cs` separam sondas explícitas em janela nativa do renderer sem mensagens. ICMP limitado ao gateway IPv4 configurado único; resolução de nome DNS completo informado pelo técnico, sem destino padrão e usando o resolvedor do Windows (pode usar cache). Sem flush, reset, renovação, HTTPS ou prova de internet. Escopo e aceite em `docs/evidencias/DESK-05C3.md`; validação Windows pendente.

## Continuidade — DESK-05D

Exportação sob demanda do resumo minimizado de uma coleta já concluída, HTML estático e JSON schema 1 próprio do desktop, sem identificadores diretos, com regras e totais de inventários; não equivale ao relatório integral do legado. Não inclui sondas ativas, histórico persistente, PDF ou exportação CSV detalhada. FND-08 e requisitos de retenção e acesso permanecem pendentes. Consulte `docs/evidencias/DESK-05D.md`.

## Continuidade — DESK-05E

Laboratório nativo de operações acessível por gesto explícito, com dois exemplos fixos (spooler e Defender) e seis cenários fictícios. A UI real de Soluções Rápidas permanece inativa. Compartilha exclusivamente os dois modelos puros de autorização e auditoria DESK-04D/E; nenhum transporte, identidade real, broker ou executor. Paridade de remediação permanece bloqueada pelos gates de segurança. Consulte `docs/evidencias/DESK-05E.md`.

## DESK-05F — Revisão de fechamento do ciclo de paridade

Base informada: `479b8c9c79ea2b8b2b02c99991eed8e95971f3ba` (DESK-05E integrada). Os registros candidatos acima são históricos; os aceites de B1 a E constam nos respectivos manifestos. A matriz abaixo substitui a avaliação inicial de cobertura, não os registros históricos. Paridade parcial é cobertura limitada, não equivalência ao legado. Simulação não constitui autorização ou execução real. Bloqueado significa indisponível no desktop, não remoção do motor legado.

### Despachante legado e cobertura atual

| Tarefa legada | Cobertura desktop | Evidência, lacuna e destino |
|---|---|---|
| `diagnostico` | Parcial | 14 regras nativas, hardware e rede; sem SMART físico, bateria ou diagnóstico integral; FND-07 |
| `analise` | Parcial | Amostra pontual e metadados de eventos System/Application, sem análise sustentada, dispositivos ou causa raiz; FND-07 |
| `corrigir` | Simulação | Dois exemplos fechados de laboratório; spooler e Defender fictícios, sem executor; DESK-04, FND-03E/05/06, SEC |
| `limpeza` | Bloqueado | Prévia não mutante e limites de limpeza precisam ser comprovados; FND-05/06 |
| `otimizar` | Bloqueado | Efeitos visuais não são otimização do Windows; FND-03E/05/06 |
| `inicializacao` | Parcial | Run máquina/usuário atual, estado conservador; sem pastas, tarefas, serviços ou outros perfis; FND-07 |
| `inicializacao-alterar` | Bloqueado | Sem mudança de registro; FND-03E e autorização |
| `rede` | Parcial | Configuração local e sondas explícitas limitadas ao gateway IPv4 único e nome DNS; sem reset, HTTPS ou prova de internet; FND-07/06 |
| `reparo` | Bloqueado | DISM, SFC e CHKDSK não migrados; FND-06 e gates de execução |
| `atualizacoes-buscar` | Bloqueado | Consulta Windows Update não migrada; FND-07 |
| `atualizacoes-instalar` | Bloqueado | Instalação não migrada; FND-03E/06 e autorização |
| `inventario` | Parcial | Uninstall máquina e usuário atual; sem outros perfis ou CSV detalhado; FND-08 |
| `completa` | Bloqueado | Sem orquestração de limpeza, otimização e diagnóstico; FND-05/06 |
| `desfazer` | Bloqueado | Sem restauração real integrada; FND-03E e autorização |

### Capacidades transversais e limites

- Hardware: identificação WMI e volumes lógicos; não inventário físico completo. Software: amostra limitada por fonte. Eventos e inicialização: amostras limitadas e estados desconhecidos explícitos. Evidências DESK-05B1/B2/C1/C2.
- Segurança: WSC agregado, BitLocker do volume do sistema e configuração EnableLUA; não comprova estado efetivo de UAC, atualidade do Defender ou proteção integral. FND-07 permanece.
- Exportação: HTML/JSON de resumo minimizado explícito, com 14 regras, totais e horário; não inclui sondas ativas, dados detalhados, PDF ou histórico persistente. FND-08 permanece.
- Histórico e modo automático: indisponíveis no desktop; preservar resultados, códigos de saída e webhook opcional do legado. FND-08/09 e SVC.
- Configurações: tema e efeitos por sessão; sem política persistente, sem configuração de serviço. FND-10/SVC/SEC.
- Interface: seis telas V5 e três controles nativos explícitos para testes ativos, exportação e simulação; ações reais do renderer inativas. Acabamento DESK-06C e distribuição DESK-07 pendentes.

### Decisão de encerramento limitado

DESK-05F propõe finalizar apenas o ciclo incremental de leitura, exportação minimizada e laboratório, mediante nova validação e aceite. DESK-05 global permanece parcial/em andamento quanto à paridade integral e retirada do HTTP. O HTTP legado fica separado e preservado; não é fallback privilegiado do desktop. Não há release, serviço ou remediação real autorizada. ISO-08, comprovação da rejeição remota, bootstrap confiável, política, auditoria protegida, FND-03E, Foundation, SEC e laboratório autorizado continuam gates conforme aplicabilidade. Próxima etapa proposta: FND-05 (auditoria não mutante, limites de limpeza e concorrência), sem antecipar FND-03E ou execução real.

### Incremento FND-07A

Tela Segurança: leitura suplementar de estado local do Defender (12 campos), sem novos IDs de regras nem exportação desses detalhes. Não comprova atualidade das assinaturas, proteção integral, aplicabilidade ou saúde de antivírus de terceiros. Score, critérios de aplicabilidade e avaliação do legado permanecem pendentes em FND-07. Atualização real continua bloqueada no desktop.

FND-07B: revisão do índice heurístico do legado (política agrupado-v1); não acrescenta índice global ao desktop, não altera as 14 regras nem o relatório nativo. FND-07A continua informativa; a semântica de aplicabilidade e eventual índice global nativo requerem especificação e validação próprias.
