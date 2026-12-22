# DESK-11A/B — recorrências de eventos e orientação de investigação (candidato)

Base Windows `23acb9061f3fd9c2ea35dd7edbce1681d16207cc`, revalidação em 08/12/2026 17:49:57 UTC: 1257 testes (325 PowerShell, 532 Python, 400 C#), 31 etapas, working tree limpa, SHA-256 do relatório `9907b38351db571b8ced1591f160b856f2c2403db1590a37684fb5e6963264e1`, fingerprint técnico `f470169440e4a21e4a0f1792dd0e58b79c1bb8d6af73782106d0278af7a50c49`. Binários recompilados têm novos hashes; o ZIP ServiceLab de SVC-08C permanece evidência histórica, não pacote desta execução.

Reutiliza a amostra local DESK-05C1 dos últimos sete dias (até 100 eventos por canal Sistema/Aplicativo). Agrupa por canal, provedor e ID, exige pelo menos dois horários distintos na precisão de milissegundos; sem unir amostras sobrepostas. Ordena pelo nível mais grave, quantidade de horários e horário recente. Diagnóstico mostra até dez grupos antes da paginação, respeitando filtros; Central de alertas resume a amostra completa independentemente dos filtros. Orientações fixas para reinicializações inesperadas, relato de erro do sistema, falhas de serviço e aplicativo, com alternativa genérica. Cobertura parcial, indisponibilidade e nova coleta explicitadas; não preserva grupos anteriores. Recorrência não comprova mesma causa, aplicativo, serviço ou incidente; zero não comprova ausência de falhas. Sem novas consultas, novas regras de saúde, persistência, rede, IPC, comandos, alteração de serviços ou remediação. Mantém as 14 condições e gates de VM.

Nove testes Python estáticos adicionais e fixtures JS executadas localmente em Node com DOM fictício. 180 testes Python desktop aprovados; build legado --check e pscheck aprovados. Previsão Windows: 1266 testes (325 PowerShell, 541 Python, 400 C#), 31 etapas. Build .NET e homologação visual/funcional pendentes. Node não é requisito novo da validação consolidada.

## Roteiro de homologação pendente

1. Abrir o desktop sem elevação e aguardar diagnóstico. Conferir Central de alertas e Diagnóstico → Eventos do Windows.
2. Conferir grupos por canal/provedor/ID, dois ou mais horários distintos, contagem e prioridade quando existentes. Se não houver grupos, registrar como não observado, sem provocar falhas.
3. Alterar canal, nível e período; a lista respeita os filtros, o resumo do Dashboard permanece relativo à amostra integral. Paginação individual não altera os grupos.
4. Atualizar diagnóstico; dados anteriores ficam ocultos durante a nova coleta; estado de cobertura explícito.
5. Conferir que as 14 condições permanecem separadas, alternar tema e fechar normalmente. Não criar eventos, alterar serviços ou provocar falhas para validar. Enviar resultado por critério; indisponibilidade/ausência de grupos não comprova critérios que dependam de ocorrência real.

## Resultado informado em 08/12/2026

DESK-11A/B: relatório Windows de 08/12/2026 17:58:54 UTC, branch feature/inteligencia-diagnostico, base 23acb9061f3fd9c2ea35dd7edbce1681d16207cc, SHA-256 integral `55bb21506f4cf56ee37bffe662bf406f6ac9d0c587d5a4d4f49f88eff08108a9`; 1266 testes (325 PS, 541 Python, 400 C#), 31 etapas aprovadas, 16 arquivos consistentes, entradas iguais, build sem avisos/erros. Fingerprint técnico `58061f281f610fcfb3589a4f8ea41655f88ac9f88ed22c04ff7534d48225b1fd`; pacote desktop `2703c48b6cdc6cf51a660a42bcbafa56b504710ba30eff8cbcc9e5f2f0ce8e8f`; ServiceLab e legado preservados. Mantenedor confirmou 5/5 critérios funcionais (resumo no dashboard, seção de recorrências, filtros, limpeza na coleta, temas e fechamento); não declarou contagens de eventos reais específicas. Integração Git pendente.

## Fechamento DESK-11A/H (08/12/2026)

DESK-11A/H: relatorio Windows UTC 2026-12-08T18:22:07.616595+00:00, SHA-256 78c530c0ce096d5854b255dcb81b195818c3b8ac76df15c6c368820ba1f3cf46; branch feature/inteligencia-diagnostico, base 23acb9061f3fd9c2ea35dd7edbce1681d16207cc. 1284 testes (325 PowerShell, 559 Python, 400 C#), 31/31 etapas, 23 arquivos consistentes, entradas estaveis, compilacao sem avisos/erros. Mantenedor confirmou 15/15 criterios funcionais em tres grupos de cinco, incluindo os casos condicionais quando aplicaveis; nao forneceu valores ou exemplos especificos de tendencias ou eventos. Suites cumulativas: 1266, 1275 e 1284, nao somar. Sem novas consultas, remediacao, servico instalado, assinatura ou publicacao. Integracao Git pendente. Consulte `docs/validacoes/DESK-11H-CHECKPOINT.json` e `docs/evidencias/DESK-11H-CHECKPOINT.md` (registro pelo registrador no Windows).
