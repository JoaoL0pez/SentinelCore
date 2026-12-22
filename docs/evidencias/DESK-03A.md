# DESK-03A — Primeira amostra real de leitura

## Escopo e aceite — protótipo anterior
Base observada: DESK-02 integrada em 11b9721, 254 testes automatizados e dez verificações funcionais. Coletor independente de leitura PowerShell 5.1, executado pelo host não elevado sem aceitar parâmetros do renderer. Consultas CIM fixas de sistema, computador, CPU e disco do sistema. Contrato JSON schema 1; ausência ou falha não substituída por valor fictício. Uma amostra por abertura; sem índice de saúde real, sem relatório e sem mutações. Demais módulos continuam simulados. Sem servidor HTTP, canal de comandos da página ou UAC. Script respeita política de execução; não relaxar GPO para testar.

Testar compilação, abertura sem rede (depois do restore), comparar dados com Gerenciador de Tarefas e informações do sistema, confirmar horário da amostra, reabrir para atualizar, distinguir diagnóstico mock, testar fechamento durante coleta. Falhas de CIM simuladas em testes; nenhum teste deve alterar registro, serviços ou energia. Confirmar que nenhuma operação administrativa foi habilitada. Hash do diretório bin inclui apphost, DLL, recursos incorporados, script e dependências presentes; não garante autenticidade ou integridade do WebView2 instalado. Nenhum dado real no relatório de validação. DESK-03 ainda não concluída; integração do diagnóstico completo e fronteira privilegiada pendentes, FND-03E adiada e visual DESK-06 reservado para o final.

## Revisão do coletor — C# local

Evidência anterior: relatório UTC 2026-11-30T21:26:40.575273+00:00, branch feature/desk-03a-leitura, base 11b97213ca0e9698a0a66b85b72382f8a429ba43, SHA técnico c965eabe960b3eda3d12a7e926a6fbaa0b1926305f551d3543c7d5827d418814. 191 testes PowerShell e 78 Python aprovados em 17 etapas; build desktop sem erros ou avisos. Esta evidência pertence ao coletor anterior.

Na homologação anterior o shell abriu, mas a amostra ficou indisponível; política efetiva Restricted, todos os escopos Undefined, execução direta do script sem Bypass retornou 1. Teste temporário com RemoteSigned no processo permitiu abertura conforme relato, sem confirmação detalhada das métricas. Política restaurada a Restricted. Mantenedor autorizou revisar a coleta em C#; ver ADR-0005.

O novo projeto desktop/SentinelCore.ReadTests testa o mesmo código C# com provedor simulado, dez verificações numeradas. ReadStatus.ps1 e tests/DESK-03A.ps1 ficam como referência histórica, sem uso pelo executável. O pacote exige System.Management.dll e não contém ReadStatus.ps1. Restore inicial NuGet pode exigir rede; após build e instalação das dependências, coleta offline. WMI pode falhar ou ser restringido; não contornar controles corporativos. Espera de 45 s na UI não garante interrupção de COM/WMI; cancelamento impede novas consultas e atualização de janela fechada.

### Roteiro de aceite da revisão

1. Validar projeto completo, incluindo desktop_read_tests e hashes novos.
2. Confirmar política efetiva Restricted em PowerShell 5.1, sem alterá-la para abrir o aplicativo.
3. Abrir SentinelCore.exe sem elevação, sem navegador externo, com dados reais.
4. Conferir identidade, Windows/build, modelo, usuário e domínio/grupo.
5. Comparar CPU, RAM total e percentual, disco do sistema e percentual livre com ferramentas Windows; admitir variação entre amostras.
6. Conferir boot, horário de coleta e atualização ao reabrir.
7. Confirmar rótulos simulados e ausência de operações administrativas reais.
8. Abrir offline em estação de desenvolvimento, após restore/build, sem afetar a operação.
9. Fechar durante coleta, se reproduzível; caso contrário registrar não verificado.

Validação Windows e aceite da revisão pendentes; sem remediação real nem commit antes do registro.

## Revisão de nulabilidade — 30/11/2026

