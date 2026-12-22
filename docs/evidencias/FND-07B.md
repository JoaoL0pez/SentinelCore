# FND-07B — agrupamento de penalidades e severidade

Base pretendida: `28adca0436130e4eeaf750bd850d2c94d6d81e84`, branch `feature/fnd-07b-diagnostico-score`.

Escopo: HTTP legado. Sete grupos fechados definidos nos produtores; maior peso por grupo (12 crítico, 4 aviso), evidência intacta, itens não classificados independentes. CPU e RAM em amostras curtas e uptime isolado não são críticos; Inicialização Rápida é informação. Estados desconhecido e não aplicável permanecem separados. Severidade governa rótulo e cor, não a faixa numérica. Política agrupado-v1 e nível aditivos no relatório, snapshot e histórico; registros antigos não são reescritos. A regra não infere causas comuns, não resolve todas as duplicidades ou falhas de coleta históricas e não comprova saúde ou conformidade.

Testes: 14 PowerShell isolados e dois Python novos. Nenhuma consulta real ou operação administrativa nesses fixtures. Regressão desktop sem elevação, sem nova regra nem score global nativo. FND-07A informativa e bloqueios de execução preservados; não há atualização/scan do Defender. Validação Windows e homologação pendentes.

<!-- validacao:FND-07B -->
## Validacao registrada — FND-07B

**Data:** 2026-12-03\
**Estado:** Validação técnica Windows aprovada e regressão funcional desktop 8/8 confirmada pelo mantenedor; evidência pré-commit\
**Branch e base antes do commit:** feature/fnd-07b-diagnostico-score / 28adca0436130e4eeaf750bd850d2c94d6d81e84\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório integral validacao.json de 2026-12-03T16:59:23.481259+00:00: 648 testes (289 PowerShell, 166 Python, 193 C#), 25 etapas aprovadas, compilação desktop sem erros ou avisos.
- SHA-256 técnico: ce7afc4d69d4303fe0c201fc117c7eebeb9c9dbc854fff57a70ee697c5368596; entradas antes/depois iguais: 0a2858d8ef34cd8f3614a668f18b5ea84229527acb300440d1fedb4cdf8a5890.
- SHA-256 StationCare.ps1: 6371cadb716d561924f2cd71c02511e05dc74efd2a39d97334b6368d65afcc63; executável desktop: 8bebf879b14addabef6fe397171660758cfd777a16c29452cd9276b94ee1c7eb; pacote desktop: ff912c8e6a2fc433bc7a9e17e53ed9f71408f7579fffee38902c5e6c710a179b.
- Quatorze testes PowerShell adicionais e dois Python; 15 arquivos alterados ou novos; Git antes/depois idêntico. Bypass restrito ao processo conforme relatório.
- Nova validação após restauração do manifesto histórico FND-07A: os seis hashes técnicos e de entradas coincidem com os da execução anterior de 2026-12-03T16:54:10.665912+00:00; manifesto histórico ausente da lista de alterações.
- Testes de agrupamento explícito, maior severidade, independência de ordem, preservação de evidências, grupos inválidos, desconhecido/não aplicável, informativo, piso do índice e compatibilidade histórica.
- Homologação funcional de regressão desktop declarada pelo mantenedor em 03/12/2026, separada da validação técnica; não representa execução funcional do motor legado.
- Homologação 01/08: Aplicativo inicia sem solicitar UAC.
- Homologação 02/08: Dashboard e as 14 regras de diagnóstico funcionam.
- Homologação 03/08: Detalhes do Microsoft Defender permanecem funcionais.
- Homologação 04/08: Inventários e diagnósticos complementares permanecem funcionais.
- Homologação 05/08: Exportação HTML e JSON funciona normalmente.
- Homologação 06/08: Laboratório de operações permanece exclusivamente simulado.
- Homologação 07/08: Operações administrativas reais permanecem indisponíveis.
- Homologação 08/08: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração FND-07B à main e conferência do vínculo ao relatório integral no Windows pendentes; conferir diff e integridade pós-merge.
- O índice legado agrupado-v1 é heurístico, não comprova causas comuns, saúde ou conformidade. Não resolve todas as duplicidades ou lacunas históricas de coleta; aplicabilidade e eventual índice global nativo requerem especificação e validação próprias.
- FND-07A informativa, idade da assinatura não comprova atualidade; não há nova regra, score global ou alteração da exportação nativa. Atualização e verificação antivírus reais não habilitadas.
- Equivalência integral da cópia reconstruída não comprovada. Homologação manual restrita à regressão desktop; política de score legado verificada por testes automatizados.
- FND-05 e FND-06 parciais; limpeza real, modo automático e manutenção composta suspensos; cancelamento cooperativo não é rollback; confirmação não substitui autorização. FND-03E, isolamento IPC, política e auditoria de produção, SVC, SEC, paridade integral e retirada HTTP pendentes. Nenhuma release ou remediação real autorizada.

**Proxima acao:** Conferir prévia e aplicação do registrador vinculado ao relatório integral, revisar diff, integrar FND-07B à main e conferir contexto pós-merge. Iniciar FND-08A (relatórios e histórico: identificação de execução e esquema estruturado), com escopo incremental a confirmar nos fontes atuais; preservar privacidade, compatibilidade e bloqueios de ações reais.
<!-- /validacao:FND-07B -->
