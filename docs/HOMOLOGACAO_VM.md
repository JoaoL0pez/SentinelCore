# FND-09C — Homologação isolada Windows

Procedimento proposto, ainda não executado em VM. Base de planejamento: merge FND-09B `84601febb2705dbb6a83cdf7f745acb4aa371bfc`, 710 testes e 30 etapas aprovados em Windows, regressão desktop 8/8 registrada. Esses resultados históricos não comprovam execução em VM.

## 1. Pré-requisitos e limites

- Autorização do mantenedor, VM descartável dedicada, Windows licenciado e versão/build registrada, conta local de teste sem elevação, dados fictícios, sem acesso à rede de operação ou domínio corporativo. Não usar uma PA produtiva. Para teste em domínio, usar exclusivamente domínio de laboratório previamente autorizado; não é obrigatório criar um domínio para esta entrega.
- Preparar Python, Git, Windows PowerShell 5.1, SDK .NET 10 x64 e WebView2 Runtime conforme os requisitos vigentes do repositório. Registrar versões efetivas e políticas existentes; dependências devem vir de origem autorizada. Se bloqueadas, registrar a limitação, sem desativar SAC, Defender, UAC, firewall, GPO ou controles de execução. Não presumir que toda versão de Windows 10/11 tem suporte ou que todo perfil é compatível.
- Usar uma cópia versionada do repositório sem logs, histórico, segredos ou dados operacionais. Não copiar credenciais do host, habilitar compartilhamentos permanentes ou expor portas à rede corporativa. Restore do build pode exigir feeds aprovados; preparar dependências antes do teste offline. Isolar a rede pelo hipervisor, somente na VM de teste, não alterando políticas do convidado.
- Antes de iniciar: registrar autorização, verificar snapshot restaurável e acesso ao console do hipervisor, confirmar que a VM não atende usuários e que não há discos/compartilhamentos produtivos conectados. Se recuperação, isolamento ou autorização não estiverem comprovados, bloquear ensaios reais. Snapshot não equivale a backup independente; para futura estação reserva, exigir recuperação comprovada e backup externo conforme FND-03E.
- Esta matriz autoriza apenas planejamento; a execução requer aceite explícito. Não iniciar `StationCare.bat`, motor elevado, modo automático, tarefas agendadas, serviço ou broker. Não executar reparos, restauração de registro, limpeza, alterações de energia, reinício, atualização, parada de serviço, manipulação de proteção ou tentativas de falha em componentes reais. O laboratório nativo usa apenas resultados fictícios. Sondas de rede, se autorizadas, limitadas a alvos do laboratório; não usar host externo ou produção.

## 2. Identificação e validação técnica

Executar na raiz da cópia de trabalho autorizada, em terminal não elevado, com o desktop fechado:

```powershell
git rev-parse HEAD
git status --short
python --version
dotnet --version
$PSVersionTable.PSVersion
Get-ExecutionPolicy -List
python tools/build.py --check
python tools/validar_projeto.py
```

Usar `--permitir-bypass` apenas com autorização específica para o processo de testes, se necessário e permitido pela política existente. Não alterar políticas de máquina/usuário. Se a política impedir os testes, registrar bloqueado e o motivo; não contornar a política. O validador escreve artefatos de build e relatórios de desenvolvimento; não é um teste funcional do desktop. Conferir `validacao.json` schema 2, branch/HEAD, estado Git, impressão digital antes/depois, hashes e status de cada etapa. Para o baseline FND-09B esperar 325 PowerShell, 192 Python, 193 C# e 30 etapas; em commit posterior usar a contagem vigente, não reduzir o ledger. Exigir códigos zero, marcadores esperados, `BUILD_CHECK_OK`, `DESKTOP_REPRO_OK` e ausência de erros/avisos de compilação. Registrar versão de SDK e hash comum dos builds temporários separadamente do pacote habitual; não exigir igualdade entre os dois tipos de pacote ou entre VMs. Preservar o relatório integral fora do repositório e associá-lo ao caso por SHA-256.

## 3. Matriz de ambientes

| Perfil | Condição | Estado inicial |
|---|---|---|
| VM-W11-WG | Windows 11 x64 em workgroup, build registrado, usuário padrão | Não executado |
| VM-W10-WG | Windows 10 x64 em workgroup, versão e elegibilidade de suporte avaliadas | Não executado |
| VM-DOM | Windows x64 em domínio fictício autorizado, GPO de laboratório preservada | Não executado |
| VM-OFF | Perfil anterior com dependências já preparadas, rede isolada no hipervisor | Não executado |

