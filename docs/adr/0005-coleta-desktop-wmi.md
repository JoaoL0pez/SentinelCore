# ADR-0005 — Coleta básica desktop em C# / WMI

Status: direção aprovada pelo mantenedor em 30/11/2026; homologação local confirmada em 01/12/2026 com Restricted e Smart App Control desativado. Complementa ADR-0004 sem substituir ADR-0001 ou ADR-0003.

## Contexto
O coletor PowerShell de DESK-03A passou em testes simulados, mas a coleta no executável ficou indisponível sob Restricted. Execução direta sem Bypass retornou 1; RemoteSigned temporário permitiu abertura informada pelo mantenedor, que restaurou Restricted. O aceite de coleta real da revisão foi confirmado posteriormente, nas condições registradas abaixo.

## Alternativas
- Manter script: depende da política corporativa, assinatura/autorização; não relaxar a política automaticamente.
- Ler WMI com System.Management: preserva quatro classes e contrato sem iniciar PowerShell; exige dependência .NET e WMI local.
- APIs nativas adicionais: requerem novas regras e testes de equivalência; não priorizadas.

## Decisão
C# com System.Management 10.0.15 para identidade, Windows, boot, CPU, memória e disco. Consultas locais SELECT fixas, sem comandos vindos do renderer, elevação ou fallback para scripts. Schema 1, amostra única, dados desconhecidos explícitos. Motor PowerShell 5.1 de diagnóstico e remediação permanece separado, sujeito às políticas corporativas e às decisões de IPC e privilégios.

## Consequências e revisão
Restore NuGet inicial pode precisar de rede; coleta WMI local não precisa de internet após build e dependências instaladas. WMI, AppLocker, WDAC e permissões continuam aplicáveis. Enumeração tem prazo de 8 s, espera da janela de 45 s; chamada WMI síncrona pode continuar até retornar ou processo terminar. Sem nova coleta na mesma abertura ou mutações. Testes simulados não substituem homologação Windows com Restricted, usuário comum, offline e dados coerentes. Distribuição e licença pendentes.

## Revisão de aceite — 01/12/2026
281 testes e 18 etapas técnicas aprovados, compilação sem erros ou avisos. O executável não assinado foi bloqueado por política Code Integrity (evento 3077, política VerifiedAndReputableDesktop identificada no evento apresentado). Após desativação do Smart App Control na máquina de desenvolvimento, mantenedor confirmou 12 verificações funcionais, incluindo Restricted e execução offline. Esta condição não é requisito do produto; assinatura confiável e homologação com controle ativado permanecem pendentes. Ver evidências DESK-03A e ADR-0006.
