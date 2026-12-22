# DESK-05F — Paridade e regressão transversal

Estado: revisão candidata; validação Windows e aceite pendentes.
Base informada: `479b8c9c79ea2b8b2b02c99991eed8e95971f3ba`. Base de trabalho reconstruída do snapshot `8fefba7` e patches homologados posteriores; conferir aplicação no Git do mantenedor.

## Escopo

Matriz de paridade atualizada contra o despachante legado e os módulos desktop; cinco testes Python transversais, sem mudança no runtime, nos contratos existentes ou nos artefatos gerados. O ciclo de incrementos DESK-05A a F não implica paridade integral nem aceite de retirada do HTTP. Os resultados anteriores são históricos. Previsão: 515 testes (191 PowerShell, 141 Python, 183 C#), 18 etapas técnicas.

## Critérios de aceite propostos

1. Aplicativo inicia sem elevação; seis telas V5 acessíveis.
2. Catálogo de 14 regras permanece disponível; desconhecido não é saudável; sem score global.
3. Inventários de hardware e software continuam disponíveis.
4. Eventos e inicialização continuam disponíveis com seus filtros.
5. Configuração de rede permanece disponível; sondas somente por solicitação explícita, em destino autorizado.
6. Exportação HTML e JSON minimizada continua funcionando, sem sobrescrita ou salvamento automático.
7. Laboratório fictício abre e apresenta aprovação e recusa simuladas, sem autorização real.
8. Ações administrativas reais permanecem inativas; histórico persistente não é apresentado como disponível.
9. Tema e efeitos continuam funcionando por sessão; fechamento e reabertura normais.
10. Revisão da matriz de paridade e aceite de seu escopo parcial: legado preservado, retirada HTTP e remediação real pendentes.

## Limites e continuidade

Testes estáticos não provam ausência de todos os caminhos de ataque ou compatibilidade com todas as estações. Não executar comandos de manutenção para homologar este incremento. FND-03E, ISO-08, confiança do broker, auditoria protegida, Foundation e SEC continuam pendentes. Próxima etapa proposta FND-05, somente no escopo seguro de auditoria e preparação; nenhuma release ou distribuição.

<!-- validacao:DESK-05F -->
## Validacao registrada — DESK-05F

**Data:** 2026-12-02\
**Estado:** Validação técnica Windows aprovada e homologação funcional 10/10 confirmada em 02/12/2026; evidência pré-commit\
**Branch e base antes do commit:** feature/desk-05f-paridade-regressao / 479b8c9c79ea2b8b2b02c99991eed8e95971f3ba\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório validacao.json de 2026-12-02T19:02:26.810905+00:00: 515 testes (191 PowerShell, 141 Python, 183 C#), 18 etapas aprovadas, build desktop sem erros ou avisos.
- SHA-256 técnico: 122666cc10042f96e77cf9e2e6eb338daa65ba429c7285b8491cf273899da1c1; entradas antes/depois iguais: bd623af47550db1266d9d83a94d5a0195e268d2a7d43ae6fbffdcb3888ec9705.
- SHA-256 StationCare.ps1: 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável desktop: ce28f2532ab75074bc721026977ddeb9e8352c458c1c7046ca49e99d888921b0; pacote desktop: 293b03d6d15722452f86c9d5341c3783e2338893cd6d61c7752190227a8f8aa6.
- Cinco novos testes Python de regressão transversal; seis arquivos alterados/novos; Git antes e depois idêntico. Bypass restrito ao processo conforme relatório. Sem mudança no código de execução; novo build apresenta hashes desktop diferentes da validação anterior.
- Aceite dos dez critérios declarado pelo mantenedor em 02/12/2026, separado do relatório técnico; não presume ensaios de produção.
- Homologação 01/10: Aplicativo inicia sem elevação e as seis telas V5 estão acessíveis.
- Homologação 02/10: As 14 regras estão disponíveis, sem índice global ou classificação de desconhecido como saudável.
- Homologação 03/10: Inventários de hardware e software funcionam.
- Homologação 04/10: Eventos e programas de inicialização funcionam com seus filtros.
- Homologação 05/10: Configuração de rede e testes ativos sob demanda funcionam.
- Homologação 06/10: Exportação HTML e JSON funciona, sem sobrescrita ou salvamento automático.
- Homologação 07/10: Laboratório apresenta aprovação e recusa simuladas corretamente.
- Homologação 08/10: Operações administrativas reais permanecem bloqueadas e histórico persistente indisponível.
- Homologação 09/10: Tema, efeitos, fechamento e reabertura funcionam normalmente.
- Homologação 10/10: Aceite da paridade parcial: motor legado preservado, retirada do HTTP e remediações reais pendentes.

**Pendencias e limites:**

- Integração DESK-05F à main pendente; conferir formatação e integridade técnica pós-merge.
- DESK-05 global permanece parcial/em andamento: motor legado preservado, retirada do HTTP e remediações reais pendentes.
- Testes estáticos e regressão funcional no ambiente do mantenedor não comprovam segurança de produção nem paridade integral.
- FND-03E, ISO-08, comprovação de rejeição remota, bootstrap confiável, política de produção, auditoria protegida, Foundation, SVC e SEC permanecem pendentes; nenhuma release ou remediação real autorizada.
- PDF, histórico persistente, DOC-02A e acabamento visual permanecem pendentes. FND-05 deve respeitar os limites de auditoria e testes isolados.
- Base reconstruída da implementação com impressão digital divergente; aplicação e validação Windows na branch e HEAD esperados confirmadas pelo relatório, sem verificação independente de equivalência integral dos fontes.

**Proxima acao:** Revisar documentos e diff, integrar DESK-05F à main e conferir contexto pós-merge; retomar Foundation em FND-05 (auditoria sem mutação, limites de limpeza, preservação de evidências e concorrência), com testes isolados e sem remediação real não autorizada.
<!-- /validacao:DESK-05F -->
