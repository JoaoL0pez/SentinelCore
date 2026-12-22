# FND-05A — auditoria de limpeza (implementação pendente de homologação)

Base observada: `b362f7eeee7b60a385cb7073690588af1b3adf3a`; branch `feature/fnd-05-limpeza-concorrencia`.

Escopo: leitura limitada de temporários locais fixos, exclusão de evidências conhecidas da contagem, identificação de reparse points observados e cobertura; limpeza real e manutenção composta/automática bloqueadas. O painel desktop não foi modificado.

Validação proposta: doze testes PowerShell numerados em fixtures, regressão Python, build e parser Windows PowerShell 5.1, testes C# existentes. Não iniciar remediações reais nem painel legado elevado para homologação.

Limites: não é inventário de todos os perfis, estimativa de espaço recuperável ou prova de que um arquivo é descartável. Verificação por caminho não elimina TOCTOU; o limite de tempo é cooperativo, chamadas nativas podem demorar. Logs e histórico habituais do motor legado não são alterados por esta entrega. Mutex, estado de serviços, executor e FND-03E permanecem pendentes.

<!-- validacao:FND-05A -->
## Validacao registrada — FND-05A

**Data:** 2026-12-02\
**Estado:** Validação técnica Windows aprovada e regressão funcional desktop 8/8 confirmada em 02/12/2026; evidência pré-commit\
**Branch e base antes do commit:** feature/fnd-05-limpeza-concorrencia / b362f7eeee7b60a385cb7073690588af1b3adf3a\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório validacao.json de 2026-12-02T19:14:16.290767+00:00: 528 testes (203 PowerShell, 142 Python, 183 C#), 19 etapas aprovadas, build desktop sem erros ou avisos.
- SHA-256 técnico: decd5a0da799c0a5276e6e5283564c0f528bf30695f7759d6cfeb02a2210fb3b; entradas antes/depois iguais: 36c8a43351c57dd7f29621d633633331e553d4618de9bfc3b2fbf6ce02405e65.
- SHA-256 StationCare.ps1: 7f27a7a9a7f0a56504e5e599030b30d588c2ef7db059d41d2fdc1883cc9cb3d2; executável desktop: 69884093e58d4e7fa0be3e7981dbafa3648dbee1415c40105718ca7f1f40a331; pacote desktop: 0ff95ecff4cba6577d83e2a0bc45c9d86d8ff52cec915ae680ee115c73890852.
- Doze novos testes PowerShell em fixtures e um teste Python de contrato do validador; 18 arquivos alterados/novos; Git antes e depois idêntico. Bypass restrito ao processo conforme relatório.
- Fixtures comprovam ausência de exclusão no escopo testado, proteção de evidências conhecidas, limites, bloqueio de junctions observadas e recusa de solicitações destrutivas/compostas. Não houve homologação funcional do painel legado elevado ou de limpeza real.
- Oito critérios de regressão desktop confirmados pelo mantenedor em 02/12/2026, separados do relatório técnico.
- Homologação 01/08: Aplicativo inicia sem solicitar UAC.
- Homologação 02/08: Dashboard e as 14 regras de diagnóstico funcionam.
- Homologação 03/08: Inventários de hardware e software funcionam.
- Homologação 04/08: Eventos e programas de inicialização permanecem disponíveis.
- Homologação 05/08: Diagnóstico de rede funciona normalmente.
- Homologação 06/08: Exportação HTML e JSON continua funcionando.
- Homologação 07/08: Laboratório de operações permanece exclusivamente simulado.
- Homologação 08/08: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração FND-05A à main pendente; conferir formatação e integridade técnica pós-merge.
- FND-05B: mutex e concorrência entre processos; FND-05C: avaliação de execução controlada e preservação do estado dos serviços, condicionada aos gates e autorização.
- Auditoria não demonstra descartabilidade, espaço recuperável, proteção contra TOCTOU ou hard links; tempo cooperativo e escopo limitado ao contexto do processo. Logs e histórico habituais do legado permanecem.
- Limpeza real, manutenção composta e modo automático suspensos; modo automático retorna 3 antes de elevação. Outras operações legadas não foram homologadas nesta entrega.
- FND-03E, ISO-08, rejeição remota, bootstrap confiável, política de produção, auditoria protegida, demais Foundation, SVC, SEC, paridade integral e retirada HTTP pendentes; nenhuma release ou remediação real autorizada.
- PDF, histórico persistente desktop, DOC-02A e acabamento visual pendentes.
- Base reconstruída com impressão digital divergente; aplicação e validação Windows na branch e HEAD esperados confirmadas pelo relatório, sem verificação independente de equivalência integral dos fontes.

**Proxima acao:** Revisar documentação e diff, integrar FND-05A à main, conferir contexto pós-merge e avançar para FND-05B (controle de concorrência entre processos, com testes isolados e sem remediação real).
<!-- /validacao:FND-05A -->
