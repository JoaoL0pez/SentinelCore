# SVC-07A/B — contrato e avaliação de recursos

Candidato de desenvolvimento. SVC-G05 permanece aberto. Nenhum contador foi coletado por este incremento; o avaliador não comprova a origem, a atribuição ou a exatidão das observações. Não executar serviço real sem autorização e VM recuperável. Não confundir a CPU da máquina exibida no dashboard com CPU consumida pelo SentinelCore.

## Evidência futura

Ensaiar separadamente portátil ativo (5 e 15 minutos) e futuro serviço de leitura (60 s, sessão zero). Para cada perfil representativo, comparar baseline sem SentinelCore e ensaio com carga equivalente, repetindo janelas de pelo menos uma hora e ensaio prolongado. Medir processos atribuíveis incluindo descendentes exclusivos WebView2 no portátil; não somar processos compartilhados ou não atribuíveis como se fossem exclusivos. Registrar limitações, reinícios, amostras perdidas e método de atribuição fora do JSON minimizado; não incluir nomes, usuários, PIDs ou caminhos no arquivo compartilhado. A escrita contabilizada é bytes lógicos de I/O atribuídos, não espaço físico consumido; pico de memória é soma de private bytes simultaneamente amostrada, não soma de picos individuais ou garantia de máximo absoluto. CPU acumulada em milissegundos de tempo de processador (usuário + kernel) com janela monotônica e quantidade constante de processadores lógicos; não usar diferença entre percentuais do Gerenciador de Tarefas. Cobertura completa exige observação contínua suficiente, contadores sem reset inexplicado, atribuição verificável e contagem de todos os ciclos. Não preencher estimativas como medição.

## Formato schema 1

JSON UTF-8, até 8192 bytes, todos os campos abaixo obrigatórios, sem campos adicionais/duplicados. Exemplo inteiramente fictício, não relatório real:

```json
{"schema":1,"scenario":"service_60s","elapsed_ms":3600000,"logical_processors":8,"cpu_ms":360000,"peak_private_bytes":134217728,"write_bytes":16777216,"max_cycle_ms":20000,"cycles_started":30,"cycles_finished":30,"timeouts":0,"overlaps":0,"coverage_complete":true}
```

`scenario`: portable_5m, portable_15m ou service_60s. `elapsed_ms`: duração monotônica da janela, 1 ms a 7 dias. `logical_processors`: 1 a 1024. `cpu_ms`, `peak_private_bytes`, `write_bytes`, `max_cycle_ms`: inteiros não negativos ou null para indisponível; não informar duração se não houver ciclo concluído. Contagens inteiras não negativas, término não excede início, timeout contado entre terminais, overlap contado por início concorrente. `coverage_complete`: booleano, declaração externa e não prova de cobertura.

## Orçamentos iniciais não aprovados

| Cenário | CPU média (núcleos lógicos equivalentes) | Pico private bytes amostrado | Escrita lógica/h | Maior ciclo |
|---|---:|---:|---:|---:|
| Portátil 5/15 min | 0,25 | 768 MiB | 64 MiB | 180 s |
| Serviço 60 s | 0,10 | 128 MiB | 16 MiB | 20 s |

Zero timeouts e sobreposições. Limites propostos para revisão com resultados, não requisitos de produção aprovados. O prazo de 20 s do loop é cooperativo, não garantia de término. CPU é razão do tempo de CPU pelo tempo de parede (1000 millicores = 1 núcleo lógico equivalente); percentual da máquina é essa razão dividida pela quantidade de processadores lógicos. Comparações exatas precedem arredondamento de exibição.

Execução offline opcional no repositório, com arquivo agregado previamente revisado, sem instalar componente:

```powershell
Get-Content -Raw -Encoding UTF8 .\ensaio-ficticio.json | python tools/avaliar_recursos.py
$LASTEXITCODE
```

