# FND-08A — Identificação de execução e histórico estruturado

Escopo: histórico do legado e metadados aditivos na API, não exportação anonimizada nem auditoria de produção. UUID aleatório por admissão, status terminal após finalização, schema 1, horários UTC, duração aproximada, métricas diagnósticas e ausência de identificadores diretos e texto livre do resultado nos novos registros. Registros anteriores preservados sem reescrita; API pode retornar dados históricos identificáveis. Exceções de registro mantidas, sem novas ações ou alterações no desktop. Falhas de escrita continuam limitando resultado de sucesso; sem garantia transacional, proteção contra adulteração ou retenção. Correlação com relatórios exportados e resultado por subetapa ficam para incrementos futuros.

Validação Windows e regressão funcional pendentes.

<!-- validacao:FND-08A -->
## Validacao registrada — FND-08A

**Data:** 2026-12-03\
**Estado:** Validação técnica Windows aprovada e regressão funcional desktop 8/8 confirmada pelo mantenedor; evidência pré-commit\
**Branch e base antes do commit:** feature/fnd-08a-relatorios-historico / 0e63f1cc2fa497eb74760e9087004e9caf9b2402\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório integral validacao.json de 2026-12-03T17:09:24.506886+00:00: 662 testes (301 PowerShell, 168 Python, 193 C#), 26 etapas aprovadas, compilação desktop sem erros ou avisos.
- SHA-256 técnico: ad390047dc4aa58c8225cc625462dc933afd54644b3354a8ef61bb306b5b88c4; entradas antes/depois iguais: 38d4b6da2d4ed8082ccd5a34072a9120669ea06b440ffb6a09b365fa86d1d666.
- SHA-256 StationCare.ps1: e919c42c11f9e66a46850bb08b8a8c471f43fc75a6c5efb68202a2ba2c1340b5; executável desktop: b37798a22da4969d38cd5e5ac782308d921fa952e47e87ff927a3db1c821d483; pacote desktop: c74f8a4d655a5a711b4d749eb92520c644682757737cff6f2c19cc8790d4e2a7.
- Doze testes PowerShell adicionais e dois Python; 16 arquivos alterados ou novos; Git antes/depois idêntico. Bypass restrito ao processo conforme relatório.
- Testes de UUID, limites UTC, reversão de relógio, agregados estruturados, ausência de dados diretos, validação de metadados, estados terminais, preservação de linhas antigas e correlação com snapshot e identificador numérico.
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

- Integração FND-08A à main e conferência do vínculo ao relatório integral no Windows pendentes; conferir diff e integridade pós-merge.
- Histórico antigo permanece intacto e pode conter dados identificáveis, inclusive nos retornos da API. A minimização de novos registros não comprova anonimização do conjunto.
- Não há garantia transacional, proteção contra adulteração ou retenção. Duração aproximada, resultado por subetapa, exportação anonimizada e correlação com arquivos de relatório pendentes.
- Equivalência integral da cópia reconstruída não comprovada. Homologação manual restrita à regressão desktop; novo esquema legado verificado por testes automatizados.
- FND-07 permanece parcial; índice heurístico legado não certifica saúde. FND-03E, FND-05/06, isolamento IPC, auditoria e autorização de produção, SVC, SEC, paridade integral e retirada HTTP pendentes. Nenhuma release ou remediação real autorizada.

**Proxima acao:** Conferir prévia e aplicação do registrador vinculado ao relatório integral, revisar diff, integrar FND-08A à main e conferir contexto pós-merge. Iniciar FND-08B: projeção de exportação minimizada do histórico e correlação por execução, com escopo a confirmar nos fontes atuais; preservar registros anteriores, compatibilidade, privacidade e bloqueios de ações reais.
<!-- /validacao:FND-08A -->