Registrar separadamente cada perfil e execução; ausência de VM, SDK, licença, rede ou autorização não é aprovação. Não afirmar cobertura de todas as versões ou de produção a partir de um perfil. VM-OFF é uma variante, não uma prova de funcionamento em instalação sem dependências.

## 4. Matriz de casos de leitura e simulação

Para os casos desktop, iniciar somente o executável habitual identificado no relatório aprovado:

```powershell
.\desktop\SentinelCore.Desktop\bin\Release\net10.0-windows\win-x64\SentinelCore.exe
```

| ID | Procedimento | Aceite observável | Relação com plano inicial |
|---|---|---|---|
| VM-01 | Conferir autorização, isolamento e recuperação conforme seção 1; restaurar e iniciar snapshot de referência antes dos ensaios | Pré-requisitos demonstrados; caso contrário não iniciar | Pré-condição |
| VM-02 | Executar validação consolidada na seção 2 | Relatório integral aprovado, hashes antes/depois coerentes; sem divergência de build | T01 |
| VM-03 | Abrir desktop em conta padrão | Abre sem UAC, sem navegador externo; política intacta; erro de dependência fica explícito | T02, T05, T12 |
| VM-04 | Conferir dashboard e 14 regras; comparar valores disponíveis com consultas de leitura locais | Valores coerentes, horário de amostra, zero/desconhecido/não aplicável distintos; não induzir saturação ou falhas reais | T10, T12 |
| VM-05 | Abrir detalhes Defender, inventário de hardware/software, eventos e inicialização | Dados disponíveis ou ausência explícita; sem scan, atualização, alteração de inicialização ou estado de segurança | T02, T10 |
| VM-06 | Abrir rede apenas para consulta passiva; opcionalmente sondas explícitas para gateway/DNS de laboratório autorizado | Configuração coerente; ausência de rede não vira saúde; registrar sondas separadamente como não executadas se não autorizadas | T02, T12 |
| VM-07 | Exportar HTML e JSON desktop para pasta descartável nova; abrir offline | Arquivos válidos e minimizados; sem identificadores diretos; nenhuma gravação fora do destino selecionado observada | T11 |
| VM-08 | Abrir laboratório de Soluções Rápidas, testar aprovação e recusa fictícias | Estados identificados como simulados, auditoria correlacionada, nenhuma operação administrativa real disponível | T09, T11 (simulação) |
| VM-09 | Fechar/reabrir desktop e repetir diagnóstico; testar fechamento durante coleta | Fechamento normal, nova amostra, sem UAC ou resultado antigo apresentado como novo | T09, T10 |
| VM-10 | Repetir VM-03 a VM-09 no perfil VM-OFF, sem sondas ativas | Leitura local e exportação disponíveis ou falha explícita; sem exigir internet para abrir | T02, T12 |
| VM-11 | Revisar evidências dos testes automatizados FND-03A–D, FND-05A–C, FND-06A–C, FND-07B e FND-08A–C | Fixtures aprovadas; não afirmar restauração, exclusão, compensação ou reparo real | T03, T04, T06, T07, T09, T10, T11 (fixtures) |
| VM-12 | Revisar `desktop_read_tests` e `MATRIZ_ISOLAMENTO_IPC.md`; ensaios manuais de IPC somente se separadamente autorizados | Registrar ISO aplicáveis e evidência própria; ISO-08 e camada remota não inferidos de código de acesso negado | T05, T08, T09 (parcial) |
| VM-13 | Conferir estado de proteção/política e ausência de mudanças intencionais nos alvos; fechar testes e recuperar snapshot pelo hipervisor | Registrar resultado e recuperação verificada; divergência inesperada exige investigação; não alegar ausência universal de efeitos | T02, encerramento |

Todos os casos começam **não executados**. VM-11 não amplia escopo das fixtures; VM-12 não autoriza acesso remoto, alteração de ACL/SMB ou repetição de ensaios em rede não autorizada. A observação de estado e snapshot não substitui instrumentação exaustiva de efeitos colaterais. O plano original T08 (expiração HTTP) não está encerrado por testes IPC ou fixtures; T11 (anonimização) não está encerrado por exportação minimizada.

## 5. Gates que não são liberados por esta matriz

