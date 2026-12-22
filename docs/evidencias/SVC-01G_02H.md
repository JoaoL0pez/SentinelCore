# SVC-01G/02H — candidato executável de laboratório

SVC-03C/05I/01F: relatório Windows de 07/12/2026 19:22:21 UTC, branch feature/servico-windows, base 03e7786, SHA-256 do relatório `3d156e9bf32b340be58f0e22927434e020d847e7bff155a0a038d021cca2f157`; 1207 testes (325 PS, 497 Python, 385 C#), 30 etapas aprovadas, 34 arquivos consistentes, entradas preservadas, build sem avisos/erros, bundle desktop igual ao SVC-03A/B. Doze casos de composição aprovados; sem nova homologação manual ou integração Git. Nenhum gate de serviço real fechado.

SVC-01G/02H (candidato): novo projeto executável `SentinelCore.ServiceLab` (net10.0-windows, win-x64, framework-dependent). O worker sintético SVC-01D/E/01F foi movido para esse projeto, sem alterar o protocolo fechado, limite de duas coletas ou prazos. Os seis casos multiprocesso existentes passam a lançar o apphost dedicado de caminho fixo copiado pelo build de ReadTests, sem referência de assembly ao executável nem fallback ao próprio runner. A entrada padrão, modos desconhecidos e argumentos adicionais são recusados. Nenhuma referência ao projeto na UI; sem lançamento implícito, SCM, autostart, serviço residente, transporte autenticado, ACL ou remediação.

A entrada separada `--machine-session-lab-authorized` prepara uma única coleta real de máquina em VM descartável autorizada. Exige Windows, sessão interativa não zero e identidade autenticada não SYSTEM/não elevada (não atesta que o ambiente seja uma VM). Reutiliza o pacote System.Management 10.0.15 já adotado e o provedor local revisado; vincula uma sessão à política 60/20/300 s, histórico de duas entradas/60 min, solicita parada após o primeiro registro terminal, devolve apenas o resumo minimizado em stdout, sem persistência. Prazo de coleta é cooperativo, não garante encerramento em 20 s se WMI bloquear. Cancelamento externo não publica resultado; cobertura parcial e falha não são sucesso. Códigos: 0 completo, 2 cancelamento, 3 entrada/identidade recusada, 4 resultado incompleto, 5 falha interna. Não executar na estação real nem automaticamente; somente VM com snapshot e autorização específica. Não demonstra token LocalService, sessão 0 ou funcionamento sem logon.

Sete novos casos C# preparados (três recusas do binário real, quatro casos de sessão com fontes fictícias); os seis casos de processo anteriores também exercitam o binário novo. Cinco novos testes Python (quatro contratos, um ledger). Validação local: 169 desktop, 82 validador e 45 contexto, build legado --check e pscheck aprovados; relatório anterior aceito só como evidência histórica. SDK .NET ausente; compilação do novo projeto, cópia MSBuild e testes C# ainda dependem do Windows. Previsão: 1219 testes (325 PS, 502 Python, 392 C#), 30 etapas. O hash do pacote desktop no relatório não abrange o executável de laboratório. Base reconstruída do ZIP 03e7786 e quatro patches anteriores, não equivale ao HEAD real. Gates SVC-G02/03/04/05/06 permanecem abertos.

## Critérios C# preparados (7)

1. Executável dedicado sem argumentos recusa inicialização.
2. Modo desconhecido recusado.
3. Argumentos adicionais recusados.
4. Uma sessão vinculada produz apenas um registro completo, zero preservado.
5. Cobertura parcial preserva valores conhecidos.
6. Cancelamento anterior à sessão não coleta.
7. Cancelamento durante primeira fonte não publica resultado e não consulta demais fontes.

Os seis testes de processo existentes continuam verificando a mesma troca fictícia, agora em apphost próprio. Não há nova homologação visual necessária.

## Roteiro de VM — não executado

Somente após validação Windows do candidato, em VM descartável com snapshot e usuário padrão, sem elevação. Não iniciar a partir de máquina de produção. Executar no terminal do repositório da VM:

```powershell
.\desktop\SentinelCore.ServiceLab\bin\Release\net10.0-windows\win-x64\SentinelCore.ServiceLab.exe --machine-session-lab-authorized
$LASTEXITCODE
```

Revisar JSON minimizado e código de saída; registrar ausência de dados, duração e eventual cancelamento. Não modificar GPO, permissões WMI, proteção ou conta para conseguir cobertura. O retorno normal deve conter uma única amostra com sequência 1; parcial, indisponível, falha, timeout e cancelamento não equivalem a completo. Não há gravação nem execução residente. Se o provedor não cooperar com o timeout, aguardar ou encerrar somente o próprio processo descartável na VM e registrar falha; não interromper serviços do Windows. A VM e o token do serviço ainda serão avaliados em gates separados.

## SVC-01G/02H-FIX1 — cópia de artefatos

SVC-01G/02H-FIX1: relatório Windows de 07/12/2026 19:35:31 UTC, SHA-256 `91e32bd8d35cd125baad76f1dc6f9f13ca3867206acad687f32a72519ea0ac98`, 29/30 etapas aprovadas; 325 PowerShell e 502 Python passaram, desktop compilou sem avisos/erros e manteve bundle anterior, mas desktop_read_tests falhou antes de executar C# (MSB3024, destino de Copy resolvido como pasta sem nome de arquivo). Não homologado. Correção candidata: retornar somente TargetDir do projeto ServiceLab; enumerar artefatos no projeto consumidor, copiar por DestinationFolder com RecursiveDir qualificado e validar presença dos arquivos essenciais na origem e destino. Sem dependência de metadado personalizado entre projetos, sem alteração do runtime, política ou ledger de testes; reforçado o teste Python de contrato existente. Aguardando build e testes C# no Windows; previsão inalterada de 1219 testes. Nenhum gate de VM ou serviço real fechado.

## Resultado de FIX1

SVC-01G/02H-FIX1: relatório Windows de 07/12/2026 19:44:56 UTC, SHA-256 `aba2e68df9850421cadc1ebbf94b2f5e6649ad902f7f0ffb4cd48b2b664f0ef8`; 1219 testes (325 PS, 502 Python, 392 C#), 30 etapas aprovadas, 42 arquivos consistentes, entradas preservadas, build desktop sem avisos/erros e bundle inalterado. Sete casos novos e seis multiprocesso aprovados; erro MSB3024 não voltou a ocorrer. Sem nova homologação funcional manual, integração Git, coleta WMI real ou instalação.
