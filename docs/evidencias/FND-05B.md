# FND-05B — exclusividade cooperante (implementação pendente de homologação)

Base observada: `3e1b77617686754bd14e6ada990166e6d90c99f7`; branch `feature/fnd-05b-concorrencia`.

Escopo: mutex global fixo de ciclo de vida do servidor legado antes da configuração, DACL explícita Administradores/SYSTEM, criação nova obrigatória, sem espera ou adoção de objeto preexistente; runspace interno compartilha referência do pai, limpeza de recursos precede liberação. Sem alteração do desktop ou reativação da limpeza.

Validação proposta: dez testes PowerShell numerados com nomes descartáveis e processos filhos, regressão Python e desktop, parser Windows. Não executar painel legado elevado ou remediações reais.

Limites: controle cooperante, não autenticação; não protege versões antigas, executores externos, troca de caminhos ou objetos precriados para negação de serviço. Abandono/encerramento abrupto não prova recuperação nem finalização de subprocessos externos. Isolamento entre sessões e usuários reais, executor seguro, estado de serviços, FND-03E e demais gates pendentes.

<!-- validacao:FND-05B -->
## Validacao registrada — FND-05B

**Data:** 2026-12-02\
**Estado:** Validação técnica Windows aprovada e regressão funcional desktop 7/7 confirmada em 02/12/2026; evidência pré-commit\
**Branch e base antes do commit:** feature/fnd-05b-concorrencia / 3e1b77617686754bd14e6ada990166e6d90c99f7\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório validacao.json de 2026-12-02T19:31:54.033722+00:00: 540 testes (213 PowerShell, 144 Python, 183 C#), 20 etapas aprovadas, build desktop sem erros ou avisos.
- SHA-256 técnico: 6b167a9cd6f249ae27479520edcd124deac6ae3f1a345d585839d15fae37e8b2; entradas antes/depois iguais: c3b1f033cc8153799630ce64f46943d19365243924868f1a58f114d5ac430f36.
- SHA-256 StationCare.ps1: 88ca676cd3245156112e5dcbe197cb48023ab3a52bc67f7c9fc2d57b5ffefeb2; executável desktop: 2ffecf78f1a3638674b9bae76e8b2f702838f9987f1b53133ccb6fefb4661ab0; pacote desktop: 14c25c831f575c214c2e39b6789bf70161a1536c769c1a228dc0346cad4c5f8a.
- Dez novos testes PowerShell e dois Python; 13 arquivos alterados/novos; Git antes e depois idêntico. Bypass restrito ao processo conforme relatório.
- Testes com nomes descartáveis comprovam no escopo testado DACL explícita, recusa de reentrada, concorrência entre processos, independência de objetos, referências inválidas, liberação e recusa de objeto abandonado retido. Não houve homologação do painel legado elevado, de limpeza real ou de isolamento entre sessões e usuários reais.
- Sete critérios de regressão desktop confirmados pelo mantenedor em 02/12/2026, separados do relatório técnico.
- Homologação 01/07: Aplicativo inicia sem solicitar UAC.
- Homologação 02/07: Dashboard e as 14 regras de diagnóstico funcionam.
- Homologação 03/07: Inventários e diagnósticos complementares continuam funcionando.
- Homologação 04/07: Exportação de relatórios funciona normalmente.
- Homologação 05/07: Laboratório de operações permanece exclusivamente simulado.
- Homologação 06/07: Duas instâncias do desktop podem coexistir sem conflito com o mutex do motor legado.
- Homologação 07/07: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração FND-05B à main pendente; conferir formatação e integridade técnica pós-merge.
- FND-05C: avaliação de execução controlada e preservação do estado dos serviços, condicionada aos gates e autorização.
- Mutex é controle cooperante, não autenticação; versões antigas, executores externos, precriação hostil, isolamento entre sessões e usuários reais e encerramento abrupto não homologados.
- Auditoria não demonstra descartabilidade, espaço recuperável, proteção contra TOCTOU ou hard links; tempo cooperativo e escopo limitado ao contexto do processo. Logs e histórico habituais do legado permanecem.
- Limpeza real, manutenção composta e modo automático suspensos; modo automático retorna 3 antes de elevação. Outras operações legadas não foram homologadas nesta entrega.
- FND-03E, ISO-08, rejeição remota, bootstrap confiável, política de produção, auditoria protegida, demais Foundation, SVC, SEC, paridade integral e retirada HTTP pendentes; nenhuma release ou remediação real autorizada.
- PDF, histórico persistente desktop, DOC-02A e acabamento visual pendentes.
- Base reconstruída com impressão digital divergente; aplicação e validação Windows na branch e HEAD esperados confirmadas pelo relatório, sem verificação independente de equivalência integral dos fontes.

**Proxima acao:** Revisar documentação e diff, integrar FND-05B à main, conferir contexto pós-merge e avançar para FND-05C (avaliação de execução controlada e preservação do estado de serviços, com simulações e sem remediação real não autorizada).
<!-- /validacao:FND-05B -->
