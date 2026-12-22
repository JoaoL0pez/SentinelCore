# DOC-02 — Validacao tecnica automatizada

## Checkpoint DOC-05 — 09/12/2026

UPD-02B/DESK-07A/DOC-05: validação Windows 09/12/2026, 1452 testes (325 PowerShell, 615 Python, 512 C#), 31/31 etapas, compilação sem erros/avisos, 27 caminhos e entradas estáveis, sem bypass de processo; base 4498b3acb2783b0fa706cc411d9ba3720368f47b; SHA-256 do relatório 3dc46615b1c732483d7d01859594cc113cf6bf864c94ad7bfd460e3d3267adf2; 9/9 critérios de regressão e relatório/contexto declarados pelo mantenedor. DOC-05 homologado no fluxo; HTTPS e empacotador aprovados com fixtures, sem consulta ou pacote real; integração pendente. Ver `docs/evidencias/DOC-05-CHECKPOINT.md`. Registros de candidato abaixo são históricos; não equivalem a aprovação de rede ou distribuição real.

## DOC-05 — relatório único (candidato)

A validação grava somente `relatorios/desenvolvimento/validacao.json`, schema 2, com stdout/stderr completos e os mesmos hashes. `report_counts` calcula contagens em memória para o contexto resumido; não cria JSON separado. Um resumo antigo, se existir, permanece intacto e não deve ser enviado como evidência atual. Preserve os bytes originais do integral; revise dados sensíveis antes do compartilhamento, e se não for seguro compartilhar, mantenha o relatório local e informe a limitação. Manifestos existentes e rejeição de relatórios resumidos antigos permanecem.

Na raiz do projeto, com Python 3.10+, Git e Windows PowerShell 5.1:

```powershell
python tools/validar_projeto.py
```

Se a politica local impedir a execucao dos testes e o mantenedor estiver autorizado, use `python tools/validar_projeto.py --permitir-bypass`. O parametro vale somente para o processo do teste PowerShell, nao altera politicas permanentes e nao supera GPO. Revise o codigo recebido antes de rodar testes; a ferramenta nao e uma sandbox.

Desde FND-09A, a etapa `build_reproducibility` executa `python tools/build.py --check` antes do build. Arquivo ausente ou divergente bloqueia o build e os testes PowerShell dependentes, sem correção silenciosa. Revise os fontes, execute explicitamente `python tools/build.py` e confira o diff antes de tentar novamente. Quando a conferência passa, o build original continua gerando StationCare.ps1 e os dois BATs, e deve preservar os bytes conferidos. PSCheck exige codigo zero e mensagem exata de sucesso, pois o verificador antigo pode retornar zero mesmo com erros. O parser usa o Windows PowerShell 5.1 sem carregar ou executar o StationCare. Testes PS sao enumerados explicitamente em PS_TESTS com marcador esperado; novos testes devem ser adicionados apos revisao. Testes Python usam unittest discovery, exigindo pelo menos um teste e resultado OK sem skips. Cada comando tem limite de 120 segundos, exceto `python_tests` e, desde FND-09B, `desktop_reproducibility`, com limite de 300 segundos cada. Timeout continua sendo falha e o relatório informa o limite efetivo. Falhas de build bloqueiam validacoes dependentes; Python pode continuar. Nao executa manutencao, nao faz commit e nao altera os quatro documentos automaticamente.

## Resultado e evidencias

O codigo de saida e 0 para aprovado, 1 para falha e 2 para bloqueio/interrupcao sem falha comprovada. O relatorio `relatorios/desenvolvimento/validacao.json` (ignorado pelo Git) contem estados individuais, stdout/stderr, branch, HEAD anterior ao commit, status Git antes/depois e SHA-256 do StationCare gerado. E sobrescrito a cada execucao concluida; se a ferramenta for interrompida antes da gravacao, um relatorio anterior pode permanecer. Confira data UTC e resultado do terminal. Saidas podem incluir caminhos locais; revise antes de compartilhar. O relatorio nao e um manifesto DOC-01: use evidencias reais para preparar o manifesto ativo e confirme manualmente testes funcionais quando aplicaveis.

## Testes e limites

`python tests/test_validar_projeto.py` testa a orquestracao com subprocessos simulados, inclusive codigo zero sem marcador, falha de build, parser bloqueado, versao incorreta, ausencia de PowerShell, zero testes Python e escopo do Bypass. Execute a ferramenta completa no Windows para homologacao. Nao testa remediacao, rollback ou integracao de dominio. Sem dependencia externa Python.

## Complemento DOC-03

O relatório schema 2 inclui `sha256_tecnico`, `sha256_entradas_antes` e `sha256_entradas_depois`. Mudanças detectadas nas entradas ou no conjunto técnico após o build bloqueiam a aprovação. Veja escopo e limites em `docs/GUIA_GERACAO_CONTEXTO_IA.md`. Relatórios antigos não comprovam identidade de todos os arquivos técnicos.

## Complemento DESK-03A — coleta nativa

`tests/DESK-03A.ps1` permanece regressão histórica do coletor anterior, não usado pelo desktop. Build requer Windows, SDK .NET 10 x64, WebView2 para execução e restore NuGet System.Management. Etapa `desktop_read_tests` executa `dotnet run --project desktop/SentinelCore.ReadTests/SentinelCore.ReadTests.csproj -c Release --no-launch-profile`, exigindo dez verificações C# numeradas com provedor simulado. Build e pacote sem script antigo são requisitos; falta de projeto ou falha do build bloqueia os testes C#. Sem Bypass para C#. Homologação funcional com Restricted permanece manual.

## Complemento DESK-03B

Etapa desktop_read_tests preserva dez testes DESK-03A e exige mais dez testes de regras DESK-03B, ambos numerados e com resumos exatos. Não aceita avisos extras ou grupo ausente. Testes simulados não equivalem a coleta real Windows. A homologação Smart App Control ativado segue pendente em SEC-01F.

## Complemento DESK-03C

`desktop_read_tests` exige três grupos de dez testes C# numerados, com resumos DESK-03A, DESK-03B e DESK-03C exatos. Não aceita grupo ausente, avisos extras ou saída de erro. Testes simulados não comprovam WMI/registro em estação real.

## Complemento DESK-03D

`desktop_read_tests` passa a exigir quatro grupos de dez testes C# com resumos exatos DESK-03A/B/C/D. Fixtures não invocam WSC ou BitLocker reais. Teste de consulta real separado; indisponibilidade explicitamente rotulada é resultado válido, não equivale a proteção confirmada.

## Complemento DESK-03E
A etapa desktop_read_tests exige cinco grupos de dez testes C# com resumos exatos DESK-03A/B/C/D/E; não aceita avisos extras. Nenhum teste nativo novo acessa rede real. Em caso de acesso negado ao executável durante build, ferramenta orienta fechar SentinelCore, sem encerrar processos ou alterar permissões.

## Complemento DESK-04B
`desktop_read_tests` passa a exigir seis grupos de dez testes C# numerados e resumos exatos (incluindo `DESK-04B IPC: 10 tests passed.`). O projeto de testes referencia a biblioteca Core sem novas dependências externas. A biblioteca não é vinculada ao executável WPF. A ausência de um grupo, registro duplicado, aviso ou stderr bloqueia aprovação. As fixtures não abrem canais IPC reais; validação de protocolo não comprova autenticação, ACL ou autorização.

## DESK-04C1 — verificação de identidade simulada e framing
A etapa desktop_read_tests exige o ledger de sete grupos de dez testes (70 C#), incluindo DESK-04C1 lab, e rejeita omissões e duplicatas. O novo grupo usa apenas streams em memória e identidade sintética; aprovação não comprova segurança de Named Pipes, sessão, ACL ou token Windows reais.

## DESK-04C2A — ledger de transporte Windows
A etapa desktop_read_tests exige oito grupos de dez testes C# (80), incluindo DESK-04C2A pipe, com ausência/duplicação rejeitada. Execute em estação de desenvolvimento autorizada, terminal Windows interativo não elevado. Se o token não puder ser verificado, houver erro de ACL, conexão ou timeout, a etapa falha; não elevar, alterar GPO/SAC ou relaxar DACL para contornar. Os pipes existem só durante os testes e não são parte do runtime.

## DESK-04C2B — ledger de processos distintos
A etapa desktop_read_tests exige os oito grupos anteriores de dez testes e o grupo DESK-04C2B peers de oito (88 C#). O filho é o próprio executável de testes, sem elevação ou serviço. Prazo cooperativo de 15 s por cenário no pai e 12 s no filho; o pai encerra apenas o filho descartável que iniciou se não terminar. Falhas de identidade, encerramento ou código de saída inesperado reprovam o teste. Não aceitar avisos, stderr, resumos ausentes ou duplicações.

## DESK-04C3 — ledger de isolamento
A etapa desktop_read_tests exige todos os 88 testes anteriores e três verificações novas com rótulos exatos (91 C#). Os modos manuais de sonda e servidor são opt-in e não fazem parte dessa contagem. Nenhum teste automatizado faz conexão remota; a matriz deve ser registrada separadamente, inclusive bloqueios.

## DESK-04D — ledger de autorização
A etapa desktop_read_tests exige os 91 testes anteriores e 12 verificações com rótulos exatos (103 C#). Total esperado: 397 testes (191 PowerShell, 103 Python, 103 C#), 18 etapas; sem nova etapa ou comando administrativo.

## DESK-04E — ledger de auditoria
A etapa desktop_read_tests exige os 103 testes anteriores e dez verificações com rótulos exatos (113 C#). Total esperado: 410 testes (191 PowerShell, 106 Python, 113 C#), 18 etapas. Nenhum teste administrativo novo.

## DESK-06B1 — painel visual
Seis testes Python adicionais validam build do documento, IDs, catálogo de regras, ausência de fixtures, texto seguro e efeitos; 416 testes esperados (191 PowerShell, 112 Python, 113 C#), 18 etapas. Teste Chromium separado com dados sintéticos não substitui coleta Windows nem homologação WPF.

## DESK-05B1 — inventário de hardware
A etapa desktop_read_tests exige os 113 testes C# anteriores e dez verificações de hardware com rótulos exatos (123 C#; 136 linhas não vazias incluindo resumos). O validador rejeita omissões, duplicações, rótulos divergentes, saída extra ou stderr. Previsão consolidada após correção do ledger: 432 testes (191 PowerShell, 118 Python, 123 C#), 18 etapas. Fixtures não comprovam coleta WMI real.

## DESK-05B2 — inventário de software
A etapa desktop_read_tests exige os 123 testes C# anteriores e dez verificações de software com rótulos exatos (133 C#; 147 linhas não vazias incluindo resumos). O validador rejeita omissões, duplicações, rótulos divergentes, saída extra ou stderr. Previsão consolidada: 445 testes (191 PowerShell, 121 Python, 133 C#), 18 etapas. Fixtures não comprovam leitura real do Registro nem funcionamento WPF; homologação separada.

## DESK-05C1 — eventos do Windows
A etapa desktop_read_tests exige os 133 testes C# anteriores e dez verificações de eventos com rótulos exatos (143 C#; 158 linhas não vazias incluindo resumos). Rejeita omissões, duplicações, rótulos divergentes, saída extra ou stderr. Previsão consolidada: 458 testes (191 PowerShell, 124 Python, 143 C#), 18 etapas. Fixtures não comprovam acesso real ao Event Log; homologação separada.

## DESK-05C2 — inicialização
A etapa desktop_read_tests exige os 143 testes C# anteriores e dez verificações de inicialização com rótulos exatos (153 C#; 169 linhas não vazias incluindo resumos). Rejeita omissões, duplicações, rótulos divergentes, saída extra ou stderr. Previsão consolidada: 471 testes (191 PowerShell, 127 Python, 153 C#), 18 etapas. Fixtures não comprovam a leitura real das chaves nem o estado efetivo de execução; homologação separada.

## DESK-05C3 — rede complementar

A etapa desktop_read_tests exige os 153 testes C# anteriores e dez verificações de rede com rótulos exatos (163 C#; 180 linhas não vazias incluindo resumos). Previsão: 484 testes (191 PowerShell, 130 Python, 163 C#), 18 etapas. Fixtures não geram tráfego, não comprovam coleta real nem resposta de gateway/DNS. Sondas reais somente sob demanda e em rede autorizada, homologação separada.

## DESK-05D — relatórios

A etapa desktop_read_tests exige os 163 testes C# anteriores e dez verificações de relatórios com rótulos exatos (173 C#; 191 linhas não vazias incluindo resumos). Previsão: 497 testes (191 PowerShell, 133 Python, 173 C#), 18 etapas. Fixtures usam dados fictícios e pasta temporária; não comprovam diálogos ou exportação real WPF.

## DESK-05E — laboratório de operações

A etapa desktop_read_tests exige os 173 testes C# anteriores e dez verificações de integração da simulação com rótulos exatos (183 C#; 202 linhas não vazias incluindo resumos). Previsão: 510 testes (191 PowerShell, 136 Python, 183 C#), 18 etapas. Fixtures não executam operações reais nem comprovam autorização, IPC ou auditoria de produção. Os testes de isolamento do Core passam a permitir exatamente os dois modelos puros vinculados como fonte, sem referência ao projeto Core.

## DESK-05F — regressão transversal

Cinco testes Python em `tests/test_desktop_parity.py` cruzam catálogo nativo, painel e relatório; contrato de envio host-renderer; controles nativos e fechamento por falha; separação de privilégios e build; e cobertura documental de todas as tarefas do despachante legado. Previsão: 515 testes (191 PowerShell, 141 Python, 183 C#), 18 etapas. Não há alteração do ledger C# nem novo comando executado. Verificações estáticas não substituem homologação funcional, paridade integral ou teste de segurança de produção.

## Complemento FND-05A

`tests/FND-05A.ps1`: doze critérios numerados obrigatórios, incluindo fixtures temporárias locais e uma junction descartável. Não executa o motor completo, não limpa pastas do sistema, não altera serviços. O código de execução automática está suspenso; regressão do desktop e parser continuam obrigatórios.

## Complemento FND-05B

`tests/FND-05B.ps1`: dez critérios numerados obrigatórios em mutexes descartáveis e processos filhos do mesmo usuário. Sem execução de painel elevado, manutenção ou comandos administrativos. Duas regressões Python verificam rejeição de ledger incompleto e ordem de aquisição/encerramento no artefato gerado. O parser oficial Windows continua obrigatório.

## Complemento FND-05C

`tests/FND-05C.ps1`: doze critérios numerados obrigatórios em modelo puro. Duas regressões Python verificam ledger incompleto e ausência de despacho/execução real do modelo. Previsão: 554 testes (225 PowerShell, 146 Python, 183 C#), 21 etapas. Validação Windows e regressão funcional pendentes.

## Complemento FND-06A

`tests/FND-06A.ps1`: 14 critérios numerados obrigatórios de decisão e rotas isoladas; dois testes Python de contrato e ledger. Previsão: 570 testes (239 PowerShell, 148 Python, 183 C#), 22 etapas. Validação Windows e regressão funcional pendentes.

## Complemento FND-06B

`tests/FND-06B.ps1`: 16 critérios numerados obrigatórios de decisão e rotas fictícias, sem listener, manutenção ou shutdown.exe real. Dois testes Python para rejeição de ledger incompleto e coerência do catálogo/ordem do gate. Previsão: 588 testes (255 PowerShell, 150 Python, 183 C#), 23 etapas. Validação Windows e regressão funcional pendentes.

## Complemento FND-06C

`tests/FND-06C.ps1`: 20 critérios numerados de progresso, decisão terminal, histórico e pipeline fictício. Dois testes Python de ledger e contrato de publicação; FND-02B4 mantém 18 testes com expectativa terminal atualizada. Previsão: 610 testes (275 PowerShell, 152 Python, 183 C#), 24 etapas. Validação Windows e regressão funcional pendentes.

## DOC-02A — resumo para continuidade (histórico, geração descontinuada no candidato DOC-05)

A mesma execução passa a gerar `relatorios/desenvolvimento/validacao_resumo.json`, sem substituir nem eliminar `validacao.json` (schema 2 integral). O resumo é uma projeção identificada por `tipo: resumo`, vinculada aos bytes do relatório integral por `sha256_relatorio_completo`. Preserva data UTC, branch, HEAD, hashes, status Git, resultado global, identificação e estado de todas as etapas, códigos e motivos de bloqueio. Omite stdout/stderr somente das etapas aprovadas; mantém os logs capturados das demais. As contagens são de testes em etapas aprovadas, não uma estimativa dos testes parcialmente executados em etapas reprovadas. Contagem ambígua fica nula; nenhuma regra de aprovação do validador é substituída.

Orientação histórica de DOC-02A, substituída pelo fluxo integral em DOC-05: para continuidade, era solicitado o resumo revisado. Falhas podem conter caminhos ou dados locais; revise os dois arquivos. O relatório integral fica local, ignorado pelo Git e substituído na próxima execução, como antes; se necessário preserve uma cópia fora do repositório. Os dois arquivos são publicados separadamente, não em transação: confira data, resultado do terminal e hash antes de usar; uma interrupção pode deixar um resumo anterior. O hash vincula os bytes, não prova autenticidade nem homologação funcional.

Previsão: 620 testes (275 PowerShell, 162 Python e 183 C#), 24 etapas. Testes Python adicionais cobrem projeção, falhas, contagem, contexto compacto e encerramento documental. Sem nova operação administrativa.

### FND-07A

O ledger C# passa a exigir os dez resultados numerados e o marcador `FND-07A Defender: 10 tests passed.`. O resumo reconhece também o ledger histórico imediatamente anterior (183 testes C#), mas a validação de nova execução exige o atual (193). A coleta real não é realizada pelos novos testes de fixture.

### FND-07B

O ledger exige 14 resultados numerados e `FND-07B: 14 tests passed.`. A contagem do relatório resumido inclui os novos testes; dois testes Python de contrato e ledger adicionais. Previsão: 289 PowerShell, 166 Python, 193 C# (648 no total); 25 etapas.

### FND-08A

O ledger exige 12 resultados numerados e `FND-08A: 12 tests passed.`. Previsão: 301 PowerShell, 168 Python, 193 C# (662 testes), 26 etapas. As verificações de histórico usam exclusivamente registros fictícios em diretório temporário e não executam operações do motor.

### FND-08B

Exige 12 resultados numerados de `tests/FND-08B.ps1` e marcador final; regressão Python de ledger e mock. A projeção não comprova anonimização nem proteção de armazenamento.

### FND-08C

Exige 12 verificações numeradas e marcador `FND-08C: 12 tests passed.`. Previsão: 325 PowerShell, 171 Python, 193 C# (689 testes), 28 etapas. As subetapas são evidências de retorno, não confirmação independente de reparo.

### FND-09A

Sete testes Python do gerador em diretórios temporários verificam equivalência com os artefatos versionados, BOM/CRLF, estabilidade LF/CRLF, ausência de escrita no modo de conferência, arquivos ausentes/divergentes e guardas de montagem. Três regressões da orquestração verificam bloqueio, marcador exato sem stderr e preservação dos bytes após build. Previsão: 325 PowerShell, 181 Python, 193 C# (699 testes), 29 etapas quando todas as dependências estão disponíveis. A conferência não executa o motor, não comprova build binário desktop reproduzível e não substitui testes em VM ou CI.

### FND-09B

Após o build desktop habitual, `desktop_reproducibility` executa `python tools/check_desktop_build.py`: snapshot dos dois projetos fonte (Desktop e Core, sem bin/obj), dois builds Release limpos no mesmo caminho temporário, renderização do recurso HTML em cada execução e comparação do SDK e do hash de todos os arquivos do diretório de saída (inclusive PDB e dependências). Exige SDK 10, pacote completo segundo `desktop_bundle_hash`, código zero, marcador, SDK e hash válidos. Falha ou timeout impede aprovação global; os testes C# continuam se o build habitual foi aprovado. A ferramenta não executa os binários temporários. O pacote habitual permanece separado; o validador reconfere seu hash depois dos testes e bloqueia a aprovação se mudou.

Limite de 120 s por build temporário, 15 s por consulta de versão e 300 s para a etapa consolidada. Os hashes do build temporário e do build habitual não são comparados entre si: caminhos absolutos podem afetar PDBs. A conferência é local, com o SDK, cache e fontes NuGet disponíveis; restore pode consultar feeds configurados. Não fixa SDK, dependências transitivas, feeds ou ambiente externo, não comprova reprodutibilidade entre estações, assinatura, publicação ou CI. Não habilita operação administrativa. Previsão: 710 testes (325 PowerShell, 192 Python, 193 C#), 30 etapas.


## SVC-01H/08A — preflight sem elevacao

SVC-01H / SVC-08A (candidato, 08/12/2026): comprovacao do build e preparacao do pacote de laboratorio. O checkpoint SVC-05J foi integrado na main e1f7c00 (8c01dc3), 1230 testes e 30 etapas anteriormente aprovados, sem novos gates de VM. Nova etapa service_lab_build: duas compilacoes isoladas de ServiceLab no mesmo caminho temporario, SDK .NET 10, hash de todos os arquivos e dependencias; build nao incremental de ReadTests, avisos como erros, compara pacote habitual e copia de testes antes de executar C# com --no-build. Reconfere ambos depois dos testes e registra sha256_service_lab_bundle no relatorio schema 2; registrador e contexto verificam a copia. Relatorios historicos permanecem legiveis. A reproducibilidade isolada nao compara PDBs de caminhos absolutos distintos. Sem alteracao de executaveis fonte, UI, WMI, SCM, ACL, IPC ou instalacao; nao comprova seguranca de implantacao, assinatura ou identidade. Previsao Windows: 1242 testes (325 PS, 517 Python, 400 C#) e 31 etapas. SDK local ausente; Windows pendente.

Na raiz, em terminal Windows nao elevado, com o desktop fechado:

```powershell
python tools/validar_projeto.py --permitir-bypass
```

A etapa service_lab_build tem prazo externo de 420 s; cada build interno 120 s. Nao executar manualmente os modos WMI, instalar servico ou alterar ACL na estacao. Para diagnostico apenas de build, `python tools/check_service_lab_build.py` (nao executa ServiceLab). Divergencia, arquivo ausente ou extra na copia de testes bloqueia aprovacao; nao apagar arquivos automaticamente. Conferir relatorio integral e hashes antes de transportar a build para VM. Evidencia local nao e assinatura nem prova de origem confiavel para instalacao privilegiada. A VM continua obrigatoria para os ensaios reais.


## SVC-08B/C — transferencia verificavel de laboratorio

SVC-01H/08A: relatorio Windows 08/12/2026 17:26:21 UTC, branch feature/integracao-servico, base e1f7c00, SHA-256 `c7a52a2d88cc0c5eaf461908ce435fe56d6f0fb3686dd50571369d89a026c49d`; 1242 testes (325 PS, 517 Python, 400 C#), 31 etapas, 21 arquivos consistentes, entradas preservadas. ServiceLab bundle `c43b439ba2874d9e14cb7e588197dff0141d9f6c2c704088c34246d05cc10894`, SDK 10.0.404, reproducibilidade isolada aprovada. Bundle desktop mudou em relacao ao checkpoint anterior, sem falha de build ou reproducibilidade; causa nao comprovada. Sem nova homologacao manual, integracao Git ou gate real.

SVC-08B/C (candidato, 08/12/2026): transferencia privada do pacote ServiceLab verificado. `tools/service_lab_transfer.py export` exige SHA-256 externo do relatorio integral schema 2, 31 etapas aprovadas na ordem esperada, ledger ServiceLab e C#, testes Python, branch/HEAD/status e impressoes digitais atuais, pacote habitual e copia de testes iguais. Cria exclusivamente `relatorios/desenvolvimento/ServiceLab-transfer.zip` sem sobrescrever; inclui apenas bytes do pacote e manifesto minimizado (sem relatorio integral). Reabre e verifica o ZIP e reconfere o contexto antes de confirmar; falha remove somente a saida criada. `verify` verifica sem extrair; `verify-extracted` confere copia extraida manualmente em diretorio novo. Ambos exigem hashes esperados obtidos independentemente do ZIP. Inventario de arquivos, ordem Windows canonica, limites 512 arquivos/64 MiB de payload, ZIP sem compressao, nomes Windows restritos e rejeicao de duplicatas, caminhos ambiguos e links/reparse observados. Diretorios vazios nao compoem o hash. Nao e assinatura, autenticacao de origem, protecao contra corrida maliciosa, instalador ou prova de ACL; uso privado por mantenedor, sem execucao, rede, WMI, SCM, remediacao ou publicacao. Quinze testes Python adicionais com bytes ficticios; previsao 1257 testes (325 PS, 532 Python, 400 C#), 31 etapas. Nenhum gate de VM fechado.

## Fechamento SVC-08C — 08/12/2026

Relatorio Windows UTC 2026-12-08T17:36:42.891047+00:00, SHA-256 d4703eee7d31c5359d842df84f4917d11c3095f91274811ceac1863385a25e8e: 1257 testes (325 PowerShell, 532 Python, 400 C#), 31/31 etapas aprovadas, 24 arquivos consistentes, entradas estaveis, build desktop sem avisos/erros; SDK 10.0.404. 27 testes adicionais desde SVC-05J. ZIP recebido e verificado independentemente com tools/service_lab_transfer.py verify: SERVICE_LAB_TRANSFER_OK, nove arquivos, CRC sem erro, manifesto vinculado ao relatorio e bundle; SHA-256 ZIP 0b900611e90f1fb1faff19b84f96066350479aa52f645770b00d6cd20b09d60b; bundle c43b439ba2874d9e14cb7e588197dff0141d9f6c2c704088c34246d05cc10894. Sem extracao ou execucao de binarios nesta verificacao. Aprovacao restrita a build, testes e transferencia privada. Sem nova homologacao funcional, WMI real, LocalService, sessao 0, IPC de producao, ACL protegida, SCM, remediacao, assinatura ou publicacao. SVC-G02 a G07 permanecem abertos. Integracao Git pendente. Ver `docs/validacoes/SVC-08C-CHECKPOINT.json`.
