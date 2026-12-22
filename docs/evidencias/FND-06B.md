# FND-06B — Confirmação de risco no legado

Base observada: `9117f17ad7622abaf1e6cf406bbb21380cd990a7`.

Escopo: declaração explícita de risco por tarefa autenticada, oito tarefas classificadas, cancelamento de reinício com confirmação própria e verificação do código de saída, recusa antes do despacho e UI com aviso central. Quatro consultas e auditoria restrita preservadas; manutenção completa e limpeza real bloqueadas. Sem alteração desktop, sem novo executor e sem reativação do modo automático.

Testes previstos: 16 PowerShell com funções e rotas isoladas, dois Python de contrato e ledger. O teste usa função fictícia no lugar do comando shutdown.exe; nenhum listener ou tarefa real. Validação Windows e regressão funcional pendentes. Não iniciar painel legado elevado para homologação. Confirmação do cliente não prova identidade, gesto humano, autorização, vínculo de parâmetros, validade temporal, antirreplay ou resultado de remediação. Cancelamento de reinício não comprova autoria nem estado posterior; FND-06C e requisitos de autorização/recuperação de produção permanecem pendentes.

<!-- validacao:FND-06B -->
## Validacao registrada — FND-06B

**Data:** 2026-12-03\
**Estado:** Validação técnica Windows aprovada e regressão funcional desktop 7/7 confirmada em 03/12/2026; evidência pré-commit\
**Branch e base antes do commit:** feature/fnd-06b-confirmacao-risco / 9117f17ad7622abaf1e6cf406bbb21380cd990a7\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório validacao.json de 2026-12-03T14:41:14.949409+00:00: 588 testes (255 PowerShell, 150 Python, 183 C#), 23 etapas aprovadas e compilação desktop sem erros ou avisos.
- SHA-256 técnico: 7103daaff315f3b6d046a2f48a43856958c04bf551db77e730476b61925b4791; entradas antes/depois iguais: 7b0969d08a63e21a7994e9b6d6802c76b2b05acfda9bc86d5ea9bb639bcac59b.
- SHA-256 StationCare.ps1: 6ddebbccc5a470ccc2797d938c7739d70c9c42d2fc4113c20db085303c4ea43c; executável desktop: a30a2cd89b16b90f20b10c729b1cce4bc1f5c07c39d4ea4429f2d83ce346b48d; pacote desktop: 78dfb5911b9ffad047aae401d774869e413b192954267af50a459186a835b56c.
- Dezesseis novos testes PowerShell e dois Python; 13 arquivos alterados/novos; Git antes e depois idêntico. Bypass restrito ao processo conforme relatório.
- Fixtures de decisão e rota: quatro consultas sem confirmação, oito tarefas de risco exigem confirmação tipada e específica, rede protegida mesmo com opções de leitura, recusa de formas inválidas, limpeza bloqueada mesmo com confirmação, auditoria restrita, autenticação e POST antes da guarda, despachante fictício, confirmação distinta para cancelamento de reinício e falha nativa fictícia não tratada como sucesso. Sem listener ou remediação real nesta homologação.
- Sete critérios de regressão desktop confirmados pelo mantenedor em 03/12/2026, separados do relatório técnico.
- Homologação 01/07: Aplicativo inicia sem solicitar UAC.
- Homologação 02/07: Dashboard e as 14 regras de diagnóstico funcionam.
- Homologação 03/07: Inventários e diagnósticos complementares permanecem funcionais.
- Homologação 04/07: Exportação HTML e JSON funciona normalmente.
- Homologação 05/07: Laboratório de operações permanece exclusivamente simulado.
- Homologação 06/07: Operações administrativas reais permanecem indisponíveis.
- Homologação 07/07: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração FND-06B à main pendente; conferir diff e integridade técnica pós-merge.
- FND-06C pendente: coerência entre progresso e resultado terminal. Cancelamento cooperativo não garante interrupção imediata de chamadas síncronas nem protege contra encerramento externo ou abrupto.
- Confirmação de risco não substitui autorização administrativa nem comprova identidade, gesto humano, vínculo de parâmetros, validade temporal ou antirreplay. Cancelamento de reinício não comprova autoria nem estado posterior. Testes de rota isolados sem listener real; painel legado elevado não homologado.
- FND-05 permanece parcial: execução real, preservação de dependências, recuperação persistida após falha abrupta e verificação real dos estados de serviços não homologadas. Modelo não conectado ao despachante.
- Mutex é controle cooperante, não autenticação; versões antigas, executores externos, precriação hostil, isolamento entre sessões e usuários reais e encerramento abrupto não homologados.
- Auditoria não demonstra descartabilidade, espaço recuperável, proteção contra TOCTOU ou hard links; tempo cooperativo e escopo limitado ao contexto do processo. Logs e histórico habituais do legado permanecem.
- Limpeza real, manutenção composta e modo automático suspensos; modo automático retorna 3 antes de elevação. Outras operações legadas não foram homologadas nesta entrega.
- FND-03E, ISO-08, rejeição remota, bootstrap confiável, política de produção, auditoria protegida, demais Foundation, SVC, SEC, paridade integral e retirada HTTP pendentes; nenhuma release ou remediação real autorizada.
- PDF, histórico persistente desktop, DOC-02A e acabamento visual pendentes.
- Base reconstruída não comprova equivalência integral dos fontes; aplicação e validação Windows na branch e HEAD esperados confirmadas pelo relatório.

**Proxima acao:** Revisar documentação e diff, integrar FND-06B à main e conferir contexto pós-merge; avançar para FND-06C (coerência entre progresso e resultado terminal), sem execução real não autorizada.
<!-- /validacao:FND-06B -->
