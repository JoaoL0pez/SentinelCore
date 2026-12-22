# FND-05C — compensação simulada de serviços (implementação pendente de homologação)

Base observada: `3cad45d2148ebab83bb8180e180b9742bf1c270a`; branch `feature/fnd-05c-execucao-controlada`.

Escopo: modelo puro de estados fictícios de BITS e wuauserv, sem SCM, disco ou executor. Preflight, compensação inversa das transições realizadas, tratamento de falhas e cancelamento e resultado separado de verificação. Sem despacho ou UI nova; nenhuma reativação da limpeza.

Validação proposta: doze testes PowerShell numerados, duas regressões Python, parser oficial e regressão desktop. Não executar remediação real nem painel legado elevado.

Limites: simulação não comprova estado real, compensação de dependências, recuperação persistida após falha abrupta ou concorrência externa; nenhuma autorização de exclusão. FND-03E, execução real, FND-06 e demais gates pendentes.

<!-- validacao:FND-05C -->
## Validacao registrada — FND-05C

**Data:** 2026-12-02\
**Estado:** Validação técnica Windows aprovada após correção UTF-8 e regressão funcional desktop 7/7 confirmada em 02/12/2026; evidência pré-commit\
**Branch e base antes do commit:** feature/fnd-05c-execucao-controlada / 3cad45d2148ebab83bb8180e180b9742bf1c270a\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório validacao.json de 2026-12-02T19:46:10.834929+00:00: 554 testes (225 PowerShell, 146 Python, 183 C#), 21 etapas aprovadas, build desktop sem erros ou avisos.
- SHA-256 técnico: 171d30e0e4183664e74dd9e1a31928e2f3a012f8f9a9a97d9309f8b25bdc199b; entradas antes/depois iguais: 426904040af7bdc9f41a5e05d4d85778b2fd6464c34c6d2edf0170f9249e6374.
- SHA-256 StationCare.ps1: bd482ca60a7e8e7fe1d21a4fc0d097fbb795d4e8301b12bfd3e555c650daa52f; executável desktop: 612585e4e424598d3690a78bff16de1c5a3c30f7e7f3331aa4df1e078944bdc1; pacote desktop: bdf8f1e059ba6411db7b550afc01a5a74a1a9d5deccad058be5a96904606c349.
- Primeira execução de 02/12/2026 às 19:41:45 UTC falhou em test_cleanup_lab_not_dispatched por UnicodeDecodeError CP1252; corrigidas três leituras com encoding=utf-8-sig, sem remoção de testes. Motor gerado com SHA-256 igual entre as duas execuções; segunda execução aprovada.
- Doze novos testes PowerShell e dois Python; 11 arquivos alterados/novos; Git antes e depois idêntico. Bypass restrito ao processo conforme relatório.
- Modelo fictício testado: preflight, recusa de estado instável, cancelamento, ausência de transições desnecessárias, ordem inversa, falhas parciais e restauração não confirmada. Não houve teste de serviços reais, exclusão, painel legado elevado ou recuperação persistida.
- Sete critérios de regressão desktop confirmados pelo mantenedor em 02/12/2026, separados do relatório técnico.
- Homologação 01/07: Aplicativo inicia sem solicitar UAC.
- Homologação 02/07: Dashboard e as 14 regras de diagnóstico funcionam.
- Homologação 03/07: Inventários e diagnósticos complementares permanecem funcionais.
- Homologação 04/07: Exportação HTML e JSON funciona normalmente.
- Homologação 05/07: Laboratório de operações permanece exclusivamente simulado.
- Homologação 06/07: Operações administrativas reais permanecem indisponíveis.
- Homologação 07/07: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração FND-05C à main pendente; conferir formatação e integridade técnica pós-merge.
- FND-05 permanece parcial: execução real, preservação de dependências, recuperação persistida após falha abrupta e verificação real dos estados de serviços não homologadas. Modelo não conectado ao despachante.
- Mutex é controle cooperante, não autenticação; versões antigas, executores externos, precriação hostil, isolamento entre sessões e usuários reais e encerramento abrupto não homologados.
- Auditoria não demonstra descartabilidade, espaço recuperável, proteção contra TOCTOU ou hard links; tempo cooperativo e escopo limitado ao contexto do processo. Logs e histórico habituais do legado permanecem.
- Limpeza real, manutenção composta e modo automático suspensos; modo automático retorna 3 antes de elevação. Outras operações legadas não foram homologadas nesta entrega.
- FND-03E, FND-06, ISO-08, rejeição remota, bootstrap confiável, política de produção, auditoria protegida, demais Foundation, SVC, SEC, paridade integral e retirada HTTP pendentes; nenhuma release ou remediação real autorizada.
- PDF, histórico persistente desktop, DOC-02A e acabamento visual pendentes.
- Base reconstruída não comprova equivalência integral dos fontes; aplicação e validação Windows na branch e HEAD esperados confirmadas pelo relatório.

**Proxima acao:** Revisar documentação e diff, integrar FND-05C à main, conferir contexto pós-merge e avançar para FND-06 (cancelamento e controle de risco), sem reativar limpeza real nem executar remediação não autorizada. FND-05 permanece parcial até os gates de execução e recuperação reais.
<!-- /validacao:FND-05C -->
