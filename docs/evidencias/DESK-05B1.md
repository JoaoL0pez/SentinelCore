# DESK-05B1 — Inventário de hardware nativo

Estado: implementação candidata, sem validação Windows ou aceite nesta evidência inicial. Base informada pelo contexto: f69e192a7a9ace642b6fbe1e518a64948bb9098d. Baseline histórico: 419 testes, 18 etapas; previsão após este incremento: 431 testes (191 PowerShell, 117 Python, 123 C#).

## Escopo e limites

- Amostra única independente, schema 1 de hardware, sem modificar o contrato StatusSnapshot ou as 14 regras. Exibição na seção de identificação do Dashboard V5, sem nova tela.
- Seis consultas WMI locais de leitura: ComputerSystem, BIOS, OperatingSystem, Processor, PhysicalMemory e LogicalDisk (DriveType=3). Sem scripts externos, tráfego externo, elevação, comandos do renderer, persistência ou exportação. Serial reportado pela BIOS não garante identificação patrimonial única; manter local e ocultar em evidências compartilhadas.
- CPU por instância reportada (não inferir topologia física da VM); memória soma capacidades reportadas dos módulos, não RAM visível ao SO. Volumes fixos com letra não são inventário físico de discos. Volumes sem letra, removíveis e mapeamentos de rede fora do escopo. Zero livre válido; campos inválidos/ausentes desconhecidos, lista vazia distinta de indisponível.
- Limites de 32 processadores, 64 módulos e 26 volumes; rejeição de fonte excedente ou ambígua, textos de até 512 caracteres, quantidades de bytes seguras para JSON/JavaScript. Dados somente em memória do host/renderer; não criar histórico.
- Prazo cooperativo de 45 s para inventário, enumeração WMI de 8 s; o worker pode sobreviver temporariamente ao prazo, sem novo worker WMI se a coleta anterior atingiu seu prazo. Não garante interrupção imediata da chamada WMI. Falha por fonte não implica ausência física. Ao atingir prazo global, descarta o resultado do inventário, preservando diagnóstico anterior.
- Mantém WebView2 sem WebMessage, objetos host, navegação externa e remediação; não autoriza DESK-04/05E, SVC, SEC ou distribuição.

## Validação a executar

Primeira execução Windows em 01/12/2026 (21:26 UTC): 17/18 etapas aprovadas, compilação sem erros ou avisos, 117 testes Python e 123 testes C# reportados como aprovados individualmente; etapa desktop_read_tests reprovada pelo ledger antigo de 125 linhas. Correção do contrato inclui os dez novos resultados e um teste Python de regressão. Nova previsão: 432 testes (191 PowerShell, 118 Python, 123 C#). Revalidação consolidada e aceite local pendentes.

Dez fixtures C# (sem WMI real) e dois testes Python de contrato e integração. Executar validador consolidado no Windows e registrar resultados efetivos, não previsões. Conferir os seguintes critérios locais em conta padrão:

1. Abertura do V5 sem UAC e seis telas preservadas; 14 regras anteriores disponíveis.
2. Inventário aparece na identificação da estação; fonte e horário da amostra explícitos.
3. Fabricante/modelo/serial BIOS e versão BIOS correspondem às fontes locais quando acessíveis.
4. Windows (edição, versão, build, arquitetura) e domínio/grupo correspondem às fontes locais.
5. CPU por instância, núcleos e processadores lógicos correspondem à consulta de leitura.
6. RAM reportada por módulos comparada com a soma de capacidades; não confundir com memória utilizável.
7. Volumes fixos com letra, capacidade e espaço livre compatíveis com consulta local no instante da amostra.
8. Tema claro/escuro, modos visuais e redimensionamento preservados; nenhum controle administrativo habilitado.
9. Ausências/indisponibilidade não aparecem como dados saudáveis ou valores inventados; fixtures cobrem falhas não observadas na máquina.
10. Fechar e reabrir normalmente, sem persistência ou exportação nova. Não compartilhar serial, usuário, domínio ou identificadores reais em prints.

Não forçar falha do WMI, modificar proteções ou executar ações administrativas para homologar. Assinatura, Smart App Control ativado, desempenho e produção permanecem sujeitos aos gates existentes.

<!-- validacao:DESK-05B1 -->
## Validacao registrada — DESK-05B1

**Data:** 2026-12-01  
**Estado:** Validação técnica Windows aprovada e homologação funcional 15/15 confirmada; evidência pré-commit  
**Branch e base antes do commit:** feature/desk-05b1-inventario-hardware / f69e192a7a9ace642b6fbe1e518a64948bb9098d  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório validacao.json de 2026-12-01T21:30:22.773639+00:00: 432 testes (191 PowerShell, 118 Python, 123 C#), 18 etapas aprovadas, build desktop sem erros ou avisos.
- SHA-256 técnico: f07abd86e02e386a8d30e432dbe447ccc5f18fd085bb5d1b5c56d369f0772403; entradas antes/depois iguais: 9f41b02775acab9638bdb204d2f05af1f61b691f45057f2fa62fe4e991392f00.
- SHA-256 StationCare.ps1: 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável desktop: f88a32dbb50e2bdc2243bf52d8934231a48d90950a7167d067cfbf00492b9e0d; pacote desktop: 09bf5fd2a240990256bd686e3bf8d2d037939cbbfc98493453e1b0b60aba6399.
- Primeira execução 21:26 UTC: 17/18 etapas aprovadas; 123 testes C# passaram individualmente, mas o contrato de saída do validador rejeitou o novo conjunto. Correção acrescentou reconhecimento explícito e um teste Python; nova execução aprovada, hashes desktop e pacote iguais aos da primeira execução.
- Dez fixtures C# de hardware aprovadas; duas verificações Python de integração e um teste de regressão do validador adicionados. Bypass restrito ao processo conforme relatório.
- Mantenedor confirmou explicitamente os 15 critérios abaixo; a evidência funcional é declarada pelo mantenedor, separada do relatório técnico. Print mostra Dashboard V5 e coleta parcial de 13/14 condições conhecidas; não comprova todos os dados do inventário isoladamente.
- Homologação 01/15: Aplicativo inicia sem elevação e sem solicitar UAC.
- Homologação 02/15: Fabricante e modelo correspondem ao equipamento.
- Homologação 03/15: Número de série corresponde ao informado pela BIOS.
- Homologação 04/15: Modelo do processador está correto.
- Homologação 05/15: Quantidade de núcleos físicos e processadores lógicos está correta.
- Homologação 06/15: Capacidade de memória RAM está correta.
- Homologação 07/15: Volumes e respectivos tamanhos estão corretos.
- Homologação 08/15: Edição, versão, arquitetura e build do Windows estão corretos.
- Homologação 09/15: Informações da BIOS estão corretas.
- Homologação 10/15: Domínio ou grupo de trabalho está correto.
- Homologação 11/15: As 14 regras anteriores de diagnóstico continuam disponíveis.
- Homologação 12/15: Interface permanece responsiva durante a coleta.
- Homologação 13/15: Layout V5 permanece organizado, sem sobreposição ou cortes.
- Homologação 14/15: Fechamento e reabertura funcionam normalmente.
- Homologação 15/15: Operações administrativas permanecem indisponíveis.

**Pendencias e limites:**

- Integração DESK-05B1 à main pendente; confirmar integridade técnica após merge.
- Título da janela ainda indica DESK-06B1; ajuste cosmético adiado para próxima entrega funcional.
- Volumes fixos com letra, não discos físicos; RAM reportada pelos módulos pode diferir da utilizável; serial BIOS não garante identificação patrimonial única. Prazo cooperativo de coleta não garante interrupção imediata de chamada WMI.
- Sem nova persistência, exportação, transmissão externa ou operações administrativas. Não foram confirmadas individualmente todas as condições de falha WMI em estação real; fixtures cobrem falhas simuladas.
- Inventário de software, restante da paridade, FND-03E, ISO-08, SVC, SEC, confiança de distribuição, assinatura e licença permanecem pendentes; nenhuma release ou remediação real autorizada.

**Proxima acao:** Revisar documentos e diff, integrar DESK-05B1 à main e confirmar contexto pós-merge; iniciar DESK-05B2 inventário de software somente de leitura.
<!-- /validacao:DESK-05B1 -->
