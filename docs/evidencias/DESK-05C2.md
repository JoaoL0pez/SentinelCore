# DESK-05C2 — inicialização do Windows

Estado: implementação candidata; validação Windows e homologação pendentes.

## Escopo e limites

- Chaves Run locais em HKLM (visões 64 e 32 bits aplicáveis) e HKCU do usuário atual. Apenas nomes das entradas, sem leitura dos comandos, argumentos ou executáveis; não acessa outros perfis. Até 512 nomes processados por fonte, contagem de entradas e não de programas únicos. Não consulta RunOnce, pastas de inicialização (inclusive redirecionadas), tarefas, serviços, aplicativos Store ou outros mecanismos.
- Estado registrado em StartupApproved, leitura da representação legada documentada (02 seguido de zeros, 03 com cabeçalho válido e 12 bytes). Não interpreta formatos novos, ausência ou valores ambíguos como habilitado. O registro não comprova que uma entrada foi executada, nem que políticas permitem sua execução. Nenhuma recomendação de desativação automática ou inferência de impacto de desempenho.
- Fontes consultadas, parciais ou indisponíveis; falhas de leitura de aprovação preservam nomes quando disponíveis. Ordenação por nome, registros distintos por fonte. Pesquisa, filtro de origem/estado e paginação de 25 registros na tela Diagnóstico. Coleta única em worker, espera de até 20 s, cancelamento cooperativo; chamadas nativas podem terminar depois do prazo.
- Sem gravação, exportação nova, persistência, comunicação externa, elevação, serviço, IPC de produção ou alterações de segurança. As 14 regras e demais inventários são independentes.

## Roteiro de aceite

1. Abrir o EXE em usuário normal, sem UAC; navegar até Diagnóstico.
2. Conferir nomes, origens e estados quando verificáveis comparando com o Gerenciador de Tarefas e as chaves Run locais (somente leitura). Não esperar cobertura idêntica ao Gerenciador de Tarefas; não alterar entradas para testar.
3. Conferir indicação de desconhecido, contagem, pesquisa, filtros e paginação quando houver registros suficientes. Não declarar verificado cenário não exercitado.
4. Preservar eventos, inventários, 14 regras, layout, operações indisponíveis, fechamento e reabertura.

Previsão: 471 testes automatizados, 18 etapas. Compilação, testes C# e homologação Windows pendentes.

<!-- validacao:DESK-05C2 -->
## Validacao registrada — DESK-05C2

**Data:** 2026-12-02\
**Estado:** Validação técnica Windows aprovada e homologação funcional 18/18 confirmada em 02/12/2026; evidência pré-commit\
**Branch e base antes do commit:** feature/desk-05c2-inicializacao / 40ff540d1712910525d3a5b58173665a9c19c6e3\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório validacao.json de 2026-12-02T14:41:50.159665+00:00: 471 testes (191 PowerShell, 127 Python, 153 C#), 18 etapas aprovadas, build desktop sem erros ou avisos.
- SHA-256 técnico: d7412712a013fd69f8ddd25610bc73e60c3488062af4a404173a029d1e93c697; entradas antes/depois iguais: a7b3b31bdd8f03fc60fc1094d4b2ca1cb0dce95305701d09319759df7cf7397e.
- SHA-256 StationCare.ps1: 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável desktop: 86ea81bc32480e37bb6501ab17c64756a7b69aeea8c7c48f090241d26ae73f0f; pacote desktop: 4e95aae12542e4e2609c40dfa4a3d459cd34879fdb72236f869f34e6d682dada.
- Dez novos testes C# de inicialização e três Python (layout e validador); contrato consolidado aprovado. Bypass restrito ao processo conforme relatório. Quatorze arquivos alterados/novos; Git antes e depois idêntico no relatório.
- Aceite dos 18 critérios declarado pelo mantenedor em 02/12/2026, separado do relatório técnico. Não foi apresentada captura nesta homologação; verificações condicionais não demonstram que todos os casos estavam presentes na estação.
- Homologação 01/18: Aplicativo inicia normalmente, sem solicitar UAC.
- Homologação 02/18: Seção de programas de inicialização aparece na tela Diagnóstico.
- Homologação 03/18: Entradas reais de inicialização são apresentadas.
- Homologação 04/18: Nomes das entradas correspondem aos registros do Windows.
- Homologação 05/18: Origem das entradas é identificada corretamente.
- Homologação 06/18: Estados habilitado e desabilitado são coerentes, quando verificáveis.
- Homologação 07/18: Estados não identificados são apresentados como desconhecidos, quando existentes.
- Homologação 08/18: Contagem de registros é coerente com a listagem.
- Homologação 09/18: Pesquisa pelo nome funciona.
- Homologação 10/18: Filtros por origem funcionam.
- Homologação 11/18: Filtros por estado funcionam.
- Homologação 12/18: Paginação funciona, caso existam mais de 25 registros.
- Homologação 13/18: Nenhuma opção de alteração ou desativação está disponível.
- Homologação 14/18: Eventos do Windows continuam funcionando.
- Homologação 15/18: Inventários de hardware e software continuam funcionando.
- Homologação 16/18: As 14 regras anteriores de diagnóstico permanecem disponíveis.
- Homologação 17/18: Interface permanece responsiva e sem erros visuais.
- Homologação 18/18: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração DESK-05C2 à main pendente; confirmar integridade técnica após merge.
- Escopo local limitado às chaves Run de HKLM (visões 64/32 aplicáveis) e HKCU do usuário atual, até 512 nomes por fonte; truncamento ou falhas podem tornar a coleta parcial. Não abrange RunOnce, pastas de inicialização, tarefas agendadas, serviços ou outros perfis.
- Estado registrado via StartupApproved em formatos reconhecidos; ausência ou representação ambígua permanece desconhecida. Não comprova execução real, impacto no desempenho ou ausência de ameaças. Contagem de entradas, não de aplicativos únicos.
- Espera de até 20 segundos com cancelamento cooperativo; sem garantia de interrupção imediata da chamada nativa. Não coleta comandos ou argumentos, não executa entradas, não grava Registro, não persiste ou transmite dados.
- Título da janela ainda indica DESK-06B1; DOC-02A e ajuste cosmético adiados. Conferir formatação integral antes do commit.
- DESK-05C3 e demais incrementos, FND-03E, ISO-08, SVC, SEC, assinatura, confiança de distribuição e licença permanecem pendentes; nenhuma release ou remediação real autorizada.

**Proxima acao:** Revisar documentos e diff, integrar DESK-05C2 à main e conferir contexto pós-merge; iniciar DESK-05C3 diagnóstico complementar de rede após revisão dos fontes e requisitos, sem remediação real.
<!-- /validacao:DESK-05C2 -->
