# DESK-05C1 — eventos do Windows

Estado: implementação candidata; validação Windows e homologação pendentes.

## Escopo e limites

- EventLogReader local com consulta fixa a System e Application; UTC, últimos sete dias em relação à coleta, níveis 1, 2 e 3, ordem reversa de leitura. Até 100 eventos por canal, uma leitura extra para detectar truncamento. Ordenação final por horário e indicação de fonte consultada, parcial ou indisponível. Uma fonte consultada vazia não atesta saúde. Não consulta Security nem canais operacionais.
- Exibição na tela Diagnóstico, separada das 14 regras: canal, provedor, ID, nível, horário local e orientação limitada para pares conhecidos de provedor/ID no canal correto. Não coleta mensagens brutas, XML, dados internos, SIDs ou comandos; não deduz causa raiz. Informações em memória, sem exportação ou persistência nova.
- Filtros locais (canal, severidade, 24 horas/3/7 dias) relativos à amostra, 25 eventos por página. Sem chamadas do renderer ao host. A amostra limitada pode omitir eventos mais antigos ou de outra severidade; filtros não executam novas consultas.
- Leitura com token normal, sem remediação, sem alterações de ACL ou limpeza. Coleta única em worker, espera de até 20 s e cancelamento cooperativo; a chamada nativa pode terminar depois do prazo. Timeout global descarta o resultado de eventos, preservando os dados anteriores do painel. Sem serviço, broker, IPC de produção ou novo canal remoto. Referência de framework WindowsDesktop no projeto de testes, já exigido para o aplicativo WPF.

## Roteiro de aceite no Windows

1. Abrir o EXE em usuário normal, sem UAC; navegar até Diagnóstico.
2. Confirmar os dois canais e o estado de cada fonte; comparar amostra (ID, provedor, nível e horário) com Visualizador de Eventos ou Get-WinEvent somente de leitura.
3. Confirmar filtros por canal, nível, período e paginação quando houver registros suficientes; diferenciar vazio de coleta parcial.
4. Orientações não afirmam causa confirmada; mensagens originais não são exibidas. Não provocar incidentes nem limpar logs para homologar.
5. Preservar 14 regras, inventários, seis telas, temas e operações administrativas indisponíveis; fechar e reabrir normalmente, sem congelamento.
6. Registrar evidências efetivamente observadas; não declarar aprovado cenário sem dados para exercitá-lo. Sem capturas com dados sensíveis.

Previsão: 458 testes automatizados, 18 etapas. Compilação, testes C# e homologação Windows ainda pendentes.

<!-- validacao:DESK-05C1 -->
## Validacao registrada — DESK-05C1

**Data:** 2026-12-02\
**Estado:** Validação técnica Windows aprovada e homologação funcional 19/19 confirmada em 02/12/2026; evidência pré-commit\
**Branch e base antes do commit:** feature/desk-05c1-eventos-windows / 8fefba721357f4ff3b0dd7cbcb2ad7b5b3f807db\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório validacao.json de 2026-12-02T14:24:41.012821+00:00: 458 testes (191 PowerShell, 124 Python, 143 C#), 18 etapas aprovadas, build desktop sem erros ou avisos.
- SHA-256 técnico: 901b2862ce54bc2d589e09ac044ef77c6b05249f33a3ebd4b517ea689733a684; entradas antes/depois iguais: ad4e0d00dcb2153faeafc6a54bcc64f075a9b427080de160160a6d0888924537.
- SHA-256 StationCare.ps1: 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável desktop: e87c3386456c7d62fe414e7de39fa6c55b38bd4720bf85d65b2c9a48255577c1; pacote desktop: 6be11a6f1578c0021495ea87671216e08d0f702ebf3530f434f53dba2dce7863.
- Dez novos testes C# de eventos e três Python (layout e validador); contrato consolidado aprovado. Bypass restrito ao processo conforme relatório.
- Primeiros patches não aplicados por divergência em CHANGELOG; validação de 445 testes anterior correspondia à base DESK-05B2, não à nova entrega. Patch sincronizado com snapshot 8fefba7 aplicado; relatório de 458 testes registra 14 arquivos alterados/novos.
- Aceite dos 19 critérios declarado pelo mantenedor em 02/12/2026, separado do relatório técnico. Captura de tela da amostra de 02/12/2026 às 11:27:33 apresenta 120 eventos, página 1/5, Sistema parcial e Aplicativo consultado. A captura confirma a seção, filtros e metadados visíveis; demais verificações são declaradas pelo mantenedor.
- Homologação 01/19: Aplicativo inicia normalmente, sem solicitar UAC.
- Homologação 02/19: Seção Eventos do Windows aparece na tela Diagnóstico.
- Homologação 03/19: Eventos reais do canal Sistema são apresentados, quando existentes.
- Homologação 04/19: Eventos reais do canal Aplicativo são apresentados, quando existentes.
- Homologação 05/19: IDs e provedores dos eventos estão corretos.
- Homologação 06/19: Datas e horários dos eventos estão corretos.
- Homologação 07/19: Classificação entre críticos, erros e avisos está correta.
- Homologação 08/19: Eventos são ordenados do mais recente ao mais antigo.
- Homologação 09/19: Filtros por canal funcionam.
- Homologação 10/19: Filtros por severidade funcionam.
- Homologação 11/19: Filtros de 24 horas, 3 dias e 7 dias funcionam.
- Homologação 12/19: Paginação funciona, caso existam mais de 25 registros filtrados.
- Homologação 13/19: Orientações dos eventos conhecidos são coerentes, quando presentes.
- Homologação 14/19: Interface permanece responsiva durante a coleta.
- Homologação 15/19: Inventários de hardware e software continuam funcionando.
- Homologação 16/19: As 14 regras anteriores de diagnóstico permanecem disponíveis.
- Homologação 17/19: Operações administrativas continuam indisponíveis.
- Homologação 18/19: Layout V5 permanece organizado, sem erros visuais.
- Homologação 19/19: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração DESK-05C1 à main pendente; confirmar integridade técnica após merge.
- Amostra local dos últimos sete dias, níveis 1, 2 e 3, até 100 eventos por canal System/Application; truncamento ou falhas podem tornar a coleta parcial. Filtros locais não consultam todo o histórico; lista vazia não atesta saúde.
- Orientações são limitadas a combinações conhecidas de canal, provedor e ID; não comprovam causa raiz. Sem mensagens brutas, XML, dados internos, Security ou canais operacionais.
- Espera de até 20 segundos com cancelamento cooperativo, sem garantia de interrupção imediata da chamada nativa. Não há persistência, exportação nova ou transmissão externa.
- Título da janela ainda indica DESK-06B1; DOC-02A e ajuste cosmético adiados. Avisos de whitespace do patch exigem conferência integral antes do commit.
- DESK-05C2 e demais incrementos, FND-03E, ISO-08, SVC, SEC, assinatura, confiança de distribuição e licença permanecem pendentes; nenhuma release ou remediação real autorizada.

**Proxima acao:** Revisar documentos e diff, integrar DESK-05C1 à main e confirmar contexto pós-merge; iniciar DESK-05C2 inventário de programas de inicialização somente de leitura após revisão dos fontes e requisitos.
<!-- /validacao:DESK-05C1 -->