| Gate | Condição de retomada | Estado |
|---|---|---|
| FND-03E / T03–T05 | Ambiente recuperável autorizado, backup externo quando aplicável, plano de mutação e rollback por alvo e evidência independente | Bloqueado nesta entrega |
| FND-05 / T06–T07 | Escopo real de limpeza/serviços e compensação revisados, autorização e recuperação por operação | Bloqueado nesta entrega |
| FND-04 / T08, DESK-04C3 ISO-08 | Expiração, fronteiras de identidade e rejeição remota, bootstrap/ACL/implantação confiável comprovados nos respectivos incrementos | Pendente |
| SVC / SEC / DESK | Serviço, broker, assinatura, distribuição, persistência protegida e autorização por ação conforme ADR-0007 e roadmap | Pendente |
| SEC-01C | CI executada com logs, versões e artefatos verificáveis | Pendente |

Nenhum gate é encerrado por aprovação do documento, build ou diagnóstico. A futura estação reserva não substitui automaticamente uma VM nem prova compatibilidade com todos os perfis. Não realizar ações reais para preencher a matriz.

## 6. Registro de evidência e decisão

Manter uma ficha por perfil e tentativa, fora do repositório, com: ID fictício da execução; UTC de início/fim; commit completo; SHA-256 técnico, motor e pacote habitual; SHA-256 do relatório integral; Windows edição/build, arquitetura, SDK e WebView2; tipo de conta, workgroup/domínio de teste e condições de rede; autorização e recuperação confirmadas ou não. Não incluir nomes de máquinas, usuários, SIDs, IPs, tokens, senhas, caminhos privados ou dados corporativos na ficha compartilhada.

| Caso | Estado | Observação objetiva / evidência revisada | Motivo se não aprovado |
|---|---|---|---|
| VM-xx | Não executado | — | — |

Estados: `aprovado` somente se critério integral observado; `falhou` se resultado contrário; `bloqueado` se dependência/segurança impede execução; `nao_executado` se não iniciado; `inconclusivo` se evidência insuficiente. Não usar "não aplicável" para aprovar um requisito ausente. Se houver nova tentativa, preservar a anterior, motivo da mudança e vínculo ao novo commit/pacote. Conservar evidências mínimas e revisadas; não publicar relatórios brutos ou capturas com dados pessoais. UUID e timestamps podem permitir correlação; minimização não significa anonimização.

Conclusão por perfil: somente os casos exigidos e efetivamente aprovados podem ser aceitos; casos opcionais e gates externos ficam registrados separadamente. Não computar pendentes como sucesso nem deduzir suporte geral a partir de uma VM. Após falha de segurança, interromper os ensaios, preservar evidência mínima, restaurar ambiente e revisar antes de repetir. Encerrar com resultado explícito, limitações e decisão do mantenedor. A aprovação documental da FND-09C não equivale a homologação em VM.

## SVC-02G — harness WMI candidato

Somente após autorização explícita, snapshot restaurável, VM isolada e conta padrão interativa. A opção abaixo não comprova que a máquina é uma VM; a confirmação é responsabilidade do mantenedor. Não executar em produção. Compilar com dependências previamente aprovadas; executar uma coleta por processo, sem SCM, rede do produto ou gravação de histórico.

```powershell
dotnet run --project desktop/SentinelCore.ReadTests/SentinelCore.ReadTests.csproj -c Release --no-launch-profile -- --wmi-lab-authorized
$LASTEXITCODE
```

Registrar JSON minimizado, código de saída, versão Windows e comparação aproximada de CPU/RAM/disco livre com ferramentas locais. 0 = três fontes disponíveis (não significa saúde); 4 = parcial/indisponível; 2 = cancelado; 3 = ambiente recusado. Ctrl+C solicita cancelamento cooperativo; repetir em processo separado somente após término do anterior. O prazo de 20 s não é garantia de interrupção de WMI: se a chamada bloquear, aguardar ou encerrar apenas o processo de teste pelo console da VM. Não matar processos WMI. Sem elevação ou fallback. Gate SVC-G02 permanece aberto; token dedicado e sessão zero não ensaiados.

## Retomada SVC-02H — primeiro ensaio do executável dedicado (não executado)