Entrada padrão, saída JSON minimizada; não cria arquivo. Códigos: 0 dentro de todos os limites propostos, 2 entrada inválida, 3 pelo menos uma violação conhecida, 4 evidência insuficiente sem violação conhecida. Para 0: uma hora, pelo menos três ciclos terminais, nenhuma pendência, cobertura declarada e métricas presentes. É apenas triagem de uma janela; não valida frequência real, representatividade, baseline, picos não amostrados, identidade, estabilidade longa ou autenticidade. `gate_approved` sempre falso. Um resultado 0 não autoriza piloto, serviço, redução de intervalos, escrita protegida ou remediação. Revisar baseline, cadência, repetição, custo de I/O, memória, CPU e impacto no usuário antes de decidir orçamento; homologação SVC-G05 separada.

## SVC-07C/D — ensaio inicial do host portátil (candidato)

Em estação autorizada, com usuário padrão, SentinelCore Release já aberto e nenhum teste privilegiado. A ferramenta não abre o aplicativo nem enumera processos; informar PID explicitamente. Confere o caminho absoluto do build Release do repositório antes de ler contadores. Usa `OpenProcess` com QUERY_LIMITED_INFORMATION e SYNCHRONIZE, `QueryFullProcessImageNameW`, `WaitForSingleObject`, `GetProcessTimes`, `GetProcessIoCounters` e `K32GetProcessMemoryInfo` (PROCESS_MEMORY_COUNTERS_EX). Referências Microsoft Learn: [direitos](https://learn.microsoft.com/windows/win32/procthread/process-security-and-access-rights), [tempos](https://learn.microsoft.com/windows/win32/api/processthreadsapi/nf-processthreadsapi-getprocesstimes), [I/O](https://learn.microsoft.com/windows/win32/api/winbase/nf-winbase-getprocessiocounters), [memória](https://learn.microsoft.com/windows/win32/api/psapi/nf-psapi-getprocessmemoryinfo). Identidade baseada no handle aberto e caminho, não assinatura ou comprovação do binário em disco.

```powershell
$exe = (Resolve-Path .\desktop\SentinelCore.Desktop\bin\Release\net10.0-windows\win-x64\SentinelCore.exe).Path
$p = @(Get-Process -Name SentinelCore -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe })
if ($p.Count -ne 1) { throw "Abra exatamente uma instancia do build Release" }
python tools/medir_recursos_portatil.py --pid $p[0].Id --seconds 60
```

Amostras a cada 2 s, janela solicitada de 60 a 3600 s, sem catch-up; duração observada pode exceder a solicitada devido ao agendamento. Manter aplicativo aberto; Ctrl+C cancela só o observador. Erro de consulta, processo encerrado ou regressão de contador invalida a janela (sem JSON; código 2); cancelamento 130; código 0 significa apenas observação emitida. A ferramenta não escreve arquivo; salvar saída explicitamente se necessário. Revisar antes de compartilhar. `cpu_ms` soma kernel+user em delta; `average_millicores` equivale a milésimos de núcleo lógico; `peak_sampled_private_bytes` não é máximo absoluto; `write_transfer_bytes` são bytes de I/O de escrita, não necessariamente disco físico. Campos de lacuna (>5 s) descrevem irregularidade. Sem PID, caminho, nome de estação, usuários, conteúdo de arquivos, memória de processo ou timestamps absolutos no JSON. APIs são sequenciais, não snapshot atômico. Custo do observador não medido. O schema `sentinelcore-host-observation-1` exclui descendentes WebView2 e provedores externos, não contém contagem de ciclos e não é aceito pelo avaliador agregado; `coverage_complete` e `gate_approved` são sempre falsos.

## DESK-08G — resumo offline de histórico exportado

Salvar histórico da sessão pelo botão existente, em JSON novo, e usar o arquivo escolhido explicitamente:

```powershell
Get-Content -Raw -Encoding UTF8 .\historico-exportado.json | python tools/resumir_historico_portatil.py
```

Limite de 20 registros/32 KiB, schema fechado, UTC estrito, percentuais e contagens coerentes. Por origem manual/periódica: quantidade retida, mediana e máximo da duração, registros com timeout, regras incompletas ou métrica desconhecida. Ausência de grupo tem duração null; zero real preservado. Resumo não contém timestamps ou métricas brutas; não lê outros arquivos, não altera o histórico. Código 0 significa resumo emitido, 2 entrada inválida. Não prova autenticidade, cobertura de toda sessão, cadência ou correlação temporal com observação do host. Não alimentar automaticamente o avaliador agregado SVC-07A/B.

### Aceite do checkpoint

22 casos Python de fixtures locais, incluindo ABI estrutural, relógio e contadores regressivos, cancelamento, caminho divergente, limites e esquema separado; não executam Win32 real. Windows: abrir Release em conta padrão, observação de 60 s com processo existente, confirmar saída parcial sem identificadores, testar resumo do arquivo exportado (manual/periódica se disponível). Medição completa com descendentes, baseline, repetição prolongada, serviço e SVC-G05 permanecem pendentes. Não realizar instalação, elevação ou mudança de ACL nesta estação.


## SVC-07E/F — observação parcial de coorte estável (candidato)

SVC-07C/D e DESK-08G: relatório Windows de 04/12/2026 19:44:43 UTC, SHA-256 `b565b3323f0565d1ad9a6bffc7a08989005e2dc475efc480421e784c644768cf`, base 1fae812, branch feature/ensaio-portatil-recursos; 1055 testes (325 PowerShell, 401 Python, 329 C#), 30 etapas aprovadas, 16 arquivos e entradas preservadas, compilação sem erros/avisos. Observação real do host informada pelo mantenedor via captura do terminal: 60 s, 31 amostras, CPU 468,75 ms (7,812 millicores), pico privado 103313408 bytes, escrita lógica 1568 bytes, maior lacuna 2016 ms, zero lacunas >5 s. Cobertura e gate falsos; repouso solicitado, carga não instrumentada, resumo de histórico real não confirmado. Não é homologação integral.

SVC-07E/F (candidato): ferramenta separada `tools/medir_arvore_portatil.py` para coorte fixa de host Release e descendentes WebView2 observados por metadados Toolhelp. Somente leitura, PID raiz explícito e caminho exato; filhos por nome, ancestralidade e ordem de criação, handles vivos e coorte igual antes/depois de cada amostra. Nenhuma autenticação de fornecedor/exclusividade, identificação de processo no JSON, contagem de ciclos, persistência automática ou aprovação de gate. Mudança de coorte, erro ou regressão individual invalida a janela. 14 novos testes Python de fixtures aprovados localmente; previsão 1069 testes; Windows pendente. Serviço, ACL, WMI de laboratório, SVC-G05 e publicação permanecem bloqueados.

O observador usa snapshot de metadados de processos (somente PID, pai e nome em memória), sem enumerar módulos, linhas de comando ou conteúdo. Não lê contadores de processos fora da cadeia observada de nomes msedgewebview2.exe. Abre handles de consulta e sincronização, confere caminho absoluto e nome do filho, compara horário de criação pai/filho e mantém handles até o encerramento. Referências: [Toolhelp](https://learn.microsoft.com/windows/win32/api/tlhelp32/nf-tlhelp32-createtoolhelp32snapshot), [modelo de processos WebView2](https://learn.microsoft.com/microsoft-edge/webview2/concepts/process-model). O grupo WebView2 pode ser compartilhado, reutilizado ou conter processos fora da árvore; nome e pai não provam identidade criptográfica nem exclusividade. Processos transitórios entre snapshots e outros provedores não são contabilizados. A memória é soma de leituras sequenciais próximas no tempo, não snapshot atômico. O custo do observador não foi medido. Limites: 64 processos na coorte incluindo host, 65536 entradas por snapshot, 60–3600 s, amostragem a cada 2 s. Falhas não viram zeros.

Em estação autorizada, conta padrão, abrir uma única instância Release e aguardar o diagnóstico inicial. Desligar Auto, iniciar o observador por 120 s e clicar uma vez em Atualizar diagnóstico durante a janela; não executar outras ações ou testes de rede. Se o processo/grupo mudar ou um contador falhar, código 2 sem JSON; não elevar nem tentar contornar acesso. Ctrl+C cancela somente o observador (130). Código 0 significa emissão de observação parcial, não aprovação. Exemplo:

```powershell
$exe = (Resolve-Path .\desktop\SentinelCore.Desktop\bin\Release\net10.0-windows\win-x64\SentinelCore.exe).Path
$p = @(Get-Process -Name SentinelCore -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe })
if ($p.Count -ne 1) { throw "Abra exatamente uma instancia do build Release" }
python tools/medir_arvore_portatil.py --pid $p[0].Id --seconds 120
```

Schema `sentinelcore-cohort-observation-1`: métricas agregadas da coorte fixa e contagem de auxiliares `webview_processes`, com `attribution_verified`, `coverage_complete` e `gate_approved` sempre falsos. Não alimentar o avaliador de janela completa. A coleta ativa solicitada não é instrumentada nem correlacionada automaticamente. O aceite Windows verifica execução, presença de descendentes, ausência de identificadores e limites declarados; o ensaio de cobertura integral, baseline, carga equivalente, janelas longas e SVC-G05 continuam pendentes.


## SVC-07G/H — diagnóstico diferencial do consumo

SVC-07E/F: relatório Windows de 04/12/2026 20:11:59 UTC, SHA-256 `7c407134d31c461c15ddd9cbed772a31fd7d21825639dc673fba67cacb81956d`, base 1fae812, branch feature/ensaio-portatil-recursos; 1069 testes (325 PowerShell, 415 Python, 329 C#), 30 etapas aprovadas, 18 arquivos e entradas preservadas, compilação sem erros/avisos. Observação real informada por captura: 120033 ms, 61 amostras, 6 descendentes WebView2, CPU 113093,75 ms (942,187 millicores), pico privado 456777728 bytes, escrita lógica 243056604 bytes, maior lacuna 2132 ms e zero lacunas >5 s. Diagnóstico ativo solicitado, não instrumentado. Atribuição, cobertura e gate falsos; não extrapolar I/O por hora, nem comparar diretamente com o ensaio de host em repouso.

SVC-07G/H (candidato): opções `--details` (schema de coorte 2, host, grupo WebView2 e slots anônimos por janela) e `--progress` (stderr a cada aproximadamente 10 s, stdout somente JSON). Sem opções, preservar schema 1 e saída anterior. Picos de grupo computados por rodada, não soma dos picos individuais. 11 novos testes Python de fixtures aprovados localmente; previsão 1080 testes, execução Windows pendente. Comparar duas janelas de 120 s em repouso, mesmo dashboard, modo Completo e modo Desempenho existente; não alterar padrão visual nem coletores antes de evidência comparável. Não provar causalidade, atribuição exclusiva, consumo total ou gate SVC-G05. Serviço, WMI laboratorial e ACL reais permanecem bloqueados.

Em conta padrão, abrir uma instância Release, desativar monitoramento periódico e aguardar diagnóstico inicial. Em Configurações > Efeitos visuais selecionar Completo; retornar ao dashboard. Executar:

```powershell
$exe = (Resolve-Path .\desktop\SentinelCore.Desktop\bin\Release\net10.0-windows\win-x64\SentinelCore.exe).Path
$p = @(Get-Process -Name SentinelCore -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe })
if ($p.Count -ne 1) { throw "Abra exatamente uma instancia do build Release" }
python tools/medir_arvore_portatil.py --pid $p[0].Id --seconds 120 --details --progress
```

Manter dashboard visível, sem acionar coleta. Depois escolher Desempenho, voltar ao mesmo dashboard e repetir a mesma janela. Registrar externamente qual modo foi selecionado, sem assumir que o JSON comprova modo ou repouso. Se houver alteração da coorte ou falha, não interpretar resultado parcial como zero. Comparação exploratória, não experimento causal controlado; carga externa, composição dos processos, custo do observador e variação do ambiente podem influenciar. Slots não identificam funções nem são estáveis entre janelas. Os picos de host e WebView2 podem ocorrer em rodadas diferentes, não somar para inferir pico total; contadores lidos sequencialmente. O schema 2 não é aceito pelo avaliador agregado. Progresso indica tempo observado, não aprovação; não executar o medidor elevado.


## DESK-08H/I — duração por fonte

SVC-07G/H: relatório Windows de 04/12/2026 21:15:05 UTC, SHA-256 `74afe59698ce6ad45326d178fa8bfb5cf9e267efe3f2da7d6a24929abcd42507`, base 1fae812, branch feature/ensaio-portatil-recursos; 1080 testes (325 PowerShell, 426 Python, 329 C#), 30 etapas aprovadas, 19 arquivos e entradas preservadas, compilação sem erros/avisos. Captura do mantenedor: progresso de 0 a 120 s e schema 2 com detalhes, 120022 ms, 61 amostras, 6 WebView2, 203,125 ms de CPU (1,692 millicores), pico privado 327221248 bytes, escrita lógica 23959 bytes, maior lacuna 2028 ms, zero lacunas >5 s. Repouso solicitado, modo visual não confirmado; comparação A/B não executada integralmente e dispensada para continuidade pelo mantenedor. Sem aprovação integral de desempenho, atribuição ou SVC-G05.

DESK-08H/I (candidato): instrumentar os dez awaits de coletores existentes com relógio monotônico do ciclo e catálogo fixo. Distinguir retorno, falha, timeout, cancelamento e não execução (duração nula). Retorno não prova disponibilidade nem saúde. Resíduo do ciclo inclui avaliação, publicação no WebView2, histórico e demais custos; não atribuir a CPU ou I/O. Último ciclo terminal somente em memória, invalidado no início de nova coleta ou erro de painel. Menu Histórico > Duração da última coleta abre JSON nativo somente leitura, cópia manual, sem persistência, alteração de schema anterior, IPC ou rede. Preservar ordem de coleta e bloqueios de timeout; não otimizar fontes ou efeitos sem evidência. 6 novos testes Python aprovados localmente (5 contratos e 1 validador); 8 testes C# preparados, pendentes no Windows; previsão 1094 testes. Gates privilegiados permanecem pendentes.

Aceite prático: em uma instância Release não elevada, desative Auto, aguarde o diagnóstico inicial, clique uma vez em Atualizar diagnóstico, aguarde o término e abra Histórico > Duração da última coleta. Copie o JSON após revisão. Deve conter dez fontes, Origem manual, TempoLimite conforme ciclo, DuracaoMs total, ForaDosColetoresMs e duração/estado por fonte. Repetir a coleta só se necessário para verificar substituição; nenhuma nova medição externa exigida para este aceite. A duração inclui espera assíncrona e retomada no dispatcher, não tempo de CPU nem escrita; operações que retornam dados parciais podem ter estado retornou. Timeout mede espera observada, não tempo até término real do trabalhador. O resumo só existe após o ciclo terminal publicado; o arquivo de histórico antigo não recebe a informação.

## DESK-08J — investigação da latência de segurança

DESK-08H/I: validação Windows 04/12/2026 21:35:40 UTC, branch feature/ensaio-portatil-recursos, base 1fae812; SHA-256 do relatório integral `27ee8df9562b5d70b166bda41e1f7fa21b2e21a8139429364a45cd2a75c1e824`; 1094 testes (325 PowerShell, 432 Python, 337 C#), 30 etapas aprovadas, 28 arquivos, entradas preservadas, compilação sem erros/avisos. Mantenedor apresentou histórico de dois ciclos manuais (8039 e 5737 ms) sem timeout e relatório individual do último: status 319, environment 134, security 5020, network 13, hardware 72, software 2, events 24, startup 1, network_details 15, defender 119 ms; resíduo 18 ms. Dez fontes retornaram, sem inferir saúde; security representa 87,5% da espera observada, não atribuição de CPU/I/O. Aceite prático do relatório confirmado no cenário observado.

DESK-08J (candidato): detalhar internamente os tempos das três consultas existentes de segurança (WSC antivírus, WSC firewall e BitLocker), sem nova chamada, cache, paralelismo, elevação ou redução de cobertura. Medir com relógio monotônico no worker; retorno não comprova disponibilidade e falha de chamada permanece distinta. Publicar detalhes somente quando a espera do worker terminou com sucesso e a evidência é coerente; prazo ou cancelamento não publica detalhes tardios. JSON local de duração passa a schema 2 com DetalhesSeguranca (nulo se indisponível), sem alterar schema do histórico exportável, estado ou regras de segurança. Não somar subtempos ao total. Preservar prazo externo de 20 s, consultas, avaliação e bloqueios. 3 novos testes Python aprovados localmente (2 contratos e 1 validador); 6 casos C# preparados, pendentes no Windows; previsão 1103 testes. Nenhuma redução de duração demonstrada; gates de serviço, ACL, WMI laboratorial e desempenho permanecem pendentes.
