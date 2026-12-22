# DESK-12A/B/C/D — referência e contenção de negativa BitLocker

Base observada: main `b6ce991bd35f7226fbf6da5b7f9a01c3bd2a8b09` (DESK-11H integrado), candidato em branch `feature/otimizacao-desempenho`. Dados de 08/12/2026, três ciclos manuais informados pelo mantenedor na estação habitual, relatório local schema 2, sem timeout. Nenhum teste privilegiado.

| Ciclo | Total ms | Segurança ms | WSC AV ms | WSC FW ms | BitLocker ms | Estado BitLocker | Restante ms |
|---|---:|---:|---:|---:|---:|---|---:|
| 1 | 5954 | 5015 | 1 | 0 | 5014 | falha | 940 |
| 2 | 5906 | 5034 | 3 | 1 | 5029 | falha | 877 |
| 3 | 5976 | 5014 | 3 | 1 | 5010 | falha | 966 |

Médias: total 5945,33 ms; BitLocker 5017,67 ms (84,40% do tempo agregado); restante 927,67 ms. Medianas: total 5954, BitLocker 5014 ms. Tempos de parede, não CPU. Eventos WMI-Activity/Operational 5858 filtrados por MicrosoftVolumeEncryption/Win32_EncryptableVolume após iniciar a aplicação: duas ocorrências `0x80041003`, 15:37:55 e 15:38:03 (hora local informada pela captura). PID igual entre ocorrências; filtro não vinculou o PID ao executável, portanto associação temporal, não prova de identidade do processo. Sem armazenar PID/usuário/máquina ou mensagem bruta. Microsoft Learn: https://learn.microsoft.com/pt-br/windows/win32/wmisdk/wmi-error-constants e https://learn.microsoft.com/pt-br/windows/win32/secprov/win32-encryptablevolume. O erro indica acesso negado; não comprova estado da proteção, ACL específica ou origem exata dos cinco segundos.

## Candidato DESK-12C/D

Negativa explícita da própria consulta BitLocker (ManagementStatus.AccessDenied, COM 0x80041003/0x80070005 ou UnauthorizedAccessException) inicia intervalo fixo de 15 min a partir da falha, em memória do processo e relógio monotônico. Nas coletas manuais ou periódicas dentro do intervalo, a consulta WMI BitLocker não é executada; o estado permanece desconhecido, orientação explícita e duração da decisão local (não duração de consulta). WSC antivírus/firewall seguem frescos; todas as demais fontes, regras, limiares, prazos e contratos de histórico permanecem. Após expirar, nova coleta tenta de novo; reabrir elimina a espera; não é retry em segundo plano. Não memoriza resultado de proteção, falhas genéricas ou cancelamentos; não renova espera por consulta adiada. Relógio regressivo admite tentativa. Não altera permissões ou elevação, não usa provedor alternativo, não promete cobertura equivalente se permissões mudarem no intervalo. Nenhum serviço, rede, persistência ou remediação. Ganho de duração esperado apenas durante espera; primeiro ciclo e nova tentativa após expiração podem permanecer lentos. Não há medição de CPU, memória ou I/O pós-alteração.

Relatório de duração local passa de schema 2 para 3 (mesmas fontes/campos, dois estados adicionais apenas no detalhe bitlocker: `acesso_negado` e `adiada_acesso_negado`). `falha` continua para outros erros; `retornou` não prova proteção. Detalhes não somados duas vezes. Histórico portátil e relatório de diagnóstico não mudam de schema. Não divulga exceção bruta.

## Aceite pendente

Executar validação consolidada Windows (previsão 1293 testes: 325 PowerShell, 560 Python, 408 C#, 31 etapas). Oito casos C# determinísticos novos (negativa, adiamento e WSC fresco, expiração, não guardar sucesso, falhas distintas, cancelamento, reversão/reabertura e schema); um Python adicional para ledger, regressões locais 198 desktop e 87 validador aprovadas; build legado --check e pscheck. SDK .NET indisponível no ambiente de preparação; compilação e C# não executados localmente. Comparar três ciclos consecutivos após abrir, manual com monitoramento desligado, sem mudanças de configuração: primeiro registra negativa ou resultado real; se negativa, dois seguintes dentro do intervalo devem informar adiamento e SEC-004 desconhecido. Copiar JSON de cada; meta exploratória abaixo de 2 s nos ciclos adiados, não garantia nem meta para o primeiro. Confirmar 14 regras, WSC/Defender independentes, temas e fechamento; reabrir e verificar nova tentativa. Não induzir falha nem elevar. DESK-12E pendente de medição; outros ambientes e custo de recursos não homologados.

## Resultado Windows e DESK-12E

DESK-12A/E: relatorio Windows UTC 2026-12-08T18:49:22.401702+00:00, SHA-256 1bd372aeb1458dc88f0d8091f1fcd30ceb6a78da9cfdbeeb2f929d66c4b00726; branch feature/otimizacao-desempenho, base b6ce991bd35f7226fbf6da5b7f9a01c3bd2a8b09. 1293 testes (325 PowerShell, 560 Python, 408 C#), 31/31 etapas, 20 arquivos consistentes, entradas estaveis, compilacao sem erros/avisos. Mantenedor confirmou 5/5 criterios funcionais. Meta exploratoria de latencia abaixo de 2 s atingida em duas coletas com adiamento (908 e 1336 ms; media 1122 ms contra 5945,33 ms em tres ciclos anteriores; reducao 81,13%). Nova tentativa: 6800 ms, BitLocker acesso_negado 5015 ms. Integracao Git pendente.

| Ciclo posterior | Total ms | Seguranca ms | WSC AV ms | WSC FW ms | BitLocker ms | Estado BitLocker |
|---|---:|---:|---:|---:|---:|---|
| Adiado 1 | 908 | 2 | 1 | 0 | 0 | adiada_acesso_negado |
| Nova tentativa | 6800 | 5028 | 8 | 1 | 5015 | acesso_negado |
| Adiado 2 | 1336 | 3 | 1 | 1 | 1 | adiada_acesso_negado |

Antes schema 2, manual, sem timeout: total 5954/5906/5976 ms, seguranca 5015/5034/5014, BitLocker falha 5014/5029/5010. Depois schema 3, manual, sem timeout: total 908/6800/1336 ms; seguranca 2/5028/3; BitLocker adiada_acesso_negado 0, acesso_negado 5015, adiada_acesso_negado 1 ms. Todas as dez fontes principais retornaram; isso nao implica cobertura completa. WSC e Defender retornaram em todos os ciclos. JSON nao identifica reabertura, confirmada separadamente pelo mantenedor.

Motor legado igual ao DESK-11H; apphost e bundles desktop e ServiceLab diferentes. Fontes ServiceLab nao constam do diff; causa da mudanca de hash nao comprovada. Transferencia ServiceLab anterior continua evidencia historica, nao corresponde ao novo bundle. Homologacao funcional nao executada pelo runner, declarada separadamente.

Comparacao de latencia de uma estacao, tres amostras antes e duas adiadas depois; nao representa todos os ciclos, CPU, memoria, I/O ou outras estacoes. Primeira tentativa e nova tentativa apos expirar podem permanecer lentas. SEC-004 desconhecido durante negativa/adiamento; 14 regras mantidas, cobertura BitLocker indisponivel. Sem nova prova de protecao, servico, remediacao ou gate de VM. Consulte o manifesto DESK-12E-CHECKPOINT.