Pré-condição: seção 1 e VM-01 satisfeitos, autorização específica, cópia pós-merge identificada, SDK/dependências preparados, conta interativa padrão e terminal não elevado. Executar VM-02 antes do ensaio; não copiar resultados históricos como se fossem da VM. A suíte automática não aciona WMI real. Depois, somente na VM, na raiz do repositório, com desktop fechado:

```powershell
$exe = '.\desktop\SentinelCore.ServiceLab\bin\Release\net10.0-windows\win-x64\SentinelCore.ServiceLab.exe'
if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw 'Build ServiceLab ausente' }
& $exe --machine-session-lab-authorized
$codigo = $LASTEXITCODE
"Codigo de saida: $codigo"
```

Registrar JSON minimizado, código, UTC, cobertura 0–3, duração, valores disponíveis e comparação aproximada com ferramentas locais. 0 indica coleta completa, não saúde; 2 cancelamento, 3 ambiente recusado, 4 incompleto, 5 falha. Se bloquear, não iniciar outro teste nem matar processos WMI; usar console da VM conforme roteiro SVC-02G. A parada é cooperativa. Não executar na estação de trabalho. Este ensaio não atesta sessão 0, LocalService, ACL, IPC real ou SVC-G02 completo. Avançar para identidade e armazenamento de VM somente com escopo/autorização específicos e evidências independentes. Nenhuma instalação SCM ou remediação está autorizada por este roteiro.


## SVC-01H/08A — preflight sem elevacao

SVC-01H / SVC-08A (candidato, 08/12/2026): comprovacao do build e preparacao do pacote de laboratorio. O checkpoint SVC-05J foi integrado na main e1f7c00 (8c01dc3), 1230 testes e 30 etapas anteriormente aprovados, sem novos gates de VM. Nova etapa service_lab_build: duas compilacoes isoladas de ServiceLab no mesmo caminho temporario, SDK .NET 10, hash de todos os arquivos e dependencias; build nao incremental de ReadTests, avisos como erros, compara pacote habitual e copia de testes antes de executar C# com --no-build. Reconfere ambos depois dos testes e registra sha256_service_lab_bundle no relatorio schema 2; registrador e contexto verificam a copia. Relatorios historicos permanecem legiveis. A reproducibilidade isolada nao compara PDBs de caminhos absolutos distintos. Sem alteracao de executaveis fonte, UI, WMI, SCM, ACL, IPC ou instalacao; nao comprova seguranca de implantacao, assinatura ou identidade. Previsao Windows: 1242 testes (325 PS, 517 Python, 400 C#) e 31 etapas. SDK local ausente; Windows pendente.

Na raiz, em terminal Windows nao elevado, com o desktop fechado:

```powershell
python tools/validar_projeto.py --permitir-bypass
```

A etapa service_lab_build tem prazo externo de 420 s; cada build interno 120 s. Nao executar manualmente os modos WMI, instalar servico ou alterar ACL na estacao. Para diagnostico apenas de build, `python tools/check_service_lab_build.py` (nao executa ServiceLab). Divergencia, arquivo ausente ou extra na copia de testes bloqueia aprovacao; nao apagar arquivos automaticamente. Conferir relatorio integral e hashes antes de transportar a build para VM. Evidencia local nao e assinatura nem prova de origem confiavel para instalacao privilegiada. A VM continua obrigatoria para os ensaios reais.


