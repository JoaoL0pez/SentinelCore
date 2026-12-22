# FND-06A — Cancelamento cooperativo e encerramento normal

Base observada: `d92d457e300897c044b59adc461406a85d815218`.

Escopo: negar parada forçada na API legada; autorizar solicitação somente para consulta classificada, job ativo e ID numérico correspondente; recusar encerramento HTTP ocupado; UI distingue solicitação de conclusão. Nenhum novo executor ou alteração desktop.

Testes: 14 PowerShell com fixtures e dois Python. Validação Windows e regressão funcional pendentes. Não iniciar o servidor elevado para homologar. Confirmação de ações disruptivas, classificação terminal e recuperação após término abrupto pendentes. Não há garantia de cancelamento de chamada síncrona nem de isolamento frente a processos externos. Limpeza real, manutenção composta e modo automático suspensos.

<!-- validacao:FND-06A -->
## Validacao registrada — FND-06A

**Data:** 2026-12-02\
**Estado:** Validação técnica Windows aprovada e regressão funcional desktop 7/7 confirmada em 02/12/2026; evidência pré-commit\
**Branch e base antes do commit:** feature/fnd-06-cancelamento-risco / d92d457e300897c044b59adc461406a85d815218\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório validacao.json de 2026-12-02T19:57:09.397936+00:00: 570 testes (239 PowerShell, 148 Python, 183 C#), 22 etapas aprovadas e compilação desktop sem erros ou avisos.
- SHA-256 técnico: f6bbb4678410cb6e856803eb8e67ee378832b9d8298b417b9932ac4cecb8f6d8; entradas antes/depois iguais: 9cfedc313819b97a712ae738dd09657ad4ef7fbb182d85f76af501efc775deb5.
- SHA-256 StationCare.ps1: 6db1d4706a42a4c640fe999376c7831be8ab4fea5fa44b3b3174535a97b8fe1b; executável desktop: a43937b0b0b1b64bfb54c332496c8452da7f4923bcf621a1343cf4e87bd18503; pacote desktop: e32f1ed21184eab5fa4c41bc64281e0c9de37d19d31e000c5a435c9c31a2eba4.
- Quatorze novos testes PowerShell e dois Python; 13 arquivos alterados/novos; Git antes e depois idêntico. Bypass restrito ao processo conforme relatório.
- Fixtures de decisão/rota: recusa de força, validação de tipo booleano e ID inteiro, ID incorreto ou obsoleto, ausência de job ativo, catálogo fechado de quatro consultas, solicitação não equivale à conclusão, repetição idempotente e encerramento HTTP bloqueado enquanto ocupado. Não houve homologação do servidor legado elevado ou de remediação real.
- Sete critérios de regressão desktop confirmados pelo mantenedor em 02/12/2026, separados do relatório técnico.
- Homologação 01/07: Aplicativo inicia sem solicitar UAC.
- Homologação 02/07: Dashboard e as 14 regras de diagnóstico funcionam.
- Homologação 03/07: Inventários e diagnósticos complementares permanecem funcionais.
- Homologação 04/07: Exportação HTML e JSON funciona normalmente.
- Homologação 05/07: Laboratório de operações permanece exclusivamente simulado.
- Homologação 06/07: Operações administrativas reais permanecem indisponíveis.
- Homologação 07/07: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração FND-06A à main pendente; conferir diff e integridade técnica pós-merge.
- FND-06B/C pendentes: confirmação de ações disruptivas, coerência entre progresso e resultado terminal. Cancelamento cooperativo não garante interrupção imediata de chamadas síncronas, nem protege contra encerramento externo ou abrupto. Testes de rota usam fixtures, sem listener real.
- FND-05 permanece parcial: execução real, preservação de dependências, recuperação persistida após falha abrupta e verificação real dos estados de serviços não homologadas. Modelo não conectado ao despachante.
- Mutex é controle cooperante, não autenticação; versões antigas, executores externos, precriação hostil, isolamento entre sessões e usuários reais e encerramento abrupto não homologados.
- Auditoria não demonstra descartabilidade, espaço recuperável, proteção contra TOCTOU ou hard links; tempo cooperativo e escopo limitado ao contexto do processo. Logs e histórico habituais do legado permanecem.
- Limpeza real, manutenção composta e modo automático suspensos; modo automático retorna 3 antes de elevação. Outras operações legadas não foram homologadas nesta entrega.
- FND-03E, ISO-08, rejeição remota, bootstrap confiável, política de produção, auditoria protegida, demais Foundation, SVC, SEC, paridade integral e retirada HTTP pendentes; nenhuma release ou remediação real autorizada.
- PDF, histórico persistente desktop, DOC-02A e acabamento visual pendentes.
- Base reconstruída não comprova equivalência integral dos fontes; aplicação e validação Windows na branch e HEAD esperados confirmadas pelo relatório.

**Proxima acao:** Revisar documentação e diff, integrar FND-06A à main e conferir contexto pós-merge; avançar para FND-06B (confirmação de ações disruptivas), sem execução real não autorizada. FND-06C tratará coerência entre progresso e resultado terminal.
<!-- /validacao:FND-06A -->
