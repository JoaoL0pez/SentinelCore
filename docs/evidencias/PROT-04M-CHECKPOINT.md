# PROT-04M-CHECKPOINT — Inspeção em lote de aplicativos — fundação e execução limitada A/B

<!-- validacao:PROT-04M-CHECKPOINT -->
## Validacao registrada — PROT-04M-CHECKPOINT

**Data:** 2026-12-09\
**Estado:** 1391 testes e 11/11 critérios funcionais confirmados; integração pendente; escopo inicial A/B\
**Branch e base antes do commit:** feature/inspecao-lote / f9146944916eea8b9a2e054478d61b474777855a\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- PROT-04M-A/B: validação Windows 09/12/2026, 1391 testes (325 PowerShell, 598 Python, 468 C#), 31/31 etapas, desktop sem erros/avisos, 22 caminhos e entradas estáveis; base f9146944916eea8b9a2e054478d61b474777855a; SHA-256 do relatório a097e33b6b57f8f1d58afcd60cc9a0b77eea1d9deb22ab1d862d1a61afa25f19; 11/11 critérios funcionais declarados pelo mantenedor. Lote SHA-256 sequencial de até quatro alvos, 64 MiB por arquivo, 256 MiB reservados, confirmação explícita, progresso e cancelamento; integração pendente, escopo inicial limitado.
- Homologação 1/11: CONFIRMADO pelo mantenedor: A nova janela de inspeção em lote abre normalmente.
- Homologação 2/11: CONFIRMADO pelo mantenedor: A listagem apresenta os aplicativos, ícones, pesquisa e seleção múltipla.
- Homologação 3/11: CONFIRMADO pelo mantenedor: As opções de seleção das sugestões visíveis e limpeza da seleção funcionam.
- Homologação 4/11: CONFIRMADO pelo mantenedor: Os caminhos dos executáveis são apresentados para confirmação antes da análise, e recusar a confirmação não inicia a leitura.
- Homologação 5/11: CONFIRMADO pelo mantenedor: O limite de quatro executáveis é respeitado.
- Homologação 6/11: CONFIRMADO pelo mantenedor: A análise de vários aplicativos conhecidos apresenta os resultados individuais e o resumo consolidado.
- Homologação 7/11: CONFIRMADO pelo mantenedor: Os aplicativos sem alvo identificado apresentam uma indicação adequada.
- Homologação 8/11: CONFIRMADO pelo mantenedor: Os indicadores de progresso funcionam e a interface permanece responsiva.
- Homologação 9/11: CONFIRMADO pelo mantenedor: O cancelamento, quando observado durante a execução, preserva apenas os resultados já concluídos.
- Homologação 10/11: CONFIRMADO pelo mantenedor: Os temas claro e escuro, botões ativos e desabilitados permanecem legíveis.
- Homologação 11/11: CONFIRMADO pelo mantenedor: A inspeção individual, o Authenticode opcional e as 14 regras continuam funcionando.
- Relatório UTC 2026-12-09T14:40:02.560585+00:00; sha256_tecnico 7f541b7212d9118ce74ac7ec8e8b044cdd2c97f28f79b7311c5389f77c27fb79; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop 4f3574fbc40994db24fd6c28c6f1d3f79a87d524ad231282c3fc503f4f26a950; sha256_desktop_bundle febb8fa24e9342e92bc960d248276b553b2980101f5962ac9ca48d4b58ffa7f7; sha256_service_lab_bundle e10a2c4f5f65959cbab6f886b2a7b9011f272ce5a635b570269d184232483e8b; sha256_entradas_depois c319a9ccd7595e4f3999b32571678f404d96b61f4ace0e9a4f43ae98191f8ae2.
- M-A: 1381 testes, 31 etapas, SHA-256 do relatório fd397605746fbfa61941d35bef3ab04ff1498e91ff8fbc20d41276041901f356; M-B: oito casos C# adicionais de execução sequencial e dois Python; evidência consolidada posterior inclui A.
- Laboratório M-A observado em captura do mantenedor: duas execuções, 12 hashes conferidos, 576 MiB lidos, limpeza 2/2; tempos abaixo de 100 ms por leitura na estação observada, alocação gerenciada aproximada 108–125 KiB por leitura. Medições não representam consumo integral da UI, pico absoluto ou disco frio. Evidência visual, sem JSON integral ou código de saída explícito.
- Runner com bypass por processo registrado; homologação não executada pelo runner, declarada separadamente pelo mantenedor.

**Pendencias e limites:**

- Não inferir conferência independente de hashes de dois executáveis reais via Get-FileHash, fechamento durante atividade, foco por teclado ou casos específicos de duplicação além dos 11 critérios declarados. Cancelamento funcional confirmado na forma condicional do checklist; não prova interrupção de I/O bloqueada.
- Limite inicial: quatro caminhos distintos, 64 MiB por arquivo e 256 MiB reservados, 20 s por alvo e 60 s por lote cooperativos. Duplicação lexical não comprova identidade física; associação sugerida não comprova executável principal. Seleção automática apenas de sugestões visíveis; não equivale a varredura integral.
- Resultados apenas em memória, sem Authenticode em lote, exportação, cobertura integral, isolamento de parsers, remediação, execução de aplicativos ou veredito de malware. Medir UI e desempenho em estações representativas antes de ampliar limites.
- ZIP f914694 e contexto confirmam base declarada; verificação local em cópia reconstruída, não checkout Windows. Vínculo do relatório e pacotes, commit, merge e arquivamento dependem de conferência no Windows.

**Proxima acao:** Conferir manifesto ativo no Windows, revisar diff, commit e merge local PROT-04M, arquivar os três patches sem sobrescrever e gerar ZIP de HEAD e contexto completo. Priorizar evolução de cobertura e capacidade com orçamento agregado e medição em estações representativas; avaliar processamento em grupos explícitos, preservando confirmação, cancelamento e resultados desconhecidos. Exportação minimizada, cobertura Store/portáteis, isolamento de parsers, Authenticode em lote e retomada em novo chat permanecem pendentes. Sem publicação ou remediação.
<!-- /validacao:PROT-04M-CHECKPOINT -->