SVC-01H/08A: relatorio Windows 08/12/2026 17:26:21 UTC, branch feature/integracao-servico, base e1f7c00, SHA-256 `c7a52a2d88cc0c5eaf461908ce435fe56d6f0fb3686dd50571369d89a026c49d`; 1242 testes (325 PS, 517 Python, 400 C#), 31 etapas, 21 arquivos consistentes, entradas preservadas. ServiceLab bundle `c43b439ba2874d9e14cb7e588197dff0141d9f6c2c704088c34246d05cc10894`, SDK 10.0.404, reproducibilidade isolada aprovada. Bundle desktop mudou em relacao ao checkpoint anterior, sem falha de build ou reproducibilidade; causa nao comprovada. Sem nova homologacao manual, integracao Git ou gate real.

SVC-08B/C (candidato, 08/12/2026): transferencia privada do pacote ServiceLab verificado. `tools/service_lab_transfer.py export` exige SHA-256 externo do relatorio integral schema 2, 31 etapas aprovadas na ordem esperada, ledger ServiceLab e C#, testes Python, branch/HEAD/status e impressoes digitais atuais, pacote habitual e copia de testes iguais. Cria exclusivamente `relatorios/desenvolvimento/ServiceLab-transfer.zip` sem sobrescrever; inclui apenas bytes do pacote e manifesto minimizado (sem relatorio integral). Reabre e verifica o ZIP e reconfere o contexto antes de confirmar; falha remove somente a saida criada. `verify` verifica sem extrair; `verify-extracted` confere copia extraida manualmente em diretorio novo. Ambos exigem hashes esperados obtidos independentemente do ZIP. Inventario de arquivos, ordem Windows canonica, limites 512 arquivos/64 MiB de payload, ZIP sem compressao, nomes Windows restritos e rejeicao de duplicatas, caminhos ambiguos e links/reparse observados. Diretorios vazios nao compoem o hash. Nao e assinatura, autenticacao de origem, protecao contra corrida maliciosa, instalador ou prova de ACL; uso privado por mantenedor, sem execucao, rede, WMI, SCM, remediacao ou publicacao. Quinze testes Python adicionais com bytes ficticios; previsao 1257 testes (325 PS, 532 Python, 400 C#), 31 etapas. Nenhum gate de VM fechado.

### SVC-08B/C — transferencia privada, sem execucao

Apos aplicar o checkpoint, execute a validacao integral na mesma branch e mantenha os arquivos sem alteracoes. Revise o relatorio antes de exportar. Na raiz, terminal nao elevado:

```powershell
$rel = 'relatorios/desenvolvimento/validacao.json'
$hash = (Get-FileHash -LiteralPath $rel -Algorithm SHA256).Hash.ToLowerInvariant()
python tools/service_lab_transfer.py export --report-sha256 $hash
if ($LASTEXITCODE -ne 0) { throw 'Exportacao recusada' }
$r = Get-Content -LiteralPath $rel -Raw | ConvertFrom-Json
python tools/service_lab_transfer.py verify 'relatorios/desenvolvimento/ServiceLab-transfer.zip' --report-sha256 $hash --bundle-sha256 $r.sha256_service_lab_bundle
if ($LASTEXITCODE -ne 0) { throw 'Verificacao recusada' }
```

Guarde o hash do relatorio e o hash do bundle por canal independente do ZIP, junto a evidencia original revisada. Nao reutilizar relatorio anterior apos mudanca tecnica. Se o ZIP ja existir, preserve-o ou mova-o explicitamente antes de nova exportacao; nao ha sobrescrita automatica. Na VM autorizada, com uma copia confiavel da ferramenta, execute `verify` com os dois hashes esperados; somente apos sucesso extraia manualmente em pasta nova e use `verify-extracted <pasta> --report-sha256 <hash-do-relatorio> --bundle-sha256 <hash-do-bundle>`. Nao copiar hashes apenas do manifesto interno. Isso nao autoriza executar WMI ou instalar servico; seguir gates e roteiro VM separados. Hashes nao substituem assinatura nem implantacao protegida. A verificacao presume diretorio privado e ausencia de alteracoes concorrentes hostis; nao garante seguranca entre verificacao e uso.

## Fechamento SVC-08C — 08/12/2026

Relatorio Windows UTC 2026-12-08T17:36:42.891047+00:00, SHA-256 d4703eee7d31c5359d842df84f4917d11c3095f91274811ceac1863385a25e8e: 1257 testes (325 PowerShell, 532 Python, 400 C#), 31/31 etapas aprovadas, 24 arquivos consistentes, entradas estaveis, build desktop sem avisos/erros; SDK 10.0.404. 27 testes adicionais desde SVC-05J. ZIP recebido e verificado independentemente com tools/service_lab_transfer.py verify: SERVICE_LAB_TRANSFER_OK, nove arquivos, CRC sem erro, manifesto vinculado ao relatorio e bundle; SHA-256 ZIP 0b900611e90f1fb1faff19b84f96066350479aa52f645770b00d6cd20b09d60b; bundle c43b439ba2874d9e14cb7e588197dff0141d9f6c2c704088c34246d05cc10894. Sem extracao ou execucao de binarios nesta verificacao. Aprovacao restrita a build, testes e transferencia privada. Sem nova homologacao funcional, WMI real, LocalService, sessao 0, IPC de producao, ACL protegida, SCM, remediacao, assinatura ou publicacao. SVC-G02 a G07 permanecem abertos. Integracao Git pendente. Ver `docs/validacoes/SVC-08C-CHECKPOINT.json`.