Relatório UTC 2026-11-30T21:44:53.000521+00:00: 191 verificações PowerShell, 80 Python e 10 C# passaram; 17/18 etapas aprovadas. Build desktop com zero erros e um aviso CS8619 em ReadStatus.cs. O aviso acrescentou uma linha à saída de desktop_read_tests, cujo verificador exige o registro numerado exato, resultando em falha de etapa apesar do código de saída 0. Corrigida a anotação de nulabilidade do valor WMI (object?), preservando nulos e sem flexibilizar o verificador. Nova validação e homologação com Restricted pendentes.

<!-- validacao:DESK-03A -->
## Validacao registrada — DESK-03A

**Data:** 2026-12-01  
**Estado:** Validação técnica aprovada e homologação funcional local 12/12 com Restricted e Smart App Control desativado; evidência pré-commit  
**Branch e base antes do commit:** feature/desk-03a-leitura / 11b97213ca0e9698a0a66b85b72382f8a429ba43  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório UTC 2026-12-01T11:41:30.027138+00:00: 18/18 etapas aprovadas, códigos de saída zero; 191 testes PowerShell, 80 Python e 10 C# (281). Build PowerShell 3093 linhas, PSCheck, PS5.1, parser e build desktop aprovados; compilação 0 erros e 0 avisos. Testes C# com provedor simulado; script antigo mantido como referência sem uso pelo executável.
- SHA-256 técnico d10d821c5b6bc5d2fed00633acc27d23538f8ecf5cc28aab6f77052095a3d4b4; entradas antes/depois d8fb7a6e637cb7b8fd29f1210cf279a81ecbd6a2a58402acb1529cf5a9aee82f; contexto UTC 2026-12-01T11:41:43.670823+00:00 confirma branch, HEAD e igualdade das impressões digitais.
- SHA-256 StationCare.ps1 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; apphost b1fc1dea19f3f7c21cba05525b7dedf7413190d71d6c0d50a7fd1aaccde6f115; pacote desktop 44f1a44d51557653c0d77b87297498e760b6ac24016a16d97803606ecef647b4. Hash não comprova assinatura digital ou confiança do Windows.
- Revisão CS8619: validação anterior tinha 281 testes executados com sucesso e 17/18 etapas por aviso de nulabilidade. Correção explicitou object? e preservou verificador estrito. Resultado final sem aviso.
- Bloqueio de inicialização apresentado: evento CodeIntegrity 3077, política VerifiedAndReputableDesktop, assinatura NotSigned. Mantenedor informou abertura após desativação do Smart App Control na estação de desenvolvimento; não é requisito do produto.
- Homologação manual 12/12 declarada pelo mantenedor: Restricted mantido; abriu sem UAC e sem navegador externo; dados reais; identificação, modelo e Windows corretos; CPU/RAM coerentes; disco coerente; tempo ligado e horário coerentes; reabertura gera nova amostra; outros módulos simulados; execução offline; fechamento durante coleta sem erros. Relatório automatizado mantém homologacao_funcional nao executada, pois o aceite é manual e posterior.
- Coleta C# / WMI sem elevação nem PowerShell externo, schema 1; uma amostra por abertura, sem remediação real. Serviço Windows e assinatura são planejamento registrado, sem implementação.

**Pendencias e limites:**

- Confirmar integração após commit/merge; não considerar DESK-03 completa. Diagnóstico integral e IPC ainda pendentes.
- Homologar com Smart App Control ativado e pacote confiável, AppLocker/WDAC autorizados, e diferentes versões Windows; não exigir redução de proteções.
- FND-03E adiada; backup/rollback reais e operações privilegiadas ainda não homologados. WMI pode falhar por permissões e timeout não garante interrupção de chamada síncrona.
- SEC: licença/autorização original, nome, elegibilidade SignPath, publicação e assinatura pendentes; manter privado. SVC: arquitetura, IPC, instalação e testes de consumo pendentes. Não há release oficial.
- DOC-04: exportação sanitizada e padronização de finais de linha planejadas; não compartilhar dados de estações ou segredos.

**Proxima acao:** Registrar DESK-03A, revisar diff e realizar commit/merge; confirmar integração pelo Git. Prosseguir DESK-03 com integração de diagnóstico somente de leitura; DESK-04 antes de habilitar operações privilegiadas. SVC/SEC planejados conforme ADR-0006, definir ordem detalhada posteriormente; FND-03E adiada; DESK-06 visual final; publicação condicionada à licença e confiança.
<!-- /validacao:DESK-03A -->
