# Diario de desenvolvimento — SentinelCore

Registro resumido de marcos e entregas. O Git guarda as alteracoes detalhadas; o CHANGELOG guarda mudancas de produto; os ADRs guardam decisoes arquiteturais. Nao registrar segredos nem dados reais de endpoints.

## 2026-11-30 — FND-00: fundacao documental

- Baseline: StationCare Enterprise 2.0.0, ainda sem alteracoes no codigo.
- Decisao do mantenedor: adotar o nome SentinelCore e manter continuidade independente de IA.
- Entrega: AGENTS.md, ROADMAP.md, AUTHORS.md, guia de continuidade, estado atual, visao, plano de testes e ADRs iniciais propostos.
- Evidencias: build recomposto identico byte a byte ao script recebido; PSCheck sem erros de delimitadores; uma execucao automatica real relatada no ESTADO_ATUAL.md.
- Nao testado: comportamento no Windows, dominio, rollback, seguranca dinamica e parser oficial.
- Estado: documentacao preparada em pacote separado, aguardando integracao local. Nenhum commit ou release criado.
- Proximo passo: FND-01 — preservar baseline, verificar direitos e nome; depois iniciar correcao FND-02.

## 2026-11-30 — FND-01: recuperacao do baseline e preparacao local

- O mantenedor informou que apagou a pasta original. Baseline recomposto a partir dos anexos recebidos, preservando os bytes dos arquivos originais.
- Entrega: duas pastas independentes, StationCare-Original e SentinelCore (baseline + Foundation). Nenhum codigo executavel alterado.
- Validacao nesta entrega: build em copia temporaria; script e dois BATs identicos byte a byte aos anexos; PSCheck sem erros de delimitadores.
- Ambiente do mantenedor: Git 2.56.1.windows.1 confirmado por print; Python e VS Code instalados conforme relato; extensoes PowerShell, Python e markdownlint confirmadas por print.
- Nao incluidos: logs, relatorios reais, historico de execucao, backups, configuracoes privadas, historico Git anterior (nao recebido).
- Pendentes: extracao local, backup externo, Git local/primeiro commit, autorizacao/licenca e disponibilidade do nome; testes funcionais Windows e rollback.
- Estado: recuperacao validada estaticamente; FND-01 ainda em andamento.

<!-- validacao:DOC-01 -->
## Validacao registrada — DOC-01

**Data:** 2026-11-30  
**Estado:** Homologado no Windows, incluindo registro ativo e reaplicação sem duplicidade; evidência pré-commit  
**Branch e base antes do commit:** feature/doc-01-automacao / 146e7de8783a50ee899ee38505f11a8052bd8018  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- DOC-01A: 5/5 testes aprovados no Windows.
- DOC-01B: patch aplicado e 14/14 testes aprovados no Windows (3,908 s).
- Manifesto histórico FND-02A: integração confirmada pelo Git; nenhum documento alterado, conforme saída e git status.
- Contexto Git identificado na branch feature/doc-01-automacao, base 146e7de8783a50ee899ee38505f11a8052bd8018.
- Pastas Pendentes e Aplicados criadas fora do repositório em C:/Projetos/SentinelCore-Patches.
- Registro ativo DOC-01: ferramenta informou quatro documentos atualizados; git status mostrou roadmap, diário, estado atual e arquivo de evidências DOC-01.
- Reaplicação do mesmo manifesto: retorno Nenhuma alteracao necessaria, confirmando idempotência no ambiente local.

**Pendencias e limites:**

- Integração da DOC-01 à main verificável pelo histórico Git; este registro documenta a homologação anterior ao commit.
- Detecção de duplicidade por títulos e marcadores, não semântica; gravação por arquivo, sem transação conjunta.
- DOC-02 e DOC-03 ainda não implementadas.
- Manutenção e remediação reais, rollback, ambiente de domínio, licença e disponibilidade do nome pendentes.

**Proxima acao:** Confirmar a integração da DOC-01 pelo histórico Git e iniciar DOC-02 (validação automatizada); depois DOC-03 (contexto para IA) e FND-02B (tratamento de erros internos).
<!-- /validacao:DOC-01 -->

<!-- validacao:DOC-02 -->
## Validacao registrada — DOC-02

**Data:** 2026-11-30  
**Estado:** Validação técnica homologada no Windows; evidência pré-commit  
**Branch e base antes do commit:** feature/doc-02-validacao / ca64bb633d17aa82dbad53c44986465056a19d65  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Fonte: relatorios/desenvolvimento/validacao.json enviado pelo mantenedor; execução em 2026-11-30T15:17:57.815996+00:00.
- Validação técnica: seis etapas aprovadas, todas com código de saída 0.
- Build: 2.520 linhas; PSCheck: delimitadores balanceados.
- Windows PowerShell 5.1: PS51_OK; parser oficial: PARSER_OK.
- Testes simulados PowerShell FND-02A: 8/8 aprovados.
- Testes Python: 24 executados em 3,658 segundos, resultado OK.
- Contexto Git: feature/doc-02-validacao; base ca64bb633d17aa82dbad53c44986465056a19d65.
- Status Git antes e depois idênticos: AGENTS.md modificado e três arquivos novos da DOC-02; nenhum novo arquivo de execução listado como alterado.
- SHA-256 do StationCare.ps1 informado pelo relatório: df645bd9c4336988c3e14bd35c8b15c7e2c4698b5bff5c6d9b65f6d27621602f.
- Relatório indica bypass_processo=true (opção de execução limitada ao processo).
- Relatório gerado e recebido; homologação funcional explicitamente marcada como não executada.

**Pendencias e limites:**

- Commit e integração da DOC-02 à main ainda não confirmados; registro pré-commit.
- Integração direta do relatório de testes ao manifesto documental ainda não implementada.
- Falhas e bloqueios da automação cobertos por testes simulados; não houve execução funcional de manutenção do StationCare nesta entrega.
- Detecção de duplicidade por títulos e marcadores; gravação documental por arquivo, sem transação conjunta.
- DOC-03 e DOC-04 ainda planejadas; FND-02B pendente.
- Manutenção e remediação reais, rollback, ambiente de domínio, licença e disponibilidade do nome pendentes; ocorrências da aba Problems ainda não analisadas.

**Proxima acao:** Revisar o registro da DOC-02, efetuar commit e merge e confirmar a integração pelo Git. Depois iniciar DOC-03 (contexto para IA), retomar FND-02B (tratamento de erros internos) e manter DOC-04 planejada.
<!-- /validacao:DOC-02 -->

<!-- validacao:DOC-03 -->
## Validacao registrada — DOC-03

**Data:** 2026-11-30  
**Estado:** Homologado no Windows: geração de contexto, integridade técnica e menu interativo; evidência pré-commit  
**Branch e base antes do commit:** feature/doc-03-contexto / 87b3b518ce5234ab2ee37af481618f8e2d138fea  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Fontes: relatório validacao.json de 2026-11-30T15:43:18.465803+00:00 e CONTEXTO_IA.md gerado em 2026-11-30T15:43:22.138958+00:00, enviados pelo mantenedor; confirmação posterior do checklist manual DOC-03B.
- Seis etapas técnicas aprovadas, todas com código de saída 0: build (2.520 linhas), PSCheck, Windows PowerShell 5.1, parser oficial, testes PowerShell e testes Python.
- Testes PowerShell FND-02A: 8/8 aprovados; testes Python: 46/46 aprovados em 18,812 segundos. Total: 54 testes unitários.
- Contexto resumido gerado; menu interativo exibido no terminal e opção 1 gerou 9.527 caracteres, conforme print do mantenedor.
- Checklist manual DOC-03B: opções 1 (resumido), 2 (técnico), 3 (por tarefa), 4 (completo) e 0 (sair) confirmadas pelo mantenedor: 5/5.
- Branch feature/doc-03-contexto; HEAD anterior ao commit 87b3b518ce5234ab2ee37af481618f8e2d138fea. Histórico reconheceu os merges FND-02A, DOC-01 e DOC-02.
- SHA-256 técnico correspondente entre relatório e contexto: b0cf5c29fa713098233c97c769ad71d1ab9712a060a34997dcb69aa0f572dbfd. SHA-256 do StationCare.ps1 correspondente: df645bd9c4336988c3e14bd35c8b15c7e2c4698b5bff5c6d9b65f6d27621602f.
- Impressões digitais das entradas antes e depois dos testes iguais; status Git antes e depois idêntico (8 entradas da DOC-03).
- Bypass limitado ao processo indicado no relatório; homologação funcional do StationCare explicitamente não executada nesta entrega.

**Pendencias e limites:**

- Integração da DOC-03 à main ainda não confirmada; este registro é anterior ao commit.
- Identificação de merges depende das mensagens padronizadas; contexto não inclui todos os fontes nem comprova homologação funcional. Revisar dados privados antes de compartilhar.
- Limites de contexto em caracteres, não tokens reais; modos sobrescrevem o mesmo arquivo de saída.
- Integração direta do relatório de testes ao manifesto documental ainda não implementada; gravação documental por arquivo, sem transação conjunta.
- FND-02B e DOC-04 pendentes; manutenção/remediação real, rollback, ambiente de domínio, licença e disponibilidade do nome pendentes. Avisos da aba Problems ainda não analisados.

**Proxima acao:** Revisar o registro da DOC-03, efetuar commit e merge e confirmar integração pelo Git. Em seguida iniciar FND-02B (tratamento de erros internos e códigos de saída nativos), consultando AGENTS.md e os fontes atuais. DOC-04 permanece planejada.
<!-- /validacao:DOC-03 -->

<!-- validacao:FND-02B1 -->
## Validacao registrada — FND-02B1

**Data:** 2026-11-30  
**Estado:** Validação técnica aprovada no Windows; evidência pré-commit; remediação real pendente  
**Branch e base antes do commit:** feature/fnd-02b1-erros / 74ad92c6506b10fefaada802b6b0db06a70f0c39  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Fontes: validacao.json de 2026-11-30T15:52:58.566680+00:00 e CONTEXTO_IA.md de 2026-11-30T15:53:04.813516+00:00, fornecidos pelo mantenedor.
- Sete etapas técnicas aprovadas, todas com código de saída 0: build (2.544 linhas), PSCheck, Windows PowerShell 5.1, parser oficial, FND-02A, FND-02B1 e testes Python.
- FND-02A: 8/8 testes; FND-02B1: 12/12 testes; Python: 47/47 testes em 20,805 segundos. Total: 67 testes unitários.
- FND-02B1: códigos de saída zero e não zero, executável ausente após sucesso, limpeza do progresso, captura da saída, preferência do chamador preservada, reparos não confirmados, falhas totais, resultados mistos, aviso, sucesso total e nenhuma etapa selecionada: 12/12 aprovados.
- Branch feature/fnd-02b1-erros; HEAD pré-commit 74ad92c6506b10fefaada802b6b0db06a70f0c39. Contexto reconhece DOC-03 no merge 74ad92c.
- SHA-256 técnico correspondente: af43cfb4a31ed0090398ebf074a598b90ede9059ae830ec8b2c31fd5653a2d33. SHA-256 do StationCare.ps1: 872debbccea67bcc7ad4a9f9b7e7b408c0a299e29872d734658df30490049744.
- Impressão digital das entradas antes e depois igual: 6ecfe3dd85d484513cc39479c4efa663de421e0f558e097f1cb6389179e38add. O build adicionou StationCare.ps1 à lista de alterações esperadas.
- Bypass restrito ao processo indicado no relatório; homologação funcional explicitamente não executada.

**Pendencias e limites:**

- Integração da FND-02B1 à main ainda não confirmada; este registro é pré-commit.
- Não foram executados reparos reais DISM, SFC ou CHKDSK nesta homologação. A semântica completa dos códigos específicos de cada utilitário permanece pendente.
- Preferência global de erros, comandos diretos de rede/energia, coletas, backup/restauração e demais tarefas não foram integralmente revisados nesta entrega.
- FND-02B2, B3 e B4 pendentes; validação em ambiente de domínio, rollback, licença, disponibilidade do nome e avisos Problems pendentes.
- Integração automática do relatório ao manifesto e gravação documental transacional ainda não implementadas.

**Proxima acao:** Revisar o registro da FND-02B1, efetuar commit e merge e confirmar integração pelo Git. Depois iniciar FND-02B2 (tratamento de erros dos cmdlets), seguindo AGENTS.md e revisando os fontes atuais; FND-02B3 e B4, FND-03 e DOC-04 permanecem pendentes.
<!-- /validacao:FND-02B1 -->

<!-- validacao:FND-02B2 -->
## Validacao registrada — FND-02B2

**Data:** 2026-11-30  
**Estado:** Validação técnica aprovada no Windows; evidência pré-commit; remediação real pendente  
**Branch e base antes do commit:** feature/fnd-02b2-cmdlets / ca56201e29572b5e279238ec09eb427169c0daf3  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Fontes: validacao.json de 2026-11-30T16:06:32.936882+00:00 e CONTEXTO_IA.md de 2026-11-30T16:08:15.991726+00:00, fornecidos pelo mantenedor.
- Oito etapas técnicas aprovadas, todas com código de saída 0: build (2.566 linhas), PSCheck, Windows PowerShell 5.1, parser oficial, FND-02A, FND-02B1, FND-02B2 e testes Python.
- FND-02A: 8/8; FND-02B1: 12/12; FND-02B2: 14/14; Python: 48/48 em 29,169 segundos. Total: 82 testes unitários.
- FND-02B2: falha e sucesso de DNS, falha ao iniciar diagnóstico de memória, falha de serviço permitido, rejeição de serviço e caminho de registro inválidos, rejeição de correção desconhecida, falhas de dispositivo e spooler, falhas nativas de energia e dispositivo, tentativa de renovação após falha de release, falha de agendamento e aceite de reinício simulado com preferência preservada: 14/14 aprovados.
- Branch feature/fnd-02b2-cmdlets; HEAD pré-commit ca56201e29572b5e279238ec09eb427169c0daf3. Contexto reconhece FND-02B1 no merge ca56201.
- SHA-256 técnico correspondente: c0e253ac5e9074f4a283ba13764afc9488df73d6853df8087a5549f98d39f065. SHA-256 do StationCare.ps1: 8628bf268b14468c08c75742e3e8c2037c9ded248bbbc119e8f841d96dd830dd.
- Impressão digital das entradas antes e depois igual: 82543abc7c2ca238aff7a4dbeb580e036615ac349a3fc858d92876b66f153193. O build acrescentou StationCare.ps1 à lista de alterações esperadas.
- Bypass restrito ao processo indicado no relatório; homologação funcional explicitamente não executada.

**Pendencias e limites:**

- Integração da FND-02B2 à main ainda não confirmada; este registro é pré-commit.
- Não houve reinício, alteração real de serviços, dispositivos ou energia, renovação real de IP ou outra remediação nesta homologação. Sucesso simulado não comprova efeito pós-ação.
- Tratamento global de erros, falhas de coleta, limpeza, backups/restauração, verificação pós-remediação e demais módulos permanecem pendentes.
- FND-02B3 e B4, validação em ambiente de domínio, rollback, licença, disponibilidade do nome e avisos Problems pendentes.
- Integração automática do relatório ao manifesto e gravação documental transacional ainda não implementadas.

**Proxima acao:** Revisar o registro da FND-02B2, efetuar commit e merge e confirmar integração pelo Git. Em seguida iniciar FND-02B3 (falhas de coleta e diagnóstico), seguindo AGENTS.md e revisando os fontes atuais; FND-02B4, FND-03 e DOC-04 permanecem pendentes.
<!-- /validacao:FND-02B2 -->

<!-- validacao:FND-02B3 -->
## Validacao registrada — FND-02B3

**Data:** 2026-11-30  
**Estado:** Homologado no Windows no escopo de diagnóstico de leitura; evidência pré-commit  
**Branch e base antes do commit:** feature/fnd-02b3-diagnostico / e93f2312b31b1b89cb442cb0f433fc9c569a858a  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Fontes: relatório validacao.json de 2026-11-30T16:29:43.922849+00:00 e contexto de 2026-11-30T16:29:46.928659+00:00 fornecidos pelo mantenedor; checklist de homologação visual confirmado em 30/11/2026.
- Nove etapas técnicas aprovadas, todas com código de saída 0: build (2.617 linhas), PSCheck, Windows PowerShell 5.1, parser oficial, FND-02A, FND-02B1, FND-02B2, FND-02B3 e testes Python.
- FND-02A: 8/8; FND-02B1: 12/12; FND-02B2: 14/14; FND-02B3: 16/16; Python: 48/48 em 33,015 segundos. Total: 98 testes unitários.
- FND-02B3: testes simulados de falhas de coleta, saída parcial descartada, ausência e invalidade de estados, perfis de firewall ausentes, proteção desativada, bateria ausente/inválida e saúde conhecida; desconhecido não contado como saudável e índice sinalizado como incompleto.
- Homologação de leitura declarada pelo mantenedor: 12/12 (interface, visão geral, diagnóstico, antivírus, firewall, BitLocker, UAC, bateria, índice de saúde, relatório HTML, histórico e encerramento).
- Branch feature/fnd-02b3-diagnostico; HEAD pré-commit e93f2312b31b1b89cb442cb0f433fc9c569a858a. Contexto reconhece FND-02B2 no merge e93f231.
- SHA-256 técnico correspondente: 2860c94434df84edef4a829c93d004678e33d724b0666fa010a50bbba9259342. SHA-256 do StationCare.ps1: c5e1b6244eee852ec5c2e8e6b496a07a9d87f33804e29fe7d5cdad7c71ce852b.
- Impressão digital das entradas antes/depois igual: 19af49d25a2097097cb0f45b95fb6b433b25a592b0d8fcee8f6fcc362ec8c83e. Build acrescentou StationCare.ps1 à lista de alterações esperadas.
- Bypass restrito ao processo indicado no relatório. Homologação funcional posterior ao relatório foi declarada pelo mantenedor, não executada pelo validador.

**Pendencias e limites:**

- Integração da FND-02B3 à main ainda não confirmada; registro pré-commit.
- Cenários reais de coleta indisponível na interface e remediações administrativas não comprovados pela homologação visual; falhas de coleta validadas por simulação.
- A fórmula de saúde permanece inalterada; interpretação de antivírus heurística e outras coletas exigem revisão. FND-02B4 e FND-07 pendentes.
- Backup/restauração, rollback, validação em domínio, licença, disponibilidade do nome e avisos Problems pendentes.
- Integração automática do relatório ao manifesto e gravação documental transacional ainda não implementadas. Renomeação do manual de contexto adiada para entrega técnica que atualize suas referências.

**Proxima acao:** Revisar o registro da FND-02B3, efetuar commit e merge e confirmar integração pelo Git. Em seguida iniciar FND-02B4 (consolidação dos resultados), revisando os fontes atuais e AGENTS.md; FND-03 e DOC-04 permanecem pendentes.
<!-- /validacao:FND-02B3 -->

<!-- validacao:FND-02B4 -->
## Validacao registrada — FND-02B4

**Data:** 2026-11-30  
**Estado:** Homologado no Windows no escopo de leitura e testes simulados; evidência pré-commit  
**Branch e base antes do commit:** feature/fnd-02b4-resultados / 45ba42254b53387360310f53c69ecda55127fb93  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Fontes: validacao.json de 2026-11-30T16:50:38.614642+00:00 e CONTEXTO_IA.md de 2026-11-30T16:50:48.818227+00:00 fornecidos pelo mantenedor; checklist de homologação visual confirmado em 30/11/2026.
- Dez etapas técnicas aprovadas, todas com código de saída 0: build (2.666 linhas), PSCheck, Windows PowerShell 5.1, parser oficial, cinco suítes PowerShell e testes Python.
- FND-02A: 8/8; FND-02B1: 12/12; FND-02B2: 14/14; FND-02B3: 16/16; FND-02B4: 18/18; Python: 48/48 em 34,938 segundos. Total: 116 testes unitários.
- FND-02B4: diagnóstico crítico distinto de falha técnica, coleta/análise incompleta, dados inválidos, etapas obrigatórias ausentes, otimização opcional, códigos automáticos 0 a 3, saúde atual no histórico, coerência com despachante e falha de gravação do histórico; 18 testes aprovados.
- Homologação visual declarada pelo mantenedor: 10/10 (abertura, visão geral, diagnóstico de leitura, progresso, mensagem de conclusão, índice de saúde, relatório HTML, histórico atual, novo registro após segundo diagnóstico e encerramento).
- Contrato do modo automático: 0 normal, 1 avisos, 2 críticos, 3 falha técnica ou execução incompleta; validado por simulação, não por manutenção real.
- O manual foi renomeado para docs/GUIA_GERACAO_CONTEXTO_IA.md; a saída gerada permanece em relatorios/desenvolvimento/CONTEXTO_IA.md. O relatório Git registra a remoção do nome antigo e a inclusão do novo.
- Branch feature/fnd-02b4-resultados; HEAD pré-commit 45ba42254b53387360310f53c69ecda55127fb93. Contexto reconhece FND-02B3 no merge 45ba422.
- SHA-256 técnico correspondente: e484dd3ef9e23d72d80005b81f2288e3433f6ec0f11b7e10f358270fc5d1702c. SHA-256 do StationCare.ps1: 105040c88c373cab2c6520561addcb230cb2af20578c2ddb987594b33682a407.
- Impressão digital das entradas antes/depois igual: 7281736cf91c05b774e3eaedbeb8a835a586220d8eaa6fef60bd03e1bb23781a. Build acrescentou StationCare.ps1 e StationCare_Automatico.bat à lista de alterações esperadas.
- Bypass restrito ao processo indicado no relatório. Homologação funcional posterior ao relatório declarada pelo mantenedor, não executada pelo validador.

**Pendencias e limites:**

- Integração da FND-02B4 à main ainda não confirmada; registro pré-commit.
- Não houve manutenção automática ou remediação real nesta homologação. Códigos de saída e falhas de coleta e histórico foram testados por simulação; não comprovam eficácia administrativa real.
- FND-02 encerra o escopo planejado de implementação, sem declarar homologação integral de remediação ou auditoria de segurança. Permanecem riscos de erros internos fora dos cenários cobertos.
- FND-03: backup verificável, bloqueio de mutações sem backup, restauração, tipos de registro, SID e rollback; FND-04 a FND-10 permanecem pendentes, incluindo limpeza, concorrência, cancelamento, score e relatórios.
- Validação em ambiente de domínio, licença/autorização, disponibilidade do nome, avisos Problems, DOC-04, integração automática do relatório ao manifesto e gravação documental transacional pendentes.

**Proxima acao:** Revisar o registro da FND-02B4, efetuar commit e merge e confirmar integração pelo Git. Em seguida iniciar FND-03 (backup e restauração), consultando AGENTS.md e os fontes atuais. FND-04 a FND-10 e DOC-04 permanecem pendentes.
<!-- /validacao:FND-02B4 -->

<!-- validacao:FND-03A -->
## Validacao registrada — FND-03A

**Data:** 2026-11-30  
**Estado:** Validação técnica aprovada no Windows; testes de arquivos temporários e registro simulado; evidência pré-commit  
**Branch e base antes do commit:** feature/fnd-03a-backup / 92cb75c30fdea4fe00646107d8034b2d164f0d08  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Fontes: validacao.json de 2026-11-30T17:05:50.356288+00:00 e CONTEXTO_IA.md de 2026-11-30T17:06:23.438796+00:00 fornecidos pelo mantenedor.
- Onze etapas técnicas aprovadas com código de saída 0: build (2.747 linhas), PSCheck, Windows PowerShell 5.1, parser oficial, seis suítes PowerShell e testes Python.
- FND-02A: 8/8; FND-02B1: 12/12; FND-02B2: 14/14; FND-02B3: 16/16; FND-02B4: 18/18; FND-03A: 18/18; Python: 48/48 em 29,172 segundos. Total: 134 testes unitários (86 PowerShell e 48 Python).
- FND-03A: ausência distinta de arquivo inválido; primeira publicação verificada; substituição preservando entradas anteriores; snapshot desatualizado e duplicidades rejeitados; candidatos rejeitados preservam arquivo anterior; arquivo bloqueado impede substituição.
- Falha de gravação bloqueia mutação simulada de registro; falha de publicação preserva original e remove candidato; arquivo vazio, JSON não array, campos ausentes, backup aninhado e entrada nula rejeitados; backup corrompido impede chamadas de registro e é preservado; array vazio válido e preferência de erros preservada.
- Branch feature/fnd-03a-backup; HEAD pré-commit 92cb75c30fdea4fe00646107d8034b2d164f0d08. Contexto reconhece FND-02B4 no merge 92cb75c, implementação e036223.
- SHA-256 técnico correspondente: 583db3f7120c4735f6bf637b664d4600bcc1f8ff1376daaca828f1b18e8e2af4. SHA-256 do StationCare.ps1: 4fa1d08d59ae1807c7f8f2467c1db1065d1f58d0607641783e21211f526951ec.
- Impressão digital das entradas antes/depois igual: 5aba0003678c0c941c5c2aa5e04f401632566779b2176e6bef9b7bba707a0842. Build acrescentou StationCare.ps1 à lista de alterações esperadas; contexto reporta dez entradas alteradas.
- Bypass restrito ao processo indicado no relatório. Homologação funcional não executada; aceite desta entrega restrito à validação técnica. Não houve teste real de alteração ou restauração do registro.

**Pendencias e limites:**

- Integração da FND-03A à main ainda não confirmada; registro pré-commit.
- Escopo limitado à persistência de backup de registro e bloqueio simulado pelo Set-RegSeguro. Não comprova proteção de todas as operações, resistência a perda de energia, concorrência entre instâncias ou autenticidade do conteúdo.
- FND-03B: proteção das demais operações, incluindo plano de energia; FND-03C: tipos de registro e SID; FND-03D: restauração e falhas parciais; FND-03E: homologação controlada de backup e rollback.
- FND-02B4 já integrada conforme Git; a linha histórica FND-02 no roadmap ainda menciona integração pendente e deve ser reconciliada em revisão documental posterior. Remediação real permanece pendente.
- FND-04 a FND-10, homologação em domínio, licença/autorização, disponibilidade do nome, avisos Problems, DOC-04, integração automática do relatório ao manifesto e gravação documental transacional pendentes.

**Proxima acao:** Revisar o registro da FND-03A, efetuar commit e merge e confirmar integração pelo Git. Em seguida iniciar FND-03B (proteção das operações de alteração), consultando AGENTS.md e os fontes atuais; FND-03C a E, FND-04 a FND-10 e DOC-04 permanecem pendentes.
<!-- /validacao:FND-03A -->

<!-- validacao:FND-03B -->
## Validacao registrada — FND-03B

**Data:** 2026-11-30  
**Estado:** Validação técnica aprovada no Windows; arquivos temporários e comandos simulados; evidência pré-commit  
**Branch e base antes do commit:** feature/fnd-03b-protecao / b660538a299b968f98c0656d976a573f0875da5a  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Fontes: validacao.json de 2026-11-30T17:15:14.178130+00:00 e CONTEXTO_IA.md de 2026-11-30T17:15:18.280574+00:00 fornecidos pelo mantenedor.
- Doze etapas técnicas aprovadas com código de saída 0: build (2.805 linhas), PSCheck, Windows PowerShell 5.1, parser oficial, sete suítes PowerShell e testes Python.
- FND-02A: 8/8; FND-02B1: 12/12; FND-02B2: 14/14; FND-02B3: 16/16; FND-02B4: 18/18; FND-03A: 18/18; FND-03B: 16/16; Python: 48/48 em 37,051 segundos. Total: 150 testes unitários (102 PowerShell e 48 Python).
- FND-03B: ausência de backup diferenciada; primeira gravação antes da alteração verificada; original preservado em alteração posterior; plano já ativo não gera alteração nem backup; alvo inválido rejeitado; backup inválido bloqueia operação e é preservado.
- Falha de consulta, GUID ambíguo, snapshot desatualizado, backup bloqueado e mudança do plano antes da alteração impedem o prosseguimento nos cenários testados. Falha no comando nativo reportada, backup mantido, ativação não confirmada rejeitada. Ambos os caminhos de alteração bloqueiam mudança insegura e checkpoint respeita a política no teste.
- Branch feature/fnd-03b-protecao; HEAD pré-commit b660538a299b968f98c0656d976a573f0875da5a. Contexto reconhece FND-03A no merge b660538, implementação be934c2.
- SHA-256 técnico correspondente: f6f2965f3f3d886407177a7e1dcadc3bd0b927cd3ec4d5972e31cfbac0b31d35. SHA-256 do StationCare.ps1: 838379d96925801d9cf569d5f51ed01f714502f261f2134ea4d4674e49a94808.
- Impressão digital das entradas antes/depois igual: d6f425f429ed37b38b1796ff6192f6162131cc6dcfd809bf7933d1641b260836. Build acrescentou StationCare.ps1 às alterações; contexto reporta 13 entradas alteradas.
- Bypass restrito ao processo indicado no relatório. Homologação funcional não executada; aceite restrito à validação técnica. Não houve teste real de alteração ou restauração do plano de energia.

**Pendencias e limites:**

- Integração da FND-03B à main ainda não confirmada; registro pré-commit.
- Escopo limitado ao plano de energia e ao comportamento do checkpoint nos cenários testados. Não comprova proteção universal das operações, concorrência entre processos, autenticidade de backup ou recuperação após perda de energia. Uma falha pode deixar alterações anteriores realizadas.
- FND-03C: preservar tipos de registro e SID correto; FND-03D: restauração segura e falhas parciais; FND-03E: homologação controlada em VM de backup e rollback. Operações irreversíveis, política corporativa de energia e remediações reais permanecem fora do aceite.
- FND-02B4 já integrada conforme Git; linha histórica FND-02 no roadmap ainda menciona integração pendente e requer reconciliação documental.
- FND-04 a FND-10, homologação em domínio, licença/autorização, disponibilidade do nome, avisos Problems, DOC-04, integração automática do relatório ao manifesto e gravação documental transacional pendentes.

**Proxima acao:** Revisar o registro da FND-03B, efetuar commit e merge e confirmar integração pelo Git. Em seguida iniciar FND-03C (tipos de registro e SID do usuário), consultando AGENTS.md e os fontes atuais; FND-03D e E, FND-04 a FND-10 e DOC-04 permanecem pendentes.
<!-- /validacao:FND-03B -->

<!-- validacao:FND-03C -->
## Validacao registrada — FND-03C

**Data:** 2026-11-30  
**Estado:** Validação técnica aprovada no Windows; testes simulados de registro e identidade; evidência pré-commit  
**Branch e base antes do commit:** feature/fnd-03c-registro / 2d06fd0acde2213cb06b959e93c487b3c9ae6b7e  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Fontes: validacao.json de 2026-11-30T17:31:02.927095+00:00 e CONTEXTO_IA.md de 2026-11-30T18:00:30.572869+00:00 fornecidos pelo mantenedor.
- Treze etapas técnicas aprovadas com código de saída 0: build (2.929 linhas), PSCheck, Windows PowerShell 5.1, parser oficial, oito suítes PowerShell e testes Python.
- FND-02A: 8/8; FND-02B1: 12/12; FND-02B2: 14/14; FND-02B3: 16/16; FND-02B4: 18/18; FND-03A: 18/18; FND-03B: 16/16; FND-03C: 34/34; Python: 48/48 em 28,518 segundos. Total: 184 testes unitários (136 PowerShell e 48 Python).
- FND-03C: identidade interativa coincidente aceita; administrador alternativo, sessão zero, shell ausente ou ambíguo e hive de outro usuário rejeitados; HKCU resolvido para SID explícito; caminho de máquina independente do shell; caminhos relativos e nomes com wildcard rejeitados.
- Tipos: bits altos de DWORD e QWORD preservados; Binary inclusive vazio e MultiString preservados sem achatamento; ExpandString preservada literalmente em JSON; valores numéricos em texto, bytes inválidos e MultiString inválido rejeitados; Binary e MultiString sobrevivem à serialização JSON.
- Schema 2 exige identidade explícita de usuário. Backup HKCU legado e ExpandString legado bloqueados; backup legado ambíguo impede mutação e restauração em preflight. Mudança de identidade antes da escrita e restauração com outro SID bloqueadas nos cenários simulados. Primeira entrada de backup preservada em escritas repetidas; preferência do chamador preservada.
- Branch feature/fnd-03c-registro; HEAD pré-commit 2d06fd0acde2213cb06b959e93c487b3c9ae6b7e. Contexto reconhece FND-03B no merge 2d06fd0, implementação 4391856.
- SHA-256 técnico correspondente: 34210009d51dc4f7c6622a9cc592dd57ca8a2a4f2d046cfbe04720c33ed8b344. SHA-256 do StationCare.ps1: a965bd9a54c86245a9fe5019f46aedce350d79e9fd7cf91458b52ef2614caa1c.
- Impressão digital das entradas antes/depois igual: 16e43c39164752af27684ee4e8d3fb4f15b6c70bc2d4698d23a8959c6784828f. Contexto reporta 14 entradas alteradas; relatório de testes anterior ao contexto, com impressões digitais coincidentes.
- Bypass restrito ao processo indicado no relatório. Homologação funcional não executada; aceite restrito à validação técnica. Nenhuma mutação real de registro comprovada.

**Pendencias e limites:**

- Integração da FND-03C à main ainda não confirmada; registro pré-commit.
- Identidade baseada no proprietário do Explorer na sessão do processo e hive carregado, sem redirecionamento automático. Homologação real em domínio, RDP, shells alternativos e execução elevada com credenciais distintas pendente.
- Backups legados ambíguos devem ser preservados sem inferir SID ou tipo; backups com diferentes SIDs podem bloquear a restauração integral. FND-03D deve tratar preflight, falhas parciais, preservação de pendências, plano de energia e confirmação do estado restaurado.
- FND-03E: homologação controlada de backup e rollback em VM; não autoriza manutenção real ou restauração em produção. Concorrência entre processos, autenticidade e permissões dos backups continuam pendentes.
- FND-02B4 já integrada conforme Git; linha histórica FND-02 no roadmap ainda menciona integração pendente e requer reconciliação documental.
- FND-04 a FND-10, licença/autorização, disponibilidade do nome, avisos Problems, DOC-04, integração automática do relatório ao manifesto e gravação documental transacional pendentes.

**Proxima acao:** Revisar o registro da FND-03C, efetuar commit e merge e confirmar integração pelo Git. Em seguida iniciar FND-03D (restauração segura e resultados parciais), consultando AGENTS.md e os fontes atuais; FND-03E, FND-04 a FND-10 e DOC-04 permanecem pendentes.
<!-- /validacao:FND-03C -->

<!-- validacao:FND-03D -->
## Validacao registrada — FND-03D

**Data:** 2026-11-30  
**Estado:** Validação técnica aprovada no Windows e homologação visual simulada confirmada; evidência pré-commit  
**Branch e base antes do commit:** feature/fnd-03d-restauracao / 9e6c8ed26d3dab36c738243b6c24c50b6ba28267  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Fontes: validacao.json de 2026-11-30T18:21:59.685070+00:00 e CONTEXTO_IA.md de 2026-11-30T18:24:07.590992+00:00 fornecidos pelo mantenedor, além da confirmação explícita dos 12 itens do checklist visual em mock.
- Catorze etapas técnicas aprovadas com código de saída 0: build (3.027 linhas), PSCheck, Windows PowerShell 5.1, parser oficial, nove suítes PowerShell e testes Python.
- FND-02A: 8/8; FND-02B1: 12/12; FND-02B2: 14/14; FND-02B3: 16/16; FND-02B4: 18/18; FND-03A: 18/18; FND-03B: 16/16; FND-03C: 34/34; FND-03D: 22/22; Python: 52/52 em 34,169 segundos. Total: 210 (158 PowerShell e 52 Python).
- A execução inicial informava 22 aprovações com apenas 12 linhas PASS; execução isolada reproduziu a divergência. Patch de conferência introduziu numeração, verificação de unicidade, ordem, quantidade e stderr, mais quatro testes Python. A execução de 18:19:04 UTC falhou com GUID de plano de energia inválido; inspeção identificou colisão de variáveis da fixture. Patch corretivo separou nomes e validou GUID de teste, sem alterar o produto. Nova execução contém 22 mensagens PASS distintas, numeradas de 01/22 a 22/22, e stderr vazio.
- FND-03D: restauração completa e parcial, valores e tipos originais, ausência original, idempotência, arrays e comparação sensível a maiúsculas, pendências preservadas e nova tentativa aprovados em simulação. Falha de energia, ativação não confirmada, plano já ativo, backup inválido, falha na publicação de pendências, falha no arquivamento e resultado inválido também testados.
- Homologação visual simulada: 12/12 itens confirmados pelo mantenedor — início do servidor mock, abertura da interface, página Backups e desfazer, backup fictício de registro e energia, confirmação, conclusão, mensagem parcial, resultados individuais de sucesso e falha, remoção da pendência de registro e preservação da pendência de energia. Não houve restauração real.
- Branch feature/fnd-03d-restauracao; HEAD pré-commit 9e6c8ed26d3dab36c738243b6c24c50b6ba28267; contexto reconhece FND-03C no merge 9e6c8ed, implementação 9ffd72f.
- SHA-256 técnico correspondente: c8ac820f9734ce9b5259e087db6f2e77e7465e68d395806fe8c870931c8003d7. SHA-256 do StationCare.ps1: e1840eacbaa516770cf2c76162e53aa4d4bcaa49596491c749e7c3102b90820b; igual ao da validação anterior à correção dos testes, preservando o produto homologado em mock.
- Impressão digital das entradas antes/depois igual: 3a0e52a7ee76f7e99cd2a4ce37b32c915b973f445002090579ebc0c59fe76c9f. Contexto posterior ao relatório, com 13 entradas alteradas e hashes correspondentes.
- Bypass restrito ao processo indicado no relatório. Homologação funcional real não executada; aceite restrito aos testes automatizados e interface em mock.

**Pendencias e limites:**

- Integração da FND-03D à main ainda não confirmada; registro pré-commit.
- FND-03E: homologação controlada de backup e rollback em VM descartável, isolada, com snapshot e autorização explícita. Não executar manutenção ou restauração em produção.
- Preflight conservador: backups ambíguos ou SIDs incompatíveis podem bloquear restauração integral; não migra backups legados ambíguos. Domínio, RDP e shells alternativos ainda não homologados.
- Conciliação de backup não é transação com o Windows; concorrência entre processos, autenticidade e permissões dos backups pendentes. Chaves vazias e operações irreversíveis não são restauradas.
- FND-02B4 integrada conforme Git; linha histórica FND-02 no roadmap ainda menciona integração pendente e requer reconciliação documental.
- FND-04 a FND-10, licença/autorização, disponibilidade do nome, avisos Problems, DOC-04, integração automática do relatório ao manifesto e gravação documental transacional pendentes.

**Proxima acao:** Revisar o registro da FND-03D, efetuar commit e merge e confirmar integração pelo Git. Em seguida preparar FND-03E (homologação controlada de backup e rollback em VM descartável com snapshot), consultando AGENTS.md e os fontes atuais; FND-04 a FND-10 e DOC-04 permanecem pendentes.
<!-- /validacao:FND-03D -->

<!-- validacao:FND-04A -->
## Validacao registrada — FND-04A

**Data:** 2026-11-30  
**Estado:** Validação técnica aprovada no Windows; homologação de autenticação em mock e servidor real confirmada pelo mantenedor, sem remediação; evidência pré-commit  
**Branch e base antes do commit:** feature/fnd-04a-autenticacao / 56a618276eb3cdc24cf2246b806fbfd447bb674e  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Fontes: relatório validacao.json de 2026-11-30T18:36:49.450942+00:00 e contexto de 2026-11-30T18:36:49.904014+00:00, fornecidos pelo mantenedor; checklist funcional de 15 itens explicitamente confirmado na conversa.
- Quinze etapas técnicas aprovadas com saída 0: build (3.093 linhas), PSCheck, Windows PowerShell 5.1, parser oficial, dez suítes PowerShell e Python. 183 verificações PowerShell e 59 testes Python (32,201 s), total 242. FND-04A: 25/25 PASS numerados sem lacunas; stderr vazio.
- Autenticação simulada: credenciais aleatórias independentes, formato, comparação exata e sensível a maiúsculas, ausência/multiplicidade de cabeçalhos, rejeição de query, loopback, Host e Origin; shell estático público sem credenciais, ping autenticado, bloqueio de arquivos e ações não autenticadas, cancelamento GET sem mutação e leitura autenticada.
- Homologação mock (5/5): início do servidor, abertura via endereço fornecido, remoção do token da barra de endereço, navegação e download HTML.
- Homologação servidor real (10/10): início pelo BAT, elevação, abertura automática do navegador, remoção do token da barra de endereço, ausência do token no terminal do servidor, diagnóstico de leitura, download HTML, bloqueio de acesso direto à API sem token, bloqueio da página após F5, encerramento e nova abertura pelo BAT. Resultados declarados pelo mantenedor, sem captura de credenciais.
- F5 perde a credencial em memória da página, não comprova revogação nem expiração no servidor. O diagnóstico pode criar relatórios e histórico; não foi autorizada remediação.
- Branch feature/fnd-04a-autenticacao; HEAD pré-commit 56a618276eb3cdc24cf2246b806fbfd447bb674e; 18 entradas alteradas no contexto. FND-03D reconhecida no merge 56a6182 (implementação c0c1fa6).
- SHA-256 técnico: 31858be8f994bdb47b2a130192fa00c4f16a5414146ed18b234c7a21521d117c; StationCare.ps1: 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532. Contexto posterior ao relatório confirma impressões digitais iguais. Entradas antes/depois iguais: a412c8f1140d667ae168643761fb21e20b40b33d44a4ef637149c1e43b5f9a72.
- Bypass restrito ao processo, conforme relatório. Campo homologacao_funcional do relatório automático permanece nao executada; a confirmação funcional posterior está registrada separadamente neste manifesto. Não equivale a teste dinâmico completo de segurança.

**Pendencias e limites:**

- FND-04A ainda não integrada à main no momento do registro; confirmar após merge.
- FND-04B: expiração por inatividade real, limite absoluto, revogação e encerramento seguro; polling não deve manter sessão viva indefinidamente. F5 não revoga o token no servidor.
- Token ainda transita no argumento do processo elevado e no lançamento do navegador; não há garantia contra leitura por processos locais ou histórico/sincronização. Não registrar segredos.
- FND-04C a E: validar métodos/corpos/parâmetros, permissões NTFS, arquivos e reparse points, segurança dinâmica e regressões; concorrência entre processos pendente na FND-05.
- FND-03E adiada por decisão do mantenedor; retomar em estação reserva isolada com recuperação comprovada, backup externo e autorização. Não executar rollback ou manutenção em produção.
- Guia técnico ainda contém orientações antigas de recuperação do endereço pelo terminal e 30 min sem uso; revisar sem afirmar expiração homologada. Correção exclusivamente documental não invalida os testes técnicos.
- FND-05 a FND-10, DOC-04, licença/autorização e disponibilidade do nome pendentes; nenhuma release oficial.

**Proxima acao:** Revisar o registro da FND-04A, corrigir instruções desatualizadas do guia do técnico, efetuar commit e merge e confirmar integração pelo Git. Em seguida iniciar FND-04B (expiração e gerenciamento de sessões), consultando AGENTS.md e fontes atuais. FND-03E adiada; FND-04C a E, FND-05 a FND-10 e DOC-04 pendentes.
<!-- /validacao:FND-04A -->

<!-- validacao:DESK-01 -->
## Validacao registrada — DESK-01

**Data:** 2026-11-30  
**Estado:** Decisão de arquitetura registrada; validação técnica aprovada no Windows; evidência pré-commit, sem nova homologação funcional  
**Branch e base antes do commit:** feature/desk-01-arquitetura / 4a4c9f94df05856de32aa97cf45cbc27f72efa9f  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Fontes: relatório de validação 2026-11-30T19:04:56.859565+00:00 e contexto de 2026-11-30T19:05:03.705997+00:00, fornecidos pelo mantenedor; decisão de adiar o acabamento visual confirmada na conversa.
- Quinze etapas técnicas com saída 0: build (3.093 linhas), PSCheck, Windows PowerShell 5.1, parser oficial, dez suítes PowerShell (183 verificações individuais) e Python (61 testes, 35,598 s), total 244. Dois testes Python adicionais em relação à FND-04A.
- Branch feature/desk-01-arquitetura; HEAD pré-commit 4a4c9f94df05856de32aa97cf45cbc27f72efa9f; dez entradas alteradas, sem alterações em src ou no script consolidado. FND-04A reconhecida no merge 4a4c9f9.
- SHA-256 técnico f09cf52f46d5fa70f3c1ca25c99635c89adbc3c302da9297e4c4b4754076dcca; StationCare.ps1 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532 (idêntico ao relatório FND-04A). Entradas antes e depois iguais: a5829ed4d95549430543dd6049439a4eb697ed6f2b46df91dc72b8870011b950. Contexto confirma impressões digitais iguais.
- ADR-0004 define WPF/WebView2 sem elevação para interface, mock inicial, contrato tipado de operações e IPC local autenticado como alvo a validar; preservação da versão web até homologação do substituto. Roadmap mantém requisitos de segurança, rollback pendente e acabamento visual ao final.
- Bypass limitado ao processo conforme relatório. Nenhuma nova homologação funcional executada; evidências de leitura da FND-04A permanecem históricas.

**Pendencias e limites:**

- Confirmar integração DESK-01 à main após commit e merge; não declarar executável ou IPC implementados.
- DESK-02: verificar SDK .NET, disponibilidade do WebView2 Runtime, build Windows, shell local e mock sem privilégios. Não habilitar remediação.
- DESK-03 e DESK-04: integração do motor, contrato tipado, autenticação e autorização IPC, ACL, identidade das partes, revogação, expiração e encerramento seguro; proteger arquivos e NTFS. Não presumir segurança pelo uso de named pipes.
- FND-04B HTTP suspensa, não homologada; limitações de segurança da versão web permanecem até substituição validada.
- FND-03E adiada pelo mantenedor: rollback real pendente; testar futuramente em estação reserva isolada com recuperação comprovada e autorização.
- DESK-05, Foundation restantes, DESK-06 visual, DESK-07 e DOC-04 pendentes; licença/autorização e disponibilidade do nome não comprovadas; nenhuma release oficial.

**Proxima acao:** Revisar o ADR-0004 e o registro DESK-01, efetuar commit e merge e confirmar integração pelo Git. Iniciar DESK-02 (shell WPF/WebView2, conteúdo local e mock sem elevação), escolher SDK .NET e estratégia de runtime. FND-04B HTTP suspensa; requisitos FND-04B a E adaptados em DESK-04. FND-03E adiada; FND-05 a FND-10 e DOC-04 pendentes; acabamento visual premium em DESK-06 e distribuição em DESK-07.
<!-- /validacao:DESK-01 -->

<!-- validacao:DESK-02 -->
## Validacao registrada — DESK-02

**Data:** 2026-11-30  
**Estado:** Validação técnica aprovada no Windows após correção do WebView2; homologação funcional do shell e mock confirmada pelo mantenedor; evidência pré-commit  
**Branch e base antes do commit:** feature/desk-02-aplicativo / 9a43057e5a563ea8fe5d0ab21789a7134fa7ebfc  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Validação técnica final de 30/11/2026 às 19:33:12.007902 UTC, branch feature/desk-02-aplicativo, base 9a43057e5a563ea8fe5d0ab21789a7134fa7ebfc, 16/16 etapas aprovadas com código de saída zero; 183 testes PowerShell e 71 Python, total 254. Build desktop DESKTOP_BUILD_OK, 0 avisos, 0 erros; SDK .NET 10.0.404 informado pelo mantenedor. Build PowerShell 3093 linhas, PSCheck e parser oficial aprovados.
- SHA-256 técnico 3a41530eecfb9a25d14b742be289fd47244f4feb5bf688db22ef5d92784b60ce; entradas antes e depois e7b068b5a87daaa3dd8359f6722d435b4b05818bec0869354b5f90d7de12e270; contexto gerado às 19:33:25.221025 UTC confirma branch, HEAD e igualdade das impressões digitais.
- SHA-256 StationCare.ps1 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532 (igual ao baseline FND-04A). SHA-256 SentinelCore.exe 8f6a2c09021213a401922f688dbf0e0c7147960014f4b36cf7ec664d85ac5460; o hash do executável framework-dependent é apenas do apphost, não da DLL que contém código e recursos; não demonstra integridade integral do pacote desktop.
- Primeira validação às 19:24:26 UTC: 252 testes e compilação aprovados, mas abertura exibiu OperationCanceled; hipótese de cancelamento da navegação inicial por inspeção. Patch CorrecaoWebView altera carregamento de conteúdo incorporado e inclui dois testes estáticos. Mantenedor confirmou abertura após correção; validação final passou. Não se afirma causa interna do runtime comprovada isoladamente.
- Homologação funcional manual declarada pelo mantenedor: 10/10. Executável abre normalmente; não solicita elevação; não abre navegador externo; interface carrega completamente; navegação entre menus funciona; diagnóstico simulado funciona; resultados simulados apresentados; minimizar e maximizar funcionam; fecha normalmente; reabre sem erros.
- Escopo: protótipo WPF/WebView2 local, dados fictícios em memória, sem listener HTTP no desenho implementado; nenhuma operação real ou integração do PowerShell pelo desktop. Homologação manual registrada separadamente do campo homologacao_funcional do relatório automatizado, que indica nao executada.

**Pendencias e limites:**

- Confirmar integração DESK-02 após commit e merge. O registro não executa testes e não substitui o histórico Git.
- Teste explícito offline e verificações negativas de bloqueios do WebView2 e ações reais não constam do checklist enviado; não declarar homologação destes cenários. Validar em DESK-03/04; não habilitar operações privilegiadas.
- Hash do apphost não cobre SentinelCore.dll, recursos incorporados ou dependências; estender evidência de integridade no próximo ciclo. Não declarar pacote ou build reproduzível integralmente homologado.
- DESK-03 contrato e motor de leitura, DESK-04 IPC autenticado e autorizado, identidade, ACL, expiração, revogação e NTFS, DESK-05 paridade; preservar modo web e automático até aceite da substituição. FND-04B HTTP suspensa, não homologada.
- FND-03E adiada pelo mantenedor; rollback real pendente em estação reserva isolada, com recuperação comprovada e autorização. Foundation restantes, DESK-06 visual premium, DESK-07 e DOC-04 pendentes.
- Preparar material de portfólio LinkedIn ao final, com números de testes efetivamente comprovados e distinção entre testes automatizados, homologação manual e cobertura; preservar créditos, verificar licença/autorização e nome antes de publicação; nenhuma release oficial.

**Proxima acao:** Revisar o registro DESK-02, efetuar commit e merge e confirmar integração pelo Git. Iniciar DESK-03 com contrato tipado e motor de leitura sem elevação; proteger fronteira de privilégios em DESK-04 antes de habilitar ações reais. Melhorar a impressão digital do build desktop para incluir DLL, recursos e dependências. FND-03E adiada; DESK-06 visual premium após consolidação funcional, DESK-07 distribuição e licença pendentes.
<!-- /validacao:DESK-02 -->

<!-- validacao:DESK-03A -->
## Validacao registrada — DESK-03A

**Data:** 2026-12-01  
**Estado:** Validação técnica aprovada e homologação funcional local 12/12 com Restricted e Smart App Control desativado; evidência pré-commit  
**Branch e base antes do commit:** feature/desk-03a-leitura / 11b97213ca0e9698a0a66b85b72382f8a429ba43  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório UTC 2026-12-01T11:41:30.027138+00:00: 18/18 etapas aprovadas, códigos de saída zero; 191 testes PowerShell, 80 Python e 10 C# (281). Build PowerShell 3093 linhas, PSCheck, PS5.1, parser e build desktop aprovados; compilação 0 erros e 0 avisos. Testes C# com provedor simulado; script antigo mantido como referência sem uso pelo executável.
- SHA-256 técnico d10d821c5b6bc5d2fed00633acc27d23538f8ecf5cc28aab6f77052095a3d4b4; entradas antes/depois d8fb7a6e637cb7b8fd29f1210cf279a81ecbd6a2a58402acb1529cf5a9aee82f; contexto UTC 2026-12-01T11:41:43.670823+00:00 confirma branch, HEAD e igualdade das impressões digitais.
- SHA-256 StationCare.ps1 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; apphost b1fc1dea19f3f7c21cba05525b7dedf7413190d71d6c0d50a7fd1aaccde6f115; pacote desktop 44f1a44d51557653c0d77b87297498e760b6ac24016a16d97803606ecef647b4. Hash não comprova assinatura digital ou confiança do Windows.
- Revisão CS8619: validação anterior tinha 281 testes executados com sucesso e 17/18 etapas por aviso de nulabilidade. Correção explicitou object? e preservou verificador estrito. Resultado final sem aviso.
- Bloqueio de inicialização apresentado: evento CodeIntegrity 3077, política VerifiedAndReputableDesktop, assinatura NotSigned. Mantenedor informou abertura após desativação do Smart App Control na estação de desenvolvimento; não é requisito do produto.
- Homologação manual 12/12 declarada pelo mantenedor: Restricted mantido; abriu sem UAC e sem navegador externo; dados reais; identificação, modelo e Windows corretos; CPU/RAM coerentes; disco coerente; tempo ligado e horário coerentes; reabertura gera nova amostra; outros módulos simulados; execução offline; fechamento durante coleta sem erros. Relatório automatizado mantém homologacao_funcional nao executada, pois o aceite é manual e posterior.
- Coleta C# / WMI sem elevação nem PowerShell externo, schema 1; uma amostra por abertura, sem remediação real. Serviço Windows e assinatura são planejamento registrado, sem implementação.

**Pendencias e limites:**

- Confirmar integração após commit/merge; não considerar DESK-03 completa. Diagnóstico integral e IPC ainda pendentes.
- Homologar com Smart App Control ativado e pacote confiável, AppLocker/WDAC autorizados, e diferentes versões Windows; não exigir redução de proteções.
- FND-03E adiada; backup/rollback reais e operações privilegiadas ainda não homologados. WMI pode falhar por permissões e timeout não garante interrupção de chamada síncrona.
- SEC: licença/autorização original, nome, elegibilidade SignPath, publicação e assinatura pendentes; manter privado. SVC: arquitetura, IPC, instalação e testes de consumo pendentes. Não há release oficial.
- DOC-04: exportação sanitizada e padronização de finais de linha planejadas; não compartilhar dados de estações ou segredos.

**Proxima acao:** Registrar DESK-03A, revisar diff e realizar commit/merge; confirmar integração pelo Git. Prosseguir DESK-03 com integração de diagnóstico somente de leitura; DESK-04 antes de habilitar operações privilegiadas. SVC/SEC planejados conforme ADR-0006, definir ordem detalhada posteriormente; FND-03E adiada; DESK-06 visual final; publicação condicionada à licença e confiança.
<!-- /validacao:DESK-03A -->

<!-- validacao:DESK-03B -->
## Validacao registrada — DESK-03B

**Data:** 2026-12-01  
**Estado:** Validação técnica aprovada e homologação funcional local 11/11 com Restricted e Smart App Control desativado; evidência pré-commit  
**Branch e base antes do commit:** feature/desk-03b-diagnostico / 00c04ba51a7584c8409e327d1cb55d8d3a3355a4  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório UTC 2026-12-01T12:06:39.078052+00:00: 18/18 etapas aprovadas, códigos de saída zero; 191 testes PowerShell, 81 Python e 20 C# (292). Build PowerShell 3093 linhas, PSCheck, PS5.1, parser e build desktop aprovados; compilação 0 erros e 0 avisos. Dez novos testes C# de regras e dez anteriores de coleta aprovados.
- SHA-256 técnico d291a842c6d769da924e7423d63d5a40bcca5f5f8209f79f9ab4ce821a80623f; entradas antes/depois 814b57abca90f52470bc2672bb529ba8fc363d4c7c1f9b0da09012d87260be80; contexto UTC 2026-12-01T12:06:47.848276+00:00 confirma branch, HEAD e igualdade das impressões digitais. Cópia local dos fontes também corresponde a essas impressões.
- SHA-256 StationCare.ps1 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; apphost f7e4ca09efe29a94549ec90e928656ecc6a7998ac263146f43ef044cf92e7a4d; pacote desktop 76e6c82f116661732b4e4e891a28d29e21952f2c25f309bcd35a9b00e96cfc55. Hash não comprova assinatura digital ou confiança do Windows.
- Verificações funcionais 01 a 04 confirmadas pelo mantenedor: aplicação abre sem elevação com Restricted e Smart App Control desativado; visão geral real preservada; menu Diagnóstico básico abre corretamente; regras CPU-001, RAM-001 e DISK-001 apresentadas.
- Verificações funcionais 05 a 08 confirmadas: percentuais correspondem à visão geral; classificações e recomendações coerentes; horário da amostra coerente ao alternar páginas; ausência de índice global e de alegação de diagnóstico completo.
- Verificações funcionais 09 a 11 confirmadas: nenhuma ação de correção na página e demais módulos simulados ou indisponíveis; reabertura gera nova amostra; funciona offline e fecha sem erros. Aceite manual posterior ao relatório automatizado, que mantém homologacao_funcional nao executada.
- Regras puras C# sobre amostra DESK-03A: limiar de atenção CPU/RAM >=85%; disco livre crítico <10%, atenção >=10% e <20%; valores ausentes ou inválidos desconhecidos. Cenários de limiar e falhas testados por fixtures, sem provocar sobrecarga real. Motor PowerShell preservado.

**Pendencias e limites:**

- Confirmar integração após commit/merge; DESK-03 não está completa. Diagnóstico avançado, regras adicionais, histórico e IPC pendentes; limiares provisórios, sem avaliação de tendência ou índice global de saúde.
- Homologação com Smart App Control ativado e pacote confiável em SEC-01F; AppLocker/WDAC autorizados e versões Windows suportadas ainda pendentes. Não exigir desativação de proteções como requisito do produto.
- FND-03E adiada; backup/rollback reais e operações privilegiadas ainda não homologados. Nenhuma remediação real autorizada nesta entrega.
- SVC e SEC planejados, não implementados; licença/autorização, nome, elegibilidade SignPath e assinatura pendentes. Manter privado; não há release oficial.

**Proxima acao:** Registrar DESK-03B, revisar diff, realizar commit/merge e confirmar integração pelo Git. Prosseguir DESK-03 com diagnóstico avançado somente de leitura em incrementos revisáveis; DESK-04 antes de habilitar operações privilegiadas. SVC/SEC conforme ADR-0006; FND-03E adiada; DESK-06 visual final; publicação condicionada à licença e confiança.
<!-- /validacao:DESK-03B -->

<!-- validacao:DESK-03C -->
## Validacao registrada — DESK-03C

**Data:** 2026-12-01  
**Estado:** Validação técnica aprovada e homologação funcional local 13/13 com Restricted e Smart App Control desativado; evidência pré-commit  
**Branch e base antes do commit:** feature/desk-03c-ambiente / 14f7efd867a92cd808758666a51856058f924871  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Validação UTC 2026-12-01T12:17:46.437862+00:00: 18/18 etapas aprovadas; 303 testes (191 PowerShell, 82 Python, 30 C#); build PowerShell 3093 linhas, PSCheck, PS5.1 e parser aprovados; build desktop 0 erros e 0 avisos. Dez novos testes de ambiente C# e vinte anteriores aprovados.
- SHA-256 técnico 3612431b12b352622ab3fac074b4ecd9ebfad866587948f6e798f0f37a90d293; entradas antes/depois 01736e11b6240706f9aaaf73b77d3a6ed7ddda64c5aa0792022cd7c8129a96a8. Contexto UTC 2026-12-01T12:17:51.036764+00:00 confirma branch, HEAD e igualdade das impressões digitais. Fontes reconstruídos localmente correspondem aos hashes de entradas e técnico.
- SHA-256 StationCare.ps1 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; apphost 1b0c03f4996fd73f54c995414341607bc9c05375597fbfab2d2f591f07864312; pacote desktop 6e0df73c147e6fd11a2c6440dfa8ffcf9915deee6cbda348c5acbaa62b02bab2. Hashes não comprovam assinatura digital ou confiança.
- Verificações funcionais 01 a 04 confirmadas pelo mantenedor: abertura sem elevação com Restricted e Smart App Control desativado; visão geral real preservada; regras CPU, RAM e disco disponíveis; oito regras no total.
- Verificações funcionais 05 a 08 confirmadas: estados coerentes de RPC, Log de Eventos e WMI; configuração do UAC apresentada corretamente.
- Verificações funcionais 09 a 13 confirmadas: disponibilidade de interface local correta; distinção de acesso à internet; classificações, recomendações e horários coerentes; nenhuma ação de remediação real disponível; funcionamento offline e fechamento sem erros. Aceite manual posterior ao relatório automatizado, que mantém homologacao_funcional nao executada.
- Reconhecimento automático do merge DESK-03B corrigido no contexto. Coleta de ambiente separada da visão geral; falhas independentes e estados desconhecidos testados com fixtures. Não foi confirmada a execução de testes adicionais não enumerados pelo mantenedor.

**Pendencias e limites:**

- Confirmar integração à main. DESK-03 não está completa; diagnóstico avançado, IPC, histórico e tendências pendentes.
- Serviço em execução não comprova funcionamento integral; EnableLUA não comprova estado efetivo do UAC; interface disponível não comprova internet, DNS ou gateway. Sem índice global de saúde.
- Homologação com Smart App Control ativado em SEC-01F e pacote confiável; AppLocker/WDAC e versões Windows suportadas ainda pendentes. Não exigir desativação de proteções como requisito do produto.
- FND-03E adiada; backup/rollback reais e operações privilegiadas não homologados. Nenhuma remediação real autorizada nesta entrega.
- SVC e SEC planejados; licença/autorização, nome, elegibilidade SignPath e assinatura pendentes. Manter privado; sem release oficial.

**Proxima acao:** Registrar DESK-03C, revisar diff, realizar commit/merge e confirmar integração pelo Git. Próximos incrementos propostos: DESK-03D segurança (antivírus, firewall e BitLocker) e DESK-03E conectividade e DNS, somente leitura. DESK-04 antes de operações privilegiadas; SVC/SEC conforme ADR-0006; FND-03E adiada; publicação condicionada à licença e confiança.
<!-- /validacao:DESK-03C -->

<!-- validacao:DESK-03D -->
## Validacao registrada — DESK-03D

**Data:** 2026-12-01  
**Estado:** Validação técnica aprovada e homologação funcional local 12/12 com Restricted e Smart App Control desativado; evidência pré-commit  
**Branch e base antes do commit:** feature/desk-03d-seguranca / 372ae556418e2811b5b9be3b4fd4a67f9604b422  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Validação UTC 2026-12-01T12:41:49.330942+00:00: 18/18 etapas aprovadas; 314 testes (191 PowerShell, 83 Python, 40 C#); build PowerShell 3093 linhas, PSCheck, PS5.1 e parser aprovados; build desktop 0 erros e 0 avisos. Dez novos testes de segurança C# e trinta anteriores aprovados.
- SHA-256 técnico bd3131731089852b58692ef829998711d7a8f9767234994513388c54dddbd2f1; entradas antes/depois 41b9ad93ce4cfbe94f62bb9b321f9540ac1318cf7e312ab6d96582f5bf374db3. Contexto UTC 2026-12-01T12:41:53.596532+00:00 confirma branch, HEAD e igualdade das impressões digitais. Fontes reconstruídos localmente correspondem aos hashes de entradas e técnico.
- SHA-256 StationCare.ps1 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; apphost 834579bfde0d17899a28e638912cd5306e7db7f284ef2a81f2992c6649650dc4; pacote desktop 88315591db75d926da26eb3577f8ee5ad09c164857e7f7cd83b881e48ba55a2c. Hashes não comprovam assinatura ou confiança.
- Primeira tentativa UTC 2026-12-01T12:39:27.708704+00:00 falhou por WinError 5 no executável; testes C# bloqueados. Nova execução aprovada com mesmo hash técnico; causa específica do bloqueio não comprovada.
- Verificações funcionais 01 a 04 confirmadas pelo mantenedor: abertura sem elevação com Restricted e Smart App Control desativado; visão geral real preservada; oito regras anteriores disponíveis; onze regras no total.
- Verificações 05 a 08 confirmadas: SEC-002 antivírus e SEC-003 firewall coerentes com Segurança do Windows; SEC-004 apresenta estado BitLocker ou desconhecido quando indisponível (estado concreto não informado); desconhecidos não apresentados como saudáveis.
- Verificações 09 a 12 confirmadas: classificações e recomendações coerentes; sem remediação real disponível; funcionamento offline; fechamento sem erros. Aceite manual posterior ao relatório automatizado, que mantém homologacao_funcional nao executada.
- Reconhecimento automático do merge DESK-03C corrigido no contexto. Não foram confirmadas verificações funcionais adicionais além das doze declaradas.

**Pendencias e limites:**

- Confirmar integração à main. DESK-03 não está completa; conectividade/DNS, IPC, histórico e tendências pendentes.
- WSC agregado não comprova proteção integral, todos os produtos ou perfis. BitLocker restringe-se ao volume do sistema, pode exigir privilégios; não coletar chaves. Sem índice global de saúde.
- Homologação com Smart App Control ativado em SEC-01F e pacote confiável; AppLocker/WDAC e versões Windows suportadas pendentes. Não exigir desativação de proteções como requisito do produto.
- FND-03E adiada; backup/rollback reais e operações privilegiadas não homologados. Nenhuma remediação real autorizada nesta entrega.
- SVC e SEC planejados; licença/autorização, nome, elegibilidade SignPath e assinatura pendentes. Manter privado; sem release oficial.
- Melhoria proposta: detectar executável em uso antes de build, sem encerrar processos automaticamente; não implementada nesta entrega.

**Proxima acao:** Registrar DESK-03D, revisar diff, realizar commit/merge e confirmar integração pelo Git. Próximo incremento proposto DESK-03E: conectividade e DNS somente leitura, com limites explícitos. DESK-04 antes de operações privilegiadas; SVC/SEC conforme ADR-0006; FND-03E adiada; publicação condicionada à licença e confiança.
<!-- /validacao:DESK-03D -->

<!-- validacao:DESK-03E -->
## Validacao registrada — DESK-03E

**Data:** 2026-12-01  
**Estado:** Validação técnica aprovada e homologação funcional local 13/13 com Restricted e Smart App Control desativado; evidência pré-commit  
**Branch e base antes do commit:** feature/desk-03e-rede / d2caf97776027b42daf33f265185f652912e21d8  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Validação UTC 2026-12-01T13:58:30.127820+00:00: 18/18 etapas aprovadas; 325 testes (191 PowerShell, 84 Python, 50 C#); build PowerShell 3093 linhas, PSCheck, PS5.1 e parser aprovados; build desktop 0 erros e 0 avisos. Dez novos testes C# de rede e quarenta anteriores aprovados.
- SHA-256 técnico 3950a79ff5209098d7895bf839015547eb17e91bf5745e33c62cc2c2446df85f; entradas antes/depois 8336fb5774e992be34877db3927de96701fbdad3c392db832f029adddc036a60. Contexto UTC 2026-12-01T13:58:37.562941+00:00 confirma branch, HEAD e igualdade das impressões digitais; cópia reconstruída corresponde aos hashes técnico e de entradas.
- SHA-256 StationCare.ps1 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável d7b9432db09aa25d295eb7882100dd6202a98403e0b89b313d779867ec0fb044; pacote desktop 4a5417c50c0161b7de6e0bf4175b7707d07067691efcb3939172afb988a0054d. Hashes não comprovam assinatura ou confiança.
- Verificações funcionais 01 a 04 confirmadas pelo mantenedor: abertura sem elevação com Restricted e Smart App Control desativado; visão geral real preservada; onze regras anteriores disponíveis; quatorze regras no total.
- Verificações 05 a 07 confirmadas: NET-002 presença de IPv4 não APIPA, NET-003 presença de gateway IPv4 e NET-004 presença de servidores DNS apresentadas corretamente.
- Verificações 08 a 10 confirmadas: classificações e recomendações coerentes, configuração de rede diferenciada de conectividade efetiva, desconhecidos não classificados como saudáveis.
- Verificações 11 a 13 confirmadas: nenhuma remediação real disponível, funcionamento sem internet e fechamento sem erros. Aceite manual posterior ao relatório automatizado, que mantém homologacao_funcional nao executada.
- Build desktop passou a orientar fechamento do aplicativo diante de PermissionError, sem encerrar processos ou alterar permissões. Não houve nova homologação manual do bloqueio do executável.

**Pendencias e limites:**

- Confirmar integração à main; DESK-03 não está completa, diagnóstico avançado e IPC permanecem pendentes.
- Configurações podem pertencer a interfaces diferentes; IPv6 exclusivo pode ser intencional. Sem ping, teste de gateway, resolução DNS ou conectividade externa; futuros testes ativos somente com destinos autorizados.
- Sem índice global, histórico/tendências, serviço Windows ou remediações reais. DESK-04 antes de habilitar ações privilegiadas.
- Homologação com Smart App Control ativado em SEC-01F e pacote confiável, AppLocker/WDAC e versões Windows suportadas pendentes; não exigir desativação de proteções como requisito do produto.
- FND-03E adiada; backup/rollback reais não homologados. SVC e SEC planejados; licença/autorização, nome, elegibilidade SignPath e assinatura pendentes. Manter privado; sem release oficial.

**Proxima acao:** Registrar DESK-03E, revisar diff, realizar commit/merge e confirmar integração pelo Git. Próximo incremento proposto DESK-04: segurança e separação de privilégios, começar pelo desenho de fronteiras e contratos sem habilitar ações privilegiadas. Testes ativos de rede com destinos autorizados permanecem pendentes; SVC/SEC conforme ADR-0006; FND-03E adiada; publicação condicionada à licença e confiança.
<!-- /validacao:DESK-03E -->

<!-- validacao:DESK-04A -->
## Validacao registrada — DESK-04A

**Data:** 2026-12-01  
**Estado:** Validação técnica aprovada, revisão documental aceita e regressão funcional breve confirmada (5/5 critérios); evidência pré-commit  
**Branch e base antes do commit:** feature/desk-04a-arquitetura-seguranca / bb7120b41c75a7b3163c15b697a368318fde7277  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Validação UTC 2026-12-01T14:13:01.503479+00:00: 18/18 etapas aprovadas; 326 testes (191 PowerShell, 85 Python e 50 C#); build PowerShell 3093 linhas, PSCheck, PS5.1 e parser aprovados; compilação desktop com 0 erros e 0 avisos.
- SHA-256 técnico b7b4553cc96824b5251170f2d486c99f95ba7fce18369a0ac724b6c6a3e031b8; entradas antes/depois 2b31ebc854bd306deb6aeed85a692591bf94b138b672623d4bdd2e5b9c95f13b; contexto UTC 2026-12-01T14:13:02.033043+00:00 confirma branch, HEAD e impressões digitais. Cópia reconstruída corresponde aos hashes técnico e de entradas.
- SHA-256 StationCare.ps1 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável 8b6081a812194510c573d38d34bf18607a9e08988ca4b3b7deec1096bfde02db; pacote desktop c579733a439481b9ca7de168b635e9f943531fc307363375e41746163d5f4ccd. Hashes registrados no relatório Windows; não comprovam assinatura ou confiança.
- Revisão 1/5 confirmada: mantenedor concorda com a separação entre Desktop, Core, Service e Broker.
- Revisão 2/5 confirmada: mantenedor concorda com autenticação mútua, ACLs, isolamento de sessão e bloqueio de comandos arbitrários.
- Revisão 3/5 confirmada: mantenedor concorda com autorização, auditoria, cancelamento e proteção dos dados.
- Revisão 4/5 confirmada: mantenedor concorda com as etapas de segurança e restrições do roadmap.
- Revisão 5/5 confirmada: aplicativo abre normalmente e mantém as 14 regras anteriores. Trata-se de regressão funcional breve, não de nova homologação integral ou dinâmica de segurança.
- ADR-0007 e índice atualizados para refletir aceite documental; estado da tarefa-pai atualizado. Nenhum código de execução alterado; mudanças técnicas restritas ao gerador de contexto e teste correspondente.

**Pendencias e limites:**

- Confirmar integração à main; DESK-04A não encerra DESK-04. DESK-04B a E ainda pendentes; contrato, transporte, identidade e autorização não homologados dinamicamente.
- Sem serviço Windows, broker, IPC real, ações privilegiadas ou remediações reais. Validar APIs, identidade, ACL, bootstrap e testes negativos antes de habilitar transporte ou operações.
- FND-03E adiada; backup e rollback reais pendentes em estação reserva isolada e autorizada. Testes ativos de rede, diagnóstico avançado, histórico e índice global pendentes.
- SVC e SEC planejados; Smart App Control ativado, assinatura, WDAC/AppLocker, licença/autorização, nome e elegibilidade SignPath pendentes. Não exigir desativação de controles; manter projeto privado e sem release oficial.

**Proxima acao:** Registrar DESK-04A, revisar diff, realizar commit/merge e confirmar integração pelo Git. DESK-04B: contrato versionado e framing em memória, mensagens tipadas, limites e testes negativos; somente leitura simulada, sem transporte real. DESK-04C a E, SVC, SEC e demais gates Foundation permanecem pendentes.
<!-- /validacao:DESK-04A -->

<!-- validacao:DESK-04B -->
## Validacao registrada — DESK-04B

**Data:** 2026-12-01  
**Estado:** Validação técnica aprovada e revisão documental e regressão funcional confirmadas (6/6 critérios); evidência pré-commit  
**Branch e base antes do commit:** feature/desk-04b-contrato-ipc / ec9db031fd61f4907f2269012fe8ef345b6dc340  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Validação UTC 2026-12-01T14:59:48.319940+00:00: 18/18 etapas aprovadas; 339 testes (191 PowerShell, 88 Python, 60 C#); build PowerShell 3093 linhas, PSCheck, PS5.1 e parser aprovados; compilação desktop com 0 erros e 0 avisos.
- SHA-256 técnico abf3e0444eab226428611cab75581d0b8a1935c79d55683baa5edcb843c6c2c8; entradas antes/depois d169260d6a19277a65ab596aabeaf5871ea6213b62c45722699080d879a9441a; contexto UTC 2026-12-01T14:59:52.769474+00:00 confirma branch, HEAD e impressão digital. Cópia local reconstruída corresponde aos hashes técnico e de entradas.
- SHA-256 StationCare.ps1 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável 6a3921b072116d433826125cc02fb273da939d3004322c7f87b41fff9ef3bfca; pacote desktop 47d13878926164c378266e0218dc7033349a03f853384844b16c6abe1209676a. Hashes do executável e pacote declarados no relatório Windows, não comprovam assinatura ou confiança.
- Dez novos testes IPC aprovados: versão e framing; resposta simulada correlacionada; versões inválidas; operações e parâmetros desconhecidos; duplicidade e IDs não canônicos; truncamento, concatenação e limites; UTF-8 e JSON inválidos; separação request/response e status fechado; correlação e simulação; cancelamento.
- Revisão 1/6 confirmada pelo mantenedor: Concordo com o contrato IPC versionado e as mensagens tipadas.
- Revisão 2/6 confirmada pelo mantenedor: Concordo com os limites de tamanho e a rejeição de mensagens inválidas.
- Revisão 3/6 confirmada pelo mantenedor: Concordo com a restrição atual à comunicação simulada, sem operações privilegiadas.
- Revisão 4/6 confirmada pelo mantenedor: Aplicativo abre normalmente, sem elevação administrativa.
- Revisão 5/6 confirmada pelo mantenedor: As 14 regras nativas de diagnóstico permanecem disponíveis.
- Revisão 6/6 confirmada pelo mantenedor: Aplicativo fecha sem erros.
- Contrato aceito documentalmente, regressão breve confirmada; nenhuma homologação dinâmica de transporte ou privilégios.

**Pendencias e limites:**

- Confirmar integração à main; DESK-04B não encerra DESK-04. DESK-04C a E pendentes: transporte local, identidade, ACL, sessão, autorização, replay, revogação, auditoria e limites operacionais.
- Sem serviço Windows, broker, IPC real, operações privilegiadas ou remediação real; contrato não autentica remetentes nem retorna dados reais de diagnóstico.
- FND-03E adiada; backup e rollback reais pendentes em estação reserva isolada e autorizada. Testes ativos de rede, histórico e índice global pendentes.
- SVC e SEC planejados; Smart App Control ativado, assinatura, WDAC/AppLocker, licença/autorização, nome e elegibilidade SignPath pendentes. Manter projeto privado e sem release oficial.

**Proxima acao:** Registrar DESK-04B, revisar diff, realizar commit e merge e confirmar integração pelo Git. DESK-04C: protótipo local de leitura, identidade mútua, ACL, isolamento de sessão e testes negativos, conforme ADR-0007; sem operações privilegiadas reais. DESK-04D/E, SVC, SEC e gates Foundation permanecem pendentes.
<!-- /validacao:DESK-04B -->

<!-- validacao:DESK-04C1 -->
## Validacao registrada — DESK-04C1

**Data:** 2026-12-01  
**Estado:** Validação técnica aprovada e revisão documental e regressão funcional confirmadas (7/7 critérios); evidência pré-commit  
**Branch e base antes do commit:** feature/desk-04c1-identidade-framing / ae93656f8cebe744cf1006122ba749eaaa7ce028  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Validação UTC 2026-12-01T15:17:16.417277+00:00: 18/18 etapas aprovadas; 352 testes (191 PowerShell, 91 Python, 70 C#); build PowerShell 3093 linhas, PSCheck, PS5.1 e parser aprovados; compilação desktop com 0 erros e 0 avisos.
- SHA-256 técnico 9f2d64871e7cce056e0e5cee2f8aab2001a1c99dd642cf96ec5b0e35ef6c58ef; entradas antes/depois b36be8730ae0042ec73b4834bb18372074a1ebbc1bac5e61f108cd3520f4a224; contexto UTC 2026-12-01T15:17:26.703612+00:00 confirma branch, HEAD e impressão digital. Cópia reconstruída corresponde aos hashes após reproduzir CRLF dos três novos arquivos C#.
- SHA-256 StationCare.ps1 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável 3d49151532a8f04a8769d2868ea80379b589a15ede96d054dadc7180caa63a29; pacote desktop 179ee14217d13cb7fa54ddc0114c3284b1bdb431ce09aa463ba420525d034e25. Hashes do executável e pacote declarados no relatório Windows, não comprovam assinatura ou confiança.
- Dez novos testes C# aprovados: identidade mútua e direção; usuário/logon/sessão divergentes; processo e instância sintética; evidência ausente; expectativas inválidas; fragmentação e frames consecutivos; comprimento antes da leitura de payload; truncamento/direção; escrita e correlação; cancelamento. Três novos testes Python aprovados no conjunto de 91.
- Revisão 1/7 confirmada pelo mantenedor: Concordo com a política de validação de identidade em laboratório.
- Revisão 2/7 confirmada pelo mantenedor: Concordo com o bloqueio de identidades ausentes ou divergentes.
- Revisão 3/7 confirmada pelo mantenedor: Concordo com os limites de tamanho, tempo e cancelamento das mensagens.
- Revisão 4/7 confirmada pelo mantenedor: Compreendo que a autenticação ainda é simulada, sem Named Pipes reais.
- Revisão 5/7 confirmada pelo mantenedor: Aplicativo abre normalmente, sem elevação administrativa.
- Revisão 6/7 confirmada pelo mantenedor: As 14 regras nativas de diagnóstico permanecem disponíveis.
- Revisão 7/7 confirmada pelo mantenedor: Aplicativo fecha sem erros.
- Revisão documental e regressão breve confirmadas; não constitui autenticação efetiva ou homologação de transporte.

**Pendencias e limites:**

- Confirmar integração à main; DESK-04C1 não encerra DESK-04C nem DESK-04. DESK-04C2, D e E pendentes: transporte local, identidade Windows, DACL, rejeição remota, sessão, autorização, replay, revogação, auditoria e limites operacionais.
- Prazo de cinco segundos cooperativo por chamada; não comprova interrupção de stream que ignore cancelamento. Ausência de pipe, serviço, broker, identidade real, operações privilegiadas e remediação.
- FND-03E adiada; backup e rollback reais pendentes em estação reserva isolada e autorizada. Testes ativos de rede, histórico e índice global pendentes.
- SVC e SEC planejados; Smart App Control ativado, assinatura, WDAC/AppLocker, licença/autorização, nome e elegibilidade SignPath pendentes. Manter projeto privado e sem release oficial.

**Proxima acao:** Registrar DESK-04C1, revisar diff, realizar commit e merge e confirmar integração pelo Git. DESK-04C2: protótipo local de leitura em laboratório, transporte Named Pipe, identidade mútua comprovada pelo SO, ACL, rejeição remota e isolamento de sessão; subdividir se necessário. Nenhuma operação privilegiada real. DESK-04D/E, SVC, SEC e gates Foundation permanecem pendentes.
<!-- /validacao:DESK-04C1 -->

<!-- validacao:DESK-04C2A -->
## Validacao registrada — DESK-04C2A

**Data:** 2026-12-01  
**Estado:** Validação técnica aprovada e revisão documental e regressão funcional confirmadas (7/7 critérios); evidência pré-commit  
**Branch e base antes do commit:** feature/desk-04c2a-transporte-ipc / c73c21f5ea4571508ff9832dd00417d3a8e2e90b  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Validação UTC 2026-12-01T16:45:53.694860+00:00: 18/18 etapas aprovadas; 365 testes (191 PowerShell, 94 Python, 80 C#); build PowerShell 3093 linhas, PSCheck, PS5.1 e parser aprovados; compilação desktop com 0 erros e 0 avisos.
- SHA-256 técnico 93984b9c4740711b08c0587c895a74166fc4f863d329e32df9678dfe30af9cf4; entradas antes/depois 94b5da65da80280bf90f6a04ecd5b98757d174138e4d2612b2c5c312ef042543; contexto UTC 2026-12-01T16:45:59.471060+00:00 confirma branch, HEAD e impressão digital. Cópia reconstruída corresponde exatamente aos dois hashes.
- SHA-256 StationCare.ps1 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável da7e2dd4ae7c3153630143c663378d1b52d9b3bc071292627fe8347e323d6c48; pacote desktop 62cbc8efd0d0303b23d0d392b7bdc0fd9f83138fbdd5b7dd6419d2d2c89f1015. Hashes do executável e pacote declarados no relatório Windows, não comprovam assinatura ou confiança.
- Dez novos testes C# aprovados: token real não elevado com sessão não zero e SID de logon; colisão da primeira instância; negação de GENERIC_WRITE; handles locais e PIDs; round-trip simulado por pipe real; comprimento excessivo; truncamento após desconexão; correlação incorreta; cancelamento de conexão e leitura. Três novos testes Python aprovados no conjunto de 94.
- Revisão 1/7 confirmada pelo mantenedor: Concordo com a utilização de Named Pipes locais para comunicação IPC.
- Revisão 2/7 confirmada pelo mantenedor: Concordo com as restrições de acesso e permissões implementadas no laboratório.
- Revisão 3/7 confirmada pelo mantenedor: Concordo com os mecanismos de validação, cancelamento e rejeição de mensagens inválidas.
- Revisão 4/7 confirmada pelo mantenedor: Compreendo que os testes atuais utilizam o mesmo processo, sem autenticação completa entre processos distintos.
- Revisão 5/7 confirmada pelo mantenedor: Aplicativo abre normalmente, sem elevação administrativa.
- Revisão 6/7 confirmada pelo mantenedor: As 14 regras nativas de diagnóstico permanecem disponíveis.
- Revisão 7/7 confirmada pelo mantenedor: Aplicativo fecha sem erros.
- Revisão documental e regressão breve confirmadas; não constituem autenticação entre processos distintos ou homologação de transporte de produção.

**Pendencias e limites:**

- Confirmar integração à main; DESK-04C2A não encerra DESK-04C2, DESK-04C ou DESK-04. C2B pendente: bootstrap, identidade mútua vinculada ao SO, token/instância, testes de acesso de outros usuários, sessões e clientes remotos e impostores.
- PIPE_REJECT_REMOTE_CLIENTS configurado, não houve tentativa remota. DACL de logon e PIDs do próprio processo não comprovam integridade de binário, tipo de logon interativo ou isolamento efetivo entre processos/sessões. Prazos cooperativos por chamada; sem garantia de tempo total de sessão.
- DESK-04D/E: autorização, replay, revogação, auditoria, concorrência e limites operacionais. Sem serviço, broker, transporte de produção, operações privilegiadas ou remediação.
- FND-03E adiada; backup e rollback reais pendentes em estação reserva isolada e autorizada. Testes ativos de rede, histórico e índice global pendentes.
- SVC e SEC planejados; Smart App Control ativado, assinatura, WDAC/AppLocker, licença/autorização, nome e elegibilidade SignPath pendentes. Manter projeto privado e sem release oficial.

**Proxima acao:** Registrar DESK-04C2A, revisar diff, realizar commit e merge e confirmar integração pelo Git. DESK-04C2B: identidade Windows entre processos distintos, bootstrap confiável, vínculo ao token e à instância, isolamento e testes negativos em laboratório autorizado. DESK-04D/E, SVC, SEC e gates Foundation permanecem pendentes. Nenhuma operação privilegiada real.
<!-- /validacao:DESK-04C2A -->

<!-- validacao:DESK-04C3 -->
## Validacao registrada — DESK-04C3

**Data:** 2026-12-01  
**Estado:** Validação técnica aprovada, matriz manual e regressão confirmadas pelo mantenedor (8/8 critérios); evidência pré-commit, sem homologação de produção  
**Branch e base antes do commit:** feature/desk-04c3-isolamento-ipc / ed91cf57839f0015625fb7802ecce554d48713ab  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório Windows UTC 2026-12-01T17:22:49.438360+00:00: 18/18 etapas aprovadas; 382 testes (191 PowerShell, 100 Python, 91 C#), compilação desktop sem erros e avisos.
- SHA-256 técnico eb89c1aabefeb382809ca6d537bcc279f457f56bfdb37bb2ed1d01975fe4dc27; entradas antes/depois d94061771907cef723b2b87cfc136faccef54541ea3084742329a9e0ffbfb235; contexto de 17:23:17 UTC confirma branch, HEAD e impressões digitais. Cópia reconstruída corresponde aos hashes.
- SHA-256 StationCare.ps1 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável 0f592d72ba7bfb287b1b1c006c7dcc8881006a481a2325146c7fd327260aec9d; pacote fb0b598afd1f0cc9e06a6136c47c765f658a2d84653840a5bbfdf7901efaaf9e. Hashes Windows declarados, não prova de assinatura.
- ISO-01: mantenedor confirmou LAB_ACCESS_OPENED e LAB_CONNECTION_OBSERVED em processos separados do mesmo logon.
- ISO-06 e ISO-07: testes Windows aprovados, impostores reais rejeitados antes do processamento de aplicação. Terceiro teste C# restringe alvo; três novos testes Python no conjunto de 100.
- Aceite 1/8: ISO-02 a ISO-05 retornaram LAB_ACCESS_DENIED 5, sem timeout.
- Aceite 2/8: controles positivos no mesmo pipe funcionaram após cada tentativa negativa.
- Aceite 3/8: diferenças de usuário, logon, sessão e computador verificadas conforme cada cenário.
- Aceite 4/8: nenhuma política ou proteção Windows alterada para viabilizar os testes.
- Aceite 5/8: SentinelCore abriu normalmente, sem elevação administrativa.
- Aceite 6/8: 14 regras de diagnóstico disponíveis.
- Aceite 7/8: aplicativo fechou normalmente.
- Aceite 8/8: mantenedor concorda com requisitos documentados e limites de segurança.
- ISO-02/03/04: acesso negado 5, diferença de identidade prevista e controle positivo confirmados. ISO-05: acesso remoto negado 5 e controle local positivo, sem evidência específica da camada de bloqueio. Nenhum identificador bruto registrado.
- Visão de produto: complemento ao Defender, diagnóstico detalhado de atualidade e futura Central de Soluções Rápidas. Nenhuma nova funcionalidade real implementada.

**Pendencias e limites:**

- ISO-05: comprovação isolada da camada de rejeição remota permanece pendente; recusa observada não comprova isoladamente PIPE_REJECT_REMOTE_CLIENTS. ISO-08: bootstrap e confiança de binário, instalação, ACL e serviço em sessão 0 pendentes. Gate DESK-04C/04C2 e produção aberto.
- DESK-04D/E: autorização, replay, revogação, auditoria, concorrência e limites; somente simulador enquanto gates aplicáveis não atendidos.
- FND-03E adiada, backup e rollback reais pendentes em estação reserva autorizada e isolada. FND-05 a 10, testes ativos e demais gates aplicáveis pendentes.
- Defender detalhado e Soluções Rápidas são requisitos planejados, não funções entregues. Sem desativar proteções, exclusões automáticas ou ações sem autorização.
- SVC/SEC, SAC ativado, assinatura, WDAC/AppLocker, licença/autorização, nome e elegibilidade SignPath pendentes. Projeto privado, sem release oficial.

**Proxima acao:** Registrar aceite, revisar diff, integrar à main e confirmar pelo Git. DESK-04D: política de autorização e catálogo fechado em simulador, sem transporte de produção ou operação real. Preservar requisitos do Defender e Soluções Rápidas e gates Foundation, SVC e SEC.
<!-- /validacao:DESK-04C3 -->

<!-- validacao:DESK-04D -->
## Validacao registrada — DESK-04D

**Data:** 2026-12-01  
**Estado:** Validação técnica aprovada e revisão/regressão confirmadas pelo mantenedor (7/7 critérios); simulação apenas, evidência pré-commit  
**Branch e base antes do commit:** feature/desk-04d-autorizacao / f123fdb369f376f935e251f85fe997bd6569d5a4  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório Windows de 2026-12-01T18:07:54.403933+00:00: 18 etapas aprovadas, 397 testes (191 PowerShell, 103 Python, 103 C#); compilação desktop 0 erros e 0 avisos.
- SHA-256 técnico: ea9dffde2731bc4547ae1cedba512eec3b8fe4b94aa43a96b17b34d5279d64ca; entradas antes/depois: 440036aa9e1616603c6afc525d813c5a806a989d9a2832a0afff12206d60241d; 18 arquivos alterados, branch e HEAD correspondentes ao contexto.
- SHA-256 StationCare.ps1: 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; desktop: 872d7dfede6b9856a631c8d6a3bf7a0933f6b6084a7112ac688db28af5fd9287; pacote desktop: 78665fdca0ae263ec6233329d93f81fe056de093dbfa6de084fa8ab218e2456b.
- 12 testes C# de autorização simulada e 3 novos testes Python aprovados; catálogo fechado, negação padrão, vínculo, validade, revogação, cancelamento, consumo único, concorrência e limite do registro.
- Mantenedor confirmou abertura normal sem elevação.
- Mantenedor confirmou disponibilidade das 14 regras de diagnóstico.
- Mantenedor confirmou que nenhuma senha administrativa foi solicitada.
- Mantenedor confirmou que nenhuma operação real foi executada.
- Mantenedor confirmou fechamento normal do aplicativo.
- Mantenedor aceitou arquitetura de elevação administrativa sob demanda.
- Mantenedor aceitou adiamento dos testes reais do spooler.

**Pendencias e limites:**

- Não há UAC real, autenticação Windows de autorizador/executor, validação de grupo TI, integração de IPC, serviço, broker ou autorização de produção.
- Spooler real adiado pelo mantenedor; atualização real do Defender não homologada. Não desativar proteções nem criar exclusões.
- Replay entre reinícios/instâncias, relógio confiável, persistência protegida, auditoria e confiança de implantação (ISO-08) permanecem pendentes. A camada específica da rejeição remota não foi isoladamente comprovada.
- FND-03E, gates Foundation, SEC, licença/autorização de redistribuição e homologação isolada permanecem pendentes.

**Proxima acao:** Registrar aceite, revisar diff, integrar à main e confirmar pelo Git. DESK-04E: auditoria, limites e testes negativos em simulador; prototipação visual após DESK-04E, sem antecipar operações reais.
<!-- /validacao:DESK-04D -->

<!-- validacao:DESK-04E -->
## Validacao registrada — DESK-04E

**Data:** 2026-12-01  
**Estado:** Validação técnica aprovada e seis critérios técnicos confirmados; início do design não confirmado (item de planejamento); simulação apenas, evidência pré-commit  
**Branch e base antes do commit:** feature/desk-04e-auditoria / aacbbaac4ffdeb779acc974ea79bb7f2c08c6a1d  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório Windows de 2026-12-01T18:18:39.202817+00:00: 18 etapas aprovadas, 410 testes (191 PowerShell, 106 Python, 113 C#), compilação desktop 0 erros e 0 avisos.
- SHA-256 técnico: 8805c513253684f8d5dd26372e05694f642b9e4a4da62dbd625c460e054b87f0; entradas antes/depois: a906cdc93d7b11ead8da7a5b120108b7667375163b3bccd8852df100ed3b3140; 18 arquivos alterados; branch e HEAD correspondentes ao contexto.
- SHA-256 StationCare.ps1: 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; desktop: e78ef22e87e8ee65d2b90b30ff483d5d1977680df7f6cfa97896a51998b2421a; pacote desktop: 752def017e149b5e559533ea0903476111a6c75b6c9b75ecf610d83259daddaa.
- 10 novos testes C# e 3 Python aprovados: correlação, recusa, revogação, expiração e cancelamento, minimização, desconexão, sequência, concorrência e saturação.
- Mantenedor confirmou abertura normal sem elevação administrativa.
- Mantenedor confirmou disponibilidade das 14 regras de diagnóstico.
- Mantenedor confirmou que nenhuma senha administrativa foi solicitada.
- Mantenedor confirmou que nenhuma operação real foi executada.
- Mantenedor confirmou fechamento normal.
- Mantenedor aceitou os limites atuais da auditoria simulada.

**Pendencias e limites:**

- Sétimo item do checklist (iniciar prototipação visual após encerramento) não confirmado; não interpretar como aceite nem rejeição definitiva.
- Sem persistência protegida, relógio confiável, integração IPC de produção, serviço, broker, UAC real ou autorização de produção.
- Spooler real adiado, atualização real do Defender não homologada; não alterar proteções. ISO-08, FND-03E, Foundation e SEC permanecem pendentes.
- Licença/autorização de redistribuição e homologação em laboratório isolado pendentes.

**Proxima acao:** Registrar aceite, revisar diff e integrar à main. Definir com o mantenedor a próxima entrega funcional ou a prototipação visual; início do design ainda não confirmado. Nenhuma operação real autorizada.
<!-- /validacao:DESK-04E -->

<!-- validacao:DESK-06B1 -->
## Validacao registrada — DESK-06B1

**Data:** 2026-12-01
**Estado:** Validação técnica aprovada no Windows e 15 critérios funcionais confirmados pelo mantenedor; leitura apenas; evidência pré-commit
**Branch e base antes do commit:** feature/desk-06b1-layout / 7460e28664bd035f00610db895fa310576377dea
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Validação consolidada de 01/12/2026 às 19:48:30 UTC: 416 testes (191 PowerShell, 112
Python, 113 C#), 18 etapas aprovadas; build desktop sem erros ou avisos.
- SHA-256 técnico 698dd09bef8e08983908eb8b86e8a32506ae141c3c326df50a9aee5c9d2b4917; contexto posterior confirmou igualdade das impressões digitais técnicas, do executável e do pacote desktop.
- Homologação 01/15: Aplicativo abre normalmente, sem solicitar UAC.
- Homologação 02/15: Layout V5 é carregado corretamente.
- Homologação 03/15: Menu lateral e navegação funcionam.
- Homologação 04/15: Cards, ícones, cores e tipografia aparecem corretamente.
- Homologação 05/15: Informações reais da estação são exibidas.
- Homologação 06/15: As 14 regras nativas de diagnóstico continuam disponíveis.
- Homologação 07/15: Redimensionamento e maximização da janela funcionam.
- Homologação 08/15: Funcionalidades administrativas ainda não implementadas permanecem inativas.
- Homologação 09/15: Nenhum erro visual, travamento ou tela em branco.
- Homologação 10/15: Aplicativo fecha e reabre normalmente.
- Homologação 11/15: As seis telas e seus respectivos filtros funcionam.
- Homologação 12/15: Alternância entre tema claro e escuro funciona.
- Homologação 13/15: Modos Completo, Equilibrado e Desempenho funcionam.
- Homologação 14/15: Dados desconhecidos são identificados corretamente, sem inventar um índice global de saúde.
- Homologação 15/15: Histórico e funcionalidades futuras do Defender estão sinalizados como indisponíveis ou planejados.

**Pendencias e limites:**

- Integração à main e revisão final documental pendentes.
- Preferências por sessão; desempenho e minimização WPF não homologados especificamente.
- Sem serviço, broker, IPC de produção, persistência protegida, histórico real, novas permissões, remediação real ou assinatura de distribuição.
- ISO-08, camada de rejeição remota, confiança de implantação, Foundation restante (FND-03E adiada), SVC, SEC, licença e publicação continuam condicionados aos gates aplicáveis.
- Validação com Smart App Control ativado não comprovada; nenhum resultado de release ou distribuição declarado.

**Proxima acao:** Revisar registro e diff, atualizar CHANGELOG e resumos documentais vigentes, realizar commit e merge e confirmar integração pelo Git. Retomar DESK-05 em incrementos revisáveis, preservando gates Foundation e de segurança, sem antecipar remediação real. Acabamento DESK-06C e distribuição DESK-07 permanecem pendentes.
<!-- /validacao:DESK-06B1 -->

<!-- validacao:DOC-03A -->
## Validacao registrada — DOC-03A

**Data:** 2026-12-01
**Estado:** Validação técnica Windows aprovada e aceite do gerador 5/5 confirmado evidência pré-commit
**Branch e base antes do commit:** feature/doc-03a-contexto / 7fc36b21b2bf938a1ac8f2ac42478f3df34b73a4  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório validacao.json de 2026-12-01T20:12:27.265373+00:00: 419 testes (191 PowerShell, 115 Python e 113 C#), 18 etapas aprovadas, build sem erros ou avisos.
- SHA-256 técnico: 2ae9c3be27f3d2acd62f095645ea80151b89303a08888d74403c80e69ea2fcfa; entradas antes/depois iguais e três arquivos modificados.
- Contexto anterior à validação reconheceu DESK-06B1 no merge 7fc36b2 e o manifesto histórico 15/15; mantenedor confirmou nova geração e os cinco critérios abaixo.
- Binários desktop recompilados apresentam hashes diferentes da validação anterior; não houve alteração de fontes de runtime nos três arquivos registrados.
- Bypass limitado ao processo conforme relatório; nenhuma nova homologação visual do aplicativo registrada.
- Homologação 01/05: DESK-06B1 reconhecida corretamente no histórico de integrações.
- Homologação 02/05: Integrações anteriores continuam sendo reconhecidas.
- Homologação 03/05: Homologação histórica de 15/15 critérios identificada no manifesto.
- Homologação 04/05: Validação técnica e homologação documental apresentadas separadamente.
- Homologação 05/05: Nova validação técnica aprovada e impressão digital correspondente.

**Pendencias e limites:**

- Integração DOC-03A à main pendente; confirmação pós-merge necessária.
- Reconhecimento por convenção de mensagem de merge não comprova aceite; manifestos antigos podem exigir consulta manual.
- DESK-05, Foundation, SVC, SEC, licença e gates de remediação real permanecem pendentes.

**Proxima acao:** Revisar documentação e diff, integrar DOC-03A à main e confirmar contexto regenerado. Retomar planejamento DESK-05 sem habilitar remediação real.
<!-- /validacao:DOC-03A -->

<!-- validacao:DESK-05B1 -->
## Validacao registrada — DESK-05B1

**Data:** 2026-12-01
**Estado:** Validação técnica Windows aprovada e homologação funcional 15/15 confirmada; evidência pré-commit
**Branch e base antes do commit:** feature/desk-05b1-inventario-hardware / f69e192a7a9ace642b6fbe1e518a64948bb9098d
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório validacao.json de 2026-12-01T21:30:22.773639+00:00: 432 testes (191 PowerShell, 118 Python, 123 C#), 18 etapas aprovadas, build desktop sem erros ou avisos.
- SHA-256 técnico: f07abd86e02e386a8d30e432dbe447ccc5f18fd085bb5d1b5c56d369f0772403; entradas antes/depois iguais: 9f41b02775acab9638bdb204d2f05af1f61b691f45057f2fa62fe4e991392f00.
- SHA-256 StationCare.ps1: 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável desktop: f88a32dbb50e2bdc2243bf52d8934231a48d90950a7167d067cfbf00492b9e0d; pacote desktop: 09bf5fd2a240990256bd686e3bf8d2d037939cbbfc98493453e1b0b60aba6399.
- Primeira execução 21:26 UTC: 17/18 etapas aprovadas; 123 testes C# passaram individualmente, mas o contrato de saída do validador rejeitou o novo conjunto. Correção acrescentou reconhecimento explícito e um teste Python; nova execução aprovada, hashes desktop e pacote iguais aos da primeira execução.
- Dez fixtures C# de hardware aprovadas; duas verificações Python de integração e um teste de regressão do validador adicionados. Bypass restrito ao processo conforme relatório.
- Mantenedor confirmou explicitamente os 15 critérios abaixo; a evidência funcional é declarada pelo mantenedor, separada do relatório técnico. Print mostra Dashboard V5 e coleta parcial de 13/14 condições conhecidas; não comprova todos os dados do inventário isoladamente.
- Homologação 01/15: Aplicativo inicia sem elevação e sem solicitar UAC.
- Homologação 02/15: Fabricante e modelo correspondem ao equipamento.
- Homologação 03/15: Número de série corresponde ao informado pela BIOS.
- Homologação 04/15: Modelo do processador está correto.
- Homologação 05/15: Quantidade de núcleos físicos e processadores lógicos está correta.
- Homologação 06/15: Capacidade de memória RAM está correta.
- Homologação 07/15: Volumes e respectivos tamanhos estão corretos.
- Homologação 08/15: Edição, versão, arquitetura e build do Windows estão corretos.
- Homologação 09/15: Informações da BIOS estão corretas.
- Homologação 10/15: Domínio ou grupo de trabalho está correto.
- Homologação 11/15: As 14 regras anteriores de diagnóstico continuam disponíveis.
- Homologação 12/15: Interface permanece responsiva durante a coleta.
- Homologação 13/15: Layout V5 permanece organizado, sem sobreposição ou cortes.
- Homologação 14/15: Fechamento e reabertura funcionam normalmente.
- Homologação 15/15: Operações administrativas permanecem indisponíveis.

**Pendencias e limites:**

- Integração DESK-05B1 à main pendente; confirmar integridade técnica após merge.
- Título da janela ainda indica DESK-06B1; ajuste cosmético adiado para próxima entrega funcional.
- Volumes fixos com letra, não discos físicos; RAM reportada pelos módulos pode diferir da utilizável; serial BIOS não garante identificação patrimonial única. Prazo cooperativo de coleta não garante interrupção imediata de chamada WMI.
- Sem nova persistência, exportação, transmissão externa ou operações administrativas. Não foram confirmadas individualmente todas as condições de falha WMI em estação real; fixtures cobrem falhas simuladas.
- Inventário de software, restante da paridade, FND-03E, ISO-08, SVC, SEC, confiança de distribuição, assinatura e licença permanecem pendentes; nenhuma release ou remediação real autorizada.

**Proxima acao:** Revisar documentos e diff, integrar DESK-05B1 à main e confirmar contexto pós-merge; iniciar DESK-05B2 inventário de software somente de leitura.
<!-- /validacao:DESK-05B1 -->

<!-- validacao:DESK-05B2 -->
## Validacao registrada — DESK-05B2

**Data:** 2026-12-02
**Estado:** Validação técnica Windows aprovada em 01/12/2026 e homologação funcional 17/17 confirmada em 02/12/2026; evidência pré-commit
**Branch e base antes do commit:** feature/desk-05b2-inventario-software / 02720fa73d0b3d47ac6fc9c5bdfbf83fe068c73d
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório validacao.json de 2026-12-01T21:45:32.188164+00:00: 445 testes (191 PowerShell, 121 Python, 133 C#), 18 etapas aprovadas, build desktop sem erros ou avisos.
- SHA-256 técnico: e4da56a5981b9cac037f38ce16187c243a23628b1aa23add9e52523b945b73fb; entradas antes/depois iguais: 19c807cede55215661097769252f5ea2f56eced0b626c8bf1a53fca30ed7cb62.
- SHA-256 StationCare.ps1: 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável desktop: 2cacc20508524a7d41084250ffc139b387267028c7f27ab517db9ea973b01da8; pacote desktop: e97b56bd4a33db355e8225e4a9262bbb6fa0b90680ef52f0c96d8a6c9c8aa303.
- Dez novos testes C# de software e três Python (layout e validador); contrato consolidado aprovado na primeira execução registrada da entrega. Bypass restrito ao processo conforme relatório.
- Aceite dos 17 critérios declarado pelo mantenedor em 02/12/2026, separado do relatório técnico de 01/12/2026. Não foi fornecido print específico do inventário de software. Paginação aprovada conforme critério condicional; não foi informado se havia mais de 50 registros.
- Homologação 01/17: Aplicativo inicia normalmente, sem solicitar UAC.
- Homologação 02/17: Inventário de software aparece no Dashboard.
- Homologação 03/17: Programas conhecidos da estação são identificados.
- Homologação 04/17: Nomes dos programas estão corretos.
- Homologação 05/17: Versões dos programas estão corretas, quando disponíveis.
- Homologação 06/17: Fabricantes são apresentados corretamente, quando disponíveis.
- Homologação 07/17: Datas de instalação são apresentadas quando disponíveis.
- Homologação 08/17: Origem dos registros é identificada corretamente.
- Homologação 09/17: Contagem de registros é coerente com a listagem.
- Homologação 10/17: Pesquisa por nome, versão e fabricante funciona.
- Homologação 11/17: Filtros por origem funcionam.
- Homologação 12/17: Paginação funciona, caso existam mais de 50 registros.
- Homologação 13/17: Inventário de hardware continua funcionando.
- Homologação 14/17: As 14 regras de diagnóstico permanecem disponíveis.
- Homologação 15/17: Interface permanece responsiva e sem erros visuais.
- Homologação 16/17: Operações administrativas continuam indisponíveis.
- Homologação 17/17: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração DESK-05B2 à main pendente; confirmar integridade técnica após merge.
- Título da janela ainda indica DESK-06B1; ajuste cosmético adiado. DOC-02A (automação de registro e CHANGELOG) adiada por decisão do mantenedor.
- Consulta Uninstall local da máquina e usuário atual; contagem de registros, não de instalações únicas. Não garante cobertura de Store, portáteis, outros perfis, componentes ocultos ou instalações sem registro; data registrada não garante a data original de instalação.
- Limite de 512 subchaves por fonte, até 1536 entradas, e espera de 20 segundos com cancelamento cooperativo; não garante interrupção imediata de chamada nativa. Falhas simuladas em fixtures não comprovam todos os cenários reais.
- Sem nova persistência, exportação, transmissão externa ou operações administrativas. DESK-05C e demais incrementos, FND-03E, ISO-08, SVC, SEC, confiança de distribuição, assinatura e licença permanecem pendentes; nenhuma release ou remediação real autorizada.

**Proxima acao:** Revisar documentos e diff, integrar DESK-05B2 à main e confirmar contexto pós-merge; iniciar DESK-05C diagnóstico complementar somente de leitura, após revisão dos requisitos e dependências.
<!-- /validacao:DESK-05B2 -->

<!-- validacao:DESK-05C1 -->
## Validacao registrada — DESK-05C1

**Data:** 2026-12-02\
**Estado:** Validação técnica Windows aprovada e homologação funcional 19/19 confirmada em 02/12/2026; evidência pré-commit\
**Branch e base antes do commit:** feature/desk-05c1-eventos-windows / 8fefba721357f4ff3b0dd7cbcb2ad7b5b3f807db\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório validacao.json de 2026-12-02T14:24:41.012821+00:00: 458 testes (191 PowerShell, 124 Python, 143 C#), 18 etapas aprovadas, build desktop sem erros ou avisos.
- SHA-256 técnico: 901b2862ce54bc2d589e09ac044ef77c6b05249f33a3ebd4b517ea689733a684; entradas antes/depois iguais: ad4e0d00dcb2153faeafc6a54bcc64f075a9b427080de160160a6d0888924537.
- SHA-256 StationCare.ps1: 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável desktop: e87c3386456c7d62fe414e7de39fa6c55b38bd4720bf85d65b2c9a48255577c1; pacote desktop: 6be11a6f1578c0021495ea87671216e08d0f702ebf3530f434f53dba2dce7863.
- Dez novos testes C# de eventos e três Python (layout e validador); contrato consolidado aprovado. Bypass restrito ao processo conforme relatório.
- Primeiros patches não aplicados por divergência em CHANGELOG; validação de 445 testes anterior correspondia à base DESK-05B2, não à nova entrega. Patch sincronizado com snapshot 8fefba7 aplicado; relatório de 458 testes registra 14 arquivos alterados/novos.
- Aceite dos 19 critérios declarado pelo mantenedor em 02/12/2026, separado do relatório técnico. Captura de tela da amostra de 02/12/2026 às 11:27:33 apresenta 120 eventos, página 1/5, Sistema parcial e Aplicativo consultado. A captura confirma a seção, filtros e metadados visíveis; demais verificações são declaradas pelo mantenedor.
- Homologação 01/19: Aplicativo inicia normalmente, sem solicitar UAC.
- Homologação 02/19: Seção Eventos do Windows aparece na tela Diagnóstico.
- Homologação 03/19: Eventos reais do canal Sistema são apresentados, quando existentes.
- Homologação 04/19: Eventos reais do canal Aplicativo são apresentados, quando existentes.
- Homologação 05/19: IDs e provedores dos eventos estão corretos.
- Homologação 06/19: Datas e horários dos eventos estão corretos.
- Homologação 07/19: Classificação entre críticos, erros e avisos está correta.
- Homologação 08/19: Eventos são ordenados do mais recente ao mais antigo.
- Homologação 09/19: Filtros por canal funcionam.
- Homologação 10/19: Filtros por severidade funcionam.
- Homologação 11/19: Filtros de 24 horas, 3 dias e 7 dias funcionam.
- Homologação 12/19: Paginação funciona, caso existam mais de 25 registros filtrados.
- Homologação 13/19: Orientações dos eventos conhecidos são coerentes, quando presentes.
- Homologação 14/19: Interface permanece responsiva durante a coleta.
- Homologação 15/19: Inventários de hardware e software continuam funcionando.
- Homologação 16/19: As 14 regras anteriores de diagnóstico permanecem disponíveis.
- Homologação 17/19: Operações administrativas continuam indisponíveis.
- Homologação 18/19: Layout V5 permanece organizado, sem erros visuais.
- Homologação 19/19: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração DESK-05C1 à main pendente; confirmar integridade técnica após merge.
- Amostra local dos últimos sete dias, níveis 1, 2 e 3, até 100 eventos por canal System/Application; truncamento ou falhas podem tornar a coleta parcial. Filtros locais não consultam todo o histórico; lista vazia não atesta saúde.
- Orientações são limitadas a combinações conhecidas de canal, provedor e ID; não comprovam causa raiz. Sem mensagens brutas, XML, dados internos, Security ou canais operacionais.
- Espera de até 20 segundos com cancelamento cooperativo, sem garantia de interrupção imediata da chamada nativa. Não há persistência, exportação nova ou transmissão externa.
- Título da janela ainda indica DESK-06B1; DOC-02A e ajuste cosmético adiados. Avisos de whitespace do patch exigem conferência integral antes do commit.
- DESK-05C2 e demais incrementos, FND-03E, ISO-08, SVC, SEC, assinatura, confiança de distribuição e licença permanecem pendentes; nenhuma release ou remediação real autorizada.

**Proxima acao:** Revisar documentos e diff, integrar DESK-05C1 à main e confirmar contexto pós-merge; iniciar DESK-05C2 inventário de programas de inicialização somente de leitura após revisão dos fontes e requisitos.
<!-- /validacao:DESK-05C1 -->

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

<!-- validacao:DESK-05C3 -->
## Validacao registrada — DESK-05C3

**Data:** 2026-12-02\
**Estado:** Validação técnica Windows aprovada e homologação funcional 26/26 confirmada em 02/12/2026; evidência pré-commit\
**Branch e base antes do commit:** feature/desk-05c3-diagnostico-rede / 4fd643a35a81fc07bb5fcb59bf950b770faf69a7\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório validacao.json de 2026-12-02T15:26:19.598601+00:00: 484 testes (191 PowerShell, 130 Python, 163 C#), 18 etapas aprovadas, build desktop sem erros ou avisos.
- SHA-256 técnico: 5acefca0d7db75e8693101adcb5a477f84502439a5c1f6025a7cbb4f9d694e95; entradas antes/depois iguais: 008bcc306c05bc621274e9559f1b029f083a15659db218c6a976d18f31cd3a33.
- SHA-256 StationCare.ps1: 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável desktop: 14b054decae1107d43c2587f12cdbe82480504a9d15c753c8489145ecc5f1760; pacote desktop: 7f209218ff0d3c88fb590953f05e1f45122e1c1a9d1d0a535a58e5259c3f6be2.
- Dez novos testes C# de rede e três Python (layout e validador); contrato consolidado aprovado. Bypass restrito ao processo conforme relatório. Dezessete arquivos alterados/novos; Git antes e depois idêntico no relatório.
- Aceite dos 26 critérios declarado pelo mantenedor em 02/12/2026, separado do relatório técnico; 25 inicialmente aprovados e fechamento/reabertura confirmado posteriormente. Sem capturas desta homologação. Critérios condicionais não provam ocorrência de todos os cenários; fechamento durante consulta ativa não foi confirmado separadamente.
- Homologação 01/26: Aplicativo inicia normalmente, sem solicitar UAC.
- Homologação 02/26: Nova seção de configuração de rede aparece na tela Diagnóstico.
- Homologação 03/26: Adaptadores de rede são identificados corretamente.
- Homologação 04/26: Tipos e estados dos adaptadores estão corretos.
- Homologação 05/26: Endereços IPv4 correspondem à configuração do Windows.
- Homologação 06/26: Endereços MAC estão corretos.
- Homologação 07/26: Estado do DHCP está correto, quando identificável.
- Homologação 08/26: Gateways correspondem à configuração do Windows.
- Homologação 09/26: Servidores DNS são apresentados corretamente.
- Homologação 10/26: Informações indisponíveis não são apresentadas como dados válidos.
- Homologação 11/26: Botão Testes ativos de rede está disponível.
- Homologação 12/26: Janela nativa abre normalmente.
- Homologação 13/26: Nenhum teste ativo é iniciado automaticamente ao abrir a janela.
- Homologação 14/26: Teste do gateway é iniciado somente mediante solicitação.
- Homologação 15/26: Quantidade de tentativas e respostas ICMP é coerente.
- Homologação 16/26: Latência e perda aparente de pacotes são apresentadas corretamente, quando mensuráveis.
- Homologação 17/26: Resolução de um nome DNS válido funciona.
- Homologação 18/26: Nome DNS inválido é rejeitado ou tratado adequadamente.
- Homologação 19/26: Interface permanece responsiva durante os testes.
- Homologação 20/26: Nenhuma configuração de rede é alterada pelos testes.
- Homologação 21/26: Inventários de hardware e software continuam funcionando.
- Homologação 22/26: Eventos e programas de inicialização continuam funcionando.
- Homologação 23/26: As 14 regras anteriores de diagnóstico permanecem disponíveis.
- Homologação 24/26: Operações administrativas continuam indisponíveis.
- Homologação 25/26: Layout V5 permanece organizado.
- Homologação 26/26: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração DESK-05C3 à main pendente; confirmar integridade técnica após merge.
- Coleta pontual de até 64 adaptadores não loopback e até 32 endereços por campo, com espera de até 10 s e cancelamento cooperativo. Não comprova rota efetiva, DHCPv6, conectividade ou funcionamento de DNS; falhas e truncamentos podem resultar em coleta parcial.
- Testes ativos somente sob solicitação em janela nativa, sem ponte de mensagens WebView2. Ping restrito ao gateway IPv4 configurado único em coleta sem ambiguidades; quatro tentativas de até 1 s. Latência das respostas e perda aparente da amostra; erro de execução pode tornar resultado indeterminado. Bloqueio ICMP não comprova falta de conectividade.
- Resolução de nome DNS ASCII explícito pelo resolvedor Windows, até 253 caracteres e 32 endereços exibidos, prazo solicitado de 5 s; pode usar cache ou rede. Não comprova servidor DNS específico nem acesso à internet. Somente destinos autorizados. Cancelamento cooperativo não garante interrupção imediata; fechamento durante consulta não confirmado separadamente.
- Nenhuma alteração de configuração, flush DNS, renovação IP, elevação, persistência ou exportação nova. Dados identificáveis exibidos localmente; janela nativa não usa tema V5. Título da janela ainda DESK-06B1; DOC-02A e ajuste cosmético adiados. Conferir formatação integral antes do commit.
- DESK-05D e demais incrementos, FND-03E, ISO-08, SVC, SEC, assinatura, confiança de distribuição e licença permanecem pendentes; nenhuma release ou remediação real autorizada.

**Proxima acao:** Revisar documentos e diff, integrar DESK-05C3 à main e conferir contexto pós-merge; iniciar DESK-05D relatórios e resultados após revisão dos fontes e requisitos de privacidade, sem remediação real.
<!-- /validacao:DESK-05C3 -->

<!-- validacao:DESK-05D -->
## Validacao registrada — DESK-05D

**Data:** 2026-12-02\
**Estado:** Validação técnica Windows aprovada e homologação funcional 18/18 confirmada em 02/12/2026; evidência pré-commit\
**Branch e base antes do commit:** feature/desk-05d-relatorios / 64a6d6b5f973524f94fc7a7185ca99e71a8f089a\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório validacao.json de 2026-12-02T18:34:54.902593+00:00: 497 testes (191 PowerShell, 133 Python, 173 C#), 18 etapas aprovadas, build desktop sem erros ou avisos.
- SHA-256 técnico: 1f08c33f79fd7d66f6126fcf27d7551eefbcbdf2e7698e3dcdd22c686262e09d; entradas antes/depois iguais: 6843c29af8665d96b2007e7c47435cf58cd0fb547cf1e5de0d3cc5b6d7cc7b49.
- SHA-256 StationCare.ps1: 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável desktop: b7ae2d7e82456efef5b61ee6f46704e4ea73d717fbde733fd9815b2c36628c71; pacote desktop: cee19b90e21bafd1fb30e1d5e5421da42771c70c2081afe3dfcd6c53577b4fc8.
- Dez novos testes C# de relatórios e três Python de layout e validador; contrato consolidado aprovado. Bypass restrito ao processo conforme relatório. Treze arquivos alterados/novos; Git antes e depois idêntico.
- Aceite dos 18 critérios declarado pelo mantenedor em 02/12/2026, separado do relatório técnico. Sem capturas ou arquivos exportados nesta homologação; não presume anonimato absoluto nem ensaios de cenários adicionais.
- Homologação 01/18: Aplicativo inicia sem solicitar UAC.
- Homologação 02/18: Botão Exportar relatório está disponível após a coleta.
- Homologação 03/18: Exportação HTML funciona.
- Homologação 04/18: Relatório HTML abre normalmente no navegador.
- Homologação 05/18: Exportação JSON funciona.
- Homologação 06/18: Arquivo JSON contém dados estruturados legíveis.
- Homologação 07/18: As 14 regras de diagnóstico aparecem no relatório.
- Homologação 08/18: Resumos dos inventários, eventos, inicialização e rede estão presentes.
- Homologação 09/18: Data, horário e identificador da coleta estão presentes.
- Homologação 10/18: Resultados desconhecidos ou parciais são identificados corretamente.
- Homologação 11/18: Usuário, domínio, IP, MAC e número de série não são exportados.
- Homologação 12/18: Cancelar a exportação não cria arquivos.
- Homologação 13/18: Arquivos existentes são preservados ao tentar exportar para o mesmo caminho.
- Homologação 14/18: Nenhum relatório é salvo automaticamente.
- Homologação 15/18: Exportação não dispara nova coleta.
- Homologação 16/18: Funcionalidades anteriores continuam operacionais.
- Homologação 17/18: Interface permanece responsiva.
- Homologação 18/18: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração DESK-05D à main pendente; conferir integridade técnica e formatação antes do encerramento.
- Resumo minimizado da coleta em memória, catálogo de 14 regras e agregados das amostras; estados parciais e indisponíveis distintos de zero. Não representa inventário integral ou índice global. Não inclui resultados de testes ativos de rede.
- HTML estático com escape e CSP; JSON schema 1 do desktop não substitui contrato legado. Sem hostname, usuário, domínio, IP, MAC, número de série, nomes de programas ou mensagens brutas; não garante anonimato absoluto. Revisar antes de compartilhar.
- Exportação explícita por diálogo nativo, somente arquivo novo, sem sobrescrita. Unidades de rede e UNC diretos recusados; pasta local pode estar sincronizada ou redirecionada. Sem upload implementado ou armazenamento protegido de auditoria.
- PDF, CSV detalhado, inventários detalhados e histórico persistente pendentes (FND-08). Sem nova coleta automática, elevação ou remediação real. DOC-02A e título da janela adiados.
- DESK-05E e DESK-05F, FND-03E, ISO-08, SVC, SEC, assinatura, confiança de distribuição e licença permanecem pendentes; nenhuma release ou operação real autorizada.

**Proxima acao:** Revisar documentos e diff, integrar DESK-05D à main e conferir contexto pós-merge; avaliar DESK-05E conforme fontes, contratos e gates de segurança, sem habilitar operações reais não autorizadas.
<!-- /validacao:DESK-05D -->

<!-- validacao:DESK-05E -->
## Validacao registrada — DESK-05E

**Data:** 2026-12-02\
**Estado:** Validação técnica Windows aprovada e homologação funcional 18/18 confirmada em 02/12/2026; evidência pré-commit\
**Branch e base antes do commit:** feature/desk-05e-operacoes / a8e903eae8ccb218b44ab53fa22de6a9a57fd79e\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório validacao.json de 2026-12-02T18:49:47.418501+00:00: 510 testes (191 PowerShell, 136 Python, 183 C#), 18 etapas aprovadas, build desktop sem erros ou avisos.
- SHA-256 técnico: 8a8cfd384c3b8003f8ecdfa9375f6413ffd83d66a7c02d6c630a0304101c79a4; entradas antes/depois iguais: 2e5a96d63c8cdd4350885c36d8bfaf72667083a96f2ad200215baf08193c3a80.
- SHA-256 StationCare.ps1: 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável desktop: ab137eaec3fd8fadf80a70a40230e427743916c34eb61beb10dd7e4659abac76; pacote desktop: 96f38ff490c1fa217704f2bd0395a401c0e557c2763cbc92d4ee3ed5e2b7b2c8.
- Dez novos testes C# de simulação e três Python; contrato consolidado aprovado. Bypass restrito ao processo conforme relatório. Dezessete arquivos alterados/novos; Git antes e depois idêntico.
- Aceite dos 18 critérios declarado pelo mantenedor em 02/12/2026, separado do relatório técnico; não presume ensaios adicionais de saturação ou reinicialização da auditoria.
- Homologação 01/18: Aplicativo inicia sem solicitar UAC.
- Homologação 02/18: Janela de laboratório de operações abre normalmente.
- Homologação 03/18: Interface identifica claramente que as operações são simuladas.
- Homologação 04/18: Nenhuma simulação é iniciada automaticamente.
- Homologação 05/18: Simulação autorizada de reinício do spooler funciona.
- Homologação 06/18: Simulação autorizada de atualização do Defender funciona.
- Homologação 07/18: Operação sem autorização é recusada.
- Homologação 08/18: Cenário de recusa por política funciona.
- Homologação 09/18: Autorização expirada impede a operação.
- Homologação 10/18: Autorização revogada impede a operação.
- Homologação 11/18: Reutilização de autorização é bloqueada.
- Homologação 12/18: Auditoria apresenta os registros em ordem sequencial.
- Homologação 13/18: Resultados simulados são identificados corretamente.
- Homologação 14/18: Nenhum serviço ou configuração do Windows é alterado pelas simulações.
- Homologação 15/18: Operações administrativas reais permanecem indisponíveis.
- Homologação 16/18: Diagnósticos, inventários e exportação continuam funcionando.
- Homologação 17/18: Interface permanece responsiva.
- Homologação 18/18: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração DESK-05E à main pendente; conferir integridade técnica e formatação antes do encerramento.
- Catálogo fixo, identidades e tempo fictícios; aprovação simulada não é autorização real. Auditoria em memória limitada e sem persistência protegida, sem exportação ou histórico real.
- A janela nativa não reativa mensagens WebView2. Somente OperationAuthorizationLab.cs e OperationAuditLab.cs compartilhados; sem referência ao projeto Core, IPC, broker, identidade real ou executor.
- FND-03E, ISO-08, bootstrap, política de produção, auditoria protegida, Foundation, SVC e SEC permanecem pendentes; nenhum reparo real ou release autorizado.
- PDF, histórico persistente, DOC-02A e acabamento visual permanecem pendentes. DESK-05F deve registrar lacunas de paridade e regressão; não confundir paridade simulada com real.
- A base de trabalho reconstruída da implementação não apresentou a mesma impressão digital da base Windows; o patch foi aplicado e a validação consolidada Windows foi aprovada na branch e HEAD esperados. Não constitui verificação independente de equivalência integral dos fontes.

**Proxima acao:** Revisar documentos e diff, integrar DESK-05E à main e conferir contexto pós-merge; executar DESK-05F para revisão de paridade e regressão, registrando lacunas e gates sem habilitar operações reais.
<!-- /validacao:DESK-05E -->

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

<!-- validacao:FND-06C -->
## Validacao registrada — FND-06C

**Data:** 2026-12-03\
**Estado:** Validação técnica Windows aprovada e regressão funcional desktop 7/7 confirmada em 03/12/2026; evidência pré-commit\
**Branch e base antes do commit:** feature/fnd-06c-progresso-resultado / 6355b6c392892937e6036ec2b5db2c16e6e6b69c\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório validacao.json de 2026-12-03T15:04:09.104083+00:00: 610 testes (275 PowerShell, 152 Python, 183 C#), 24 etapas aprovadas e compilação desktop sem erros ou avisos.
- SHA-256 técnico: 1ce25475d7d02db5e25b942928b31979203f0d455adf0b6124868719f925725e; entradas antes/depois iguais: 41b05c6c17621ab0086e8012ae3d546ff7adc4d0b9a219bbc0ef04f8c7ba65b3.
- SHA-256 StationCare.ps1: 721351b0b451df7d35010f9804633bcf5bee09653167d953eafa6f4cb8fb18c6; executável desktop: f86fcc0dd2709f2eda60b593477d82d8c104d36cb275a9c7e6f11b3d789edfd4; pacote desktop: 74f30db35c21b4497326e04f1929d8c46b19f3e29c49dd7fcea5107f7a7eb4f0.
- Vinte novos testes PowerShell e dois Python; 17 arquivos alterados/novos; Git antes e depois idêntico. Bypass restrito ao processo conforme relatório.
- Fixtures: progresso monotônico limitado, cancelamento observado no checkpoint distinto de solicitação tardia ou exceção alheia, estados parcial e falha, saúde distinta do sucesso de execução, falha de histórico, resultado ausente/inválido, falhas de pipeline, barreira EndInvoke, publicação única, snapshot ativo sem estado terminal, duração congelada, coleções conhecidas distintas de ausência de resultado e isenção histórica preservada. Sem listener ou remediação real nesta homologação.
- Sete critérios de regressão desktop confirmados pelo mantenedor em 03/12/2026, separados do relatório técnico.
- Homologação 01/07: Aplicativo inicia sem solicitar UAC.
- Homologação 02/07: Dashboard e as 14 regras de diagnóstico funcionam.
- Homologação 03/07: Inventários e diagnósticos complementares permanecem funcionais.
- Homologação 04/07: Exportação HTML e JSON funciona normalmente.
- Homologação 05/07: Laboratório de operações permanece exclusivamente simulado.
- Homologação 06/07: Operações administrativas reais permanecem indisponíveis.
- Homologação 07/07: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração FND-06C à main pendente; conferir diff e integridade técnica pós-merge.
- FND-06A/B/C aprovadas no escopo declarado; progresso estimativo, cancelamento cooperativo sem garantia de interrupção imediata ou proteção contra término externo, sem rollback de alterações anteriores ou garantia transacional de histórico. Legado elevado e ações disruptivas reais não homologados.
- Confirmação de risco não substitui autorização administrativa nem comprova identidade, gesto humano, vínculo de parâmetros, validade temporal ou antirreplay. Cancelamento de reinício não comprova autoria nem estado posterior. Testes de rota isolados sem listener real; painel legado elevado não homologado.
- FND-05 permanece parcial: execução real, preservação de dependências, recuperação persistida após falha abrupta e verificação real dos estados de serviços não homologadas. Modelo não conectado ao despachante.
- Mutex é controle cooperante, não autenticação; versões antigas, executores externos, precriação hostil, isolamento entre sessões e usuários reais e encerramento abrupto não homologados.
- Auditoria não demonstra descartabilidade, espaço recuperável, proteção contra TOCTOU ou hard links; tempo cooperativo e escopo limitado ao contexto do processo. Logs e histórico habituais do legado permanecem.
- Limpeza real, manutenção composta e modo automático suspensos; modo automático retorna 3 antes de elevação. Outras operações legadas não foram homologadas nesta entrega.
- FND-03E, ISO-08, rejeição remota, bootstrap confiável, política de produção, auditoria protegida, demais Foundation, SVC, SEC, paridade integral e retirada HTTP pendentes; nenhuma release ou remediação real autorizada.
- PDF, histórico persistente desktop e acabamento visual pendentes.
- DOC-02A priorizada antes de FND-07: relatório completo deve permanecer local, resumo compartilhável e encerramento documental ainda a implementar.
- Base ZIP do commit 6355b6c; SHA-256 do motor coincidente com relatório Windows. Equivalência integral byte a byte não demonstrada; diferença de fingerprint entre ZIP extraído e Windows não explicada.

**Proxima acao:** Revisar documentação e diff, integrar FND-06C à main e conferir contexto pós-merge; retomar DOC-02A conforme acordo com o mantenedor: relatórios compactos com evidência completa local, contexto seletivo e automatização do encerramento documental. FND-07 após DOC-02A, sem remediação real não autorizada.
<!-- /validacao:FND-06C -->

<!-- validacao:DOC-02A -->
## Validacao registrada — DOC-02A

**Data:** 2026-12-03\
**Estado:** Validação técnica Windows aprovada e homologação das ferramentas 5/5 confirmada pelo mantenedor; evidência pré-commit\
**Branch e base antes do commit:** feature/doc-02a-otimizacao-fluxo / d56dbfe759de9237cccc9d925698a31a4350fbc0\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório integral validacao.json de 2026-12-03T15:47:00.014161+00:00: 620 testes (275 PowerShell, 162 Python, 183 C#), 24 etapas aprovadas, compilação desktop sem erros ou avisos.
- SHA-256 técnico: c55cf1c19ff5a43bfcfb95dd03f183c8f0a093572fa0fc13b8f32c3e6a7b8f70; entradas antes/depois iguais: 90beeb6b9ecd7206456dd541053db51e6278810e224c1c0d6cef8f449d0975af.
- SHA-256 StationCare.ps1: 721351b0b451df7d35010f9804633bcf5bee09653167d953eafa6f4cb8fb18c6 (inalterado); executável desktop: 7bb50a332d2685c1622a55d37b518be29d940a8555f3d760d823d55e510f9cd0; pacote desktop: 513c20e9319c4d338a771621bc93f7c9ecc1b9a71224eec25089932be8014189.
- Dez testes Python adicionais; 14 arquivos alterados/novos; Git antes e depois idêntico. Bypass restrito ao processo conforme relatório.
- Testes automatizados de relatório compacto, retenção de logs de falha, hash e contexto, acréscimo de baseline, CHANGELOG exato e idempotência, recusa de relatório divergente. Nenhum runtime alterado.
- Homologação das ferramentas confirmada pelo mantenedor em 03/12/2026, separada do relatório técnico.
- Homologação 01/05: O arquivo validacao.json continua sendo gerado normalmente.
- Homologação 02/05: O arquivo validacao_resumo.json foi gerado.
- Homologação 03/05: O CONTEXTO_IA.md foi gerado com conteúdo mais enxuto.
- Homologação 04/05: O contexto apresenta a branch, HEAD e a integridade técnica.
- Homologação 05/05: Os comandos foram executados sem erros.

**Pendencias e limites:**

- Integração DOC-02A à main e aplicação do registrador com verificação do relatório integral no Windows pendentes; conferir diff e integridade pós-merge.
- Relatórios e documentos gravados separadamente, sem transação conjunta; SHA-256 não comprova autenticidade. Resumo opcional, relatório integral preservado localmente; envio de logs exige revisão de privacidade.
- Equivalência integral da cópia local não comprovada; causa da diferença de fingerprint entre ZIP extraído e Windows não comprovada. Motor coincidente.
- FND-05 e FND-06 parciais; limpeza real, modo automático e manutenção composta suspensos, cancelamento cooperativo sem garantia de prazo, confirmação não substitui autorização, recuperação real e operações disruptivas reais não homologadas.
- FND-03E, ISO-08, rejeição remota, bootstrap confiável, política de produção, auditoria protegida, demais Foundation, SVC, SEC, paridade integral e retirada HTTP pendentes; nenhuma release ou remediação real autorizada. PDF, histórico persistente desktop e acabamento visual pendentes.

**Proxima acao:** Conferir prévia e aplicação do registrador com vínculo ao relatório integral, revisar diff, integrar DOC-02A à main e conferir contexto pós-merge. Iniciar FND-07 (diagnóstico, score e leitura de estado do Microsoft Defender), sem atualização real ou remediação não autorizada.
<!-- /validacao:DOC-02A -->

<!-- validacao:FND-07A -->
## Validacao registrada — FND-07A

**Data:** 2026-12-03\
**Estado:** Validação técnica Windows aprovada e homologação funcional 12/12 confirmada pelo mantenedor; evidência pré-commit\
**Branch e base antes do commit:** feature/fnd-07a-defender / 8b9b027094151f102c2a805283149e7a76fc8c8c\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório integral validacao.json de 2026-12-03T16:00:19.420954+00:00: 632 testes (275 PowerShell, 164 Python, 193 C#), 24 etapas aprovadas, compilação desktop sem erros ou avisos.
- SHA-256 técnico: 5b35a38ad3e5d0b71003ff1afde9b8e10377e3d542adf0a1ad413fdfedfb3a43; entradas antes/depois iguais: d94e5e5580ae5e20db3dbfba5cea93483d4a877dae806eb399cc9ae25c2ffafb.
- SHA-256 StationCare.ps1: 721351b0b451df7d35010f9804633bcf5bee09653167d953eafa6f4cb8fb18c6 (inalterado); executável desktop: 57331644940a95ad4ac3d82735bce7847150109c4172bf0ab186e3bde96f82b4; pacote desktop: a4508cf47d54b103adc799707ab88dfcc357c6b366295142eb5b6c882ce45467.
- Dez testes C# adicionais de Defender e dois Python; 17 arquivos alterados ou novos; Git antes/depois idêntico. Bypass restrito ao processo conforme relatório.
- Testes de fonte local fixa, flags tipadas, versões, idades, datas, modos distintos, campos desconhecidos independentes, fonte ausente/ambígua/negada, JSON mínimo e cancelamento antes da consulta.
- Homologação funcional declarada pelo mantenedor em 03/12/2026, separada da validação técnica.
- Homologação 01/12: Aplicativo inicia sem solicitar UAC.
- Homologação 02/12: Dashboard e as 14 regras de diagnóstico funcionam.
- Homologação 03/12: Tela Segurança apresenta os novos detalhes do Microsoft Defender.
- Homologação 04/12: Modo de operação e estado das proteções são exibidos corretamente.
- Homologação 05/12: Versões, idade e data das assinaturas são apresentadas corretamente.
- Homologação 06/12: Informações indisponíveis não são apresentadas como proteção desativada.
- Homologação 07/12: Atualização dos dados funciona normalmente.
- Homologação 08/12: Inventários e diagnósticos complementares permanecem funcionais.
- Homologação 09/12: Exportação HTML e JSON funciona normalmente.
- Homologação 10/12: Laboratório de operações permanece exclusivamente simulado.
- Homologação 11/12: Nenhuma ação administrativa real do Defender está disponível.
- Homologação 12/12: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração FND-07A à main e verificação do vínculo ao relatório integral no Windows pendentes; conferir diff e integridade pós-merge.
- Leitura somente informativa: idade da assinatura não comprova atualidade ou conformidade; modo passivo não é falha automática; fonte indisponível não prova ausência ou não aplicabilidade. Espera limitada não garante interrupção de WMI síncrono.
- FND-07B: revisar regras, severidade, score sem duplicidade e estados desconhecido/não aplicável; detalhes Defender não entram no score nem na exportação nesta entrega.
- Equivalência integral da cópia reconstruída não comprovada; motor PowerShell coincidente.
- FND-05 e FND-06 parciais; limpeza real, modo automático e manutenção composta suspensos; cancelamento cooperativo não é rollback; confirmação não substitui autorização. FND-03E, isolamento IPC, política e auditoria de produção, SVC, SEC, paridade integral e retirada HTTP pendentes. Nenhuma release ou remediação real autorizada.

**Proxima acao:** Conferir prévia e aplicação do registrador vinculado ao relatório integral, revisar diff, integrar FND-07A à main e conferir contexto pós-merge. Iniciar FND-07B: revisar semântica das regras, severidade, desconhecido e não aplicável e evitar penalidades duplicadas no score; preservar leitura e bloqueios de ações reais.
<!-- /validacao:FND-07A -->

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

<!-- validacao:FND-08B -->
## Validacao registrada — FND-08B

**Data:** 2026-12-03\
**Estado:** Validação técnica Windows aprovada e regressão funcional desktop 8/8 confirmada pelo mantenedor; evidência pré-commit\
**Branch e base antes do commit:** feature/fnd-08b-exportacao / 9717488ca28b4878944b2570d7a0046ec8f608ad\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório integral validacao.json de 2026-12-03T17:19:19.641852+00:00: 676 testes (313 PowerShell, 170 Python, 193 C#), 27 etapas aprovadas, compilação desktop sem erros ou avisos.
- SHA-256 técnico: 45c8d1fb5a7d6c202df1b3ffa8ff6c0b25b6ae59d1b8f81ed5a672a5a308bde8; entradas antes/depois iguais: 11dfc7271e052e37cfe1aec1bf7350ccaf6f552c85750d51361c4d2efb5f9247.
- SHA-256 StationCare.ps1: 53af0415cb0de85ea7d5364b0c6b19ef494e1001046698caa13d1bbba03cf63e; executável desktop: 6fb13bf0524f557e1f4771652970d6b34069267a1f00eaaac46b220fe25e4bf8; pacote desktop: c1264a17dc12589c0c6d4d217606039e72fa887fac063d4065255148eb68172c.
- Doze testes PowerShell adicionais e dois Python; 15 arquivos alterados ou novos; Git antes/depois idêntico. Bypass restrito ao processo conforme relatório.
- Testes de UUID, UTC, agregados tipados, lista de campos permitidos, esquema, data, duração, estados desconhecidos, falhas e cancelamento, janela de 60 linhas, contagem de omissões, preservação do histórico e GET autenticado.
- Homologação funcional de regressão desktop declarada pelo mantenedor em 03/12/2026, separada da validação técnica; não representa teste funcional da exportação no motor legado.
- Homologação 01/08: Aplicativo inicia sem solicitar UAC.
- Homologação 02/08: Dashboard e as 14 regras de diagnóstico funcionam.
- Homologação 03/08: Detalhes do Microsoft Defender permanecem funcionais.
- Homologação 04/08: Inventários e diagnósticos complementares permanecem funcionais.
- Homologação 05/08: Exportação HTML e JSON funciona normalmente.
- Homologação 06/08: Laboratório de operações permanece exclusivamente simulado.
- Homologação 07/08: Operações administrativas reais permanecem indisponíveis.
- Homologação 08/08: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração FND-08B à main e conferência do vínculo ao relatório integral no Windows pendentes; conferir diff e integridade pós-merge.
- Exportação minimizada não garante anonimização: UUID e horários permitem correlação. Histórico anterior e relatórios HTML/CSV existentes não foram saneados nem vinculados aos arquivos exportados.
- Janela das últimas 60 linhas físicas, não total do arquivo; sem garantia de retenção, ACL, tamanho do arquivo ou integridade contra adulteração. Resultado por subetapa, persistência nativa e vinculação aos relatórios existentes pendentes.
- Equivalência integral da cópia reconstruída não comprovada. Homologação manual restrita à regressão desktop; exportação legada verificada por testes automatizados.
- FND-07 permanece parcial; índice heurístico legado não certifica saúde. FND-03E, FND-05/06, isolamento IPC, auditoria e autorização de produção, SVC, SEC, paridade integral e retirada HTTP pendentes. Nenhuma release ou remediação real autorizada.

**Proxima acao:** Conferir prévia e aplicação do registrador vinculado ao relatório integral, revisar diff, integrar FND-08B à main e conferir contexto pós-merge. Atualizar a cópia dos fontes pelo Git e iniciar FND-08C: avaliar resultado estruturado por subetapa e sua correlação com a execução, com escopo incremental a confirmar nos fontes atuais; preservar privacidade, compatibilidade e bloqueios de ações reais.
<!-- /validacao:FND-08B -->

<!-- validacao:FND-08C -->
## Validacao registrada — FND-08C

**Data:** 2026-12-03\
**Estado:** Validação técnica Windows aprovada e regressão funcional desktop 8/8 confirmada pelo mantenedor; evidência pré-commit\
**Branch e base antes do commit:** feature/fnd-08c-resultados-etapas / 516f2eb371bfa6d8b65a58620096832dda1de289\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório integral validacao.json de 2026-12-03T17:58:17.104880+00:00: 689 testes (325 PowerShell, 171 Python, 193 C#), 28 etapas aprovadas, compilação desktop sem erros ou avisos.
- SHA-256 técnico: b73b102cc7a73cf475cabac45f5f2ffcdf59cfcc7fcf1ddece78f07b13e22eae; entradas antes/depois iguais: ad8497f918d70d03cc212f1b31e635f4dc22382150bf7678b40a1ed0ed181baa.
- SHA-256 StationCare.ps1: c60fa0f50b82f27d820f8abe139bdf231f9a622591f02a815bfa9560ade7b193; executável desktop: ffe4d8eb9d3a486bfeb38ce3ed89fba1fa784a5aaa611a3f625578541e1e5690; pacote desktop: ecdb674c91f52c6befcd3725f2eb5ab778aeb8dac1bd1256d40461e97f647eec.
- Doze testes PowerShell adicionais e um Python; 14 arquivos alterados ou novos; Git antes/depois idêntico. Bypass restrito ao processo conforme relatório.
- Testes de IDs e estados fixos, evidência ausente, inconsistência terminal, duplicidade, limites, privacidade, correlação UUID, compatibilidade histórica e validação da extensão na exportação. Resultados de reparo obtidos por simulação, sem remediação real.
- Homologação funcional de regressão desktop declarada pelo mantenedor em 03/12/2026, separada da validação técnica; não representa teste funcional de reparo no motor legado.
- Homologação 01/08: Aplicativo inicia sem solicitar UAC.
- Homologação 02/08: Dashboard e as 14 regras de diagnóstico funcionam.
- Homologação 03/08: Detalhes do Microsoft Defender permanecem funcionais.
- Homologação 04/08: Inventários e diagnósticos complementares permanecem funcionais.
- Homologação 05/08: Exportação HTML e JSON funciona normalmente.
- Homologação 06/08: Laboratório de operações permanece exclusivamente simulado.
- Homologação 07/08: Operações administrativas reais permanecem indisponíveis.
- Homologação 08/08: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração FND-08C à main e conferência do vínculo ao relatório integral no Windows pendentes; conferir diff e integridade pós-merge.
- Escopo limitado aos resultados retornados de DISM, SFC e CHKDSK; não comprova reparo, etapas omitidas, recuperação após interrupção ou execução completa. Outras tarefas e persistência nativa pendentes.
- Exportação minimizada não garante anonimização: UUID e horários permitem correlação. Histórico anterior e relatórios HTML/CSV não saneados. Sem garantia transacional, retenção, ACL ou proteção contra adulteração.
- ZIP do commit 516f2eb disponível e SHA-256 do motor após patch coincidente; impressão digital conjunta dos fontes extraídos ainda divergente do Windows. Homologação manual restrita ao desktop.
- FND-07 permanece parcial; FND-03E, FND-05/06, isolamento IPC, auditoria e autorização de produção, SVC, SEC, paridade integral e retirada HTTP pendentes. Nenhuma release ou remediação real autorizada.

**Proxima acao:** Conferir prévia e aplicação do registrador vinculado ao relatório integral, revisar diff, integrar FND-08C à main e conferir contexto pós-merge. Iniciar FND-09A: revisar testes e build, critérios de reprodutibilidade e regressões com escopo incremental a confirmar nos fontes atuais; preservar bloqueios de ações reais e não presumir CI ou testes em VM concluídos.
<!-- /validacao:FND-08C -->

<!-- validacao:FND-09A -->
## Validacao registrada — FND-09A

**Data:** 2026-12-03\
**Estado:** Validação técnica Windows aprovada e regressão funcional desktop 8/8 confirmada pelo mantenedor; evidência pré-commit\
**Branch e base antes do commit:** feature/fnd-09a-testes-build / 6082ea603c9b7b5b81bf6be373f6bde37cafab50\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório integral validacao.json de 2026-12-03T18:24:25.812410+00:00: 701 testes (325 PowerShell, 183 Python, 193 C#), 29 etapas aprovadas, compilação desktop sem erros ou avisos.
- SHA-256 técnico: bfe6fa2d7dbee5018b72e41ffdcbb4f576749b8b8815779f0f199f8f77b805ac; entradas antes/depois iguais: be144d0396cf5299a29534cf7987b98dabd5cc7254fdba1346cf3d990fcad77c.
- SHA-256 StationCare.ps1: c60fa0f50b82f27d820f8abe139bdf231f9a622591f02a815bfa9560ade7b193; executável desktop: f5cca9e1a036d165e01a6cad405f9def75b3fc1e79fe7792ebc42f8ba678fae4; pacote desktop: 83528379a344f93b83b3b6881e56d6fef610cb923c01622ef1520f4f2e19f75f.
- Doze testes Python adicionais em relação à FND-08C; dez arquivos alterados ou novos; Git antes/depois idêntico. Bypass restrito ao processo conforme relatório.
- Etapa build_reproducibility aprovada (BUILD_CHECK_OK); parser oficial PowerShell 5.1, regressões e build desktop aprovados. Motor legado com SHA-256 igual ao relatório anterior.
- Primeira validação falhou por timeout Python de 120 s; execução isolada posterior: 181 testes em 128,560 s, OK. Patch complementar ampliou exclusivamente python_tests para 300 s e acrescentou dois testes. Nova validação integral aprovada: 183 testes Python em 125,782 s, OK.
- Homologação funcional de regressão desktop declarada pelo mantenedor em 03/12/2026, separada da validação técnica.
- Homologação 01/08: Aplicativo inicia sem solicitar UAC.
- Homologação 02/08: Dashboard e as 14 regras de diagnóstico funcionam.
- Homologação 03/08: Detalhes do Microsoft Defender permanecem funcionais.
- Homologação 04/08: Inventários e diagnósticos complementares permanecem funcionais.
- Homologação 05/08: Exportação HTML e JSON funciona normalmente.
- Homologação 06/08: Laboratório de operações permanece exclusivamente simulado.
- Homologação 07/08: Operações administrativas reais permanecem indisponíveis.
- Homologação 08/08: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração FND-09A à main e conferência integral do vínculo ao relatório no Windows pendentes; revisar diff e integridade pós-merge.
- Reprodutibilidade limitada a StationCare.ps1 e dois BATs; não comprova reprodutibilidade dos binários .NET, assinatura, autenticidade, integridade contra concorrência hostil ou geração transacional. Testes em VM e CI pendentes.
- Impressão digital conjunta da base reconstruída localmente diverge da cópia Windows; SHA-256 do motor coincide. Homologação manual restrita à regressão desktop.
- FND-08 permanece parcial; demais pendências históricas de segurança, remediação, persistência, paridade e publicação preservadas. Nenhuma operação real autorizada ou habilitada.

**Proxima acao:** Conferir prévia e aplicação do registrador vinculado ao relatório integral, revisar diff, integrar FND-09A à main e conferir contexto pós-merge. Iniciar FND-09B: avaliar reprodutibilidade e integridade do build desktop .NET, com escopo incremental a confirmar nos fontes atuais; manter testes em VM e CI como pendências até evidência efetiva.
<!-- /validacao:FND-09A -->

<!-- validacao:FND-09B -->
## Validacao registrada — FND-09B

**Data:** 2026-12-03\
**Estado:** Validação técnica Windows aprovada e regressão funcional desktop 8/8 confirmada pelo mantenedor; evidência pré-commit\
**Branch e base antes do commit:** feature/fnd-09b-build-desktop / 7b24ad4d6dff041972d97eeda6e67c7c668d8c95\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório integral validacao.json de 2026-12-03T18:34:41.112655+00:00: 710 testes (325 PowerShell, 192 Python e 193 C#), 30 etapas aprovadas, compilação sem erros ou avisos.
- SHA-256 técnico: 89a841410f91c983ad0c2a3feac20298181c2d2596d1ce0c8639ebc181040140; entradas antes/depois iguais: f987144a9449ea6a9b4a4130fe5e66121b086e96e0b2fef6d4934655711dcef5.
- SHA-256 StationCare.ps1: c60fa0f50b82f27d820f8abe139bdf231f9a622591f02a815bfa9560ade7b193; executável desktop habitual: e528a6ae3b1be7f50390c5f8af7939b3637751fd36a8490c418bebecbf6bee61; pacote desktop habitual: 2552947615a82033b0e177ac84120e4a4105527ca9d4bae33e223d72b980e8ed.
- Nove testes Python adicionais em relação à FND-09A; 192 testes Python em 117,627 s, OK. Dez arquivos alterados ou novos; Git antes/depois idêntico. Bypass restrito ao processo conforme relatório.
- Etapa desktop_reproducibility aprovada (DESKTOP_REPRO_OK), SDK 10.0.404, SHA-256 comum dos dois builds temporários: 4b80842f0c5293ae88c51f6cd4284a7677e3b584fa315eac64e41f245be6c31c. Não se afirma igualdade com o pacote habitual. Validador aprovou a conferência final de integridade.
- Etapa build_reproducibility aprovada (BUILD_CHECK_OK); parser oficial PowerShell 5.1, regressões e build desktop aprovados. Motor legado com SHA-256 igual ao relatório anterior.
- Homologação funcional de regressão desktop declarada pelo mantenedor em 03/12/2026, separada da validação técnica.
- Homologação 01/08: Aplicativo inicia sem solicitar UAC.
- Homologação 02/08: Dashboard e as 14 regras de diagnóstico funcionam.
- Homologação 03/08: Detalhes do Microsoft Defender permanecem funcionais.
- Homologação 04/08: Inventários e diagnósticos complementares permanecem funcionais.
- Homologação 05/08: Exportação HTML e JSON funciona normalmente.
- Homologação 06/08: Laboratório de operações permanece exclusivamente simulado.
- Homologação 07/08: Operações administrativas reais permanecem indisponíveis.
- Homologação 08/08: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração FND-09B à main e conferência integral do vínculo ao relatório no Windows pendentes; revisar diff e integridade pós-merge.
- Reprodutibilidade desktop limitada ao mesmo ambiente e caminho temporário, snapshot e SDK; não garante igualdade com build habitual, outros computadores, caches, feeds ou versões. Restore pode consultar feeds configurados. Não comprova assinatura, autenticidade ou proteção contra concorrência hostil.
- Testes em VM e CI pendentes; planejar homologação isolada em FND-09C e CI em SEC-01C.
- Impressão digital conjunta da base reconstruída localmente diverge da cópia Windows; SHA-256 do motor coincide. Homologação manual restrita à regressão desktop.
- FND-08 permanece parcial; demais pendências históricas de segurança, remediação, persistência, paridade e publicação preservadas. Nenhuma operação real autorizada ou habilitada.

**Proxima acao:** Conferir prévia e aplicação do registrador vinculado ao relatório integral, revisar diff, integrar FND-09B à main e conferir contexto pós-merge. Iniciar FND-09C: preparar matriz e procedimento de homologação em VM isolada com critérios e evidências, sem presumir disponibilidade de VM ou testes executados; manter CI para avaliação em SEC-01C e remediações reais condicionadas à autorização.
<!-- /validacao:FND-09B -->

<!-- validacao:FND-09C -->
## Validacao registrada — FND-09C

**Data:** 2026-12-03\
**Estado:** Validação técnica Windows aprovada e regressão funcional reduzida e disponibilidade documental 5/5 confirmadas pelo mantenedor; execução em VM não realizada; evidência pré-commit\
**Branch e base antes do commit:** feature/fnd-09c-homologacao-vm / 84601febb2705dbb6a83cdf7f745acb4aa371bfc\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório integral validacao.json de 2026-12-03T18:55:06.405534+00:00: 710 testes (325 PowerShell, 192 Python e 193 C#), 30 etapas aprovadas, compilação sem erros ou avisos.
- SHA-256 técnico: 89a841410f91c983ad0c2a3feac20298181c2d2596d1ce0c8639ebc181040140; entradas antes/depois iguais: f987144a9449ea6a9b4a4130fe5e66121b086e96e0b2fef6d4934655711dcef5; ambos coincidem com o relatório FND-09B.
- SHA-256 StationCare.ps1: c60fa0f50b82f27d820f8abe139bdf231f9a622591f02a815bfa9560ade7b193; executável desktop habitual: 2c8fedbfa9fbb4f65b47be1df6b1ee89c22473481d8071a31195e1fdc94f760c; pacote desktop habitual: fe05a7712fc55533f9a22de7614ac536ceaaea2501bc18222beee7c4719bc950.
- 192 testes Python em 98,536 s, OK. Cinco arquivos documentais alterados ou novos; Git antes/depois idêntico. Bypass restrito ao processo conforme relatório.
- Etapa desktop_reproducibility aprovada (DESKTOP_REPRO_OK), SDK 10.0.404, SHA-256 comum dos dois builds temporários nesta validação: be3c30db5a8a65e74ec22c0983865e1825579826924fbed077a1d6c793743f58. Não se afirma igualdade com o pacote habitual nem com execuções anteriores.
- Etapa build_reproducibility aprovada (BUILD_CHECK_OK); parser oficial PowerShell 5.1, regressões e build desktop aprovados. Motor legado inalterado.
- Matriz de 13 casos VM-01 a VM-13 em docs/HOMOLOGACAO_VM.md, referenciada em README e plano de testes; critérios de isolamento, recuperação, evidência e gates explícitos. A entrega não inclui execução em VM.
- Checklist reduzido de regressão desktop e disponibilidade documental declarado pelo mantenedor em 03/12/2026, separado da validação técnica e sem comprovar execução em VM.
- Homologação 01/05: Aplicativo inicia sem solicitar UAC.
- Homologação 02/05: Dashboard funciona normalmente.
- Homologação 03/05: Operações administrativas reais permanecem indisponíveis.
- Homologação 04/05: Fechamento e reabertura funcionam normalmente.
- Homologação 05/05: Documento docs/HOMOLOGACAO_VM.md disponível para consulta.

**Pendencias e limites:**

- Integração FND-09C à main e conferência integral do vínculo ao relatório no Windows pendentes; revisar diff e integridade pós-merge.
- Disponibilidade de VM e execução dos 13 casos por perfil não confirmadas. FND-09C aprova apenas a preparação documental e a regressão reduzida; não encerra a homologação em VM. CI permanece pendente para SEC-01C.
- Reprodutibilidade desktop limitada às duas compilações no mesmo ambiente e caminho temporário; não implica igualdade entre computadores, com pacote habitual ou com execuções anteriores; hashes desktop variaram em relação à FND-09B.
- Impressão digital conjunta da base reconstruída localmente diverge da cópia Windows; SHA-256 do motor coincide.
- FND-03E adiada; FND-08 parcial; demais gates de segurança, persistência, paridade, licença, assinatura e publicação preservados. Nenhuma operação real autorizada ou habilitada.

**Proxima acao:** Conferir prévia e aplicação do registrador vinculado ao relatório integral, revisar diff, integrar FND-09C à main e conferir contexto pós-merge. Iniciar FND-10A: revisar identidade SentinelCore e mapear nomes, créditos e compatibilidade de artefatos, com escopo a confirmar nos fontes atuais; preservar créditos, contratos legados e gates de licença e publicação. Manter execução em VM e CI pendentes, sem liberar remediações reais.
<!-- /validacao:FND-09C -->

<!-- validacao:FND-10A -->
## Validacao registrada — FND-10A

**Data:** 2026-12-03\
**Estado:** Validação técnica Windows aprovada e checklist de regressão desktop, mock legado e documentação 11/11 confirmado pelo mantenedor; evidência pré-commit\
**Branch e base antes do commit:** feature/fnd-10a-identidade / 3ac86c710cf5555f8914b0d28a91c162d7b479ef\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório integral validacao.json de 2026-12-03T19:20:27.119426+00:00: 713 testes (325 PowerShell, 195 Python e 193 C#), 30 etapas aprovadas, compilação sem erros ou avisos.
- SHA-256 técnico: 882318da288b3f9dfee73f4c7d6413f47969beed2f47f29c93341caef34b382a; entradas antes/depois iguais: 135978b514b060b0ac9dfa9dda47e4fb72ece8fee18afc2eea0c48da99905a78.
- SHA-256 StationCare.ps1: 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; executável desktop habitual: 96a8310c0aac58133b7ffea1022a26f206cfe3d40bd283c3dc708b223efff113; pacote desktop habitual: 8aae3b3377f77b3cf4bc3b593d0c5fff68f8189b200dc76306b8646021011d82. Motor atualizado conforme esperado; executável e pacote habitual coincidem com a validação anterior da branch sem patch.
- 195 testes Python em 80,742 s, OK. Quinze arquivos alterados ou novos conforme escopo; Git antes/depois idêntico. Bypass restrito ao processo conforme relatório.
- Relatórios anteriores da branch sem alterações não comprovaram a FND-10A; após nova aplicação, o relatório atual registra os 15 arquivos e três testes adicionais. Causa da aplicação anterior não confirmada.
- Etapa build_reproducibility aprovada (BUILD_CHECK_OK), parser oficial PowerShell 5.1 e regressões aprovados.
- Etapa desktop_reproducibility aprovada (DESKTOP_REPRO_OK), SDK 10.0.404, SHA-256 comum dos dois builds temporários nesta validação: c4c2285f54d0fddec367d6aed830671d88ea8737cee90d9902622aef4916845b. Não se afirma igualdade com o pacote habitual nem com execuções anteriores.
- Identidade exibida alinhada em fontes e artefatos gerados; nomes físicos StationCare, versão 2.0.0, parâmetros, caminhos de dados, esquemas e rótulos operacionais herdados preservados. Mapa em docs/IDENTIDADE_COMPATIBILIDADE.md.
- Checklist declarado pelo mantenedor em 03/12/2026, separado do relatório técnico; não comprova execução real do motor legado ou operações administrativas.
- Homologação 01/11: Desktop inicia sem solicitar UAC.
- Homologação 02/11: Dashboard e as 14 regras de diagnóstico funcionam.
- Homologação 03/11: Inventários e diagnósticos complementares funcionam.
- Homologação 04/11: Exportação HTML e JSON funciona normalmente.
- Homologação 05/11: Laboratório permanece exclusivamente simulado.
- Homologação 06/11: Operações administrativas reais permanecem indisponíveis.
- Homologação 07/11: Fechamento e reabertura funcionam normalmente.
- Homologação 08/11: Painel legado simulado apresenta o nome SentinelCore.
- Homologação 09/11: Título da aba do navegador apresenta SentinelCore.
- Homologação 10/11: Documento docs/IDENTIDADE_COMPATIBILIDADE.md disponível.
- Homologação 11/11: Créditos originais em AUTHORS.md preservados.

**Pendencias e limites:**

- Integração FND-10A à main e conferência integral do vínculo ao relatório no Windows pendentes; revisar diff e integridade pós-merge.
- Migração física ainda não executada: inventariar consumidores externos, definir transição e reversão, avaliar em ambiente autorizado e recuperável antes de alterar nomes ou lançadores.
- Licença original, titularidade, disponibilidade de marca, assinatura e autorização de publicação não confirmadas. Nenhuma release ou redistribuição autorizada.
- Homologação do painel limitada ao mock; BATs e motor elevado não executados para validar identidade. Não se afirma verificação visual dos novos relatórios HTML legados ou títulos do console/BAT em execução.
- Reprodutibilidade desktop limitada às duas compilações no mesmo ambiente e caminho temporário; não implica igualdade entre computadores ou execuções anteriores.
- Impressão digital conjunta da base reconstruída localmente diverge da cópia Windows; SHA-256 do motor coincide.
- Execução VM-01 a VM-13, CI, FND-03E, persistência nativa, paridade e demais gates de segurança permanecem pendentes. Nenhuma remediação real habilitada.

**Proxima acao:** Conferir prévia e aplicação do registrador vinculado ao relatório integral, revisar diff, integrar FND-10A à main e conferir contexto pós-merge. Avaliar FND-10B: inventário de referências e estratégia de transição dos nomes físicos, sem renomear ou criar lançadores até revisão e aceite específicos. Preservar créditos, contratos e gates de licença, marca e publicação; VM e CI pendentes; sem remediações reais.
<!-- /validacao:FND-10A -->

<!-- validacao:FND-10B -->
## Validacao registrada — FND-10B

**Data:** 2026-12-03\
**Estado:** Validação técnica Windows aprovada e checklist de regressão desktop e revisão documental 6/6 confirmado pelo mantenedor; evidência pré-commit\
**Branch e base antes do commit:** feature/fnd-10b-compatibilidade / 4f37a0d5105e0f12cece58f92963a55d589d2c2c\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório integral validacao.json de 2026-12-03T19:29:47.771971+00:00: 713 testes (325 PowerShell, 195 Python e 193 C#), 30 etapas aprovadas, compilação sem erros ou avisos.
- SHA-256 técnico: 882318da288b3f9dfee73f4c7d6413f47969beed2f47f29c93341caef34b382a; entradas antes/depois iguais: 135978b514b060b0ac9dfa9dda47e4fb72ece8fee18afc2eea0c48da99905a78. Ambos coincidem com FND-10A.
- SHA-256 StationCare.ps1: 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0 (inalterado); executável desktop habitual: 67cebb671d0baa81d08ba90b59a4f05ac650dd3ddf6c66ac874b72191b523082; pacote desktop habitual: 720f4ed1b89274c834de73ea17238e29efe504c8a40de8edf09a1a9e92a2e88a. Os hashes desktop diferem da execução FND-10A apesar da impressão digital técnica igual; causa não confirmada.
- 195 testes Python em 100,240 s, OK. Quatro arquivos documentais alterados ou novos conforme escopo; Git antes/depois idêntico. Bypass restrito ao processo conforme relatório.
- Etapa build_reproducibility aprovada (BUILD_CHECK_OK), parser oficial PowerShell 5.1 e regressões aprovados.
- Etapa desktop_reproducibility aprovada (DESKTOP_REPRO_OK), SDK 10.0.404, SHA-256 comum dos dois builds temporários nesta validação: 88ce917e87d7fcb739ccba3d1e0e1456f388278d15b4da7122895e1069196283. Não se afirma igualdade com pacote habitual, entre execuções ou entre computadores.
- Inventário estático MIG-01 a MIG-07, estratégia de transição/reversão e critérios de bloqueio em docs/IDENTIDADE_COMPATIBILIDADE.md; consumidores externos não inspecionados e nenhum nome físico ou lançador alterado.
- Checklist declarado pelo mantenedor em 03/12/2026, separado do relatório técnico; sem execução dos BATs, motor elevado ou remediação real.
- Homologação 01/06: Aplicativo inicia sem solicitar UAC.
- Homologação 02/06: Dashboard funciona normalmente.
- Homologação 03/06: Operações administrativas reais permanecem indisponíveis.
- Homologação 04/06: Fechamento e reabertura funcionam normalmente.
- Homologação 05/06: Documento docs/IDENTIDADE_COMPATIBILIDADE.md apresenta os sete grupos MIG-01 a MIG-07.
- Homologação 06/06: Nomes físicos dos três artefatos legados permanecem preservados.

**Pendencias e limites:**

- Integração FND-10B à main e conferência integral do vínculo ao relatório no Windows pendentes; revisar diff e integridade pós-merge.
- Inventário de consumidores externos, decisão sobre migração coordenada ou adaptadores, ensaios de transição e reversão e migração física ainda não executados. Não se afirma compatibilidade em produção.
- Licença original, titularidade, disponibilidade de marca, assinatura e autorização de publicação não confirmadas. Nenhuma release ou redistribuição autorizada.
- Reprodutibilidade desktop limitada às duas compilações no mesmo ambiente e caminho temporário; hashes desktop habituais variaram entre validações com impressão digital técnica igual, causa não confirmada.
- Impressão digital conjunta da base reconstruída localmente diverge da cópia Windows; SHA-256 do motor coincide.
- Execução VM-01 a VM-13, CI, FND-03E, persistência nativa, paridade e demais gates de segurança permanecem pendentes. Nenhum serviço instalado ou remediação real habilitada.

**Proxima acao:** Conferir prévia e aplicação do registrador vinculado ao relatório integral, revisar diff, integrar FND-10B à main e conferir contexto pós-merge. Avaliar SVC-01A: desenho da arquitetura do serviço Windows, identidade, privilégio mínimo, fronteiras de confiança, ciclo de vida, modo portátil e ordem dos gates, consultando ADRs e fontes atuais; escopo documental, sem instalação de serviço ou remediação. Preservar pendências Foundation, licença, marca, assinatura, VM e CI.
<!-- /validacao:FND-10B -->

<!-- validacao:SVC-01B -->
## Validacao registrada — SVC-01B

**Data:** 2026-12-03\
**Estado:** Validação técnica Windows aprovada; laboratório SVC-01B 10/10 e regressão desktop 4/4 declarada pelo mantenedor; integração pendente\
**Branch e base antes do commit:** feature/svc-01a-arquitetura / 731b23fb10f9ab5d0a0b94374573478fbb828b4d\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório integral UTC 2026-12-03T20:45:58.586195+00:00, 725 testes (325 PowerShell, 197 Python, 203 C#), 30/30 etapas, 24 arquivos esperados, Git antes/depois igual; bypass restrito ao processo.
- SHA-256 técnico b9672ee895d28c85bac156cacd8fdf5b5cbf39cabed3d37dc5ff6a47f9b86e29; entradas estáveis 226ff3c28ca92b81050e833fef890cf8f4d7c26f497fdebd1979ca64249b767f.
- SHA-256 motor 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; desktop c20bb5c553ae30ac6395fcf84c2fd8893f9ca1eb2117667e46c1042bfdfc02f5; bundle 0966e363da0de58c678eb8639f9e484113f85aa33d624efa56164e10d35ca5ab; os três coincidem com a validação individual SVC-01A.
- Reprodutibilidade desktop aprovada no SDK 10.0.404; SHA-256 comum dos builds temporários a3ecbeb3c248ea7750c8da358d7c069a1e7beeb20ed62375a75802e93c94e547; não implica igualdade entre execuções.
- 197 testes Python em 105,709 s; 10/10 novos casos C# SVC-01B: limites, cancelamento prévio, zero/UTC, métricas inválidas, amostra vazia, recuperação, backoff, parada durante espera/coleta, prazo e exclusão de sobreposição.
- SVC-01A e PROT-01 referenciam este manifesto em suas evidências individuais. A suíte compartilhada é contada uma única vez; não há aceite documental específico declarado no checklist.
- Homologação 01/04: Aplicativo inicia sem solicitar UAC.
- Homologação 02/04: Dashboard e diagnósticos funcionam normalmente.
- Homologação 03/04: Operações administrativas reais permanecem indisponíveis.
- Homologação 04/04: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Conferência do vínculo integral no Windows e integração pendentes; impressão digital da cópia reconstruída local não coincide com Windows.
- SVC-01A/PROT-01: revisão específica de arquitetura antes da implementação de produção; identidade, ACL, IPC, persistência, SCM, coleta sem sessão, desempenho e recuperação ainda não homologados.
- Prazo cooperativo não garante interrupção de coletor bloqueado; sem monitoramento real ou acesso a perfis.
- PROT-01 é proposta; motores, fontes, licenças, atualização assinada, inspeção, eficácia, coexistência e resposta permanecem pendentes. Nenhuma rede ou quarentena habilitada.
- VM, CI, FND-03E, marca, direitos autorais, assinatura e publicação permanecem pendentes.

**Proxima acao:** Conferir vínculo ao relatório integral, integrar checkpoint e gerar contexto pós-merge. Avançar em SVC-02 por blocos revisáveis: contratos de leitura de máquina e extração de regras puras, sem SCM ou coleta privilegiada, preservando paridade de diagnóstico. Avaliar PROT-02 em paralelo apenas após revisão de desenho; nenhuma rede, licença, instalação ou remediação real sem gates aplicáveis. Manter documentos atualizados a cada incremento.
<!-- /validacao:SVC-01B -->

<!-- validacao:SVC-02B -->
## Validacao registrada — SVC-02B

**Data:** 2026-12-03\
**Estado:** Validação técnica Windows aprovada; regressão desktop 7/7 declarada pelo mantenedor; integração pendente\
**Branch e base antes do commit:** feature/svc-02-monitoramento / 56d219f703196478c71a4b6c53de5b703e94b2ed\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório integral UTC 2026-12-03T21:05:18.386577+00:00; 763 testes (325 PowerShell, 203 Python, 235 C#), 30/30 etapas, 31 arquivos esperados, Git antes/depois igual; bypass restrito ao processo.
- SHA-256 técnico f8a79a91a0b5980735c27b9f33d1c9115aba233a503b61841869ac1830861f82; entradas estáveis 0f9dc336e7de1165e3e256f8ae8db6083fbd6e58058d14f37d0f6167853c1b67.
- SHA-256 motor 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; desktop 9f485896333cbde0e48bf849ff3711006646ac8dfd90b83c450e8bbc6ea01234; bundle 0a0ea6fd0fa8b1e2f48806040a4bb39b81167c4c9d4db2d485f90d7065e3f377; os três coincidem com a validação SVC-02A/DOC-03B.
- Reprodutibilidade desktop aprovada no SDK 10.0.404; SHA-256 comum dos builds temporários 060a112425b21ed24d85cdb137305c2be6da543667ef1e6d882810d782868a3d; não implica igualdade entre execuções.
- 203 testes Python em 86,414 s; oito casos SVC-02A, oito SVC-02B, dez SVC-05A e seis SVC-06A aprovados. DOC-03B coberta por testes Python. A suíte de 737 testes anterior permanece evidência histórica, não somável.
- As cinco entregas referenciam um manifesto canônico; nenhuma conferência manual do contexto pós-merge foi declarada.
- Homologação 01/07: Aplicativo inicia sem solicitar UAC.
- Homologação 02/07: Dashboard e as 14 regras de diagnóstico funcionam normalmente.
- Homologação 03/07: Inventários e diagnósticos complementares funcionam.
- Homologação 04/07: Exportação HTML e JSON funciona normalmente.
- Homologação 05/07: Laboratório de operações permanece exclusivamente simulado.
- Homologação 06/07: Operações administrativas reais permanecem indisponíveis.
- Homologação 07/07: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Conferência do vínculo integral no Windows e integração pendentes; impressão digital da cópia reconstruída local não coincide com Windows.
- DOC-03B: confirmar manualmente reconhecimento do checkpoint SVC-02B no contexto pós-merge; não presumir a partir da regressão desktop.
- SVC-G02/G04 abertos: integração laboratorial entre loop e histórico, provedores reais, identidade dedicada, execução sem sessão, persistência, ACL, configuração protegida, recuperação e benchmarks pendentes.
- PROT-01 permanece proposta; PROT-02 e gates de rede, eficácia e resposta pendentes. Nenhum serviço, rede, quarentena ou remediação real habilitados.
- VM, CI, FND-03E, marca, direitos autorais, assinatura e publicação permanecem pendentes.

**Proxima acao:** Conferir vínculo ao relatório integral, integrar checkpoint e gerar contexto pós-merge. Avançar autonomamente em blocos maiores de integração laboratorial do loop e histórico, contratos de persistência protegida, configuração e provedores de máquina conforme gates; avaliar PROT-02 em paralelo após revisão de desenho. Manter todos os documentos pertinentes atualizados. Sem SCM, rede, remediação real, licença ou publicação sem gates e autorização aplicáveis.
<!-- /validacao:SVC-02B -->

<!-- validacao:SVC-02D -->
## Validacao registrada — SVC-02D

**Data:** 2026-12-03\
**Estado:** Validação técnica Windows aprovada; regressão desktop 4/4 declarada pelo mantenedor; integração pendente\
**Branch e base antes do commit:** feature/svc-monitoramento-integracao / 623e27aee8b34825c88e217b3e59e06b7b0df04e\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório integral UTC 2026-12-03T21:27:02.965586+00:00; 811 testes (325 PowerShell, 207 Python, 279 C#), 30/30 etapas, 26 arquivos esperados, Git antes/depois igual; bypass restrito ao processo.
- SHA-256 técnico f0d5a881eb02b736cbdb111c89cb01e000e209d6c57e2e183d2c591baf78951c; entradas estáveis 4b4f50b7a6181f82939c3a5243d936670d62c90c5941dc89fc658cc25cfc61b9.
- SHA-256 motor 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; desktop 31dfa175437c01f98d22c120534741a825338e21e4b6f731ee9c148b2142cfe1; bundle 41efecd42ffd6aa66e4cd4277d2f85803b9b0b4512c9c83724f4290b7820cc19; os três coincidem com o relatório anterior de 787 testes.
- Reprodutibilidade desktop aprovada no SDK 10.0.404; SHA-256 comum dos builds temporários 4febd70f3b580c9b38944da5499c52e7c448a95f4884ad8d7b1b718dfe767138; não implica igualdade entre execuções.
- 207 testes Python em 101,947 s; SVC-02C 8/8, SVC-05B 8/8, SVC-06B 6/6, SVC-05C 10/10, SVC-02D 6/6 e SVC-06C 6/6. Relatório anterior de 787 testes é evidência histórica, não somável.
- PROT-02A avaliação documental preliminar; nenhuma aprovação de motor ou teste de eficácia. As sete entregas referenciam um único manifesto.
- Homologação 01/04: Aplicativo inicia sem solicitar UAC.
- Homologação 02/04: Dashboard e diagnósticos funcionam normalmente.
- Homologação 03/04: Operações administrativas reais permanecem indisponíveis.
- Homologação 04/04: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Conferência do vínculo integral no Windows e integração pendentes; cópia local reconstruída não equivale ao objeto Git ou impressão digital Windows.
- SVC-G02/G04 abertos: provedores reais, identidade dedicada, execução sem sessão, persistência protegida, ACL, controle de concorrência, durabilidade, origem e rollback, configuração protegida e desempenho pendentes.
- PROT-01 proposta; PROT-02A avaliação documental, sem adoção, eficácia ou direitos confirmados. Gates de rede, detecção e resposta pendentes.
- VM, CI, FND-03E, marca, direitos autorais, assinatura e publicação pendentes. Nenhuma instalação, quarentena, remediação real ou teste em produção.
- Observação visual do mantenedor após checklist: RAM 85% com barra verde e diagnóstico em atenção. Regressão funcional 4/4 preservada; consistência visual não homologada. Corrigir no próximo bloco, sem mudar os limiares CPU/RAM >=85%, disco livre <20% e <10%.

**Proxima acao:** Conferir vínculo ao relatório integral, integrar checkpoint e gerar contexto pós-merge. Avançar em bloco de provedores de máquina somente leitura e desenho de armazenamento protegido, com testes isolados e gates SVC-G02/G04; avaliar contratos de proteção com fixtures inertes e revisão de desenho sem dependência ou feed adotados. Sem instalação SCM, execução em sessão zero, rede do produto, remediação real, licença ou publicação sem gates e autorização aplicáveis. Incluir correção visual DESK-06C no próximo bloco: barras CPU/RAM/disco coerentes com as regras compartilhadas da mesma amostra; verificar limites e estados desconhecidos nos dois temas.
<!-- /validacao:SVC-02D -->

<!-- validacao:SVC-02F -->
## Validacao registrada — SVC-02F

**Data:** 2026-12-04\
**Estado:** Validação técnica Windows aprovada; regressão visual DESK-06C 8/8 anterior aplicável ao bundle idêntico; integração pendente\
**Branch e base antes do commit:** feature/svc-provedores-monitoramento / 87ad22c42edcfa717705c285f3eedd2bffa8d230\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório integral UTC 2026-12-03T21:52:06.563253+00:00: 835 testes (325 PowerShell, 211 Python, 299 C#), 30/30 etapas, 29 arquivos esperados, Git antes/depois igual, bypass restrito ao processo.
- SHA-256 técnico 628ab3521159b79e06880cb734e1a2f8e76c71f18b6ba46ae5499655f8e79fd3; entradas antes/depois iguais 46b78b41a4009ceaeff7ca9d84126681bd44fbe7ab6bb1278cbe4dab7eadc03d.
- SHA-256 motor 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; desktop d9297264f8fe64330a25b19ff99b7452dfa2cafbdb9daaf6dc546bffb46ea678; bundle 9673106b3d618abb20ba5945229b7f3b41871041a98bdb8f5ac96f0cd76bae0a; os três coincidem com relatório de 819 testes.
- Reprodutibilidade desktop aprovada no SDK 10.0.404; SHA-256 comum dos builds temporários 33f3c6e6cacfde67c298f69989fa01a0318dca236169be1dc6f86c24160bbac0; não implica igualdade entre execuções.
- 211 testes Python em 103,276 s; SVC-02E 6/6, SVC-02F 6/6, SVC-05E 8/8. SVC-05D desenho, sem aprovação de armazenamento. Relatório de 819 é histórico, não somável.
- Homologação visual declarada pelo mantenedor após relatório UTC 2026-12-03T21:45:16.478653+00:00 (819 testes); reutilizada exclusivamente para o bundle desktop idêntico; nenhuma nova homologação manual declarada no relatório de 835. Não recebido screenshot novo para inspeção independente.
- Homologação 01/08: Aplicativo inicia sem solicitar UAC.
- Homologação 02/08: CPU e RAM apresentam cores coerentes com o diagnóstico.
- Homologação 03/08: Disco apresenta percentual utilizado, em vez de percentual livre.
- Homologação 04/08: Unidade e capacidades do disco são exibidas corretamente.
- Homologação 05/08: Indicadores permanecem legíveis nos temas claro e escuro.
- Homologação 06/08: Diagnósticos continuam funcionando normalmente.
- Homologação 07/08: Operações administrativas reais permanecem indisponíveis.
- Homologação 08/08: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Vinculação ao relatório integral no Windows e integração pendentes. Cópia local reconstruída não equivale ao objeto Git ou impressão digital técnica Windows; renovar ZIP após merge.
- SVC-G02/G04/G05 abertos: WMI real sob identidade dedicada, execução sem sessão, limites reais de cancelamento e desempenho; armazenamento físico, ACL, durabilidade, recuperação e proteção anti-rollback não demonstrados.
- PROT-01/02 permanecem propostas/avaliação; nenhuma detecção ou eficácia real, feed, motor ou licença adotados.
- DESK-06D/E, DESK-07/DOC-04 planejadas; logo/ícone, splash, assinatura, empacotamento e publicação pendentes. VM, CI, FND-03E, IPC de produção e remediação real pendentes.

**Proxima acao:** Conferir vínculo integral, integrar checkpoint e gerar contexto pós-merge. Renovar cópia dos fontes via git archive do HEAD integrado para reduzir divergências da reconstrução. Preparar laboratório de leitura WMI em VM autorizada, desenho de identidade e armazenamento protegido (SVC-G02/G04/G05), e contratos PROT com fixtures inertes; avançar em blocos maiores onde independentes. DESK-06D/E identidade e abertura originais, DESK-07/DOC-04 distribuição pronta e fontes permanecem planejadas. Sem SCM, execução em sessão zero, rede do produto, remediação real, adoção de dependência, licença ou publicação sem gates e autorização.
<!-- /validacao:SVC-02F -->

<!-- validacao:PROT-06A-CHECKPOINT -->
## Validacao registrada — PROT-06A-CHECKPOINT

**Data:** 2026-12-04\
**Estado:** Validação técnica Windows aprovada; homologação funcional não executada; integração pendente\
**Branch e base antes do commit:** feature/svc-protecao-integracao / 79cb374546dfd90fd8a272e852a8ee7ee37fa473\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório UTC 2026-12-04T14:54:38.772726+00:00: 949 testes, 30/30 etapas, 20 arquivos, Git antes/depois idêntico, compilação sem avisos ou erros.
- PROT-02B 15, PROT-03A 20, SVC-05F 18, PROT-03B 8 C# e 1 Python, PROT-04A 22, PROT-05A 14 e PROT-06A 16 novos casos; SVC-02G harness compilado, coleta real não executada.
- SHA-256 técnico 05dadb2a1e369fba1f6a4e54697926c4512b727b5021f7f411aca154d9876eae; entradas estáveis 01a8b114d9376f99838d297d2a2a0d331245ebc2f5b2e36ec4e5090cc695ecda.
- Motor 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; desktop d00830df23745fc0e1624755ce57ce5efb183152811026251f7c5a67456b94a2; bundle 5c6ddb9de77820426debffbb858284588c47fc3cd52f8b9522581c1601dddd4a; iguais ao relatório anterior desta branch.
- Reprodutibilidade desktop aprovada; SDK 10.0.404.

**Pendencias e limites:**

- Homologação funcional não executada; não reaproveitar homologação visual histórica sem verificar bundle correspondente.
- WMI real, identidade dedicada, ACL e armazenamento físico, SCM e sessão zero pendentes.
- ADR-0009 proposta: sem scanner real, atualização online, monitoramento real, eficácia demonstrada ou remediação.
- Licença, publicação, identidade visual e distribuição pendentes.

**Proxima acao:** Conferir vínculo integral e integrar checkpoint documental; renovar ZIP e contexto após merge. Priorizar homologação WMI em VM autorizada e evolução funcional sob gates; DESK-06D/E e DESK-07/DOC-04 permanecem planejados.
<!-- /validacao:PROT-06A-CHECKPOINT -->

<!-- validacao:SVC-07B-CHECKPOINT -->
## Validacao registrada — SVC-07B-CHECKPOINT

**Data:** 2026-12-04\
**Estado:** Validacao tecnica Windows aprovada; homologacoes praticas parciais declaradas em conversa; integracao Git pendente\
**Branch e base antes do commit:** feature/integracao-funcional-desktop / 10c29f3141b6ffaf89eab68872f9b817d9e2cfc0\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Execucao UTC 2026-12-04T19:16:47.056262+00:00; 30/30 etapas aprovadas, 1033 testes, zero erros/avisos WPF, Git antes/depois identico; SDK 10.0.404 e reprodutibilidade desktop aprovada.
- SHA-256 tecnico 34a0363771047bb149ec466d6289f7e7b43ecd53ab5547353057e7410175f7aa; entradas antes/depois b6ff104b76d2aa55fe3e06cc20f68e3d9cbb772a2c1e0607d8bbf2c08872092c.
- Motor 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; apphost 90ba9d40362a4293ea55a479df4dc143671172cdd91222265f996a43416190b8; bundle 7680e0c98f130fa6ee9ef85a961cca76ac619d95c3577a26119684c36ca3e772. Motor e bundle iguais ao relatorio SVC-05G/H.
- Serie acumulada de testes: DOC-03C 955; DESK-06D 960 previsto, D1 962, D2 967, E 973; DESK-08A/B 981, C/D 989, E/F 1003; SVC-05G/H 1019; SVC-07A/B 1033. Contagens intermediarias nao devem ser somadas.
- Mantenedor confirmou coleta automatica e historico no DESK-08C/D, e graficos e salvar/reabrir no DESK-08E/F em conversa. DESK-06E teve relato de legenda branca e aceite de continuidade, sem checklist numerado; DESK-08A/B teve autorizacao de continuidade sem aceite discriminado.
- SVC-05G/H: 14 casos C# de recuperacao logica aprovados; SVC-07A/B: 14 novos testes Python de avaliador offline incluidos na suite aprovada. Nenhuma medicao real produzida por esses testes.

**Pendencias e limites:**

- Relatorio declara homologacao funcional nao executada; nao converter confirmacoes de conversa em aceite de todos os cenarios.
- Legenda branca da janela, medicao quantitativa de recursos, WMI em VM autorizada, identidade dedicada, ACL, armazenamento fisico, SCM e sessao zero pendentes.
- Limites de recursos propostos, nao aprovados; SVC-G05 aberto. Exportacao manual nao autenticada e nao equivale a armazenamento protegido.
- Nenhuma remediacao real, protecao operacional, autorizacao de publicacao, release ou revisao final de licenca comprovada.
- Base reconstruida localmente nao equivale ao HEAD Windows; verificacao integral do vinculo deve ocorrer na branch original.

**Proxima acao:** Revisar previa e vinculo ao relatorio integral, registrar checkpoint e integrar apenas apos revisao do Git. Renovar ZIP e contexto apos integracao. Priorizar ensaio WMI autorizado em VM e medicao real do consumo; preservar gates de armazenamento fisico, servico, protecao e publicacao.
<!-- /validacao:SVC-07B-CHECKPOINT -->

<!-- validacao:DESK-10C-CHECKPOINT -->
## Validacao registrada — DESK-10C-CHECKPOINT

**Data:** 2026-12-07\
**Estado:** Validacao tecnica Windows aprovada; 38 criterios funcionais declarados em seis blocos; integracao Git pendente\
**Branch e base antes do commit:** feature/ensaio-portatil-recursos / 1fae812fe4b33f3ba599d126486ac85c895c3245\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatorio Windows UTC 2026-12-07T17:35:52.774543+00:00; 1159 testes (325 PowerShell, 483 Python, 351 C#), 30/30 etapas, 61 arquivos antes do registro documental, entradas e Git antes/depois iguais; SDK 10.0.404, build reprodutivel, zero erros/avisos.
- SHA-256 tecnico 8debe4eb93f87c62a93d4c4a1a5d56057204cf425c5a0c581f48b227616d84ac; entradas cfbcfb9cb4ad9df491d162c6a731ca737413813a083b4326a3c6121390f1b6a7.
- Motor 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; apphost c8188e4bf8f3e39a978f31f9dc1891db7c3d430b1baec131bc8b78d26df2b72c; bundle 153b7d4fa8c1bfce452956bc4a03ed099faed18b2e35eabf87a3483f3badec72.
- Serie acumulada desde 1033: SVC-07C/D e DESK-08G 1055; SVC-07E/F 1069; SVC-07G/H 1080; DESK-08H/I 1094; DESK-08J 1103; DESK-09A/B 1111; C/D 1119; E/F 1128; G/H 1138; DESK-10A 1153; B/C 1159. Total adicional 126; contagens nao devem ser somadas.
- Ensaios portateis parciais SVC-07C-H registrados em ENSAIO_RECURSOS.md: coortes e condicoes diferentes, comparativo A/B dispensado, sem atribuicao exclusiva nem aprovacao SVC-G05.
- DESK-08H/I: relatorio manual 5737 ms; security 5020 ms (87,5% da espera observada), sem prova de custo CPU/I/O. DESK-08J: seis testes C# aprovados, abertura confirmada; detalhes internos de latencia nao fornecidos.
- O campo homologacao_funcional do JSON continua nao executada. As 38 declaracoes seguintes foram fornecidas separadamente pelo mantenedor, em seis checklists, e nao sao testes automatizados.
- Homologação 1/38: DESK-09A/B (1111 testes acumulados) — Ausencia da antiga barra superior de ferramentas.
- Homologação 2/38: DESK-09A/B (1111 testes acumulados) — Atualizacao do diagnostico pelo Dashboard.
- Homologação 3/38: DESK-09A/B (1111 testes acumulados) — Exportacao e janela de testes de rede no Diagnostico.
- Homologação 4/38: DESK-09A/B (1111 testes acumulados) — Salvar, abrir historico e consultar detalhes tecnicos.
- Homologação 5/38: DESK-09A/B (1111 testes acumulados) — Controle do monitoramento em Configuracoes.
- Homologação 6/38: DESK-09A/B (1111 testes acumulados) — Indicador de coleta no rodape.
- Homologação 7/38: DESK-09A/B (1111 testes acumulados) — Navegacao, temas e redimensionamento normais.
- Homologação 8/38: DESK-09C/D (1119 testes acumulados) — Exibicao das prioridades do diagnostico.
- Homologação 9/38: DESK-09C/D (1119 testes acumulados) — Funcionamento dos filtros de ferramentas.
- Homologação 10/38: DESK-09C/D (1119 testes acumulados) — Atualizacao do diagnostico pela central.
- Homologação 11/38: DESK-09C/D (1119 testes acumulados) — Abertura da janela de testes de rede sem iniciar sondas.
- Homologação 12/38: DESK-09C/D (1119 testes acumulados) — Atalhos de seguranca e inventario.
- Homologação 13/38: DESK-09C/D (1119 testes acumulados) — Operacoes administrativas permanecem indisponiveis.
- Homologação 14/38: DESK-09C/D (1119 testes acumulados) — Apresentacao visual adequada.
- Homologação 15/38: DESK-09E/F (1128 testes acumulados) — Painel de mudancas na pagina Seguranca.
- Homologação 16/38: DESK-09E/F (1128 testes acumulados) — Painel de alertas recorrentes em Solucoes rapidas.
- Homologação 17/38: DESK-09E/F (1128 testes acumulados) — Comparacao apresentada apos a segunda coleta.
- Homologação 18/38: DESK-09E/F (1128 testes acumulados) — Funcionamento normal das funcionalidades anteriores.
- Homologação 19/38: DESK-09G/H (1138 testes acumulados) — Central de alertas exibida no Dashboard.
- Homologação 20/38: DESK-09G/H (1138 testes acumulados) — Remocao dos antigos cartoes duplicados.
- Homologação 21/38: DESK-09G/H (1138 testes acumulados) — Orientacoes do Defender na pagina Seguranca.
- Homologação 22/38: DESK-09G/H (1138 testes acumulados) — Painel de mudancas do Defender apos duas coletas.
- Homologação 23/38: DESK-09G/H (1138 testes acumulados) — Funcionamento normal das funcionalidades anteriores.
- Homologação 24/38: DESK-10A (1153 testes acumulados) — Painel de salvamento automatico exibido.
- Homologação 25/38: DESK-10A (1153 testes acumulados) — Salvamento desligado por padrao.
- Homologação 26/38: DESK-10A (1153 testes acumulados) — Ativacao e criacao do arquivo JSON.
- Homologação 27/38: DESK-10A (1153 testes acumulados) — Novas coletas acrescentadas ao arquivo.
- Homologação 28/38: DESK-10A (1153 testes acumulados) — Historico preservado apos fechar e reabrir.
- Homologação 29/38: DESK-10A (1153 testes acumulados) — Continuidade ao selecionar o arquivo existente.
- Homologação 30/38: DESK-10A (1153 testes acumulados) — Desativacao interrompe novas gravacoes.
- Homologação 31/38: DESK-10A (1153 testes acumulados) — Funcionamento normal das funcionalidades anteriores.
- Homologação 32/38: DESK-10B/C (1159 testes acumulados) — Botoes de salvar e restaurar preferencias disponiveis.
- Homologação 33/38: DESK-10B/C (1159 testes acumulados) — Tema preservado apos fechar e reabrir.
- Homologação 34/38: DESK-10B/C (1159 testes acumulados) — Efeitos visuais preservados apos reabrir.
- Homologação 35/38: DESK-10B/C (1159 testes acumulados) — Restauracao dos padroes funcionando.
- Homologação 36/38: DESK-10B/C (1159 testes acumulados) — Painel de armazenamento apresentado corretamente.
- Homologação 37/38: DESK-10B/C (1159 testes acumulados) — Monitoramento e historico automatico desligados ao reabrir.
- Homologação 38/38: DESK-10B/C (1159 testes acumulados) — Funcionamento normal das funcionalidades anteriores.

**Pendencias e limites:**

- Os checklists cobrem cenarios funcionais declarados, nao todos os testes negativos, concorrencia, crash ou resistencia a adulteracao. Canal WebView2 exige ensaio negativo real antes da distribuicao; laboratorio opt-in nao e fronteira de seguranca.
- Historico local e preferencias visuais nao autenticados, sem autoridade de remediacao; monitoramento e salvamento automatico desligados por abertura. Preferencia de intervalo persistente adiada.
- Legenda branca, detalhes internos do coletor de seguranca e otimizacao pendentes; comparativo A/B dispensado para continuidade, nao aprovado. SVC-G05 e limites de producao pendentes.
- WMI laboratorial, identidade dedicada, ACL, armazenamento fisico protegido, IPC de producao, SCM, sessao zero, remediacao real e protecao operacional nao aprovados.
- Licenca, assinatura, distribuicao, revisao de marca e publicacao pendentes; nao executar push.
- A copia reconstruida localmente tem fingerprint diferente do Windows; a lista de 61 arquivos coincide, mas nao prova igualdade de bytes. Verificacao integral do relatorio e bundle deve ocorrer no Windows original.

**Proxima acao:** Conferir vinculo ao relatorio integral e previa; registrar e integrar na main local sem publicar. Gerar ZIP e contexto pos-merge. Retomar ADR-0008, SVC-G02 (WMI em VM) e SVC-G03/G04/G05; projetar host separado de leitura com fixtures, sem SCM ou instalacao ate gates e autorizacao.
<!-- /validacao:DESK-10C-CHECKPOINT -->

<!-- validacao:SVC-05J-CHECKPOINT -->
## Validacao registrada — SVC-05J-CHECKPOINT

**Data:** 2026-12-07\
**Estado:** Validação técnica Windows aprovada; regressão 3/3 declarada no SVC-01C; integração Git pendente\
**Branch e base antes do commit:** feature/servico-windows / 03e77863ed70c29e9866a25cacc20422da168c5f\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório Windows UTC 2026-12-07T20:06:25.549097+00:00, SHA-256 2d7a09e08ca61015b7e8c421fae6f741f6b84b16ca19da2bd174d7bf1757da2e: 1230 testes (325 PowerShell, 505 Python, 400 C#), 30/30 etapas, 46 arquivos antes do fechamento, entradas e Git estáveis, build desktop sem erros/avisos e reproduzível (SDK 10.0.404). Oito casos físicos SVC-05J aprovados. Integração Git pendente.
- SHA-256 técnico 95100638e6dc00f4d71bed64014b8f11784b3ec8c5850ee707b5fede1c6da29a; entradas 88592814a0ebd83c51d83ac2e93b5bb5d9d5952fa45b90180e8513854d830968.
- Motor 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; apphost desktop dfac9615ffa0c02c2ddade3a9e033fc68563a1fcd2efa54e0830c060ee896328; bundle 2b9658f4c6935d24456b91752beb2d4c28dd1f4cf0f2c2fdfa7ada00e0e6e96e.
- Série acumulada: 1159 (DESK-10C), 1170 (SVC-01C), 1179 (SVC-01D/E), 1190 (SVC-03A/B), 1207 (SVC-03C/05I/01F), 1219 (SVC-01G/02H-FIX1), 1230 (SVC-05J). Acréscimo de 71, não somar totais.
- Falha MSB3024 no build ReadTests do primeiro SVC-01G/02H, corrigida pelo FIX1 e revalidada com 1219 testes.
- Oito casos SVC-05J: estado vazio, reabertura exata, predecessor, terceira geração, candidatos inválidos, âncora antiga/relógio regressivo, staging interrompido, corrupção sem promoção do predecessor.
- Homologação 1/3: SVC-01C — SentinelCore abriu normalmente.
- Homologação 2/3: SVC-01C — diagnóstico executado normalmente.
- Homologação 3/3: SVC-01C — aplicativo fechou normalmente.
- O campo homologacao_funcional do relatório final permanece nao executada; a regressão acima foi declarada separadamente pelo mantenedor no SVC-01C.

**Pendencias e limites:**

- Aprovação restrita a fixtures e processo finito de laboratório. Sem WMI real, token dedicado, sessão 0, transporte autenticado, ACL de produção, âncora durável, crash real, SCM, remediação ou publicação. Gates SVC-G02 a G07 permanecem abertos. O hash do bundle desktop não cobre ServiceLab.
- SVC-02G/H: ensaio interativo em VM não executado; argumento explícito não comprova isolamento. WMI pode bloquear além do prazo cooperativo.
- SVC-05J: arquivos temporários fictícios em ReadTests, sem integração com ServiceLab, ACL, concorrência entre processos, resistência a reparse/corridas ou durabilidade em crash.
- SVC-03: evidência de identidade sintética; IPC v1 não carrega métricas; streams herdados não são transporte autenticado de produção.
- Licença, marca, assinatura e distribuição pendentes; sem push.
- Cópia reconstruída do ZIP e patches tem fingerprint técnica diferente do Windows; lista de arquivos coincide, não prova igualdade de bytes. Validar vínculo do relatório original pelo registrador no Windows antes de integrar.

**Proxima acao:** Registrar manifesto no Windows original e integrar na main local sem push. Gerar ZIP e contexto pós-merge. Retomar SVC-02G/H em VM autorizada com snapshot e conta padrão, antes de identidade dedicada, IPC, ACL, consumo e instalação; não executar ensaio WMI na estação real.
<!-- /validacao:SVC-05J-CHECKPOINT -->

<!-- validacao:SVC-08C-CHECKPOINT -->
## Validacao registrada — SVC-08C-CHECKPOINT

**Data:** 2026-12-08\
**Estado:** Validacao tecnica Windows e verificacao independente do ZIP aprovadas; integracao Git pendente\
**Branch e base antes do commit:** feature/integracao-servico / e1f7c00c325c13fea6123d5cb23de4353d6146eb\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatorio Windows UTC 2026-12-08T17:36:42.891047+00:00, SHA-256 d4703eee7d31c5359d842df84f4917d11c3095f91274811ceac1863385a25e8e: 1257 testes (325 PowerShell, 532 Python, 400 C#), 31/31 etapas aprovadas, 24 arquivos consistentes, entradas estaveis, build desktop sem avisos/erros; SDK 10.0.404. 27 testes adicionais desde SVC-05J.
- ZIP recebido e verificado independentemente com tools/service_lab_transfer.py verify: SERVICE_LAB_TRANSFER_OK, nove arquivos, CRC sem erro, manifesto vinculado ao relatorio e bundle; SHA-256 ZIP 0b900611e90f1fb1faff19b84f96066350479aa52f645770b00d6cd20b09d60b; bundle c43b439ba2874d9e14cb7e588197dff0141d9f6c2c704088c34246d05cc10894. Sem extracao ou execucao de binarios nesta verificacao.
- SHA-256 tecnico 61ca03910a385e58d330c2c952fa0cf940f5f6dadf7851b27ac94e0ed43de6f0; entradas 42951d59ac9e75f3fbb3cbcecafa2a192814b095c221c1c77ab4958389833358.
- Motor 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; apphost desktop 206c08d7eb59ea94886d76eb39b1926b38f1481e6ddb4bb88daffbe0246f9fb4; bundle desktop cd73a1071cbb8a59ed7f9aa07efd3ff4da6af6c9af7fdf6b7717de9016938809. Iguais ao SVC-01H/08A.
- SVC-01H/08A: 1242 testes e 31 etapas; SVC-08B/C: 1257 testes e 31 etapas; nao somar totais.

**Pendencias e limites:**

- Aprovacao restrita a build, testes e transferencia privada. Sem nova homologacao funcional, WMI real, LocalService, sessao 0, IPC de producao, ACL protegida, SCM, remediacao, assinatura ou publicacao. SVC-G02 a G07 permanecem abertos.
- Verificacao de ZIP nao comprova autenticidade ou seguranca de implantacao; extracao manual na VM e verify-extracted ainda nao realizados.
- Reproducibilidade avaliada no escopo de cada build; hashes isolados variam entre execucoes, sem causa confirmada.
- Copia reconstruida tem HEAD e fingerprint distintos do Windows; validar relatorio original com registrador na estacao.

**Proxima acao:** Registrar manifesto no Windows original, revisar diff e integrar na main local sem push. Preservar ZIP e hashes independentes. Retomar SVC-02G/H somente em VM isolada autorizada com snapshot e conta padrao; demais gates permanecem obrigatorios. Nenhum novo teste privilegiado na estacao.
<!-- /validacao:SVC-08C-CHECKPOINT -->

<!-- validacao:DESK-11H-CHECKPOINT -->
## Validacao registrada — DESK-11H-CHECKPOINT

**Data:** 2026-12-08\
**Estado:** Validacao tecnica Windows e 15/15 criterios funcionais declarados; integracao Git pendente\
**Branch e base antes do commit:** feature/inteligencia-diagnostico / 23acb9061f3fd9c2ea35dd7edbce1681d16207cc\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- DESK-11A/H: relatorio Windows UTC 2026-12-08T18:22:07.616595+00:00, SHA-256 78c530c0ce096d5854b255dcb81b195818c3b8ac76df15c6c368820ba1f3cf46; branch feature/inteligencia-diagnostico, base 23acb9061f3fd9c2ea35dd7edbce1681d16207cc. 1284 testes (325 PowerShell, 559 Python, 400 C#), 31/31 etapas, 23 arquivos consistentes, entradas estaveis, compilacao sem avisos/erros. Mantenedor confirmou 15/15 criterios funcionais em tres grupos de cinco, incluindo os casos condicionais quando aplicaveis; nao forneceu valores ou exemplos especificos de tendencias ou eventos. Suites cumulativas: 1266, 1275 e 1284, nao somar. Sem novas consultas, remediacao, servico instalado, assinatura ou publicacao. Integracao Git pendente.
- 1. DESK-11A/B: Central de alertas com resumo de eventos; secao de recorrencias; filtros; ocultacao durante coleta; temas e fechamento confirmados (5/5).
- 2. DESK-11C/D/E: resumo e primeira prioridade quando existente; painel e lista completa; recorrencia apos segunda coleta quando existente; contexto e limites quando existentes; regressao confirmados (5/5).
- 3. DESK-11F/G/H: tendencias na Central e Historico; comparacoes apos tres coletas validas; indicadores quando aplicaveis sem alterar alertas; ocultacao e isolamento do arquivo importado; regressao e reinicio da janela confirmados (5/5).
- Fingerprint tecnico c21231b9ec38755bc8936489dee8c815abe7f7ce20cca27124ff693a8bec256e; entradas 75b8e73892ec034bbe63772e0b40f2d3e66d0016018019ecce00788a07608d55; motor 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; apphost ecfb8431e765245f6a84d1a3a1be623527ad452d631627376dbe4cce6f184b16; bundle desktop 6184c65ae3c10e32f75fadcbf21c79b4340d248bb4cf467833e04bf91fc13483; bundle ServiceLab 37c11897e09397ad36b0d856199a085bcbb3178a581a7e3778b53acf1fe803db.
- O relatorio tecnico declara homologacao funcional nao executada pelo runner; os 15 criterios sao declaracoes manuais separadas. Legado e ServiceLab iguais ao relatorio anterior; bundle desktop mudou.

**Pendencias e limites:**

- Sem prova de causa, previsao de falha, cobertura continua ou reparo; nenhuma alteracao da severidade das 14 regras. Casos condicionais confirmados pelo mantenedor, sem evidencia de valores individuais.
- Sem otimizacao dos coletores nesta fase. Comparar duracoes antes de modificar consultas; nao inferir CPU a partir de tempo decorrido.
- Servico real, WMI dedicado, armazenamento protegido, remediacao, assinatura, licenca e publicacao pendentes. Copia reconstruida nao substitui a verificacao do registrador no Windows.

**Proxima acao:** Conferir o manifesto e registrar no Windows original; integrar DESK-11H na main local sem push. Antes de otimizar coletores, medir tres ciclos manuais comparaveis pelo painel Historico > Detalhes tecnicos / duracao da ultima coleta (schema 2, detalhes de seguranca), com Auto desligado e sem induzir carga. Preservar cobertura; gates de VM permanecem abertos.
<!-- /validacao:DESK-11H-CHECKPOINT -->

<!-- validacao:DESK-12E-CHECKPOINT -->
## Validacao registrada — DESK-12E-CHECKPOINT

**Data:** 2026-12-08\
**Estado:** 1293 testes e 5/5 criterios funcionais; meta local de latencia atingida em dois ciclos adiados; integracao pendente\
**Branch e base antes do commit:** feature/otimizacao-desempenho / b6ce991bd35f7226fbf6da5b7f9a01c3bd2a8b09\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- DESK-12A/E: relatorio Windows UTC 2026-12-08T18:49:22.401702+00:00, SHA-256 1bd372aeb1458dc88f0d8091f1fcd30ceb6a78da9cfdbeeb2f929d66c4b00726; branch feature/otimizacao-desempenho, base b6ce991bd35f7226fbf6da5b7f9a01c3bd2a8b09. 1293 testes (325 PowerShell, 560 Python, 408 C#), 31/31 etapas, 20 arquivos consistentes, entradas estaveis, compilacao sem erros/avisos. Mantenedor confirmou 5/5 criterios funcionais. Meta exploratoria de latencia abaixo de 2 s atingida em duas coletas com adiamento (908 e 1336 ms; media 1122 ms contra 5945,33 ms em tres ciclos anteriores; reducao 81,13%). Nova tentativa: 6800 ms, BitLocker acesso_negado 5015 ms. Integracao Git pendente.
- 1. CONFIRMADO pelo mantenedor: BitLocker permanece desconhecido apos acesso negado e durante o adiamento.
- 2. CONFIRMADO pelo mantenedor: As 14 regras continuam disponiveis e as demais consultas funcionam.
- 3. CONFIRMADO pelo mantenedor: A orientacao informa o motivo do adiamento.
- 4. CONFIRMADO pelo mantenedor: Ao fechar e reabrir o aplicativo, ocorre uma nova tentativa.
- 5. CONFIRMADO pelo mantenedor: Navegacao, temas, atualizacao e fechamento continuam funcionando.
- Antes schema 2, manual, sem timeout: total 5954/5906/5976 ms, seguranca 5015/5034/5014, BitLocker falha 5014/5029/5010. Depois schema 3, manual, sem timeout: total 908/6800/1336 ms; seguranca 2/5028/3; BitLocker adiada_acesso_negado 0, acesso_negado 5015, adiada_acesso_negado 1 ms. Todas as dez fontes principais retornaram; isso nao implica cobertura completa. WSC e Defender retornaram em todos os ciclos. JSON nao identifica reabertura, confirmada separadamente pelo mantenedor.
- Fingerprint tecnico da4f6e421dab2b19e1d4e4d0cd724d1b34b22c1dbd9aa9c33ab300074994437f; entradas 416dd24bd7daffdf9c8ccdf388b0bea872866577f40d676c6b814666fd5d46ef; motor 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; apphost 7297d5da90642b8f3c0c29621289f733c0769fdfb34c231bdcd0b30245568e96; bundle desktop 6dd5a3741fe6cfbcdd8ed0a0a122c0cd996a7d5bf38e63a0269e5b3606780d16; bundle ServiceLab 8aff793604d71fdda66894b711e96a63d6c6082c9c832391e45a19709361c8d9. SDK 10.0.404, builds reproduziveis aprovados no relatorio.
- Motor legado igual ao DESK-11H; apphost e bundles desktop e ServiceLab diferentes. Fontes ServiceLab nao constam do diff; causa da mudanca de hash nao comprovada. Transferencia ServiceLab anterior continua evidencia historica, nao corresponde ao novo bundle. Homologacao funcional nao executada pelo runner, declarada separadamente.

**Pendencias e limites:**

- Comparacao de latencia de uma estacao, tres amostras antes e duas adiadas depois; nao representa todos os ciclos, CPU, memoria, I/O ou outras estacoes. Primeira tentativa e nova tentativa apos expirar podem permanecer lentas. SEC-004 desconhecido durante negativa/adiamento; 14 regras mantidas, cobertura BitLocker indisponivel. Sem nova prova de protecao, servico, remediacao ou gate de VM.
- Expiracao de 15 min e recuperacao com nova leitura cobertas por fixtures C#; nao houve ensaio real de expiracao ou mudanca de permissoes. Nenhuma elevacao ou alteracao de politica para homologar.
- Copia reconstruida difere em fingerprint tecnico do Windows; registrador deve conferir o relatorio integral e os bundles locais antes de integrar.

**Proxima acao:** Conferir manifesto e hashes no Windows original; integrar DESK-12E na main local sem push. Depois revisar PROT e ADR-0009 para protecao complementar nao invasiva, preservando autorizacao e gates de VM; avaliar custo de CPU/RAM/I/O separadamente.
<!-- /validacao:DESK-12E-CHECKPOINT -->

<!-- validacao:PROT-06B-CHECKPOINT -->
## Validacao registrada — PROT-06B-CHECKPOINT

**Data:** 2026-12-08\
**Estado:** 1300 testes e 5/5 criterios funcionais; integracao pendente\
**Branch e base antes do commit:** feature/protecao-complementar / 933daf576e66c01b1d258e8216afb855db825a7d\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- PROT-04B/05B/06B: relatorio Windows UTC 2026-12-08T19:07:24.422659+00:00, SHA-256 8b0bbea426f54712c5baa937e5206aaf3471a365c3bec1b8c31df8d2aba8d124; branch feature/protecao-complementar, base 933daf576e66c01b1d258e8216afb855db825a7d. 1300 testes (325 PowerShell, 567 Python, 408 C#), 31/31 etapas, 17 arquivos consistentes, entradas estaveis, compilacao sem erros/avisos. Mantenedor confirmou 5/5 criterios funcionais. Revisao passiva de postura, sem novas consultas ou motor de deteccao; integracao pendente.
- 1. CONFIRMADO pelo mantenedor: Seguranca apresenta a nova Revisao passiva de protecao e o Dashboard resume a cobertura.
- 2. CONFIRMADO pelo mantenedor: Condicoes nao confirmadas sao separadas dos alertas, incluindo o BitLocker.
- 3. CONFIRMADO pelo mantenedor: As orientacoes sobre o Defender sao coerentes com os indicadores apresentados, quando aplicaveis.
- 4. CONFIRMADO pelo mantenedor: Uma nova coleta oculta a revisao anterior e o historico importado nao interfere na revisao local.
- 5. CONFIRMADO pelo mantenedor: As 14 regras, temas, navegacao e fechamento continuam funcionando.
- sha256_tecnico b61f7647f52df925b6b1f61537b773b5688575ec75b5cf171a38875cf166afe1; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop ad99b980f6c05f672dedcc1ad0bef229a8b0c8c3635e23bf3264c4a0ee53d6b6; sha256_desktop_bundle bc9a09e264b0ee1be05be950b8fa2ffe100ed233d0e47d0b34934a2f9aa10856; sha256_service_lab_bundle f7fdad58e4d80ab9569ba754f5ce4a1120ac17ef1ea405d6c708ed6473829f9e; sha256_entradas_depois bc847c52b81ce8a6be291206f449fca6ed9a3cf8a89e888098249b9b42b7516e. SDK 10.0.404; builds reproduziveis aprovados no relatorio.
- Motor legado igual ao DESK-12E; homologacao funcional nao executada pelo runner, declarada separadamente.

**Pendencias e limites:**

- ADR-0009 continua proposta; sem inspeção de arquivos, coleta comportamental real, perfil efetivo, inteligencia de ameacas ativa, eficacia antivirus, notificacoes do SO, resposta, quarentena, elevacao ou gate de VM. Cobertura conhecida nao significa protecao integral.
- Nenhuma medicao de custo CPU/RAM/I/O ou latencia apos esta entrega. A meta de latencia DESK-12E e evidencia historica de dois ciclos adiados, nao uma nova medicao.
- Fingerprint tecnico da copia reconstruida 6db02f23cf52854a1a5ce1280c20a17a6ef2c8d2451f29cb6682778c6c223c19 difere do Windows; registrador deve conferir o relatorio integral e ambos os bundles locais. Hashes apphost e ServiceLab mudaram desde DESK-12E; fontes ServiceLab nao constam do diff; causa nao demonstrada. Transferencia anterior permanece historica.

**Proxima acao:** Conferir manifesto e hashes no Windows original; integrar PROT-06B na main local sem push. Gerar ZIP e CONTEXTO_IA completos se trocar de conversa. Depois revisar PROT-04/03 e ADR-0009 para inspeção local explicitamente solicitada de arquivo benigno selecionado, com limites, cancelamento, cobertura e hash sem veredito; assinatura, confianca, rede, perfis reais, comportamento e resposta dependem de gates e revisao. Nenhuma remediacao ou elevacao.
<!-- /validacao:PROT-06B-CHECKPOINT -->

<!-- validacao:PROT-04D-CHECKPOINT -->
## Validacao registrada — PROT-04D-CHECKPOINT

**Data:** 2026-12-08\
**Estado:** 1313 testes e 5/5 criterios funcionais; integracao pendente\
**Branch e base antes do commit:** feature/inspecao-integridade / 503a5a8f724dba2226903c76647b3d6555301586\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- PROT-04C/04D: relatorio Windows UTC 2026-12-08T19:25:52.109349+00:00, SHA-256 982705d89c6e9ccbd0f321c20a6c0ff2028a5abf253a8b3e49f2b25b4e6379dd; branch feature/inspecao-integridade, base 503a5a8f724dba2226903c76647b3d6555301586. 1313 testes (325 PowerShell, 572 Python, 416 C#), 31/31 etapas, 27 caminhos conferidos e consistentes, entradas estaveis, compilacao desktop sem erros/avisos. Mantenedor confirmou 5/5 criterios funcionais. Inspecao local de arquivo benigno e comparacao SHA-256; integracao pendente. PROT-06B integrado na main 503a5a8 segundo contexto Windows.
- 1. CONFIRMADO pelo mantenedor: A página Segurança apresenta a nova opção e abre a janela nativa de integridade.
- 2. CONFIRMADO pelo mantenedor: O SHA-256 e o tamanho do arquivo correspondem aos valores apresentados pelo Windows.
- 3. CONFIRMADO pelo mantenedor: A comparação identifica corretamente hashes coincidentes e divergentes; editar a entrada limpa o resultado anterior.
- 4. CONFIRMADO pelo mantenedor: Caminho local inexistente ou referência inválida são recusados sem reaproveitar resultados anteriores.
- 5. CONFIRMADO pelo mantenedor: As 14 regras, revisão passiva, temas, atualização, navegação e fechamento continuam funcionando.
- sha256_tecnico 57d0aac743faed0e023cc428d8d577197d07366d048d97d46a3944065ed5c6cd; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop d3e0b6f30780cb32089e50f4ae15297e52531ad7ad951052b4e09bad5d2a0b25; sha256_desktop_bundle 5458e0881983d00ec83a3f732a7d55fe699a69a60c6dae252c63bd2d0b74dfcd; sha256_service_lab_bundle ad791fadccf0a96c2effb6dede2c01e32e50e285e9c126d687a99b6b9b9f7daa; sha256_entradas_depois 19cb127e1f4625fc6b4b120e118a3aa5d8b9e07afab0edcb06f4908a03ffc00c. SDK 10.0.404; builds reproduziveis aprovados no relatorio.
- Motor legado igual ao PROT-06B; homologacao funcional nao executada pelo runner, declarada separadamente.

**Pendencias e limites:**

- Escopo: um arquivo benigno autorizado, caminho absoluto local digitado/colado, 16 MiB, prazo cooperativo de 20 s. Verificacoes de caminho e atributos best effort; nao comprovam identidade por handle, ausencia de corridas, redirecionamento SUBST ou isolamento hostil. Leitura pode gerar efeitos normais do SO/antivirus; cancelamento real nao foi declarado separadamente. Referencia SHA-256 nao autenticada; igualdade nao demonstra seguranca.
- ADR-0009 continua proposta. Sem veredito de malware, assinatura digital, reputacao, inteligencia ativa, comportamento real, perfis efetivos, resposta, quarentena, elevacao ou homologacao VM. Nenhuma nova medicao de CPU/RAM/I/O ou latencia.
- Fingerprint tecnico da copia reconstruida f3457de06cac1182be7b6a8c1f4761508c8ae2fd50803e582e9cdd80784845a7 difere do Windows; registrador deve conferir relatorio integral e bundles no Windows original. Hashes desktop e ServiceLab mudaram desde PROT-06B; fontes ServiceLab nao constam do diff; causa da mudanca ServiceLab nao comprovada. Transferencia anterior permanece historica.

**Proxima acao:** Conferir manifesto e hashes no Windows original; integrar PROT-04D na main local sem push. Gerar ZIP e CONTEXTO_IA completos. Antes de ampliar inspecao, revisar limites de identidade por handle, politica de confianca de assinaturas (cadeia, revogacao, offline e catalogos) e testes benignos; evoluir PROT-03/04 apenas com gates aplicaveis. Nao executar malware, remediacao, instalacao de servico ou testes privilegiados fora da VM autorizada.
<!-- /validacao:PROT-04D-CHECKPOINT -->

<!-- validacao:PROT-04F-CHECKPOINT -->
## Validacao registrada — PROT-04F-CHECKPOINT

**Data:** 2026-12-08\
**Estado:** 1325 testes e 5/5 criterios funcionais; integracao pendente\
**Branch e base antes do commit:** feature/assinatura-authenticode / 6de250ce074c69d75d3425b07684195965bbd559\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- PROT-04E/F: relatorio Windows UTC 2026-12-08T19:40:30.722267+00:00, SHA-256 dc132324c1f93db5ddf9ddeb07a7d83586f44b631e84a9392d33f6768b14ab91; branch feature/assinatura-authenticode, base 6de250ce074c69d75d3425b07684195965bbd559. 1325 testes (325 PowerShell, 576 Python, 424 C#), 31/31 etapas, 23 caminhos conferidos e consistentes, entradas estaveis, compilacao desktop sem erros/avisos. Mantenedor confirmou 5/5 criterios funcionais e enviou tres capturas de consultas benignas. Integracao pendente. PROT-04D integrado na main 6de250c segundo contexto Windows.
- Homologação 1/5: CONFIRMADO pelo mantenedor: A opção Authenticode aparece desmarcada por padrão e o TXT continua apresentando o SHA-256 corretamente.
- Homologação 2/5: CONFIRMADO pelo mantenedor: Ao ativar a opção para um TXT, o aplicativo informa formato fora do escopo.
- Homologação 3/5: CONFIRMADO pelo mantenedor: Um executável benigno com assinatura incorporada conhecida apresenta estado e código de avaliação.
- Homologação 4/5: CONFIRMADO pelo mantenedor: Um executável benigno conhecido como não assinado apresenta resultado coerente, sem classificação automática como malware.
- Homologação 5/5: CONFIRMADO pelo mantenedor: Alterar as entradas limpa o resultado anterior; as 14 regras, revisão passiva, temas, navegação, atualização e fechamento continuam funcionando.
- Captura SentinelCore.exe: 192000 bytes, SHA-256 d60611041e138acea874320a4e60e857579eca3e2fac504a1f742c669a1351af igual ao executavel do relatorio, assinatura nao localizada 0x800B0100.
- Captura notepad.exe: 360448 bytes, assinatura nao localizada 0x800B0100; existencia de assinatura por catalogo nao determinada, nao constitui falha nem prova de adulteracao.
- Captura chrome.exe: 4264600 bytes, aceita pela politica local do Windows 0x00000000; sem referencia SHA-256, sem verificacao atual de revogacao. Nao comprova publicador, cadeia independente ou assinatura incorporada por verificacao separada.
- sha256_tecnico 301dbdbcd44ff054aaed530a9a39a93645cc366902779b8e3d88e188a5d6869f; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop d60611041e138acea874320a4e60e857579eca3e2fac504a1f742c669a1351af; sha256_desktop_bundle 5d2241237a1cd72e4bae81ba9e32071808f0b299fcc6c89db147825503d194a2; sha256_service_lab_bundle ed64dda83321a1b8282b6c1f72918ffd08b9dd4c424f451646c564180f5fa662; sha256_entradas_depois 1890f248502b5a2f3058ca2bdc6bcf8069b3c156ba50beee490d59c0869a815e. SDK 10.0.404; builds reproduziveis aprovados no relatorio.
- Motor legado igual ao PROT-04D; homologacao funcional nao executada pelo runner, declarada separadamente.

**Pendencias e limites:**

- Escopo benigno: um arquivo local, EXE/DLL opt-in, 16 MiB, prazo cooperativo 20 s. WinVerifyTrust pode bloquear ate retornar; nao foi medido trafego do SO ou testado cancelamento real separadamente. Sem garantia de identidade contra corridas de caminho ou isolamento hostil.
- ADR-0009 permanece proposta. Sem revogacao atual, pesquisa explicita de catalogos, extracao de publicador/certificado, avaliacao independente de cadeia, timestamp individual ou todas as assinaturas. Aceite local nao e veredito de seguranca. Sem inteligencia ativa, comportamento real, perfis efetivos, quarentena, remediacao, VM ou distribuicao. Nenhuma nova medicao de CPU/RAM/I/O.
- Fingerprint tecnico da copia reconstruida d5b0c6953f0ae959a789e58ba4bb18dae6d2b4a885b59def456204cbc565aa22 difere do Windows; registrador deve conferir relatorio integral e bundles no Windows original. Hash do ServiceLab mudou desde PROT-04D sem fontes ServiceLab no diff; causa nao comprovada. Transferencia anterior permanece historica.

**Proxima acao:** Conferir manifesto e hashes no Windows original; integrar PROT-04F na main local sem push. Gerar ZIP e CONTEXTO_IA completos. Revisar extracao do publicador a partir do mesmo estado de confianca, vida util dos handles e dados de certificado, limites de revogacao, cadeia e catalogos; evoluir inteligencia apenas com fontes autorizadas e gates aplicaveis. Nao executar malware, remediacao, instalacao de servico ou testes privilegiados fora da VM autorizada.
<!-- /validacao:PROT-04F-CHECKPOINT -->

<!-- validacao:PROT-04H-CHECKPOINT -->
## Validacao registrada — PROT-04H-CHECKPOINT

**Data:** 2026-12-08\
**Estado:** 1333 testes e 5/5 criterios funcionais confirmados; integracao pendente\
**Branch e base antes do commit:** feature/certificado-signatario / a5710a4971001234fe3b72ed7af71ec0ab5e8bba\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- PROT-04G/H: PROT-04F integrado na main a5710a4 conforme contexto Windows; relatorio Windows UTC 2026-12-08T20:04:36.074358+00:00, SHA-256 7001b9b8f9df1ddbc19b780b87c708569952598cf79234d39bf2aa821cc39b46; branch feature/certificado-signatario, base a5710a4971001234fe3b72ed7af71ec0ab5e8bba. 1333 testes (325 PowerShell, 578 Python, 430 C#), 31/31 etapas, 6/6 novos casos C#, desktop sem erros/avisos, entradas e estado Git estaveis. Mantenedor confirmou 5/5 criterios funcionais; duas capturas benignas. Integracao PROT-04H pendente.
- Homologação 1/5: CONFIRMADO: A opção Authenticode permanece desmarcada por padrão e a verificação de TXT funciona corretamente, inclusive com o tratamento de formato fora do escopo.
- Homologação 2/5: CONFIRMADO: O executável assinado apresenta corretamente os dados do certificado.
- Homologação 3/5: CONFIRMADO: O executável sem assinatura localizada apresenta resultado coerente, sem classificação como malware.
- Homologação 4/5: CONFIRMADO: Alterar as entradas limpa os resultados anteriores.
- Homologação 5/5: CONFIRMADO: As 14 regras, revisão passiva, temas, navegação, atualização e fechamento continuam funcionando.
- Captura de executavel identificado pelo mantenedor como Chrome: 4264600 bytes, retorno 0x00000000, subject Google LLC, emissor DigiCert Trusted G4 Code Signing RSA4096 SHA384 2021 CA1, datas declaradas 2024-04-08 a 2027-04-10 UTC, SHA-256 do certificado exibido. Sem comparacao independente das propriedades do certificado documentada.
- Captura SentinelCore.exe: 192000 bytes, retorno 0x800B0100, detalhes indisponiveis, SHA-256 do arquivo igual ao relatorio; nenhuma classificacao de malware.
- Hashes do relatorio: sha256_tecnico 4745b1138e1ac72ebed213da6c03742e1ac06a319c2908f7b117c43869bfbc9f; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop 21825717138045b8a839625b3d728bc995254730058b420a1bfe415c9e7f80ee; sha256_desktop_bundle aa82cc5aa4c20b3b4f22ddf62fc0f290595ac4ef55211e53fd6ca06c73ccfd47; sha256_service_lab_bundle b2f103922e9e0adb5fb6eff2cefc387a16f475586df12aad5ee22b480ee57588; sha256_entradas_depois af5da2a9c7bf6814afc64e76b196b89f618fc41db4543d2f1ddb5b3225326032.
- Runner com bypass por processo registrado; homologacao funcional nao executada pelo runner, confirmada separadamente pelo mantenedor.

**Pendencias e limites:**

- Somente arquivo benigno local autorizado ate 16 MiB, EXE/DLL opt-in, prazo cooperativo 20 s; chamada nativa pode bloquear. Sem isolamento hostil, garantia contra corrida de caminho, medicao de trafego do SO ou de consumo de recursos.
- Primeiro signatario exposto pelo provedor apos retorno zero; subject e emissor declarados, sem prova de identidade juridica, cadeia independente, revogacao atual, carimbo de tempo, pesquisa explicita de catalogos ou todas as assinaturas. Aceite local nao garante ausencia de malware. Comparacao independente com propriedades do certificado nao documentada.
- Fingerprint da copia reconstruida divergiu anteriormente do Windows; vinculo integral precisa ser confirmado pelo registrador na maquina original. Sem VM, remediacao, instalacao, inteligencia ativa ou distribuicao; ADR-0009 permanece proposta.

**Proxima acao:** Conferir vinculo ao relatorio integral no Windows original; integrar PROT-04H na main local sem push e arquivar patches concluidos. Aplicar DOC-03D em branch propria apos conferir a base; priorizar fluxo operacional e contexto em todos os modos. Depois evoluir UX de seguranca simplificada e avancada, catalogo visual local com icones, resolucao conservadora de executaveis, inspecao individual e lote com limites; conciliar roadmap e gates. Sem remediacao, malware real, servico privilegiado, licenca ou publicacao sem autorizacao.
<!-- /validacao:PROT-04H-CHECKPOINT -->

## 2026-12-08 — DOC-03D (candidato)

Mantenedor aprovou padronizar pastas Pendentes/Aplicados, comandos, continuidade independente do chat e UX simplificada com catálogo visual local, seleção individual e lote futuro. Gerador inclui fluxo e próxima ação antes de históricos nos quatro modos; sem alteração de runtime. Base esperada: PROT-04H após merge; patch preparado sobre cópia local com PROT-04G/H aplicado. Verificar compatibilidade após fechamento; não misturar a nova validação com a anterior. Homologação Windows e novo chat pendentes.

<!-- validacao:DOC-03D-CHECKPOINT -->
## Validacao registrada — DOC-03D-CHECKPOINT

**Data:** 2026-12-08\
**Estado:** 1337 testes e 6/6 criterios funcionais confirmados; integracao e teste de novo chat pendentes\
**Branch e base antes do commit:** feature/continuidade-operacional / 48ce039d8e47aeeee1fb88be5e96a6cf7545cb62\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- DOC-03D: PROT-04H integrado na main 48ce039 (implementacao d751a74) conforme Git Windows mostrado pelo mantenedor. Relatorio Windows UTC 2026-12-08T21:20:58.020601+00:00, SHA-256 94a01f0ef348a0d28d5c8af062446b3fdd1aa33275a5f9fe986def29ca2428f2; 1337 testes (325 PowerShell, 582 Python, 430 C#), 31/31 etapas, desktop sem erros/avisos, entradas e estado Git estaveis. Mantenedor confirmou 6/6 criterios funcionais. Integracao DOC-03D e teste de retomada em novo chat pendentes.
- Homologação 1/6: CONFIRMADO: Os quatro modos de geração de contexto funcionam corretamente.
- Homologação 2/6: CONFIRMADO: Os caminhos das pastas Pendentes e Aplicados estão presentes, assim como os comandos padronizados de aplicação de patches.
- Homologação 3/6: CONFIRMADO: As condições de utilização do --permitir-bypass estão documentadas.
- Homologação 4/6: CONFIRMADO: O contexto apresenta o estado Git e a próxima ação antes dos grandes trechos históricos.
- Homologação 5/6: CONFIRMADO: O roadmap contempla a central de segurança simplificada, catálogo visual de aplicativos e inspeção em lote.
- Homologação 6/6: CONFIRMADO: O SentinelCore continua abrindo normalmente, com as 14 regras, navegação, temas e fechamento funcionando.
- Hashes do relatorio: sha256_tecnico 07438855235b048f8c18a2d2751dd9a6f4a74f5c478ac45814863460462cd94b; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop 75feb50bb509437d68fe873bff4a2a3e693c7425c970d4067f60ac90243e336f; sha256_desktop_bundle 8fcf2192377e3715a0cfef6b5bd73bf4d336889f4a33b18bfb057ff0366100ad; sha256_service_lab_bundle 89cf828a6ea08347739071e9b615b9f77c039bb9f3a4a7cb588015313f84bd31; sha256_entradas_depois 33e3b93888a649ba0d4463ccb2270cd129ccc88e33546386339ba88f2e88030a.
- Runner com bypass por processo registrado; homologacao funcional nao executada pelo runner, confirmada separadamente pelo mantenedor.

**Pendencias e limites:**

- Teste real de retomada apos merge permanece pendente; os quatro modos foram confirmados pelo mantenedor, mas o contexto completo gerado nesta branch nao foi compartilhado para inspecao independente. A confirmacao nao garante cumprimento futuro das instrucoes por outra IA.
- Hashes dos pacotes desktop e ServiceLab diferem do relatorio PROT-04H, embora os novos builds sejam reproduziveis e o diff reportado nao altere runtime. Causa nao investigada; nao afirmar igualdade binaria entre entregas. Conferir vinculo atual ao relatorio integral na maquina Windows original.
- PROT-04I a M sao planejamento, nao implementacao; preservar limites de leitura, privacidade, offline e nao equiparar assinatura a ausencia de malware. Gates Windows/VM, remediacao, licenca e publicacao continuam aplicaveis.

**Proxima acao:** Conferir vinculo ao relatorio integral no Windows original, integrar DOC-03D na main local sem push e arquivar patches concluidos. Gerar ZIP de HEAD e contexto completo revisado; testar retomada em novo chat sem depender do historico anterior, conferir branch/base, fluxo operacional, comandos e proxima tarefa. Registrar resultado em evidencia posterior; nao repetir homologacao ja confirmada. Avancar em PROT-04I/J (central simplificada e catalogo visual local com icones, pesquisa e seletor), depois K/L (resolucao conservadora de executaveis e inspecao individual) e M (lote, progresso, cancelamento e limites) conforme gates; agrupar incrementos independentes. Sem remediacao, malware real, rede do produto, servico privilegiado, licenca ou publicacao sem autorizacao.
<!-- /validacao:DOC-03D-CHECKPOINT -->

<!-- validacao:PROT-04I-CHECKPOINT -->
## Validacao registrada — PROT-04I-CHECKPOINT

**Data:** 2026-12-09\
**Estado:** 1349 testes e 6/6 critérios funcionais confirmados no escopo inicial; integração pendente\
**Branch e base antes do commit:** feature/inspecao-visual-aplicativos / 4fa448a8547bf9fdd21b3af245f4217642a7c1b1\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- DOC-03D: base main 4fa448a8547bf9fdd21b3af245f4217642a7c1b1 registrada em relatório Windows limpo; integração informada pelo mantenedor, teste de novo chat pendente. PROT-04I e fundação parcial J/K/L: relatório Windows UTC 2026-12-09T13:16:18.660376+00:00, SHA-256 6382be68d28d5950187756a7ea1dd4c72e482ca38f1136235723e550facb89f9; 1349 testes (325 PowerShell, 586 Python, 438 C#), 31/31 etapas, 23 caminhos e entradas estáveis, desktop sem erros/avisos. Mantenedor confirmou 6/6 critérios funcionais; integração pendente. Sem ícones reais, resolução completa, lote ou mudança de orçamento.
- Homologação 1/6: CONFIRMADO pelo mantenedor: A nova janela abre corretamente, respeita os temas e permite navegação pelo teclado. A listagem só começa mediante solicitação.
- Homologação 2/6: CONFIRMADO pelo mantenedor: A listagem apresenta os registros, pictogramas e cobertura. A pesquisa por nome, fabricante e versão funciona, inclusive quando não há resultados.
- Homologação 3/6: CONFIRMADO pelo mantenedor: A seleção apresenta o caminho sugerido, respeita a recusa de confirmação e permite seleção manual quando não há sugestão.
- Homologação 4/6: CONFIRMADO pelo mantenedor: O seletor nativo funciona, o TXT apresenta SHA-256 nos detalhes e o Authenticode permanece opcional, com tratamento de formato fora do escopo.
- Homologação 5/6: CONFIRMADO pelo mantenedor: Os executáveis benignos assinados e não assinados apresentam resultados coerentes, sem classificação como malware. Alterar as entradas limpa os resultados anteriores.
- Homologação 6/6: CONFIRMADO pelo mantenedor: O cancelamento, fechamento, 14 regras, revisão passiva, atualização, navegação e temas continuam funcionando.
- Hashes do relatório: sha256_tecnico 3354481a81bd876ae94be787c4e5c5b65b240d481c8db4f70c89b051c93d349e; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop 237390af40041f7c9da4b8a2c4aba13bcb2f4ffbbe0024874fde77ee6afd36b8; sha256_desktop_bundle 393027ca7e594df35ffdc25d21acd55cbe69376e13c7ea6eb40d446572e16c1c; sha256_service_lab_bundle b00d1c2b96c7a5af981d6928c453b7734f6be8ed30fc6462e2b6721ccae20023; sha256_entradas_depois 46aef62169e9da014900dbbe0fa852aa095905807f97d080a0adf3ba19536446.
- Runner com bypass por processo registrado; homologação não executada pelo runner, confirmada separadamente pelo mantenedor.

**Pendencias e limites:**

- Mantenedor reiterou em 09/12/2026: listar apps com seus ícones e analisar o escolhido, em vez de apontar para o arquivo. Requisito prioritário do complemento J/K/L; não é funcionalidade já entregue.
- Ícones originais locais, cobertura de fontes adicionais, resolução conservadora aprimorada, fluxo direto pelo app, orçamento de arquivos maiores e progresso granular ainda pendentes. Fallback manual quando alvo desconhecido/ambíguo; não executar apps ou comandos de registro.
- Sem captura visual da nova janela nesta homologação; aceite funcional declarado pelo mantenedor, não inspeção visual independente. Teste de retomada em novo chat pendente.
- Limite vigente 16 MiB, prazo cooperativo 20 s; escopo benigno, sem isolamento contra arquivos hostis ou corrida de caminhos, sem veredito de malware, cadeia independente ou revogação atual. Lote, remediação e publicação não autorizados neste checkpoint.

**Proxima acao:** Conferir manifesto no Windows, integrar PROT-04I-CHECKPOINT localmente e arquivar patches. Gerar ZIP de HEAD e contexto completo revisado. Priorizar complemento PROT-04J/K/L: catálogo de aplicativos como tela principal, carregamento ao abrir por gesto explícito de acesso à inspeção, ícones locais originais quando disponíveis com fallback genérico, pesquisa e análise do aplicativo selecionado sem digitar ou procurar caminho quando alvo inequívoco. Identificar alvo de modo conservador, apresentar arquivo real e limites, pedir confirmação quando necessária e manter seleção manual como alternativa. Cobertura explícita, incluir novas fontes (Store, atalhos etc.) somente após revisão; não prometer todos os apps. Rever orçamento de 16 MiB com testes de recursos antes de ampliar. Preservar Authenticode opt-in, cancelamento e ausência de veredito de malware. PROT-04M lote depois; sem rede, execução de apps, remediação ou publicação. Teste de novo chat pendente.
<!-- /validacao:PROT-04I-CHECKPOINT -->

<!-- validacao:PROT-04J-L-CHECKPOINT -->
## Validacao registrada — PROT-04J-L-CHECKPOINT

**Data:** 2026-12-09\
**Estado:** 1358 testes e 7/7 critérios do refinamento visual confirmados; integração pendente; escopo J/L parcial\
**Branch e base antes do commit:** feature/catalogo-visual-apps / a5fb4c62ccd7f346c60c2afc77e8338f95600135\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- PROT-04J/L: Windows 09/12/2026, 1358 testes (325 PowerShell, 591 Python, 442 C#), 31/31 etapas, desktop sem erros/avisos, 18 caminhos e entradas estáveis; base a5fb4c62ccd7f346c60c2afc77e8338f95600135 confirma o HEAD pré-commit deste bloco. Relatório SHA-256 5752cda24d1d6538787a5c3caa3fa9cd9337e0260d95dfa3b2110942cf51a87c; sete critérios de refinamento confirmados pelo mantenedor; integração pendente. Catálogo automático, ícones locais elegíveis e fallback, seleção por app com confirmação do arquivo; resolução, orçamento e cobertura ainda parciais.
- Primeiro relatório Windows: 1356 testes; capturas mostram 23 registros, 10 ícones locais, AnyDesk com alvo sugerido e Dell SubAgent sem alvo; fundos brancos em botões desabilitados. Refinamento usa template compartilhado nos quatro botões, sem mudança de lógica de inspeção.
- Homologação 1/7: CONFIRMADO pelo mantenedor: Botão Cancelar permanece legível mesmo desabilitado.
- Homologação 2/7: CONFIRMADO pelo mantenedor: Selecionar o AnyDesk mantém os botões com as cores corretas.
- Homologação 3/7: CONFIRMADO pelo mantenedor: Selecionar o Dell SubAgent mantém o botão de análise desabilitado, sem ficar branco.
- Homologação 4/7: CONFIRMADO pelo mantenedor: Passar o mouse sobre os botões produz um efeito visual adequado.
- Homologação 5/7: CONFIRMADO pelo mantenedor: Navegar pelo teclado apresenta o destaque de foco.
- Homologação 6/7: CONFIRMADO pelo mantenedor: Tema claro e escuro continuam funcionando.
- Homologação 7/7: CONFIRMADO pelo mantenedor: Listagem, ícones, análise e cancelamento continuam funcionando.
- Relatório UTC 2026-12-09T13:53:37.051421+00:00; sha256_tecnico ff754511824c7354d643e0823be462d41e1ab848bca711161de2c015020e4ad5; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop fe71eed1b57391989e7124b5ca05fa7ef5479426bb83319bd17052b9c366118b; sha256_desktop_bundle a65551a015c77d7b5197e7c240d22cbc4efcbf81863de134183f9e3c14d25709; sha256_service_lab_bundle 58d81111b6ff40c170a740ff03c0f2ef0d1ce99dc5c3c4bf6e28558bc597738b; sha256_entradas_depois 9931740f7e3254bf65ac0d7dce098a158ffcb8f27240263294763e51ffb473da.
- Runner com bypass por processo registrado; homologação não executada pelo runner, confirmada separadamente pelo mantenedor.

**Pendencias e limites:**

- Sete confirmações se referem ao refinamento. Busca por todos os campos, carregamento sem análise automática, recusa do alvo, detalhes/Authenticode e seleção manual, 14 regras e demais regressões específicas não foram reconfirmados individualmente neste ciclo; não declarar aceite integral dos seis critérios do catálogo. Sem captura pós-correção, alto contraste e estado pressionado não confirmados isoladamente.
- DisplayIcon literal EXE índice zero permanece sugestão; não prova executável principal. Cobertura ampliada, Store/portáteis, progresso granular e lote pendentes. Limite de análise 16 MiB e prazo cooperativo 20 s.
- Ícones locais elegíveis: parser nativo sem isolamento próprio, sem garantia contra arquivos hostis ou corrida de caminhos. Ícone não prova confiança; assinatura não é veredito de malware. Sem rede intencional, execução, remediação ou publicação.
- Integração PROT-04I informada pelo mantenedor; base a5fb4c6 agora confirmada por relatório deste bloco, ancestralidade e novo merge a verificar no Git real. Cópia reconstruída não é HEAD real; teste de retomada em novo chat pendente.

**Proxima acao:** Conferir manifesto ativo no Windows, revisar diff, commit e merge local do PROT-04J/L, arquivar os três patches sem sobrescrever, gerar ZIP do HEAD e contexto completo. Priorizar PROT-04K/L: identificação conservadora por fontes locais adicionais, evidência de associação e ambiguidades explícitas; ampliar orçamento de arquivo somente após ensaios de limites, tempo, memória e cancelamento, sem executar apps, alterar registro ou proteções. Completar regressões específicas ainda não confirmadas. PROT-04M lote e cobertura Store/portáteis depois de gates; testar retomada em novo chat. Sem publicação ou remediação.
<!-- /validacao:PROT-04J-L-CHECKPOINT -->

<!-- validacao:PROT-04K-L-CHECKPOINT -->
## Validacao registrada — PROT-04K-L-CHECKPOINT

**Data:** 2026-12-09\
**Estado:** 1372 testes e 9/9 critérios funcionais confirmados; integração pendente; escopo K/L parcial\
**Branch e base antes do commit:** feature/resolucao-executaveis / ced875aab52456bbbfb073cc4f44cd1dcc790939\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- PROT-04K/L: validação Windows 09/12/2026, 1372 testes (325 PowerShell, 595 Python, 452 C#), 31/31 etapas, desktop sem erros/avisos, 25 caminhos e entradas estáveis; base ced875aab52456bbbfb073cc4f44cd1dcc790939; relatório SHA-256 bd67897353aec17030d73ed9ba5d6ae69a1e71112da7a549f7bca4112b00a2d7; 9/9 critérios funcionais declarados pelo mantenedor. Resolução adicional conservadora, SHA-256 até 64 MiB e progresso; Authenticode até 16 MiB. Integração pendente; escopo parcial, sem identidade principal garantida.
- Homologação 1/9: CONFIRMADO pelo mantenedor: O catálogo carrega normalmente, preservando os ícones originais, pesquisa e seleção.
- Homologação 2/9: CONFIRMADO pelo mantenedor: A seleção de aplicativos apresenta a origem da associação e permite analisar os alvos elegíveis sem procurar manualmente o arquivo.
- Homologação 3/9: CONFIRMADO pelo mantenedor: Os aplicativos sem associação disponível continuam oferecendo a alternativa manual.
- Homologação 4/9: CONFIRMADO pelo mantenedor: Os arquivos de 32 e 64 MiB são analisados corretamente, e o SHA-256 confere com o PowerShell.
- Homologação 5/9: CONFIRMADO pelo mantenedor: O arquivo de 65 MiB é recusado com uma mensagem clara.
- Homologação 6/9: CONFIRMADO pelo mantenedor: O indicador de progresso funciona e a interface permanece responsiva.
- Homologação 7/9: CONFIRMADO pelo mantenedor: O cancelamento, quando possível durante a leitura, não publica um resultado incompleto.
- Homologação 8/9: CONFIRMADO pelo mantenedor: O Authenticode mantém o limite de 16 MiB, sem impedir o cálculo SHA-256 de arquivos elegíveis maiores.
- Homologação 9/9: CONFIRMADO pelo mantenedor: Os temas, botões, navegação, atualização, revisão passiva e as 14 regras continuam funcionando.
- Relatório UTC 2026-12-09T14:09:02.622316+00:00; sha256_tecnico a2bdcd51e88f2125882871d34e57f4671d74fac9c949b57b79efd6cdada3814f; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop 661529915068ca6f7acbeeb510ff790af2e0d81040a423168c20940e42264114; sha256_desktop_bundle b7386d5822df3c45dc81edc7face372832beda196f14c5ceae899804fe55ed0a; sha256_service_lab_bundle 8897b600881b064aca4b043c4fd5720120f35daf671671b6b37d4730737b8a90; sha256_entradas_depois 09ab0561bd19f1941f2b6cac5d84197b05d7073fa28182834d4b56fbbf3a3658.
- Runner com bypass por processo registrado; homologação não executada pelo runner, declarada separadamente pelo mantenedor. Testes C# de orçamento, conflito, progresso, cancelamento e limite de assinatura aprovados. Reconhecimento de aliases de merge coberto por teste Python; contexto pós-merge real ainda pendente.

**Pendencias e limites:**

- Sem medições reais de tempo, memória gerenciada/nativa ou I/O informadas; responsividade declarada não é medição quantitativa. Ensaio de alocação gerenciada usa stream sintético. Fronteira exata 64 MiB + 1 byte, conflito real, recusa de alvo, detalhe do cancelamento e cobertura por campo não foram confirmados isoladamente; não inferir casos além dos nove critérios declarados.
- SHA-256 até 64 MiB com buffer de 64 KiB; prazo 20 s cooperativo, não interrupção garantida de I/O. Authenticode até 16 MiB; estado de limite não é veredito. Sem garantia de identidade do executável principal, ausência de malware, cobertura total, isolamento de parser nativo ou segurança contra corrida de caminhos.
- Lote PROT-04M, cobertura Store/portáteis e ampliação Authenticode pendentes; medir recursos antes de habilitar lote. Sem rede intencional, execução, remediação ou publicação.
- Base recebida ced875a confirmada pelo ZIP/contexto e relatório; diferença anterior de fingerprint ZIP Linux versus checkout Windows não explicada. Vínculo do relatório/pacotes e branch/HEAD deve ser verificado no Windows; merge atual, arquivamento e retomada em novo chat não confirmados.

**Proxima acao:** Conferir manifesto ativo no Windows, revisar diff, commit e merge local PROT-04K-L, arquivar os dois patches sem sobrescrever e gerar ZIP de HEAD e contexto completo; conferir reconhecimento do merge e evidência no contexto. Antes de habilitar PROT-04M, medir tempo e memória em arquivos benignos e preparar lote explícito e limitado, com confirmação de alvos, orçamento agregado, execução sequencial, cancelamento, cobertura e estados desconhecidos. Não aumentar limite Authenticode sem ensaio próprio. Cobertura Store/portáteis, isolamento de parsers e retomada em novo chat pendentes; sem publicação ou remediação.
<!-- /validacao:PROT-04K-L-CHECKPOINT -->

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

<!-- validacao:UPD-01-CHECKPOINT -->
## Validacao registrada — UPD-01-CHECKPOINT

**Data:** 2026-12-09\
**Estado:** 1406 testes, 31 etapas e 10/10 critérios funcionais confirmados; somente fundação e prévia offline; integração pendente\
**Branch e base antes do commit:** feature/atualizador-seguro / fc425378e65fcfbdf83c510c466c34cadc0774af\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- UPD-01A/B: validação Windows 09/12/2026, 1406 testes (325 PowerShell, 601 Python, 480 C#), 31/31 etapas, compilação desktop sem erros/avisos, 25 caminhos e entradas estáveis; base fc425378e65fcfbdf83c510c466c34cadc0774af; SHA-256 do relatório f82c367ce334fc4916e97efb91ad0f64aa773d3c03ddf3468c1d0fe93cd6f4dc; 10/10 critérios funcionais declarados pelo mantenedor. Fundação e interface de catálogo fictício offline, sem HTTP, download ou instalação; integração pendente.
- Homologação 1/10: CONFIRMADO pelo mantenedor: A opção Atualizações do aplicativo abre normalmente em Configurações.
- Homologação 2/10: CONFIRMADO pelo mantenedor: A versão de desenvolvimento está claramente separada da versão fictícia.
- Homologação 3/10: CONFIRMADO pelo mantenedor: O canal estável não oferece a versão beta.
- Homologação 4/10: CONFIRMADO pelo mantenedor: O canal beta apresenta a nova versão fictícia e suas novidades.
- Homologação 5/10: CONFIRMADO pelo mantenedor: A simulação sem versão mais recente apresenta resultado correto.
- Homologação 6/10: CONFIRMADO pelo mantenedor: A consulta indisponível não informa incorretamente que o aplicativo está atualizado.
- Homologação 7/10: CONFIRMADO pelo mantenedor: Alterar o canal limpa o resultado anterior.
- Homologação 8/10: CONFIRMADO pelo mantenedor: Os temas claro e escuro e a navegação por teclado permanecem legíveis.
- Homologação 9/10: CONFIRMADO pelo mantenedor: É possível fechar e reabrir a janela normalmente.
- Homologação 10/10: CONFIRMADO pelo mantenedor: O diagnóstico, as 14 regras e as inspeções individual e em lote continuam funcionando.
- Relatório UTC 2026-12-09T17:58:24.926382+00:00; sha256_tecnico 5f598eb86dc652a11842bf4078d7bc999ae961117a435745af06a5c63a3de4e7; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop 9e629716a0964b1e5e3e8f885dbaed5e1a1e1cd1909481b65c9a6a34c0eb8f4a; sha256_desktop_bundle b857ec01889df8e74ea2ba4f8f10e7fa2167a78770892f627779d6d1fe206000; sha256_service_lab_bundle 355dfee99197119ae7e3b21f6ff19fa1bbe4270c5584e1bef7a789dadb380b95; sha256_entradas_depois 6d7f87b179825a75ea3ab1ce8c338122503ac6435fe42c366360dbd2fbb418e5.
- Runner registrou bypass de processo e homologação funcional não executada; declarações do mantenedor são evidência separada.
- Relatório contém 12 novos casos C# de catálogo e três novos testes Python; não inclui instalação real.

**Pendencias e limites:**

- Sem consulta real, download, assinatura de produção, instalação, persistência, elevação, publicação ou autorização de execução. Catálogo offline não prova confiança ou disponibilidade de release.
- Direitos de código herdado, revisão de segredos, assinatura, pacote e gates de Windows limpo permanecem abertos. Não enviar ao GitHub.
- REL-01: limpeza, otimização e reparos elegíveis são objetivos de lançamento, exigem implementação, backup quando aplicável e homologação isolada. Não expor controles simulados ou incompletos no fluxo público.
- Validação do vínculo integral e pacotes exige Windows original; cópia local apenas verifica preparação e idempotência documental. Gerador de contexto ainda não reconhece prefixo UPD; não confundir ausência na lista com falta de merge.

**Proxima acao:** Conferir manifesto ativo e vínculo integral no Windows, revisar diff, integrar UPD-01 localmente sem push, arquivar dois patches sem sobrescrever, gerar ZIP e contexto completo. O gerador atual não reconhece prefixo UPD nos merges; conferir Git e manifesto diretamente e corrigir reconhecimento no próximo incremento técnico. Priorizar UPD-02/03 e DESK-07 com transporte simulado, manifesto autenticado e pacote privado, e REL-01 com escopo de limpeza, otimização e reparos elegíveis efetivamente homologados antes da primeira versão pública. Manter remediação real, instalação de updates, envio e publicação bloqueados até gates e direitos aplicáveis.
<!-- /validacao:UPD-01-CHECKPOINT -->

<!-- validacao:UPD-02-CHECKPOINT -->
## Validacao registrada — UPD-02-CHECKPOINT

**Data:** 2026-12-09\
**Estado:** 1433 testes, 31 etapas e 9/9 critérios de regressão/contexto confirmados; transporte e manifesto offline; integração pendente; produção bloqueada\
**Branch e base antes do commit:** feature/atualizador-confianca / 70f6ed2916bf6f4aa0c7bf88421bf68a0e852e6d\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- UPD-02/03: validação Windows 09/12/2026, 1433 testes (325 PowerShell, 604 Python, 504 C#), 31/31 etapas, compilação sem erros/avisos, 22 caminhos e entradas estáveis; base 70f6ed2916bf6f4aa0c7bf88421bf68a0e852e6d; SHA-256 do relatório 80f99bf42cb497f9cafc6a3be8dfc601ce40daf8053711b1393ccbae1dc793a6; 9/9 critérios de regressão e contexto declarados pelo mantenedor. Transporte e manifesto de laboratório offline, 24 novos testes C#; sem rede ou instalação real; integração pendente.
- Homologação 1/9: CONFIRMADO pelo mantenedor: A janela de atualizações continua abrindo normalmente.
- Homologação 2/9: CONFIRMADO pelo mantenedor: Os canais beta e estável apresentam resultados coerentes.
- Homologação 3/9: CONFIRMADO pelo mantenedor: O cenário indisponível e a troca de canal funcionam corretamente.
- Homologação 4/9: CONFIRMADO pelo mantenedor: Os temas claro e escuro permanecem funcionando.
- Homologação 5/9: CONFIRMADO pelo mantenedor: O diagnóstico e as 14 regras continuam funcionando.
- Homologação 6/9: CONFIRMADO pelo mantenedor: As inspeções individual e em lote continuam funcionando.
- Homologação 7/9: CONFIRMADO pelo mantenedor: O aplicativo fecha e reabre normalmente.
- Homologação 8/9: CONFIRMADO pelo mantenedor: O gerador de contexto aceita a tarefa UPD-02.
- Homologação 9/9: CONFIRMADO pelo mantenedor: O contexto completo reconhece o merge UPD-01 (70f6ed2).
- Relatório UTC 2026-12-09T18:21:05.055716+00:00; sha256_tecnico 1240b9e5764a82d4caec017a203e18210de559cc1071f8262624d480363830cf; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop 087ba553a479163cc3f405c6aa011953784577f1e32a000f465df26bd7559bbc; sha256_desktop_bundle b4264ffdf8829bfde2efcd85cadabbe32aae5b20a7a18cf7d627b57f2eb0034d; sha256_service_lab_bundle f8dde42ee4a7b3f6edd5bc790582886b4b9451cb64a46b57b534f879dd823570; sha256_entradas_depois c6b537730ce449b79815ea2b2bb2fdc44b260fb8280611ec8091220e6dcea6f1.
- Runner registrou bypass de processo e homologação funcional não executada; declarações de regressão são evidência separada.
- 12 testes de transporte e 12 de manifesto aprovados; revisão DESK-07/REL-01 documental, sem pacote criado.

**Pendencias e limites:**

- Sem HTTP real, chave de produção, persistência de geração confiável, política de relógio/chave, Authenticode do pacote, staging seguro ou instalação. Dados de fixture não autorizam execução.
- Licença, direitos herdados, revisão de segredos e assinatura/distribuição permanecem bloqueadores. Sem push.
- REL-01: limpeza, otimização e reparos elegíveis precisam ser implementados e homologados com gates próprios; não expor controles simulados ou incompletos.
- Remover geração automática do resumo no próximo patch técnico consolidado, conforme pedido explícito do mantenedor. Preservar relatório integral, histórico e vínculos de manifesto.
- A cópia reconstruída localmente não contém bundles do Windows; vínculo integral depende de conferência no checkout original.

**Proxima acao:** Conferir manifesto ativo e vínculo integral no Windows; revisar diff, integrar UPD-02 localmente (merge: UPD-02 laboratorio de transporte e confianca UPD-03), arquivar os dois patches sem sobrescrever e gerar ZIP/contexto. Próximo bloco consolidado: remover geração automática de validacao_resumo.json e revisar consumidores, testes e documentação, preservar validacao.json integral e hashes, não apagar históricos; avançar UPD-02 HTTPS nativo sujeito a revisão antes de rede, UPD-03 cadeia de confiança e estado antirrollback, DESK-07A pacote privado e REL-01. Manter rede real, instalação, remediação, envio e publicação bloqueados até os respectivos gates e direitos.
<!-- /validacao:UPD-02-CHECKPOINT -->

<!-- validacao:DOC-05-CHECKPOINT -->
## Validacao registrada — DOC-05-CHECKPOINT

**Data:** 2026-12-09\
**Estado:** 1452 testes, 31 etapas e 9/9 critérios confirmados; relatório integral único e contagens em memória homologados; integração pendente\
**Branch e base antes do commit:** feature/atualizador-distribuicao / 4498b3acb2783b0fa706cc411d9ba3720368f47b\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- UPD-02B/DESK-07A/DOC-05: validação Windows 09/12/2026, 1452 testes (325 PowerShell, 615 Python, 512 C#), 31/31 etapas, compilação sem erros/avisos, 27 caminhos e entradas estáveis, sem bypass de processo; base 4498b3acb2783b0fa706cc411d9ba3720368f47b; SHA-256 do relatório 3dc46615b1c732483d7d01859594cc113cf6bf864c94ad7bfd460e3d3267adf2; 9/9 critérios de regressão e relatório/contexto declarados pelo mantenedor. DOC-05 homologado no fluxo; HTTPS e empacotador aprovados com fixtures, sem consulta ou pacote real; integração pendente.
- Homologação 1/9: CONFIRMADO pelo mantenedor: O validacao.json integral foi atualizado normalmente.
- Homologação 2/9: CONFIRMADO pelo mantenedor: O validacao_resumo.json não foi criado ou atualizado.
- Homologação 3/9: CONFIRMADO pelo mantenedor: O gerador de contexto resumido funciona e apresenta as contagens corretas.
- Homologação 4/9: CONFIRMADO pelo mantenedor: O gerador de contexto por tarefa UPD-02 funciona normalmente.
- Homologação 5/9: CONFIRMADO pelo mantenedor: A janela de atualizações e os canais beta e estável continuam funcionando offline.
- Homologação 6/9: CONFIRMADO pelo mantenedor: Os temas claro e escuro continuam funcionando.
- Homologação 7/9: CONFIRMADO pelo mantenedor: O diagnóstico e as 14 regras continuam funcionando.
- Homologação 8/9: CONFIRMADO pelo mantenedor: As inspeções individual e em lote continuam funcionando.
- Homologação 9/9: CONFIRMADO pelo mantenedor: O aplicativo fecha e reabre normalmente.
- Relatório UTC 2026-12-09T18:35:57.399677+00:00; sha256_tecnico 5376375b869e298e1c8b9f58a1344bf2c1b2b4a4772a540502bce3f3ba030f9b; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop 03af3dacbe8c3be2c70aff29cfe12f332f9fe29d5ae3085d6dbc41776b4b2c4d; sha256_desktop_bundle c7fafef161bad92a911644f443a266fdc7c4a5cb53c0e9f60ad1dfca6882c7cd; sha256_service_lab_bundle c4069967a84a44c20bd14cd6bf7280328ad356d2cd8b7cbdff985e1856002039; sha256_entradas_depois 99ca2a2ecbd17e4e001d917b1b9492211e4809d5c13133c0bf8eb48ef54db70c.
- Runner sem bypass de processo; campo homologacao_funcional permanece nao executada no relatório técnico; declarações acima são evidência separada.
- 8 testes HTTPS com respostas fictícias aprovados. Mensagem de restore/publish bloqueado na suíte Python é esperada. Nenhum pacote real gerado.

**Pendencias e limites:**

- UPD-02B: TLS, proxy, rate limit e paginação em rede real não homologados; transporte não conectado à UI.
- DESK-07A: autorização específica e revisão de restore/publish privado, dependências, avisos, arquitetura, Windows limpo, WebView2 externo e instalador pendentes. Não executar empacotador até gate.
- UPD-03: chave de produção, confiança persistente, antirrollback, Authenticode, staging e instalação segura pendentes.
- REL-01: limpeza, otimização e reparos elegíveis precisam ser implementados e homologados com gates próprios; não expor controles simulados ou incompletos.
- Licença, direitos herdados, revisão de segredos, assinatura e autorização de distribuição pendentes; sem push.
- Cópia reconstruída localmente não contém bundles Windows; vínculo integral depende de conferência no checkout original.

**Proxima acao:** Conferir manifesto ativo e vínculo integral no Windows; revisar diff, integrar DOC-05 localmente (merge: DOC-05 relatorio integral transporte e pacote privado), arquivar os dois patches sem sobrescrever e gerar ZIP/contexto. Próximo bloco: revisar empacotador DESK-07A e obter autorização específica de restore/publish privado antes de executar; preparar confiança persistente UPD-03, fundação de limpeza e otimização elegíveis REL-01, sem mutação real. Manter consulta real, instalação, remediação, envio e publicação bloqueados até gates e direitos aplicáveis.
<!-- /validacao:DOC-05-CHECKPOINT -->

<!-- validacao:DESK-13A-CHECKPOINT -->
## Validacao registrada — DESK-13A-CHECKPOINT

**Data:** 2026-12-09\
**Estado:** 1479 testes, 31 etapas e 8/8 critérios de regressão confirmados; fundação de manutenção em laboratório; integração pendente; coletor, UI e execução real pendentes\
**Branch e base antes do commit:** feature/manutencao-confianca / dbc4d86fb495ae9b9c3cc90e2137d0f57ef39876\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- DESK-13A/UPD-03B/DESK-07A: validação Windows 09/12/2026, 1479 testes (325 PowerShell, 620 Python, 534 C#), 31/31 etapas, compilação sem erros/avisos, 26 caminhos e entradas estáveis, sem bypass de processo; base dbc4d86fb495ae9b9c3cc90e2137d0f57ef39876; SHA-256 do relatório 31994888901bf74f4d315d64a4c408f4141da7627e698c9fe746cb86e61ea3fe; 8/8 critérios de regressão declarados pelo mantenedor. Fundação de manutenção sobre fixtures, checkpoint de confiança com âncora externa e revisão de avisos do empacotador aprovados em laboratório; integração pendente. Sem coletor ou UI novos, remediação, persistência protegida, consulta HTTPS ou pacote real.
- Homologação 1/8: CONFIRMADO pelo mantenedor: O aplicativo abre normalmente e apresenta o dashboard.
- Homologação 2/8: CONFIRMADO pelo mantenedor: O diagnóstico e as 14 regras continuam funcionando.
- Homologação 3/8: CONFIRMADO pelo mantenedor: A Central de Soluções Rápidas mantém o comportamento anterior.
- Homologação 4/8: CONFIRMADO pelo mantenedor: As inspeções individual e em lote continuam funcionando.
- Homologação 5/8: CONFIRMADO pelo mantenedor: A janela de atualizações e os canais beta e estável continuam funcionando offline.
- Homologação 6/8: CONFIRMADO pelo mantenedor: Os temas claro e escuro permanecem funcionando.
- Homologação 7/8: CONFIRMADO pelo mantenedor: O monitoramento e o histórico continuam funcionando.
- Homologação 8/8: CONFIRMADO pelo mantenedor: O aplicativo fecha e reabre normalmente.
- Relatório UTC 2026-12-09T18:51:23.321176+00:00; sha256_tecnico e6dd691b7a150193119dc18975cb25a0e3fad398cfbb9443e3c034eab6b2ce45; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop ef892f460981b57027c13aa24346aac87edadd868c7d567fdb6045bce8c48e26; sha256_desktop_bundle 2ebce22530608bb4f81e105ded3d6bcf31cd1e52cb68d5fa7610ac45c2c5f944; sha256_service_lab_bundle 551b38e0d37b974b0ac9e77445fcdbbb511113440a4d8f3585a90bcec41cebc4; sha256_entradas_depois 0cd7327572b42a8ff67e90f46ea2edf0736d3db767f991a52b1edb8da6e70e3c.
- 12 testes C# de planejamento de manutenção e 10 de checkpoint de confiança aprovados. Revisão de avisos do pacote coberta pela suíte Python. Runner sem bypass; campo homologacao_funcional permanece nao executada no relatório técnico, declarações acima são evidência separada.

**Pendencias e limites:**

- DESK-13A: metadados fictícios; estimativa lógica não é espaço recuperável. Coletor real, interface e revisão de identidade, links, limites, TOCTOU e política ainda pendentes.
- Remediação real, limpeza, alterações de energia/inicialização, reparos e recuperação dependem de autorização específica e laboratório isolado conforme FND-03E, FND-05 e ADR-0003.
- UPD-03B: âncora externa obrigatória; persistência protegida, atomicidade, concorrência, rotação/revogação, relógio confiável, retry, ativação e instalação pendentes. Não confundir checkpoint candidato com instalação.
- DESK-07A: avisos conhecidos preservados em fixtures; restore/publish real, fontes e dependências, inventário PE, direitos, WebView2 e Windows limpo pendentes. Não executar sem autorização específica.
- Consulta HTTPS real, chave de produção, assinatura, licenças, auditoria e publicação pendentes; sem push.
- Cópia reconstruída localmente não contém histórico ou bundles Windows; vínculo integral exige conferência no checkout original.

**Proxima acao:** Conferir manifesto e vínculo integral no Windows, integrar DESK-13A localmente (merge: DESK-13A fundacao manutencao e confianca UPD-03B), arquivar os dois patches sem sobrescrever e gerar ZIP/contexto. Próximo bloco: DESK-13B coletor de metadados somente leitura em raízes fixas, limites e reparse checks; DESK-13C interface explícita de análise e recomendações, sem exclusões ou alterações. Priorizar gates de identidade, cobertura e privacidade; avançar confiança protegida e pacote privado somente nos escopos autorizados. Restore/publish privado requer autorização específica e revisão de dependências; rede real, instalação, remediação, envio e publicação bloqueados até gates e direitos.
<!-- /validacao:DESK-13A-CHECKPOINT -->

<!-- validacao:DESK-13B-CHECKPOINT -->
## Validacao registrada — DESK-13B-CHECKPOINT

**Data:** 2026-12-09\
**Estado:** 1495 testes, 31 etapas e 12/12 critérios funcionais confirmados após corretivo 01; análise de temporários de primeiro nível homologada somente leitura; integração pendente; execução real bloqueada\
**Branch e base antes do commit:** feature/analise-manutencao / 5af7eb139a9abebe58910eabdabaf18caa201a5e\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- DESK-13B/C após corretivo 01: validação Windows 09/12/2026, 1495 testes (325 PowerShell, 624 Python, 546 C#), 31/31 etapas, compilação sem erros/avisos, 27 caminhos e entradas estáveis, sem bypass de processo; base 5af7eb139a9abebe58910eabdabaf18caa201a5e; SHA-256 do relatório aprovado ad6f8f9dd19db8e20b7d59f239d77c311f808767b69adf2b4ecb8225d9d588bd; 12/12 critérios funcionais declarados pelo mantenedor. Coletor de temporários e modal de manutenção homologados no escopo somente leitura; integração pendente. Sem exclusão, otimização ativa, persistência protegida de confiança, consulta HTTPS ou pacote real.
- Homologação 1/12: CONFIRMADO pelo mantenedor: A nova opção de análise de manutenção aparece em Soluções Rápidas.
- Homologação 2/12: CONFIRMADO pelo mantenedor: A janela abre normalmente, sem solicitar elevação.
- Homologação 3/12: CONFIRMADO pelo mantenedor: A análise dos temporários do usuário apresenta resultado coerente.
- Homologação 4/12: CONFIRMADO pelo mantenedor: A análise dos temporários do Windows apresenta resultado ou indisponibilidade coerente.
- Homologação 5/12: CONFIRMADO pelo mantenedor: A seleção simultânea das duas categorias funciona.
- Homologação 6/12: CONFIRMADO pelo mantenedor: Alterar a seleção invalida o resultado anterior.
- Homologação 7/12: CONFIRMADO pelo mantenedor: O cancelamento funciona quando acionado durante uma análise ativa.
- Homologação 8/12: CONFIRMADO pelo mantenedor: As recomendações de otimização aparecem após o diagnóstico.
- Homologação 9/12: CONFIRMADO pelo mantenedor: Não existe opção habilitada para excluir arquivos ou alterar o sistema.
- Homologação 10/12: CONFIRMADO pelo mantenedor: Os temas claro e escuro funcionam na nova janela.
- Homologação 11/12: CONFIRMADO pelo mantenedor: O diagnóstico, as 14 regras e as inspeções continuam funcionando.
- Homologação 12/12: CONFIRMADO pelo mantenedor: A janela de atualizações, a navegação e o fechamento continuam funcionando.
- Falha histórica UTC 2026-12-09T19:07:57.995135+00:00; SHA-256 c226d4393be27bc2dd29717dcae3a6eb112a6ed503b5485e9d2eb688af8f2c26; caso 06 de DESK-13B/C interrompido por InvalidDataException não tratada; corretivo 01 preserva guardas. Relatório aprovado posterior é o único vínculo ativo.
- Relatório aprovado UTC 2026-12-09T19:13:30.152724+00:00; sha256_tecnico 821b24889a1d359d1ae863d166ccc8631a76eef969c66b6e41feb0288e2186b4; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop be856125d90faae5affd8ad73292a71143ebd4016e513ee423be6693f95c3aa1; sha256_desktop_bundle 8a13a2fea797ecac87c0662a67d73fff0b83487184b4654135ff3e2b23f44ed6; sha256_service_lab_bundle 9fd01ec618a2e904ce729706f18b0fc4fd2947bf1bafa26ffe74cd755a0084f6; sha256_entradas_depois 4f0fb60386a7bdf733241468d8afb4fb08e8c476f3c0ebbf95cc0fa8d76a6d89.
- 12 testes específicos C# aprovados, inclusive caminho recusado e fixtures físicas descartáveis. Campo homologacao_funcional permanece nao executada no relatório técnico; as declarações acima são evidência separada. Nenhuma captura de tela recebida neste checkpoint; revisão visual independente não realizada.

**Pendencias e limites:**

- Somente primeiro nível de Windows\Temp e LocalAppData\Temp, extensões .tmp/.temp e ambos timestamps com idade mínima de sete dias; 10000 entradas por categoria e prazo cooperativo de 15 s. Estimativa de tamanho lógico não garante espaço recuperável; cobertura parcial e indisponível não significam zero.
- Guardas gerenciadas não demonstram contenção contra TOCTOU, hardlinks ou aliases; sem lista de alvos ou executor. Ampliação, revalidação de identidade, autorização, backup quando aplicável, recuperação e laboratório isolado exigem gates próprios.
- Recomendações usam última amostra de diagnóstico, energia e política desconhecidas; nenhuma mudança de energia, inicialização ou sistema, nem reparo real autorizado.
- UPD-03B e DESK-07A permanecem limitados a fixtures, sem âncora protegida, rede, publish real, instalação ou distribuição. Licenças, assinatura e direitos pendentes; sem push.
- Cópia reconstruída localmente não contém histórico ou bundles Windows; vínculo integral exige conferência no checkout original.

**Proxima acao:** Conferir manifesto e vínculo integral no Windows, integrar DESK-13B localmente (merge: DESK-13B analise manutencao DESK-13C), arquivar os três patches sem sobrescrever e gerar ZIP/contexto. Próximo bloco proposto: ampliar análise de limpeza com limites, privacidade, identidade e cobertura explícita; preparar planejamento e revisão de execução segura em fixtures, sem exclusão real. Revisar opções de manutenção, confiança protegida e pacote privado dentro dos gates. Restore/publish privado exige autorização específica; rede real, instalação, remediação, envio e publicação continuam bloqueados até gates e direitos.
<!-- /validacao:DESK-13B-CHECKPOINT -->

<!-- validacao:DESK-13D-CHECKPOINT -->
## Validacao registrada — DESK-13D-CHECKPOINT

**Data:** 2026-12-09\
**Estado:** 1512 testes, 31 etapas e 12/12 critérios funcionais confirmados; análise ampliada homologada somente leitura; integração pendente; execução real bloqueada\
**Branch e base antes do commit:** feature/limpeza-segura / ede3b1fa4267f591b1460be68901d59118530848\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- DESK-13D/E: validação Windows 09/12/2026, 1512 testes (325 PowerShell, 627 Python, 560 C#), 31/31 etapas, compilação sem erros/avisos, 22 caminhos e entradas estáveis, sem bypass de processo; base ede3b1fa4267f591b1460be68901d59118530848; SHA-256 do relatório 0ff3ada9e20f0f09b256624d95a8f392132070a85e26f151f711fed11aac302a; 12/12 critérios funcionais declarados pelo mantenedor. Análise ampliada de temporários homologada somente leitura; planejamento e execução fictícia aprovados em laboratório, integração pendente. Sem exclusão real, otimização ativa, persistência protegida de confiança, consulta HTTPS ou pacote real.
- Homologação 1/12: CONFIRMADO pelo mantenedor: A janela de manutenção abre normalmente, sem elevação.
- Homologação 2/12: CONFIRMADO pelo mantenedor: A nova opção de análise ampliada aparece desmarcada por padrão.
- Homologação 3/12: CONFIRMADO pelo mantenedor: A análise simples continua funcionando normalmente.
- Homologação 4/12: CONFIRMADO pelo mantenedor: A análise ampliada apresenta resultados coerentes.
- Homologação 5/12: CONFIRMADO pelo mantenedor: Alterar a opção de subpastas invalida o resultado anterior.
- Homologação 6/12: CONFIRMADO pelo mantenedor: As duas categorias de temporários funcionam com a análise ampliada.
- Homologação 7/12: CONFIRMADO pelo mantenedor: O cancelamento funciona durante uma análise ampliada ativa.
- Homologação 8/12: CONFIRMADO pelo mantenedor: As recomendações de otimização continuam funcionando após o diagnóstico.
- Homologação 9/12: CONFIRMADO pelo mantenedor: Nenhuma opção de exclusão real foi habilitada.
- Homologação 10/12: CONFIRMADO pelo mantenedor: Os temas claro e escuro continuam funcionando.
- Homologação 11/12: CONFIRMADO pelo mantenedor: O diagnóstico, as 14 regras e as inspeções continuam funcionando.
- Homologação 12/12: CONFIRMADO pelo mantenedor: O monitoramento, o histórico, as atualizações offline e o fechamento continuam funcionando.
- Relatório aprovado UTC 2026-12-09T19:25:57.091209+00:00; sha256_tecnico e84f70b1a178b89b1263e4a2ecfb1ea8e551a0d475ae3211a73a81f1ccbe8a8e; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop a43bd373f93841cd4d15def94cba72ac677617444f3324854a63b16f29b8b744; sha256_desktop_bundle 2a32ff248e9c626da1541f4b99505bab9f4c91fddf8e5c426c06c8af9739cec9; sha256_service_lab_bundle 80c6518ae2143e7440d26a60177e58c93c8ef86ad98e7393e192f5034eb86ca2; sha256_entradas_depois 2381c152805bd9c4b6a82ecfdc2f784485d3f0fd95d47611685940b74114b1f6.
- 14 testes C# específicos aprovados: sete da ampliação e sete da revisão fictícia. Campo homologacao_funcional permanece nao executada no relatório técnico; declarações acima são evidência separada. Sem captura de tela ou revisão visual independente.

**Pendencias e limites:**

- Análise opt-in de até dois níveis, 10000 entradas por categoria, prazo cooperativo de 15 s, extensões .tmp/.temp e criação/modificação há pelo menos sete dias. Tamanho lógico não garante espaço recuperável; dados agregados e voláteis.
- Guardas gerenciadas não comprovam contenção contra TOCTOU, hardlinks ou aliases. Identidade física, revalidação, autorização e recuperação exigem gates próprios.
- Laboratório DESK-13E usa IDs fictícios, até 128 alvos/1 GiB, confirmação de uso único e expiração de dois minutos. WouldRemove e bytes simulados não representam exclusão real; sem I/O nem vínculo com UI de produção.
- Otimização ativa, persistência protegida de confiança, rede, pacote real, instalação, direitos e assinatura pendentes. Sem push.
- Cópia reconstruída localmente não contém histórico original ou bundles Windows; vínculo integral exige conferência no checkout original.

**Proxima acao:** Conferir manifesto e vínculo integral no Windows, integrar DESK-13D localmente (merge: DESK-13D analise ampliada DESK-13E), arquivar os dois patches sem sobrescrever e gerar ZIP/contexto. Próximo bloco proposto: verificar identidade física dos arquivos e contenção por handles, preparar revisão de alvos e revalidação em laboratório descartável, com contabilização e recuperação; sem habilitar exclusão de dados reais. Otimização ativa, confiança protegida, rede, restore/publish privado e distribuição continuam condicionados aos gates e autorizações.
<!-- /validacao:DESK-13D-CHECKPOINT -->

<!-- validacao:DESK-13F-CHECKPOINT -->
## Validacao registrada — DESK-13F-CHECKPOINT

**Data:** 2026-12-09\
**Estado:** 1525 testes, 31 etapas e 8/8 critérios de regressão confirmados; identidade física NTFS aprovada em laboratório; integração pendente; execução real bloqueada\
**Branch e base antes do commit:** feature/identidade-limpeza / 10ddd2376fb7f2fc5f5c9287995e891689bb0a38\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- DESK-13F: validação Windows 09/12/2026, 1525 testes (325 PowerShell, 630 Python, 570 C#), 31/31 etapas, compilação sem erros/avisos, 17 caminhos e entradas estáveis, sem bypass de processo; base 10ddd2376fb7f2fc5f5c9287995e891689bb0a38; SHA-256 do relatório 7b6ec70215290bc7d5ba42a3c2a887ff65e5462a54829f8b2e85d845dcda609b; 8/8 critérios de regressão declarados pelo mantenedor. Identidade física NTFS e ensaio de substituição/restauração de fixtures aprovados exclusivamente no executável de testes, integração pendente. Sem executor de produção, exclusão de dados reais, otimização ativa, rede, pacote ou publicação.
- Homologação 1/8: CONFIRMADO pelo mantenedor: O aplicativo abre normalmente e apresenta o dashboard.
- Homologação 2/8: CONFIRMADO pelo mantenedor: O diagnóstico e as 14 regras continuam funcionando.
- Homologação 3/8: CONFIRMADO pelo mantenedor: A análise simples e ampliada de temporários continuam funcionando.
- Homologação 4/8: CONFIRMADO pelo mantenedor: As recomendações de otimização continuam funcionando.
- Homologação 5/8: CONFIRMADO pelo mantenedor: As inspeções individual e em lote continuam funcionando.
- Homologação 6/8: CONFIRMADO pelo mantenedor: Os temas claro e escuro permanecem funcionando.
- Homologação 7/8: CONFIRMADO pelo mantenedor: O monitoramento, o histórico e as atualizações offline continuam funcionando.
- Homologação 8/8: CONFIRMADO pelo mantenedor: O aplicativo fecha e reabre normalmente, sem habilitar exclusões reais.
- Relatório aprovado UTC 2026-12-09T19:39:56.062031+00:00; sha256_tecnico ba829ba6f59e4a2d6cda64cff51b5233278d2165ef63cad12ef78d8e9a35658f; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop fcdb099c4f2a92124e497ef9431d0273ee8a7223c4cb71036e114d47ddb3ff5a; sha256_desktop_bundle a1b9bdd39466a5a955c32110f1d04c4078d00fe0acab105400a67ed38ae69a2e; sha256_service_lab_bundle f555dc34f4ea5b9b2bc53b1d41f8d0b1c749c058e795311e3c1438b7784220f5; sha256_entradas_depois edba85abbb085999973de2fcf23d00d19786adf14531d761e625340335006c87.
- 10 testes C# específicos aprovados: identidade de volume/arquivo/diretório por handles, distinção de tamanho igual, elegibilidade, slots fechados, hardlinks, alteração de metadados, substituição/restauração e cancelamento. Campo homologacao_funcional permanece nao executada no relatório técnico; as declarações acima são evidência separada. Sem revisão visual independente.

**Pendencias e limites:**

- Laboratório somente no ReadTests, NTFS local, IDs de 64 bits, handles de leitura de atributos, nomes fixos e dados criados pelo teste. Sem leitura de conteúdo ou integração com a interface.
- Não há prova de contenção contra todas as condições de corrida, abertura relativa por handle ou identidade durável após remoção/recriação. Não autoriza exclusão real, nem constitui backup de produção.
- Teardown limitado aos slots e diretórios próprios, sem recursão. Ensaio de renomeação sem sobrescrita não equivale a limpeza efetiva nem recuperação após falha de produção.
- Otimização ativa, persistência protegida de confiança, rede, pacote real, instalação, direitos e assinatura pendentes. Sem push.
- Cópia reconstruída localmente não contém histórico original ou bundles Windows; vínculo integral exige conferência no checkout original.

**Proxima acao:** Conferir manifesto e vínculo integral no Windows, integrar DESK-13F localmente (merge: DESK-13F identidade fisica NTFS), arquivar os dois patches sem sobrescrever e gerar ZIP/contexto. Próximo bloco proposto: revisão de alvos somente leitura e ensaio de execução por handles em fixtures descartáveis, com contenção, verificação pós-operação e recuperação; não habilitar exclusão de dados reais sem gates e autorização. Otimização ativa, confiança protegida, rede, restore/publish privado e distribuição continuam condicionados aos gates e direitos.
<!-- /validacao:DESK-13F-CHECKPOINT -->

<!-- validacao:DESK-13G-CHECKPOINT -->
## Validacao registrada — DESK-13G-CHECKPOINT

**Data:** 2026-12-09\
**Estado:** 1541 testes, 31 etapas e 12/12 critérios funcionais confirmados; revisão visual homologada somente leitura; integração pendente; execução real bloqueada\
**Branch e base antes do commit:** feature/revisao-limpeza / e2965e9ddeb4fc97ab92ffc9a0c54a44426b9237\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- DESK-13G/H: validação Windows 09/12/2026, 1541 testes (325 PowerShell, 633 Python, 583 C#), 31/31 etapas, compilação desktop sem erros/avisos, 21 caminhos e entradas estáveis, sem bypass de processo; base e2965e9ddeb4fc97ab92ffc9a0c54a44426b9237; SHA-256 do relatório 264f4f93f2b5e76b020aece03aec5719fe91f2fff3afa7a8ecbb1a2699c5d730; 12/12 critérios funcionais declarados pelo mantenedor. Revisão visual homologada somente leitura; disposição por handle e verificação de ausência aprovadas exclusivamente em fixtures ReadTests; integração pendente. Sem executor de produção, exclusão de dados reais, rollback de exclusão, otimização ativa, rede, pacote ou publicação.
- Homologação 1/12: CONFIRMADO pelo mantenedor: A janela de manutenção abre normalmente, sem elevação.
- Homologação 2/12: CONFIRMADO pelo mantenedor: A análise simples e ampliada continuam funcionando.
- Homologação 3/12: CONFIRMADO pelo mantenedor: O botão Revisar candidatos observados funciona após uma análise com candidatos.
- Homologação 4/12: CONFIRMADO pelo mantenedor: A listagem apresenta nome, categoria, nível e tamanho dos arquivos, sem caminhos completos.
- Homologação 5/12: CONFIRMADO pelo mantenedor: A seleção múltipla atualiza corretamente a quantidade e o tamanho selecionado.
- Homologação 6/12: CONFIRMADO pelo mantenedor: Desmarcar os arquivos atualiza os totais corretamente.
- Homologação 7/12: CONFIRMADO pelo mantenedor: Alterar as categorias ou a profundidade invalida a revisão anterior.
- Homologação 8/12: CONFIRMADO pelo mantenedor: Executar uma nova análise não mantém seleções antigas.
- Homologação 9/12: CONFIRMADO pelo mantenedor: Nenhuma opção de exclusão real está habilitada.
- Homologação 10/12: CONFIRMADO pelo mantenedor: Os temas claro e escuro funcionam na nova interface.
- Homologação 11/12: CONFIRMADO pelo mantenedor: O diagnóstico, as 14 regras e as inspeções continuam funcionando.
- Homologação 12/12: CONFIRMADO pelo mantenedor: O monitoramento, o histórico, as atualizações offline e o fechamento continuam funcionando.
- Relatório aprovado UTC 2026-12-09T20:36:17.802649+00:00; sha256_tecnico 47db87956f3d6df8b7363a61965852b44a8836df713155cf65dce559986d66f1; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop d46adc8bf83412c96a085922cf606d1074776f4a0929e1284954f82d99b6aa35; sha256_desktop_bundle dbeb161f8197e9efe42e6122ad364ec72e0d64c4b1d52856424c76714d3f3b84; sha256_service_lab_bundle 56bb65579e7e50037f5ead329f77c573cf3a25fed4fc063190d2a5b8f73c9e78; sha256_entradas_depois 782762ed32d639ff71d1690b087c275f03b0fd3037c585cf4b7db2cef374001c.
- 6 testes C# específicos de revisão e 7 de disposição por handle aprovados. Campo homologacao_funcional permanece nao executada no relatório técnico; as declarações acima são evidência separada. Sem revisão visual independente.

**Pendencias e limites:**

- Revisão somente leitura, até 128 linhas compartilhadas, nomes de folhas sanitizados, categoria, nível e tamanho lógico; sem caminho completo, exportação, persistência ou autorização de limpeza. A lista é limitada e não representa amostra estatística nem prova identidade física.
- Disposição por handle exclusivo somente no executável ReadTests em NTFS local, slots fixos criados pelo teste; verificação de ausência do nome após fechamento, sem fallback. Ausência não comprova espaço liberado; estado indeterminado não é sucesso.
- Não há prova de contenção contra todas as condições de corrida, identidade durável após remoção/recriação ou recuperação de dados apagados. Não autoriza exclusão real.
- Otimização ativa, persistência protegida de confiança, rede, pacote real, instalação, direitos e assinatura pendentes. Sem push.
- Cópia reconstruída localmente não contém histórico original ou bundles Windows; vínculo integral exige conferência no checkout original.

**Proxima acao:** Conferir manifesto e vínculo integral no Windows, integrar DESK-13G localmente (merge: DESK-13G revisao de limpeza DESK-13H), arquivar os dois patches sem sobrescrever e gerar ZIP/contexto. Próximo bloco proposto: compor planejamento, autorização de uso único, identidade física, disposição e verificação de resultado em laboratório com slots descartáveis; classificar falhas e cancelamento sem repetir operações indeterminadas. Preparar os requisitos de contenção e política de produção sem habilitar exclusão de dados reais. Otimização ativa, confiança protegida, rede, restore/publish privado e distribuição continuam condicionados aos gates e direitos.
<!-- /validacao:DESK-13G-CHECKPOINT -->

<!-- validacao:DESK-13I-CHECKPOINT -->
## Validacao registrada — DESK-13I-CHECKPOINT

**Data:** 2026-12-09\
**Estado:** 1554 testes, 31 etapas e 8/8 critérios de regressão confirmados; composição de autorização e remoção aprovada exclusivamente em fixtures ReadTests; integração pendente; execução real bloqueada\
**Branch e base antes do commit:** feature/composicao-limpeza / 34cd652caaab73b406baa1d95608996695cbdd9b\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- DESK-13I/J: validação Windows 09/12/2026, 1554 testes (325 PowerShell, 636 Python, 593 C#), 31/31 etapas, compilação desktop sem erros/avisos, 22 caminhos e entradas estáveis, sem bypass de processo; base 34cd652caaab73b406baa1d95608996695cbdd9b; SHA-256 do relatório ea7198c5b5d3fbce3e4494583579b9983057085b56421588cd461a27744bf7da; 8/8 critérios de regressão declarados pelo mantenedor. Composição de autorização, remoção por handle e contabilização de resultados aprovada exclusivamente em fixtures ReadTests; integração pendente. Handoff por contexto, ZIP pontual. Sem executor de produção, exclusão de dados reais, rollback de exclusão, otimização ativa, rede, pacote ou publicação.
- Homologação 1/8: CONFIRMADO pelo mantenedor: O aplicativo abre normalmente e apresenta o dashboard.
- Homologação 2/8: CONFIRMADO pelo mantenedor: O diagnóstico e as 14 regras continuam funcionando.
- Homologação 3/8: CONFIRMADO pelo mantenedor: A análise simples e ampliada de temporários continuam funcionando.
- Homologação 4/8: CONFIRMADO pelo mantenedor: A revisão dos candidatos e a seleção múltipla continuam funcionando.
- Homologação 5/8: CONFIRMADO pelo mantenedor: As recomendações de otimização continuam funcionando.
- Homologação 6/8: CONFIRMADO pelo mantenedor: As inspeções individual e em lote continuam funcionando.
- Homologação 7/8: CONFIRMADO pelo mantenedor: Os temas claro e escuro permanecem funcionando.
- Homologação 8/8: CONFIRMADO pelo mantenedor: O monitoramento, o histórico, as atualizações offline e o fechamento continuam funcionando, sem exclusão real habilitada.
- Relatório aprovado UTC 2026-12-09T20:48:47.401285+00:00; sha256_tecnico 910167fa33da774e19410cf87dca124c8d8a53b204429a26d309c2db280a6d36; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop f799a4724dfa79e1dd61baaf136abe8d52db7e526facb3329662ceb3a6a9ee17; sha256_desktop_bundle 72456f301a71f316ed2ca701c9b4a0b1ad768177e4bd139fb136312c3331fbb5; sha256_service_lab_bundle 3409d157ffe2f5f754ee0fc6da5b2610e4b16d56c13efae8eff0d4216a8e9471; sha256_entradas_depois c23c3d92f3466021ca339066420adeec5d245fea86902e7197deae12826ce3f6.
- 10 testes C# específicos de composição em fixture aprovados. Campo homologacao_funcional permanece nao executada no relatório técnico; as declarações acima são evidência separada. Sem revisão visual independente.

**Pendencias e limites:**

- Composição exclusivamente ReadTests, até dois slots próprios, autorização de laboratório de uso único; validade verificada no início do lote, sem expiração durante execução ou política real.
- Bloqueio, recusa nativa, indeterminado, removido, cancelado e não iniciado separados; somente ausência confirmada soma bytes lógicos. Regra de parada em indeterminado testada logicamente, não por falha física de disco. Sem retry ou rollback de exclusão.
- Não há prova de contenção adversarial ou executor de produção. Exigir identidade, escopo, política, concorrência, autorização, testes isolados Windows/VM e gates antes de qualquer exclusão de dados preexistentes.
- Otimização ativa, persistência protegida de confiança, rede, pacote real, instalação, direitos e assinatura pendentes. Sem push.
- Cópia reconstruída localmente não contém histórico original ou bundles Windows; vínculo integral exige conferência no checkout original.

**Proxima acao:** Conferir manifesto e vínculo integral no Windows, integrar DESK-13I localmente (merge: DESK-13I composicao de limpeza DESK-13J), arquivar os dois patches sem sobrescrever e enviar somente contexto atualizado. ZIP apenas se necessário conforme FLUXO_OPERACIONAL. Próximo bloco proposto DESK-13K/L: política explícita e contenção para futuro executor, identidade e escopo do usuário, concorrência, limites e testes negativos isolados; sem habilitar exclusão de dados reais. Otimização ativa, confiança protegida, rede, restore/publish privado e distribuição continuam condicionados aos gates e direitos.
<!-- /validacao:DESK-13I-CHECKPOINT -->

<!-- validacao:DESK-13K-CHECKPOINT -->
## Validacao registrada — DESK-13K-CHECKPOINT

**Data:** 2026-12-09\
**Estado:** 1569 testes, 31 etapas e 8/8 critérios de regressão confirmados; política de admissão aprovada exclusivamente em ReadTests; integração pendente; execução real bloqueada\
**Branch e base antes do commit:** feature/politica-limpeza / 53137195f7013361396b7b9e3db40d9f28a9e581\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- DESK-13K/L: validação Windows 09/12/2026, 1569 testes (325 PowerShell, 639 Python, 605 C#), 31/31 etapas, compilação desktop sem erros/avisos, 17 caminhos e entradas estáveis, sem bypass de processo; base 53137195f7013361396b7b9e3db40d9f28a9e581; SHA-256 do relatório 9f5994e1232dd774ce1d258f509b28a01e769d67e2b60d097ef4a853629be5c2; 8/8 critérios de regressão declarados pelo mantenedor. Política de admissão lógica e comparação de raízes físicas em leitura aprovadas exclusivamente em ReadTests; integração pendente. Identidades, política e relógios fictícios; concorrência restrita ao processo. Sem executor de produção, exclusão de dados reais, otimização ativa, rede, pacote ou publicação.
- Homologação 1/8: CONFIRMADO pelo mantenedor: O aplicativo abre normalmente e apresenta o dashboard.
- Homologação 2/8: CONFIRMADO pelo mantenedor: O diagnóstico e as 14 regras continuam funcionando.
- Homologação 3/8: CONFIRMADO pelo mantenedor: A análise simples e ampliada de temporários continuam funcionando.
- Homologação 4/8: CONFIRMADO pelo mantenedor: A revisão dos candidatos e a seleção múltipla continuam funcionando.
- Homologação 5/8: CONFIRMADO pelo mantenedor: As recomendações de otimização continuam funcionando.
- Homologação 6/8: CONFIRMADO pelo mantenedor: As inspeções individual e em lote continuam funcionando.
- Homologação 7/8: CONFIRMADO pelo mantenedor: Os temas claro e escuro permanecem funcionando.
- Homologação 8/8: CONFIRMADO pelo mantenedor: O monitoramento, o histórico, as atualizações offline e o fechamento continuam funcionando, sem exclusão real habilitada.
- Relatório aprovado UTC 2026-12-09T21:02:46.828407+00:00; sha256_tecnico 81dd4480edb3330857a8c87044142678dc0f2b6e19644f18ba014d3c876f70e4; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop 7febf1ce03f9a7ab316a13e81ae294c6367f143887641257841de3a242eadf97; sha256_desktop_bundle 2a1235bc3c042469046060f6d1a72c34941da3354c26f825ab12b8972163a6ea; sha256_service_lab_bundle 41c08b8592f0637a907efe94a948b8a93ff487e1f0555602b51b9387b3e7ade5; sha256_entradas_depois eeb3562e0681f2f9ddfc0df0136ca9a6439225727fcebb73f91c98d349a733da.
- 12 testes C# específicos de política e contenção em fixture aprovados. Campo homologacao_funcional permanece nao executada no relatório técnico; as declarações acima são evidência separada. Sem revisão visual independente.

**Pendencias e limites:**

- Política privada de ReadTests, identidade e política fictícias, sessão interativa não elevada, escopo CurrentUser, três slots fechados, tetos propostos de 32 alvos/64 MiB. Autorização de dois minutos e orçamento cooperativo de 30 s com relógios injetados, sem deadline de I/O.
- Exclusão mútua somente dentro do processo durante admissão lógica; a admissão final libera o gate e não autoriza mutação posterior. Comparação de duas raízes NTFS descartáveis em leitura; sem nova disposição ou integração com FixtureBatch.
- Não há prova de contenção adversarial, identidade Windows ou política corporativa real. Exigir vínculo com token e pasta conhecida, política confiável, contenção ancorada, exclusão mútua entre processos durante toda a operação, testes isolados Windows/VM e autorização antes de qualquer exclusão real.
- Otimização ativa, persistência protegida de confiança, rede, pacote real, instalação, direitos e assinatura pendentes. Sem push.
- Cópia reconstruída localmente não contém histórico original ou bundles Windows; vínculo integral exige conferência no checkout original.

**Proxima acao:** Conferir manifesto e vínculo integral no Windows, integrar DESK-13K localmente (merge: DESK-13K politica de admissao DESK-13L), arquivar os dois patches sem sobrescrever e enviar somente contexto atualizado. ZIP apenas se necessário conforme FLUXO_OPERACIONAL. Próximo bloco proposto DESK-13M/N: evidência de identidade real do usuário Windows e concorrência entre processos em laboratório, com testes negativos e preparação de integração; sem habilitar exclusão de dados reais. Otimização ativa, confiança protegida, rede, restore/publish privado e distribuição continuam condicionados aos gates e direitos.
<!-- /validacao:DESK-13K-CHECKPOINT -->

<!-- validacao:DESK-13M-CHECKPOINT -->
## Validacao registrada — DESK-13M-CHECKPOINT

**Data:** 2026-12-09\
**Estado:** 1582 testes, 31 etapas e 8/8 critérios de regressão confirmados após corretivo 01; identidade Windows e reserva exclusiva aprovadas exclusivamente em ReadTests; integração pendente; execução real bloqueada\
**Branch e base antes do commit:** feature/identidade-concorrencia / 9e2d453681bf27f3e50f60c653edd30204f69b45\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- DESK-13M/N após corretivo 01: validação Windows 09/12/2026, 1582 testes (325 PowerShell, 642 Python, 615 C#), 31/31 etapas, compilação desktop sem erros/avisos, 17 caminhos e entradas estáveis, sem bypass de processo; base 9e2d453681bf27f3e50f60c653edd30204f69b45; SHA-256 do relatório 05c272f3352962d81be278a5bdff62b9035c7f2fd064c667ab09ca9a5e2a7a1a; 8/8 critérios de regressão declarados pelo mantenedor. Identidade real Windows e reserva exclusiva entre processos aprovadas exclusivamente em ReadTests; integração pendente. Falha inicial de acesso ao token próprio corrigida com Query e Duplicate, sem elevação; causa provável sem stack trace. Sem integração da reserva à remoção, política corporativa comprovada, mutex de produção, exclusão de dados reais, otimização ativa, rede, pacote ou publicação.
- Homologação 1/8: CONFIRMADO pelo mantenedor: O aplicativo abre normalmente e apresenta o dashboard.
- Homologação 2/8: CONFIRMADO pelo mantenedor: O diagnóstico e as 14 regras continuam funcionando.
- Homologação 3/8: CONFIRMADO pelo mantenedor: A análise simples e ampliada de temporários continuam funcionando.
- Homologação 4/8: CONFIRMADO pelo mantenedor: A revisão dos candidatos e a seleção múltipla continuam funcionando.
- Homologação 5/8: CONFIRMADO pelo mantenedor: As recomendações de otimização continuam funcionando.
- Homologação 6/8: CONFIRMADO pelo mantenedor: As inspeções individual e em lote continuam funcionando.
- Homologação 7/8: CONFIRMADO pelo mantenedor: Os temas claro e escuro permanecem funcionando.
- Homologação 8/8: CONFIRMADO pelo mantenedor: O monitoramento, o histórico, as atualizações offline e o fechamento continuam funcionando, sem exclusão real habilitada.
- Relatório aprovado UTC 2026-12-09T21:26:14.012401+00:00; sha256_tecnico b5096d45359cc03a957f51689a70e4903114e1d8e48c0382d6755b9056a53439; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop 248ba60afe72f91687c116bafeca6c7ac35382966f9201a3e1ea29cd8fc29176; sha256_desktop_bundle d3a6adffd5f7846f602ab13a450eec3305e1eab0aa222ecae11a9a7ed711aed0; sha256_service_lab_bundle f603caeeb12083bf9f1c2401c6a4dc29af92c69965acfd0cebd617a1f0ed54b2; sha256_entradas_depois ee164a27b3383f1bbe5bc8fb380645770010fa8968c9b98732c0e8593cb16941.
- 10 testes C# específicos de identidade e reserva em fixture aprovados após corretivo 01. Falha anterior documentada em docs/evidencias/DESK-13M-N.md (SHA-256 do relatório 95f5e0570070c6934d38b3f3904884005104c2cda427fa00ba9282b9f3d104f6). Campo homologacao_funcional permanece nao executada no relatório técnico; as declarações acima são evidência separada. Sem revisão visual independente.

**Pendencias e limites:**

- Evidência de token próprio não elevado, usuário/logon/sessão e grupo Interactive, sem impersonação. Divergências por expectativas fictícias; não foram iniciadas sessões de outros usuários. Sem política corporativa comprovada ou vinculação a pasta conhecida.
- Reserva de named pipe local descartável, DACL de logon, primeira instância e GUID aleatório; sem transporte, sem mutex de produção entre usuários ou sessões. Término limitado ao filho de teste próprio. Não há integração com PolicyReview ou disposição de arquivos.
- Antes de produção, integrar política, identidade e reserva a toda a transação de fixture, comprovar contenção e segurança de namespace, validar em Windows isolado/VM e obter autorização explícita. Não há prova de resistência adversarial nem recuperação de estado após falha.
- Otimização ativa, persistência protegida de confiança, rede, pacote real, instalação, direitos e assinatura pendentes. Sem push.
- Cópia reconstruída localmente não contém histórico original ou bundles Windows; vínculo integral exige conferência no checkout original.

**Proxima acao:** Conferir manifesto e vínculo integral no Windows, integrar DESK-13M localmente (merge: DESK-13M identidade Windows DESK-13N), arquivar os três patches incluindo corretivo 01 sem sobrescrever e enviar somente contexto atualizado. ZIP apenas se necessário conforme FLUXO_OPERACIONAL. Próximo bloco proposto DESK-13O/P: integrar evidência real de identidade, política de admissão, reserva exclusiva e remoção de fixtures descartáveis, manter reserva até verificação final, testar divergências, cancelamento e resultados indeterminados. Sem habilitar exclusão de dados reais. Otimização ativa, confiança protegida, rede, restore/publish privado e distribuição continuam condicionados aos gates e direitos.
<!-- /validacao:DESK-13M-CHECKPOINT -->

<!-- validacao:DESK-13O-CHECKPOINT -->
## Validacao registrada — DESK-13O-CHECKPOINT

**Data:** 2026-12-10\
**Estado:** 1595 testes, 31 etapas e 8/8 critérios de regressão confirmados; fluxo integrado aprovado exclusivamente em fixtures ReadTests; integração pendente; execução real bloqueada\
**Branch e base antes do commit:** feature/integracao-limpeza / 51b20c09ad92912ce144e6fddc2c0ff370ee8348\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- DESK-13O/P: validação Windows 09/12/2026, 1595 testes (325 PowerShell, 645 Python, 625 C#), 31/31 etapas, compilação desktop sem erros/avisos, 21 caminhos e entradas estáveis, sem bypass de processo; base 51b20c09ad92912ce144e6fddc2c0ff370ee8348; SHA-256 do relatório 5627ebe29e933df04208e80b71a4062e3493a0d5c542383dee631d380a5fa107; 8/8 critérios de regressão declarados pelo mantenedor em 10/12/2026. Fluxo integrado de identidade real, política de fixture, autorização, reserva, disposição e verificação aprovado exclusivamente em ReadTests; integração pendente. Reserva por revisão, não por escopo; indeterminação simulada, sem comprovação de política corporativa, contenção de raízes reais, executor de produção, exclusão de dados preexistentes, otimização ativa, rede, pacote ou publicação.
- Homologação 1/8: CONFIRMADO pelo mantenedor: O aplicativo abre normalmente e apresenta o dashboard.
- Homologação 2/8: CONFIRMADO pelo mantenedor: O diagnóstico e as 14 regras continuam funcionando.
- Homologação 3/8: CONFIRMADO pelo mantenedor: A análise simples e ampliada de temporários continuam funcionando.
- Homologação 4/8: CONFIRMADO pelo mantenedor: A revisão dos candidatos e a seleção múltipla continuam funcionando.
- Homologação 5/8: CONFIRMADO pelo mantenedor: As recomendações de otimização continuam funcionando.
- Homologação 6/8: CONFIRMADO pelo mantenedor: As inspeções individual e em lote continuam funcionando.
- Homologação 7/8: CONFIRMADO pelo mantenedor: Os temas claro e escuro permanecem funcionando.
- Homologação 8/8: CONFIRMADO pelo mantenedor: O monitoramento, o histórico, as atualizações offline e o fechamento continuam funcionando, sem exclusão real habilitada.
- Relatório aprovado UTC 2026-12-09T21:43:01.544221+00:00; sha256_tecnico 1c9f24ab441db753c1f0b1c100f346215bd2e0694dd8ada062c8fb3c91560707; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop 2482d093be09d4d3220b3bcceb8667797153f1a81d7fdcc92d5b5b0edd0c7e37; sha256_desktop_bundle ad4530dd506e7264749a2e7408527c54052567db55d795b5cadee39c690a4c72; sha256_service_lab_bundle d92bdf176f39b79d140bbb6f1256d5fe7ddef682f254f9b23beac31e5a60cb7b; sha256_entradas_depois ebf250d399e8a89bcafcc55a5f17eafe123a29fb8acba45906f1b689f73f6bb7.
- 10/10 testes C# específicos DESK-13O/P aprovados: recusa de política e seleção inválidas, consumo da revisão após recusa ou revogação, colisão, reserva retida até verificação e preservação de slot não selecionado, contabilização ordenada, interrupção em alteração ou bloqueio, cancelamento e ausência simulada de confirmação. Campo homologacao_funcional permanece nao executada no relatório técnico; declarações acima são evidência separada, sem revisão visual independente.

**Pendencias e limites:**

- Apenas ReadTests e dois slots descartáveis fechados; política bool? fictícia, identidade real do token próprio, autorização única, reserva por GUID da revisão e admissão no handle exclusivo. Não constitui executor de produção ou política corporativa comprovada.
- Reserva retida até projeção do resultado; não é trava comum entre revisões independentes, usuários ou sessões. Orçamento cooperativo, não prazo rígido. Qualquer alvo sem confirmação ou cancelamento interrompe novos alvos; contabiliza bytes lógicos confirmados, não espaço efetivamente liberado.
- Indeterminação ensaiada por supressão da confirmação após disposição; não simula falha física de disco nem oferece rollback. Contenção adversarial e recuperação após falha de processo não comprovadas.
- Antes de exclusão real, validar raízes conhecidas, identidade, namespace e concorrência por escopo, política confiável, executor e homologação isolada com autorização explícita. Otimização ativa, rede, confiança protegida, pacote, instalação, direitos e publicação pendentes. Sem push.
- Cópia local reconstruída com oito patches e ZIP 34cd652; sem histórico Git original ou bundles Windows. Impressão digital local não coincide com a do Windows. Vínculo integral deve ser conferido no checkout original; novo ZIP no checkpoint de transição.

**Proxima acao:** Conferir manifesto e vínculo integral no Windows, integrar DESK-13O localmente (merge: DESK-13O integracao de limpeza DESK-13P), arquivar os dois patches sem sobrescrever e enviar contexto atualizado. Próximo bloco DESK-13Q/R proposto: identificar fisicamente raízes permitidas e reservar escopo comum entre revisões independentes, com política confiável e recusa por padrão, sem exclusão de dados reais. Neste checkpoint de transição para produção, solicitar ZIP de HEAD para conferir a base antes de alterar componentes sensíveis; manter gates de homologação isolada e autorização. Otimização ativa, confiança protegida, rede, restore/publish privado e distribuição continuam condicionados aos gates e direitos.
<!-- /validacao:DESK-13O-CHECKPOINT -->

<!-- validacao:DESK-13Q-CHECKPOINT -->
## Validacao registrada — DESK-13Q-CHECKPOINT

**Data:** 2026-12-10\
**Estado:** 1610 testes, 31 etapas e 8/8 critérios de regressão confirmados; raiz real CurrentUser verificada somente leitura e reserva comum aprovada em ReadTests; integração pendente; execução real bloqueada\
**Branch e base antes do commit:** feature/raizes-reserva / 96e9b350155434e901635f049c5c3ef709ceaa3d\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- DESK-13Q/R: validação Windows 10/12/2026, 1610 testes (325 PowerShell, 648 Python, 637 C#), 31/31 etapas, compilação desktop sem erros/avisos, 20 caminhos e entradas estáveis, sem bypass de processo; base 96e9b350155434e901635f049c5c3ef709ceaa3d; SHA-256 do relatório 99528eca27cc088b3e22a08344d0b975477caf506a97e82fea647f65c1df1fcc; 8/8 critérios de regressão declarados pelo mantenedor em 10/12/2026. Caso 04/12 confirmou metadados físicos da raiz real CurrentUser no Windows, somente leitura. Reserva por identidade física comum a revisões independentes aprovada exclusivamente em ReadTests; integração pendente. Sem política corporativa comprovada, reserva de produção, contenção adversarial comprovada, executor de produção, exclusão de dados preexistentes, otimização ativa, rede, pacote ou publicação.
- Homologação 1/8: CONFIRMADO pelo mantenedor: O aplicativo abre normalmente e apresenta o dashboard.
- Homologação 2/8: CONFIRMADO pelo mantenedor: O diagnóstico e as 14 regras continuam funcionando.
- Homologação 3/8: CONFIRMADO pelo mantenedor: A análise simples e ampliada de temporários continuam funcionando.
- Homologação 4/8: CONFIRMADO pelo mantenedor: A revisão dos candidatos e a seleção múltipla continuam funcionando.
- Homologação 5/8: CONFIRMADO pelo mantenedor: As recomendações de otimização continuam funcionando.
- Homologação 6/8: CONFIRMADO pelo mantenedor: As inspeções individual e em lote continuam funcionando.
- Homologação 7/8: CONFIRMADO pelo mantenedor: Os temas claro e escuro permanecem funcionando.
- Homologação 8/8: CONFIRMADO pelo mantenedor: O monitoramento, o histórico, as atualizações offline e o fechamento continuam funcionando, sem exclusão real habilitada.
- Relatório aprovado UTC 2026-12-10T17:47:01.030011+00:00; sha256_tecnico 7a7ed8a60ba851b7299747e3bd40a56e5261ad1f63b2d596ff7b800f5ac6e5e1; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop 2bd5f8f772584a06ca58b4fc84e8e9531ab58a76a1cbd53ab20ede52c8da7af6; sha256_desktop_bundle 6f06914ec62d6db34ab79f1bf9b674b0056e64c42f32af4c863eb38d13a357b9; sha256_service_lab_bundle 7200f8084ad302a2d3b40c9b25bbc57b5814e37f51280ceaf6867fb13ecf170a; sha256_entradas_depois 29810df1eac656ac96f5773cbf919a3154e9d4a6b7c40155c9cc04a39e9d026d.
- 12/12 testes C# específicos DESK-13Q/R aprovados. Caso 04/12: real known root metadata verified, não indisponibilidade. Revisões independentes da mesma raiz compartilham reserva, filho distinto recusado durante reserva, escopo físico distinto admitido e fixtures preservadas. Campo homologacao_funcional permanece nao executada no relatório técnico; declarações acima são evidência separada, sem revisão visual independente.
- Envios anteriores de 10/12/2026 correspondiam ao relatório DESK-13O/P de 09/12 e à validação de main limpa (1595 testes), não ao candidato Q/R; patch ausente no caminho esperado. Aplicação posterior confirmada pelo relatório atual na branch correta, sem necessidade de corretivo.

**Pendencias e limites:**

- Raiz real restrita a UserProfile\AppData\Local\Temp, NTFS local e metadados por handles; nenhum conteúdo enumerado pelo novo guard. Evidência neste Windows não comprova propriedade/SID, política corporativa ou contenção adversarial. Sem chamada pela UI.
- Reserva por volume/índice derivada em GUID, namespace de laboratório e DACL de logon; colisões negam trabalho. Não comprova exclusão mútua de produção entre todos os usuários/sessões nem resistência a processo hostil. Disposição permanece exclusiva de fixtures ReadTests.
- Antes de exclusão real, definir fonte de política confiável e precedência, reserva comum de produção, executor restrito e homologação isolada com autorização explícita. Otimização ativa, rede, confiança protegida, pacote, instalação, direitos e publicação pendentes. Sem push.
- Base local extraída do ZIP 96e9b35 e patch Q/R exato; sem histórico original ou bundles Windows. Hash técnico bruto local diverge do checkout Windows; vínculo integral deve ser conferido no Windows.

**Proxima acao:** Conferir manifesto e vínculo integral no Windows, integrar DESK-13Q localmente (merge: DESK-13Q raizes fisicas DESK-13R), arquivar os dois patches sem sobrescrever e enviar somente contexto atualizado. Próximo bloco DESK-13S/T proposto: definir fonte confiável e precedência de política com recusa por padrão, preparar executor nativo restrito ao usuário atual e reserva comum de produção, reutilizando mecanismos homologados e mantendo gates de autorização e homologação isolada antes de exclusão real. Otimização ativa, confiança protegida, rede, restore/publish privado e distribuição continuam condicionados aos gates e direitos.
<!-- /validacao:DESK-13Q-CHECKPOINT -->

<!-- validacao:DESK-13S-CHECKPOINT -->
## Validacao registrada — DESK-13S-CHECKPOINT

**Data:** 2026-12-10\
**Estado:** 1625 testes, 31 etapas e 8/8 critérios de regressão confirmados; verificador de política assinada e pré-admissão nativa aprovados em fixtures; integração pendente; execução real bloqueada\
**Branch e base antes do commit:** feature/admissao-limpeza / 0cf352e00299b29ccc813cda1537028bffbcf989\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- DESK-13S/T: validação Windows 10/12/2026, 1625 testes (325 PowerShell, 651 Python, 649 C#), 31/31 etapas, compilação desktop sem erros/avisos, 22 caminhos e entradas estáveis, sem bypass de processo; base 0cf352e00299b29ccc813cda1537028bffbcf989; SHA-256 do relatório c6fc3a7b2a7b91747d98e3c68d10d7c1d597ef54b77869133830ef55f44b8405; 8/8 critérios de regressão declarados pelo mantenedor em 10/12/2026. Verificação de política assinada e pré-admissão nativa aprovadas em fixtures, sem chamada da UI; integração pendente. Autoridade de produção ausente e entrada real recusada; reserva nova ensaiada no mesmo processo. Sem fonte protegida, estado antirrollback durável, revogação real, executor de disposição de produção, exclusão de dados preexistentes, otimização ativa, rede, pacote ou publicação.
- Homologação 1/8: CONFIRMADO pelo mantenedor: O aplicativo abre normalmente e apresenta o dashboard.
- Homologação 2/8: CONFIRMADO pelo mantenedor: O diagnóstico e as 14 regras continuam funcionando.
- Homologação 3/8: CONFIRMADO pelo mantenedor: A análise simples e ampliada de temporários continuam funcionando.
- Homologação 4/8: CONFIRMADO pelo mantenedor: A revisão dos candidatos e a seleção múltipla continuam funcionando.
- Homologação 5/8: CONFIRMADO pelo mantenedor: As recomendações de otimização continuam funcionando.
- Homologação 6/8: CONFIRMADO pelo mantenedor: As inspeções individual e em lote continuam funcionando.
- Homologação 7/8: CONFIRMADO pelo mantenedor: Os temas claro e escuro permanecem funcionando.
- Homologação 8/8: CONFIRMADO pelo mantenedor: O monitoramento, o histórico, as atualizações offline e o fechamento continuam funcionando, sem exclusão real habilitada.
- Relatório aprovado UTC 2026-12-10T18:41:02.067894+00:00; sha256_tecnico 689687ce726a033dad20d051453b04bafdee375777eb3a6a3bb9877cbfba658f; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop 97fdc29d61be84cacaf0e19ef312372f963107be1faf165ccd1d89690d048f17; sha256_desktop_bundle 0868c013197c8b3ceeb1206aebd224c4a200ee041e034650909c6d5d73094205; sha256_service_lab_bundle 0d77fefe06b5942106e07ba55429e3d2f9e68ee7bbe2326556514ef4d95d9ee7; sha256_entradas_depois b18ec056bd491536b7dbc53a5345ae8c08a1d26e6d89e5cf30a9b135017453c2.
- 12/12 testes C# específicos DESK-13S/T aprovados: identidade nativa, recusa por ausência de autoridade, política assinada, consentimento, SID, geração e expiração, âncora e formato, recusa nativa, reserva comum, escopo independente, cancelamento e liberação com preservação de fixtures. Campo homologacao_funcional permanece nao executada no relatório técnico; declarações acima são evidência separada, sem revisão visual independente.

**Pendencias e limites:**

- LoadProduction devolve null e TryOpenCurrentUser recusa; chave/piso externos fictícios nos testes, sem provisionamento protegido, estado durável antirrollback, refresh/revogação real nem prova de política GPO/Intune. Definir política pessoal explícita sem fallback permissivo.
- Nova reserva nativa por identidade física, DACL de logon, primeira instância e orçamento cooperativo; colisão ensaiada no mesmo processo, sem prova de concorrência entre processos da nova implementação ou isolamento adversarial multiusuário.
- Sem seleção física vinculada à pré-admissão, DELETE ou disposição no novo componente, executor de produção, exclusão de dados preexistentes ou chamada pela UI. Exigir autorização e homologação isolada; otimização ativa, rede, confiança protegida, pacote, instalação, direitos e publicação pendentes. Sem push.
- Base local reconstruída do ZIP 96e9b35, dois patches Q/R e candidato S/T; sem histórico original ou bundles Windows. Hash técnico bruto local diverge do checkout Windows; vínculo integral deve ser conferido no Windows.

**Proxima acao:** Conferir manifesto e vínculo integral no Windows, integrar DESK-13S localmente (merge: DESK-13S autoridade e admissao DESK-13T), arquivar os dois patches sem sobrescrever e enviar somente contexto atualizado. Próximo bloco DESK-13U/V proposto: fonte protegida de autoridade e estado de política, precedência e revogação, seleção física vinculada à admissão, teste entre processos da nova reserva; avaliar política pessoal sem dependência corporativa, sem fallback permissivo e mantendo autorização e homologação isolada antes de exclusão real. Otimização ativa, confiança protegida, rede, restore/publish privado e distribuição continuam condicionados aos gates e direitos.
<!-- /validacao:DESK-13S-CHECKPOINT -->

<!-- validacao:DESK-13U-CHECKPOINT -->
## Validacao registrada — DESK-13U-CHECKPOINT

**Data:** 2026-12-10\
**Estado:** 1640 testes, 31 etapas e 8/8 critérios de regressão confirmados; fonte candidata e revisão física vinculada aprovadas em fixtures, reserva nativa entre processos aprovada; integração pendente; execução real bloqueada\
**Branch e base antes do commit:** feature/politica-selecao / d36a45398ab685d968a9d192e8fd4c782692ce03\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- DESK-13U/V: validação Windows 10/12/2026, 1640 testes (325 PowerShell, 654 Python, 661 C#), 31/31 etapas, compilação desktop sem erros/avisos, 23 caminhos e entradas estáveis, sem bypass de processo; base d36a45398ab685d968a9d192e8fd4c782692ce03; SHA-256 do relatório d4424054caa33691ab7a2d0b5ac1cf839ea279f5afecfa34cd84e84ac4511a3c; 8/8 critérios de regressão declarados pelo mantenedor em 10/12/2026. Formato e descritores de política administrativa, revogação assinada em fixture, revisão física somente leitura e reserva nativa entre processos distintos na mesma sessão aprovados; integração pendente. Sem leitura real da fonte homologada, provisionamento, antirrollback durável, seleção física da UI, disposição no mesmo handle de produção, exclusão de dados preexistentes, otimização ativa, rede, pacote ou publicação.
- Homologação 1/8: CONFIRMADO pelo mantenedor: O aplicativo abre normalmente e apresenta o dashboard.
- Homologação 2/8: CONFIRMADO pelo mantenedor: O diagnóstico e as 14 regras continuam funcionando.
- Homologação 3/8: CONFIRMADO pelo mantenedor: A análise simples e ampliada de temporários continuam funcionando.
- Homologação 4/8: CONFIRMADO pelo mantenedor: A revisão dos candidatos e a seleção múltipla continuam funcionando.
- Homologação 5/8: CONFIRMADO pelo mantenedor: As recomendações de otimização continuam funcionando.
- Homologação 6/8: CONFIRMADO pelo mantenedor: As inspeções individual e em lote continuam funcionando.
- Homologação 7/8: CONFIRMADO pelo mantenedor: Os temas claro e escuro permanecem funcionando.
- Homologação 8/8: CONFIRMADO pelo mantenedor: O monitoramento, o histórico, as atualizações offline e o fechamento continuam funcionando, sem exclusão real habilitada.
- Relatório aprovado UTC 2026-12-10T21:24:42.144116+00:00; sha256_tecnico 6580ff72f04f1fbde5d43ce7c2934353b4a5a6e3fea2b6145ef31a95e8de1f0d; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop daab0d5b335337b1ac5debec181a43eb175e94495276e460a77ba2f7e11eb598; sha256_desktop_bundle b0d8df9ec8f77c055e679d667bec12f1530cbdf75f4fce44026be46a09fbca5a; sha256_service_lab_bundle 35f85b3d652bfcbaeb31338128cb77ba646472b278bb70fa7dadcf6761d63a96; sha256_entradas_depois 2f762051d3bcc9d7ae64cb808ed6de7b3a0084cf104bf285150d52fb2a2cdf67.
- 12/12 testes C# específicos DESK-13U/V aprovados: ACL e dono em fixtures, formato e piso, revogação assinada, identidade física, seleção fechada, recusa de uso único, vínculo de política, bloqueio de processo concorrente, admissão após liberação e alteração de metadados com preservação das fixtures. Campo homologacao_funcional permanece nao executada no relatório técnico; declarações acima são evidência separada, sem revisão visual independente.

**Pendencias e limites:**

- ReadMachine somente leitura ainda não conectado à entrada real; formato e descritores exercitados em fixtures, sem provisionamento protegido ou teste de leitura real, GPO/Intune, antirrollback durável ou proteção contra administrador/VM. LoadProduction permanece recusando.
- Revogação por mudança da observação injetada e reserva nativa entre processos na mesma sessão com raiz descartável; sem prova de isolamento adversarial multiusuário ou revogação administrativa real.
- Revisão física de primeira camada, até 32 alvos/64 MiB lógicos, dois minutos e 30 s cooperativos; handle fecha após observação, sem disposição, seleção física da UI ou executor de produção. Exigir autorização e homologação isolada antes de exclusão de dados preexistentes. Sem push ou publicação.
- Base local reconstruída do ZIP 96e9b35, quatro patches Q/R e S/T e candidato U/V; sem histórico original ou bundles Windows. Hash técnico bruto local diverge do checkout Windows; vínculo integral deve ser conferido no Windows.

**Proxima acao:** Conferir manifesto e vínculo integral no Windows, integrar DESK-13U localmente (merge: DESK-13U politica e selecao DESK-13V), arquivar os dois patches sem sobrescrever e enviar somente contexto atualizado. Próximo bloco DESK-13W/X proposto: provisionamento administrativo controlado e executor restrito com revalidação e disposição no mesmo handle, contabilização somente confirmada e preparação de ensaio isolado. Preservar recusa por padrão, limites CurrentUser, precedência administrativa e ausência de fallback permissivo; parar antes de provisionamento real, elevação ou exclusão preexistente sem autorização. Otimização ativa, rede, pacote e publicação permanecem condicionados aos gates e direitos.
<!-- /validacao:DESK-13U-CHECKPOINT -->

<!-- validacao:DESK-13W-CHECKPOINT -->
## Validacao registrada — DESK-13W-CHECKPOINT

**Data:** 2026-12-11\
**Estado:** 1655 testes, 31 etapas e 8/8 critérios de regressão confirmados; plano administrativo offline e disposição integrada no mesmo handle aprovados em fixtures ReadTests; integração pendente; execução real bloqueada\
**Branch e base antes do commit:** feature/executor-restrito / 0d57388f8245cac758834e3bb2d82f99f2a12503\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- DESK-13W/X: validação Windows 10/12/2026, 1655 testes (325 PowerShell, 657 Python, 673 C#), 31/31 etapas, compilação desktop sem erros/avisos, 28 caminhos e entradas estáveis, sem bypass de processo; base 0d57388f8245cac758834e3bb2d82f99f2a12503; SHA-256 do relatório 1fdaecb2c7cd7349f60ebb168c8443a2d55f55c16b7251306bad90900da96991; 8/8 critérios de regressão declarados pelo mantenedor em 11/12/2026. Plano de provisionamento offline e disposição no mesmo handle aprovados exclusivamente com fixtures, disposição compilada somente em ReadTests; integração pendente. Sem escrita administrativa, publicação protegida, antirrollback durável, leitura real da política homologada, executor de produção, seleção física na UI, exclusão de dados preexistentes, otimização ativa, rede, pacote ou publicação.
- Homologação 1/8: CONFIRMADO pelo mantenedor: O aplicativo abre normalmente e apresenta o dashboard.
- Homologação 2/8: CONFIRMADO pelo mantenedor: O diagnóstico e as 14 regras continuam funcionando.
- Homologação 3/8: CONFIRMADO pelo mantenedor: A análise simples e ampliada de temporários continuam funcionando.
- Homologação 4/8: CONFIRMADO pelo mantenedor: A revisão dos candidatos e a seleção múltipla continuam funcionando.
- Homologação 5/8: CONFIRMADO pelo mantenedor: As recomendações de otimização continuam funcionando.
- Homologação 6/8: CONFIRMADO pelo mantenedor: As inspeções individual e em lote continuam funcionando.
- Homologação 7/8: CONFIRMADO pelo mantenedor: Os temas claro e escuro permanecem funcionando.
- Homologação 8/8: CONFIRMADO pelo mantenedor: O monitoramento, o histórico, as atualizações offline e o fechamento continuam funcionando, sem exclusão real habilitada.
- Relatório aprovado UTC 2026-12-10T21:40:08.592036+00:00; sha256_tecnico 666a8fa126944361de60e3b8246dbfdb380254575e306162742105cf234f8de5; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop 445cc15fb9bb92e16eee2bf418f412c5d5c55392a41eafb7d40eea3a0e7d74f1; sha256_desktop_bundle f616e5bd4bebde211bfe43a6d669301bd638b5695c7aefd1281c2a1639d897b8; sha256_service_lab_bundle f354332d06ee66aec51a5f68c2680d59cad59892ee572fa35327717230b8cabe; sha256_entradas_depois a940805baa7378b3c1da7ff80ea4ae45e877b0b23663d0e37a9aad7dfd15296c.
- 12/12 testes C# específicos DESK-13W/X aprovados: matrícula explícita, sucessor, regressão, pin/SID, revogação, recusa, revogação no handle, alteração, ocupação, cancelamento prévio, cancelamento após confirmação e disposição de dois slots selecionados. Campo homologacao_funcional permanece nao executada no relatório técnico; declarações acima são evidência separada, sem revisão visual independente.

**Pendencias e limites:**

- Plano offline com precondição por digest, sem escrita administrativa, publicação protegida, persistência antirrollback, rotação de chave, leitura real homologada ou recuperação administrativa. Predecessor inválido ou expirado exige recuperação explícita; não há fallback.
- Disposição somente no ReadTests (SENTINELCORE_EXECUTOR_FIXTURE); slots descartáveis próprios, sem elevação. Revalidação no handle exclusivo e ausência confirmada; bytes lógicos não equivalem a espaço físico liberado. Caminho absoluto e guardas não provam contenção adversarial ou revogação instantânea.
- LoadProduction continua recusando; sem vínculo de seleção física da UI ou exclusão preexistente. Exigir autorização específica e homologação isolada antes de escrita administrativa ou execução real. Sem push ou publicação.
- Base local reconstruída do ZIP 96e9b35, seis patches Q/R, S/T e U/V e candidato W/X; sem histórico Git original ou bundles Windows. Hash técnico bruto local diverge do checkout Windows; vínculo integral deve ser conferido no Windows.

**Proxima acao:** Conferir manifesto e vínculo integral no Windows, integrar DESK-13W localmente (merge: DESK-13W provisionamento e executor DESK-13X), arquivar os dois patches sem sobrescrever e enviar contexto atualizado. Próximo bloco DESK-13Y/Z proposto: provisionador administrativo separado, publicação protegida e persistência da política, preparação da seleção física na UI e ensaio isolado do executor. Preservar recusa por padrão, escopo CurrentUser, confirmação explícita e limites; parar antes de elevação, escrita administrativa real ou exclusão preexistente sem autorização específica. Sem liberação de limpeza na UI antes de homologação isolada. Otimização ativa, rede, pacote e publicação condicionados aos gates e direitos.
<!-- /validacao:DESK-13W-CHECKPOINT -->

<!-- validacao:DESK-13Y-CHECKPOINT -->
## Validacao registrada — DESK-13Y-CHECKPOINT

**Data:** 2026-12-11\
**Estado:** 1668 testes, 31 etapas e 12/12 critérios funcionais confirmados após corretivo 01; provisionador separado e publicação em memória aprovados, conferência física da seleção homologada somente leitura; integração pendente; execução real bloqueada\
**Branch e base antes do commit:** feature/provisionador-selecao / da9e04234cf2c6a3ab3d7416e0af6de3a1d81fb1\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- DESK-13Y/Z: validação Windows 11/12/2026 após corretivo 01, 1668 testes (325 PowerShell, 660 Python, 683 C#), 31/31 etapas, compilação desktop sem erros/avisos, 27 caminhos e entradas estáveis, sem bypass de processo; base da9e04234cf2c6a3ab3d7416e0af6de3a1d81fb1; SHA-256 do relatório 65bfba145b8e0304c97177d71941a342da69f4a40e5085899a0cfb421c6191fc; 12/12 critérios funcionais declarados pelo mantenedor em 11/12/2026. Provisionador separado compilado, lógica de publicação aprovada em memória e conferência física da seleção homologada na UI somente leitura; integração pendente. Sem publicação real no Registro, leitura administrativa real homologada, antirrollback durável, autorização de remoção, executor de produção, exclusão de dados preexistentes, otimização ativa, rede, pacote ou publicação de release.
- Homologação 1/12: CONFIRMADO pelo mantenedor: O aplicativo abre normalmente e apresenta o dashboard.
- Homologação 2/12: CONFIRMADO pelo mantenedor: O diagnóstico e as 14 regras continuam funcionando.
- Homologação 3/12: CONFIRMADO pelo mantenedor: A análise simples e ampliada de temporários continuam funcionando.
- Homologação 4/12: CONFIRMADO pelo mantenedor: A revisão distingue candidatos com conferência física disponível daqueles disponíveis somente para estimativa.
- Homologação 5/12: CONFIRMADO pelo mantenedor: O botão de conferência física é habilitado ao selecionar um candidato elegível.
- Homologação 6/12: CONFIRMADO pelo mantenedor: A conferência física apresenta resultado coerente, sem autorização de limpeza.
- Homologação 7/12: CONFIRMADO pelo mantenedor: Alterar a seleção limpa o resultado da conferência anterior.
- Homologação 8/12: CONFIRMADO pelo mantenedor: O botão permanece desabilitado para seleções não elegíveis ou vazias.
- Homologação 9/12: CONFIRMADO pelo mantenedor: As recomendações de otimização continuam funcionando.
- Homologação 10/12: CONFIRMADO pelo mantenedor: As inspeções individual e em lote continuam funcionando.
- Homologação 11/12: CONFIRMADO pelo mantenedor: Os temas claro e escuro apresentam a nova interface corretamente.
- Homologação 12/12: CONFIRMADO pelo mantenedor: O monitoramento, o histórico, as atualizações offline e o fechamento continuam funcionando, sem exclusão real habilitada.
- Relatório com falha 33f2393ba5263451a193f30d8f840e0f8ec0439aaed2197185e165d6ac8d7361, UTC 2026-12-11T18:03:11.690468+00:00: 30/31 etapas, 659/660 Python, 325 PS e 683 C#; falha de leitura com codificação padrão no teste test_visual_check_never_dispatches_mutation. Corretivo 01 explicita UTF-8 nas oito leituras sem relaxar asserções. Revalidação integral aprovada; hashes StationCare, desktop e ambos bundles iguais aos do relatório com falha.
- Relatório aprovado UTC 2026-12-11T18:10:33.198689+00:00; sha256_tecnico 2eb37652827192b9f8c5653571b901e98d1141ffba675392813c360bbadfe170; sha256_stationcare 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; sha256_desktop 66cef4507aa939b986052fcaf09e7cea354180ab4e882b493f42a9be748bced6; sha256_desktop_bundle 0a7de3d932c335253036626e8077737a636bf487aa92c8f56693a3c12cbf616f; sha256_service_lab_bundle 93b605726e5d5cff0e51f69496319fdaccac55d0c1d847a892c5a6ece2824536; sha256_entradas_depois ae29153966480af78ce6272e20ad95c91eab80c3f2de4bd789f55f541bf558a9.
- 10/10 testes C# específicos: prévia, ausência desconhecida, predecessor alterado, leitura de confirmação, revogação/regressão, resultado incerto sem retry, cancelamento, identidade física observada, seleção inválida e alteração de metadados. Campo homologacao_funcional permanece nao executada no relatório técnico; confirmação funcional separada, sem observação visual independente.

**Pendencias e limites:**

- Provisionador separado: escrita real ainda não ensaiada; chave administrativa existente, ACL e identidade administrativa exigidas, sem criação de chave ou alteração de permissões. Testes em memória não comprovam publicação ou leitura real, atomicidade CAS, durabilidade absoluta, revogação real ou proteção contra rollback administrativo/GPO/snapshot. Relatório não inclui hash separado do provisionador; inventariar antes do ensaio.
- UI somente leitura: conferência física limitada a CurrentUser primeiro nível, 32 arquivos/64 MiB, resultado volátil sem autorização de remoção. Disposição permanece exclusiva de ReadTests e LoadProduction recusa. Não executar provisionador ou exclusão real nesta instalação.
- Base local reconstruída do ZIP 96e9b35 e dez patches (Q/R, S/T, U/V, W/X, Y/Z e corretivo); sem histórico Git original nem bundles Windows. Hash técnico bruto local diverge do Windows; conferência integral obrigatória no checkout original. Solicitar ZIP novo no checkpoint crítico anterior à homologação privilegiada.

**Proxima acao:** Conferir manifesto e vínculo integral no Windows, integrar DESK-13Y localmente (merge: DESK-13Y provisionador e selecao visual DESK-13Z), arquivar candidato, corretivo e fechamento sem sobrescrever e enviar contexto atualizado e ZIP do merge (checkpoint crítico antes do ensaio privilegiado). Próxima prioridade: revisar o provisionador, inventariar e vincular o binário, preparar protocolo de homologação administrativa e do executor em ambiente isolado autorizado; não executar escrita administrativa, elevação ou exclusão de dados preexistentes sem autorização específica. Preservar recusa por padrão, escopo CurrentUser, limites e confirmação explícita. Sem liberação de limpeza na UI antes de homologação isolada; otimização ativa, rede, pacote e publicação condicionados aos gates e direitos.
<!-- /validacao:DESK-13Y-CHECKPOINT -->

## Modelo para futuras entregas

### AAAA-MM-DD — ID da tarefa: titulo
- Baseline/branch/commit (se existente):
- Objetivo e criterio de aceite:
- Decisoes e justificativas (referenciar ADR, se aplicavel):
- Arquivos alterados:
- Testes executados e resultados:
- Testes pendentes e riscos:
- Estado (proposto, implementado, validado ou bloqueado):
- Proxima acao:
## FND-01 — Versionamento local

**Data:** 30/11/2026

**Objetivo:** Estabelecer a referência inicial do SentinelCore e garantir a rastreabilidade das futuras implementações.

### Atividades realizadas

- Instalação do Git, Python e Visual Studio Code.
- Instalação das extensões PowerShell, Python e markdownlint.
- Recuperação e organização do código-fonte original.
- Integração da documentação Foundation.
- Inicialização do repositório Git local.
- Validação do build: 2.499 linhas.
- Validação PSCheck: delimitadores balanceados.
- Criação do primeiro commit e da tag de referência.

### Evidências

- Commit: `7a1a5d4`
- Branch: `main`
- Tag: `baseline-2.0.0`
- Estado após o commit: working tree clean.

### Pendências

- Conferência final dos arquivos versionados.
- Confirmação da licença de redistribuição.
- Homologação funcional em Windows.
- Validação dos backups e restauração.

### Próxima implementação

FND-02 — Tratamento de erros e confiabilidade do motor PowerShell.
## FND-02A — Classificação dos resultados

**Data:** 30/11/2026

**Status:** Homologado no escopo previsto.

### Implementações

- Classificação de sucesso, sucesso parcial e falha.
- Melhorias no estado das tarefas e histórico.
- Tratamento de falhas na exportação do inventário CSV.

### Evidências

- Build: 2.520 linhas.
- PSCheck: aprovado.
- Parser oficial PowerShell: 0 erros.
- Testes unitários: 8/8 aprovados.
- Testes funcionais de leitura: 9/9 aprovados.

### Limitações

Operações de manutenção e remediação ainda não homologadas em ambiente controlado.

### Próxima etapa

FND-02B — Tratamento de erros internos e confiabilidade das operações.
## Revisão de coleta local — histórico anterior ao aceite

Registro histórico da DESK-03A preservado; o aceite consolidado é registrado pelo manifesto ativo da entrega.

- Validação anterior: 269 testes e 17 etapas aprovados; shell exibiu leitura indisponível sob Restricted. Teste direto sem Bypass retornou 1. RemoteSigned temporário e restauração a Restricted relatados pelo mantenedor; dados reais ainda sem confirmação detalhada.
- Mantenedor autorizou C# / WMI para coleta básica, mantendo schema 1 e motor PowerShell. ADR-0005 registra decisão; testes C# integrados e pacote sem antigo script de runtime.
- Estado: revisão pendente de validação Windows, sem commit, remediação real ou homologação. Ver docs/evidencias/DESK-03A.md.
- Revisão de nulabilidade: primeira execução da coleta C# em 30/11/2026 teve 281 testes aprovados, mas 17/18 etapas devido ao aviso CS8619 na saída do teste nativo. Ajuste explícito de object? no adaptador WMI, mantendo verificação estrita; repetir validação e homologar com Restricted.

## Desenvolvimento de diagnóstico básico — 01/12/2026

Base DESK-03A integrada em 00c04ba. DESK-03B inicia regras nativas puras sobre a amostra validada, sem novas consultas ou privilégios. Limiares provisórios documentados. Interface distingue cobertura incompleta, mantém os outros módulos simulados/indisponíveis e não executa manutenção. Aguardando testes Windows e aceite local; ver docs/evidencias/DESK-03B.md.

## Desenvolvimento do diagnóstico de ambiente — 01/12/2026

Base 14f7efd, DESK-03B integrada. Coleta adicional independente, consultas fixas de serviços e leitura local de EnableLUA e disponibilidade de rede. Não executar comandos, alterar políticas ou testar internet. Aguardar validação e aceite local; ver evidências DESK-03C. Sem IPC, serviço Windows ou remediação.

## Desenvolvimento — leitura de proteções Windows

Base 372ae55, DESK-03C integrada. Três regras adicionais com API documentada WSC e propriedade WMI de proteção do volume do sistema. Não coletar chaves, executar comandos, modificar configurações ou elevar privilégios. Aceite Windows pendente; ver evidências DESK-03D. Sem IPC, serviço Windows ou remediação.

## Desenvolvimento — configuração de rede e DNS
Base d2caf97, DESK-03D integrada. Três novas regras de configuração passiva, sem tráfego de teste, sem alteração ou exposição de endereços. Mensagem específica de acesso negado no build orienta fechar aplicativo sem finalizar processos automaticamente; não identifica a causa do bloqueio. Aguardar testes Windows e aceite local; ver docs/evidencias/DESK-03E.md.

## Desenvolvimento — fronteiras de confiança
Base bb7120b, DESK-03E integrada com 325 testes e 13 verificações locais. DESK-04A documenta arquitetura separada de leitura, UI e broker temporário, ameaças, controles e gates; sem alterações no runtime. Revisão documental e regressão técnica pendentes; ver ADR-0007 e evidências.

## Desenvolvimento — contrato de comunicação em memória
Base ec9db03, DESK-04A integrada, 326 testes e cinco critérios de revisão. DESK-04B introduz Core reutilizável com contrato IPC v1, mensagens fechadas e framing limitado; testes em memória, sem integração ao runtime, pipes, autenticação real ou operações administrativas. Aguardar validação Windows e revisão do contrato; ver docs/CONTRATO_IPC.md e evidências.

## Desenvolvimento — política de identidade simulada e framing
Base ae93656, DESK-04B integrada, 339 testes e seis critérios aceitos. DESK-04C subdividida para separar a política simulada e codec de stream (C1) da prova de transporte e identidade Windows (C2). C1 não abre pipe nem coleta token real; não altera Desktop ou motor legado. Aguardando testes Windows e revisão.

## Desenvolvimento — transporte Windows descartável
Base c73c21f, C1 integrada com 352 testes e 7/7 critérios. C2 subdividida: A prova pipe real no próprio processo de testes, sem dados reais, com direitos individuais, DACL de logon, primeira instância, modo rejeita remoto, verificação de PID, framing e cancelamento; B prova identidade entre processos e testes negativos reais. Sem runtime, instalação, elevação ou ações. Validação Windows e revisão pendentes.

## Desenvolvimento — identidade de processos Windows em laboratório
Base 3943cc5, C2A integrada com 365 testes e 7/7 critérios. DESK-04C2B inicia processo filho descartável do próprio projeto de testes e usa evidência real de PID/token/sessão; somente resposta simulada. Rejeições com expectativas divergentes e token anônimo; matriz real de isolamento e confiança de implantação fica em DESK-04C3, sem relaxar os gates. Sem runtime, serviço ou ações. Validação Windows e revisão pendentes.

## 01/12/2026 — matriz de isolamento de laboratório
C2B integrada em ed91cf5; hash técnico preservado. Novo harness descartável de acesso sem payload, dois testes de processos impostores e matriz de evidências com controles positivos. Oito cenários ISO-01 a ISO-08, sem declarar aprovação de outro usuário, sessão ou host. Validação Windows e ensaios manuais pendentes. Confiança de implantação depende de SVC/SEC; gate C permanece aberto.

## Desenvolvimento — autorização específica em memória
Base f123fdb, C3 integrada, 382 testes e aceite 8/8. Mantenedor escolheu consulta não elevada e elevação apenas sob demanda para ações administrativas. DESK-04D modela dois exemplos fechados sem execução, autorização por ação e identidade, negação por padrão, prazo, revogação e replay. Spooler real adiado; testes Windows e revisão pendentes.

## Desenvolvimento — auditoria de operações simuladas
Base aacbbaa, D integrada, 397 testes e aceite 7/7. DESK-04E implementa wrapper de auditoria em memória, sequência, correlação, resultado tipado, limite e encerramento. Armazenamento protegido e transporte real permanecem futuros. Validação Windows e revisão pendentes. Após aceite simulado, iniciar prototipação visual em paralelo a DESK-05; não antecipar operações reais.

## Desenvolvimento — identidade visual e leitura local
Base 7460e28, E integrada. Mantenedor aprovou V5 (seis telas, tema escuro padrão e claro, efeitos completos padrão com opções reduzidas). O novo documento local recebe apenas as quatro mensagens de leitura já emitidas pelo host. Sem gráfico ou histórico inventados, sem remediação. Validação Windows e aceite pendentes. A decisão de design ocorreu depois das seis confirmações técnicas da auditoria.

## 03/12/2026 — checkpoint SVC-01A/B (candidato)
SVC-01A: relatório técnico Windows aprovado, 713 testes/30 etapas; homologação manual pendente. Mantenedor autorizou fluxo autônomo em blocos, ampliação para produto de propósito geral e proteção complementar futura com inteligência online opcional. Preparado protótipo de loop isolado SVC-01B, sem ligação com runtime, com dez novos casos C# e guardas Python. Aguardar validação nativa antes de continuar coleta real. Não registrar manifesto aprovado nem publicar.

## 03/12/2026 — revisão autônoma do checkpoint e proposta PROT-01
Suíte Python local completa (197 testes) aprovada; build legado --check e PSCheck aprovados. Sem SDK .NET/PowerShell Windows: não atravessar gate SVC-01B antes da validação nativa. Trabalho paralelo documental ADR-0009, sem dependência do código SVC; riscos PT-01 a PT-09, atualização confiável, coexistência, privacidade, perfis e limites. Roadmap, estado, changelog, arquitetura, visão, plano de testes, continuidade e evidências atualizados. Nenhuma licença, detecção, rede, instalação ou resposta real adotada. PROT-01 ainda não aceito.

## 2026-12-03 — candidato SVC-02A + DOC-03B

- Base Windows observada: 56d219f703196478c71a4b6c53de5b703e94b2ed; cópia reconstruída, sem equivalência de hash agregado presumida.
- Extração das regras CPU/RAM/disco sem alteração intencional de limiares, IDs, unidades ou textos; desktop vincula apenas o fonte puro, não a biblioteca de laboratório inteira.
- Contexto: corrigida lacuna de reconhecimento de SVC/PROT/SEC; validação de manifesto permanece intacta.
- Checkpoint técnico Windows e homologação funcional ainda pendentes; ver evidências. Nenhuma instalação ou operação real.

## 2026-12-03 — avanço autônomo sobre SVC-02A/DOC-03B
Relatório Windows 2026-12-03T20:58:06.785692+00:00, base 56d219f703196478c71a4b6c53de5b703e94b2ed, 737 testes/30 etapas aprovadas; SHA-256 do relatório `3623cf102cbe1e353a647d0aadc4ab31cffe9cf3ac7fd6ab0a2d5b90e3f59f11`. 22 arquivos esperados, sem alteração durante testes; motor preservado. Homologação manual ainda não executada e branch não integrada.
Cópia local reconstruída separada, baseline sintético do patch aplicado (não é commit Windows). SVC-02B, SVC-05A e SVC-06A candidatos: fontes injetadas, histórico em memória, política compartilhada com loop; 203 testes Python aprovados localmente, 24 casos C# preparados, sem execução C# ou PowerShell oficial local. PROT-02 e integração real pendentes. Checkpoint incremental, sem reaplicar SVC-02A/DOC-03B.

## 2026-12-03 — integração laboratorial, contrato de dados e avaliação preliminar PROT
Contexto pós-merge 623e27a confirma SVC-02B integrado, 763 testes/30 etapas e 7/7 declarados, hash técnico Windows f8a79a91a0b5980735c27b9f33d1c9115aba233a503b61841869ac1830861f82. DOC-03B reconhece SVC. Cópia reconstruída separada, HEAD sintético. SVC-02C/SVC-05B/SVC-06B candidatos; 22 casos nativos preparados e duas verificações Python adicionais. PROT-02A compara motores/fontes sem adoção, sem tráfego do produto. Não confundir bytes com persistência ou inspeção de arquivo lógico com detecção de malware. Compilação C# e validação Windows pendentes.

Validação local deste candidato: suíte Python 205/205 aprovada (5,025 s), `build.py --check` e PSCheck aprovados; motor SHA-256 `56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0`. SDK .NET e PowerShell oficial indisponíveis no ambiente local; previsão Windows 787 testes (325 PowerShell, 205 Python, 257 C#), 30 etapas, não é resultado executado.

## 2026-12-03 — avanço autônomo após validação do checkpoint de integração
Relatório Windows 2026-12-03T21:18:45.149848+00:00, branch feature/svc-monitoramento-integracao, base 623e27aee8b34825c88e217b3e59e06b7b0df04e, SHA-256 integral `ec2af15d9b80fbd07a13b5359c52259ce3e3ca27f730d90332504d2e9896a430`: 787 testes (325 PowerShell, 205 Python, 257 C#), 30/30 etapas aprovadas, 20 arquivos esperados antes/depois, entradas inalteradas e compilação sem erros ou avisos. SHA-256 técnico Windows `f3d40236a8c64a30abc5987149b150c4422beb08da17e317d955901dedfb3953`; motor preservado. Homologação funcional e integração pendentes. Hashes desktop variaram entre execuções; não equivalem a falha da reprodutibilidade dentro da mesma execução. Novos candidatos SVC-02D/SVC-05C/SVC-06C: recuperação lógica de histórico e sequência após retenção, retomada em sessão nova e envelope de política injetado; sem SCM, armazenamento real, rede ou remediação. A base local é reconstruída; o commit sintético de trabalho não é o HEAD Windows. 22 casos nativos preparados; execução pendente.

Validação local do candidato: suíte Python 207/207 aprovada (4,913 s), `build.py --check` e PSCheck aprovados; motor SHA-256 `56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0`. SDK .NET e PowerShell oficial indisponíveis localmente. Previsão Windows: 811 testes (325 PowerShell, 207 Python, 279 C#), 30 etapas. Não é execução nativa nem homologação.

## 03/12/2026 — candidato DESK-06C / SVC-02E e planejamento
Base Windows observada 87ad22c após integração SVC-02D. Mantenedor identificou RAM 85% com barra verde apesar do aviso e disco livre em direção oposta a CPU/RAM; pediu disco em uso, capacidade e unidade. Corrigida apresentação sem duplicar regras; candidato WMI separado com fixtures. SVC-05D desenho, sem acesso físico. Novas solicitações: logo no canto superior esquerdo, ícone e identidade, abertura inspirada no Opera GX, release pronta para uso e fontes abertas conforme direitos. DESK-06D/E, DESK-07/DOC-04 registrados. Sem aceite Windows novo.

## 03/12/2026 — evidência intermediária DESK-06C e candidatos de composição/publicação
Relatório Windows 03/12/2026 21:45:16 UTC, SHA-256 47995b5533898faddf1200c26f16f34e6530e86d7fb3cda5cd57117aa9ff3830, base 87ad22c, branch feature/svc-provedores-monitoramento: 819 testes (325 PS, 209 Python, 285 C#), 30 etapas, compilação sem erros/avisos, 25 arquivos esperados, integridade de entradas e motor preservada. Checklist DESK-06C 8/8 declarado pelo mantenedor, sem screenshot novo; não houve inspeção visual independente. SVC-02E seis casos de fontes injetadas aprovados; SVC-05D desenho apenas. Sem integração, token dedicado ou persistência física.
Decisão técnica reversível: composição exclusiva via BindSession (recusa chamada direta/segunda sessão; recuperação inválida não permite fallback) e modelo de publicação em memória, sem E/S, geração esperada, anterior preservado, buffers destacados e recusa de sequência/horário regressivos. 14 casos C# preparados; revisão Windows pendente. Manter gates SVC-G02/G04 e PROT.

## 2026-12-04 — PROT-02B / SVC-02G / SVC-05F (candidato)

- Base 79cb374 via git archive; novo repositório local somente para produzir diff.
- PROT-02B: 15 exemplos de aceitação inertes; 226 testes Python locais aprovados, build --check e PSCheck aprovados.
- SVC-02G e SVC-05F: roteiros documentais, sem execução em VM.
- Pendente: validação consolidada Windows, revisão dos gates, registro de evidência e integração. Nenhuma alteração no runtime.

## PROT-03A - candidato de 04/12/2026

PROT-03A: contrato laboratorial de pacote inerte, JSON fechado, tamanho declarado, SHA-256 dos bytes e validade UTC; origem e relogio injetados. 20 casos Python locais aprovados; validacao Windows pendente. Sem assinatura, ativacao, rede ou runtime.
PROT-02B: relatorio Windows recebido com 850 testes e 30 etapas aprovadas; homologacao funcional nao executada. SVC-02G e SVC-05F permanecem roteiros, sem execucao real. PROT-04 continua planejado.

## SVC-02G — candidato de harness local

PROT-03A: relatório Windows de 04/12/2026 aprovado, 870 testes (325 PowerShell, 246 Python, 299 C#), 30 etapas; homologação funcional não executada. SVC-02G acrescenta entrada explícita no projeto de testes nativos para uma coleta WMI local, token interativo não elevado, três métricas minimizadas e cancelamento cooperativo. A suíte automática permanece com fontes fictícias. Compilação Windows e ensaio em VM pendentes; ver HOMOLOGACAO_VM.md. Sem SCM, armazenamento físico ou mudança de runtime desktop. SVC-G02/G04/G05 abertos.

## SVC-05F — candidato de critérios executáveis de armazenamento

SVC-02G: relatório Windows de 04/12/2026 13:24:26 UTC, SHA-256 `76e04115b466f55722263f2711290411c2cae4a60adaf81fdcdea2cc008808b1`, base 79cb374, 870 testes (325 PowerShell, 246 Python, 299 C#), 30 etapas aprovadas, 14 arquivos acumulados e entradas preservadas. Compilação sem erros/avisos; ensaio WMI real não executado.
SVC-05F: 18 casos Python de aceitação com evidência fictícia, identidade dedicada, proprietário e ACL explícitos, negação ao desktop e terceiros, volume local, caminho por handle, ausência de reparse, mesmo volume e escritor exclusivo; recuperação distingue ausência, corrupção, acesso negado e publicação ambígua. Backup válido exige revisão manual, nunca restauração automática. Nenhuma consulta de token/ACL, E/S física ou integração ao runtime; SVC-G04 aberto. Validação local dos 53 casos Python laboratoriais aprovada; validação Windows consolidada pendente (previsão 888 testes).

## PROT-03B — candidato de ensaio criptografico

SVC-05F: relatorio Windows de 04/12/2026, SHA-256 `2307d1f847c7f29a7dbefdff63cc3d813e4125cc65399743b3df8dd6e4fc4199`, 888 testes e 30 etapas aprovadas, 15 arquivos acumulados; sem homologacao funcional.
PROT-03B: oito casos C# de assinatura RSA-PSS/SHA-256 sobre bytes ficticios com chaves descartaveis e chave publica separada; um caso Python de regressao do ledger. Nenhuma escolha criptografica de producao, protocolo, cadeia de confianca, integracao com o parser PROT-03A, rede ou ativacao. ADR-0009 segue proposta. Compilacao e execucao C# pendentes; previsao de 897 testes.

## PROT-04A — candidato de coordenacao de inspeção inerte

PROT-03B: relatório Windows de 04/12/2026, SHA-256 `ddb0396f967412778ca040516dd67eedb7712c9aa8a20301ab314a89271cfd1a`, 897 testes (325 PowerShell, 265 Python, 307 C#), 30 etapas aprovadas, 18 arquivos acumulados; sem homologação funcional.
PROT-04A: 22 casos Python locais aprovados em `tests/test_inspection_contract_lab.py`. Agenda UTC fictícia, admissão diária/sob demanda sem fila, autorização e validade de regras simuladas, limites de itens/bytes/ticks fictícios, cancelamento entre itens e cobertura parcial explícita. Somente tuplas de bytes benignos em memória; não há motor, leitura de arquivos, agendador real, controle de CPU/RAM, medição de desempenho ou alteração do Defender. Hora 03 UTC e limites são escolhas de fixture, não defaults do produto. ADR-0009 segue proposta. Validação Windows pendente; previsão 919 testes.

## PROT-05A / PROT-06A — candidato laboratorial (04/12/2026)

PROT-04A: relatório Windows SHA-256 `e3eab7c444d7a7d3cfba44c9eb0699434dbcc40a7f37e6cce80da7125ff511e3`, 919 testes (325 PowerShell, 287 Python, 307 C#), 30 etapas aprovadas, 19 arquivos acumulados; sem homologação funcional.
PROT-05A/06A: `tests/test_behavior_profile_lab.py`, 14 casos de correlação e 16 de perfis, 105 casos Python laboratoriais acumulados aprovados localmente. Sinais fictícios de um único sujeito/janela, deduplicação, motivos fechados, cobertura incompleta e suspeita distinta de detecção. Perfis essencial, equilibrado, rigoroso e personalizado com limites fictícios e precedência de política administrativa injetada; notificações simuladas separadas do achado. Sem coleta, temporização real, avaliação de eficácia, resposta, persistência, mudança de Defender ou integração de produção. ADR-0009 permanece proposta. Validação Windows pendente; previsão 949 testes.

## 2026-12-04 — DOC-03C candidato

Base fornecida 10c29f3 (ZIP íntegro, comentário correspondente ao contexto); evidência histórica 949 testes. Corrigido reconhecimento de manifesto consolidado com vínculo restrito para merge sem mudança de árvore. Seis testes novos, 45 do gerador aprovados localmente. Primeira execução revelou colisão de identidade dos commits fictícios quando metadados coincidiam; fixture corrigida com assunto independente. Sem execução Windows ou alteração de histórico real. Próximo: validar e conferir contexto real; depois WMI autorizado.

## 2026-12-04 — DESK-06D candidato visual

DOC-03C aprovado no Windows (955 testes, 30 etapas), contexto reconhece manifesto consolidado. A pedido do mantenedor, priorizada a frente visual na estação autorizada; WMI experimental permanece restrito à VM. Símbolo geométrico bicolor com núcleo central, SVG/PNG/ICO locais e ícones no painel, WPF e EXE. Candidato reversível, sem aceite visual ou liberação de marca. Nenhuma mudança de coleta, privilégio, rede ou remediação.

## 2026-12-04 — DESK-06D1 candidato

Mantenedor declarou 7/7 critérios de identidade e anexou capturas de Soluções rápidas e Diagnóstico; relatou geometria lateral deslocada pelo comprimento da página. Reprodução em Chromium: aside com cerca de 2450 px na janela 720 px; candidato mantém 720 px, inclusive após rolagem nas seis telas em ambos os temas. Menu rolável em altura 440 px e layout estreito preservado. Dois testes estáticos novos; relatório técnico DESK-06D não recebido. Próximo: validação consolidada e regressão visual Windows, depois splash DESK-06E. Sem mudança de runtime privilegiado, rede ou remediação.

## 2026-12-04 — DESK-06D2 candidato

Validação consolidada D1 do mantenedor: 962 testes aprovados, 30 etapas, 21 arquivos acumulados, entradas estáveis e motor legado preservado. Captura da barra padrão do Windows e solicitação de azul integrado. Escolhida a API documentada DwmSetWindowAttribute (atributos 36/37) com guarda de versão, recuperação de cor padrão se falhar e alto contraste; controles de janela permanecem nativos. Estilo WPF aplicado somente aos três botões existentes, sem alterar eventos ou permissões. Cinco novos testes estáticos; validação Windows e regressão visual D1/D2 pendentes. Próximo: DESK-06E após aceite visual; WMI em VM segue pendente.

## 2026-12-04 — DESK-06E candidato

Validação de D2 recebida (967 testes, 30 etapas, 24 arquivos); aceite D1/D2 8/8 declarado pelo mantenedor. Reconstrução da base 10c29f3 com DOC-03C/D/D1/D2; comparação da lista de alterações. Abertura na própria janela, anterior à visibilidade do WebView2, marca derivada do SVG local, movimento finito opcional respeitando o sistema. Retirada antes de mostrar o painel somente após a prontidão existente, também em erro e fechamento. Seis novos testes Python estáticos e 79 testes desktop aprovados localmente; compilação, medição de tempo e homologação de WPF pendentes. Não impor tempo mínimo de exibição.

## 2026-12-04 — DESK-08A/B candidato consolidado
Recebida validação de E (973 testes, 30 etapas, entradas estáveis). Legenda branca relatada pelo mantenedor; acabamento explicitamente não bloqueia avanço. Reutilizados coletores de leitura previamente integrados; atualização exclusivamente manual, sem serviço nem agendamento; limpeza de estado anterior e bloqueio de repetição após prazo excedido. Histórico resumido desta sessão limitado a 20 itens. Regressão local 87 testes Python desktop, inclusive oito novos contratos; Chromium confirmou reset, zero/desconhecido, histórico, rejeição de contagens inconsistentes, capacidade, conclusão duplicada e navegação com fixtures. Windows ainda necessário; não declarar aprovação de WPF, persistência ou serviço.

## 2026-12-04 — DESK-08C/D (checkpoint candidato)
- Evidência anterior: relatório DESK-08A/B aprovado 981 testes, 30 etapas; aceite funcional específico não documentado. Continuidade autorizada.
- Agendamento portátil opcional no dispatcher; intervalos 5/15 min após término, janela ativa, sem persistência; falhas de prazo ou ausência de regras conhecidas desarmam. Histórico de amostras com percentuais, origem, duração e variação. Sem serviço/SCM, remediação, fonte nova ou mudança do relatório.
- Aceite e custo de ciclos reais no Windows pendentes; barra branca e gates de VM preservados.
- Teste local: 95 testes Python relacionados ao desktop (oito novos); Chromium em documento local de teste com fixtures confirmou zero, desconhecido, variação, origem, timeout, rejeição de percentuais/data ausentes, retenção e término duplicado. Não exercitou timer WPF nem coletores reais.

## 2026-12-04 — DESK-08E/F (checkpoint candidato)
- Evidência anterior: relatório DESK-08C/D aprovado 989 testes/30 etapas, motor preservado; confirmação do mantenedor da coleta automática e dos registros. Custo real não medido.
- Entrega: exportação/importação portátil explícita em JSON limitado; dados externos isolados, gráficos por ordem das amostras. Sem persistência automática ou serviço.
- Testes locais: 101 Python desktop (seis novos), 72 validador, Chromium fixtures; oito casos C# preparados, não executados localmente. Compilação/aceite Windows pendentes, previsão 1003 testes.

## 2026-12-04 — SVC-05G/H (checkpoint candidato)
DESK-08E/F: relatório Windows de 04/12/2026 18:32:56 UTC aprovado (1003 testes: 325 PowerShell, 363 Python, 315 C#; 30 etapas, zero erros/avisos WPF), SHA-256 do relatório `7a1e443e2307722ec0a7eb70e34b817f4c2abb707321f1348186d54e82495f0b`, SHA-256 técnico `f0dfa7463c243ac68633920c3b1085a0c02ac86c1e9bef635b3d5e23790c3700`; motor legado preservado. Mantenedor confirmou gráficos e salvar/reabrir histórico em conversa. Não inferir testes negativos, métricas de consumo ou homologação protegida; relatório ainda indica homologação funcional não executada.

SVC-05G/H: inspeção lógica de duas gerações e classificação de resultado de publicação a partir de âncoras e observações fictícias. Política inteira vinculada, limites existentes, hashes SHA-256 de bytes canônicos, geração consecutiva, sequência e watermark não regressivos, predecessor esperado preservado. Ausência inicial distinta de corrupção, acesso negado e ambiguidade; candidato anterior válido nunca promovido automaticamente. Não há E/S, SCM, ACL, fonte real de autoridade nem armazenamento confiável de âncora. Não autentica o conteúdo, não garante durabilidade nem evita rollback se âncora também for substituída. 14 casos C# preparados, não executados localmente; dois novos testes Python do validador (74 aprovados), previsão 1019 testes consolidados. SVC-G02/03/04/05 abertos.
Base local reconstruída de 10c29f3 e patches, sem equiparar fingerprint ao Windows. Nenhuma alteração desktop funcional ou legado neste incremento.


## SVC-07A/B — avaliação de recursos (candidato)
SVC-05G/H: relatório Windows de 04/12/2026 18:57:48 UTC aprovado (1019 testes: 325 PowerShell, 365 Python, 329 C#; 30 etapas, 14/14 casos C# de recuperação, zero erros/avisos WPF), SHA-256 do relatório `5118a64b162b0fa05820a069fddfb67693dc32084da4a3719906819ffce8cd3a`, SHA-256 técnico `a371401351dc31f704c3b425b77bea933b45e57ceb9a6380187cfeeb88750eb2`; motor legado e bundle desktop preservados. Homologação funcional não executada; nenhuma prova de persistência física.

SVC-07A/B: avaliador offline de evidência agregada e orçamentos propostos, com JSON fechado, limites, distinção entre desconhecido e zero, critérios de suficiência e falhas explícitas; 14 testes Python de fixtures. Não coleta contadores, não instala serviço, não aprova SVC-G05. Previsão 1033 testes consolidados. Consulte [ensaio de recursos](ENSAIO_RECURSOS.md).

## SVC-07C/D e DESK-08G — observação portátil (candidato)

SVC-07C/D e DESK-08G (candidato): observação explícita do processo principal do desktop por PID e caminho do build, consultas Win32 de leitura com handle único e direitos mínimos, janela de 60–3600 s e amostragem de 2 s. Relatório parcial separado do schema agregado, sem PID/caminho, sem descendentes WebView2, sem aprovação de gate. Resumo offline de arquivo portátil: duração mediana/máxima por origem, timeout e lacunas de cobertura; dados não autenticados, sem inferência de ciclos omitidos. 22 novos testes Python de fixtures aprovados localmente; Windows e ensaio real pendentes; previsão 1055 testes. Sem mudança do runtime, serviço, WMI, ACL ou legado. Consulte [ensaio de recursos](ENSAIO_RECURSOS.md).
Base entregue pelo mantenedor: main 1fae812fe4b33f3ba599d126486ac85c895c3245, contexto reconhece merge SVC-07B e impressão digital técnica Windows igual à validação de 1033 testes. ZIP extraído tem impressão digital técnica local divergente; não inferir igualdade. Próxima ação: validar checkpoint em branch nova, realizar ensaio curto não elevado e resumir histórico exportado; gates de VM e publicação permanecem abertos.


## SVC-07E/F — observação de coorte portátil

SVC-07C/D e DESK-08G: relatório Windows de 04/12/2026 19:44:43 UTC, SHA-256 `b565b3323f0565d1ad9a6bffc7a08989005e2dc475efc480421e784c644768cf`, base 1fae812, branch feature/ensaio-portatil-recursos; 1055 testes (325 PowerShell, 401 Python, 329 C#), 30 etapas aprovadas, 16 arquivos e entradas preservadas, compilação sem erros/avisos. Observação real do host informada pelo mantenedor via captura do terminal: 60 s, 31 amostras, CPU 468,75 ms (7,812 millicores), pico privado 103313408 bytes, escrita lógica 1568 bytes, maior lacuna 2016 ms, zero lacunas >5 s. Cobertura e gate falsos; repouso solicitado, carga não instrumentada, resumo de histórico real não confirmado. Não é homologação integral.

SVC-07E/F (candidato): ferramenta separada `tools/medir_arvore_portatil.py` para coorte fixa de host Release e descendentes WebView2 observados por metadados Toolhelp. Somente leitura, PID raiz explícito e caminho exato; filhos por nome, ancestralidade e ordem de criação, handles vivos e coorte igual antes/depois de cada amostra. Nenhuma autenticação de fornecedor/exclusividade, identificação de processo no JSON, contagem de ciclos, persistência automática ou aprovação de gate. Mudança de coorte, erro ou regressão individual invalida a janela. 14 novos testes Python de fixtures aprovados localmente; previsão 1069 testes; Windows pendente. Serviço, ACL, WMI de laboratório, SVC-G05 e publicação permanecem bloqueados. Consulte [ensaio de recursos](ENSAIO_RECURSOS.md).


## SVC-07G/H — discriminação de consumo e progresso

SVC-07E/F: relatório Windows de 04/12/2026 20:11:59 UTC, SHA-256 `7c407134d31c461c15ddd9cbed772a31fd7d21825639dc673fba67cacb81956d`, base 1fae812, branch feature/ensaio-portatil-recursos; 1069 testes (325 PowerShell, 415 Python, 329 C#), 30 etapas aprovadas, 18 arquivos e entradas preservadas, compilação sem erros/avisos. Observação real informada por captura: 120033 ms, 61 amostras, 6 descendentes WebView2, CPU 113093,75 ms (942,187 millicores), pico privado 456777728 bytes, escrita lógica 243056604 bytes, maior lacuna 2132 ms e zero lacunas >5 s. Diagnóstico ativo solicitado, não instrumentado. Atribuição, cobertura e gate falsos; não extrapolar I/O por hora, nem comparar diretamente com o ensaio de host em repouso.

SVC-07G/H (candidato): opções `--details` (schema de coorte 2, host, grupo WebView2 e slots anônimos por janela) e `--progress` (stderr a cada aproximadamente 10 s, stdout somente JSON). Sem opções, preservar schema 1 e saída anterior. Picos de grupo computados por rodada, não soma dos picos individuais. 11 novos testes Python de fixtures aprovados localmente; previsão 1080 testes, execução Windows pendente. Comparar duas janelas de 120 s em repouso, mesmo dashboard, modo Completo e modo Desempenho existente; não alterar padrão visual nem coletores antes de evidência comparável. Não provar causalidade, atribuição exclusiva, consumo total ou gate SVC-G05. Serviço, WMI laboratorial e ACL reais permanecem bloqueados.


## DESK-08H/I — duração por fonte

SVC-07G/H: relatório Windows de 04/12/2026 21:15:05 UTC, SHA-256 `74afe59698ce6ad45326d178fa8bfb5cf9e267efe3f2da7d6a24929abcd42507`, base 1fae812, branch feature/ensaio-portatil-recursos; 1080 testes (325 PowerShell, 426 Python, 329 C#), 30 etapas aprovadas, 19 arquivos e entradas preservadas, compilação sem erros/avisos. Captura do mantenedor: progresso de 0 a 120 s e schema 2 com detalhes, 120022 ms, 61 amostras, 6 WebView2, 203,125 ms de CPU (1,692 millicores), pico privado 327221248 bytes, escrita lógica 23959 bytes, maior lacuna 2028 ms, zero lacunas >5 s. Repouso solicitado, modo visual não confirmado; comparação A/B não executada integralmente e dispensada para continuidade pelo mantenedor. Sem aprovação integral de desempenho, atribuição ou SVC-G05.

DESK-08H/I (candidato): instrumentar os dez awaits de coletores existentes com relógio monotônico do ciclo e catálogo fixo. Distinguir retorno, falha, timeout, cancelamento e não execução (duração nula). Retorno não prova disponibilidade nem saúde. Resíduo do ciclo inclui avaliação, publicação no WebView2, histórico e demais custos; não atribuir a CPU ou I/O. Último ciclo terminal somente em memória, invalidado no início de nova coleta ou erro de painel. Menu Histórico > Duração da última coleta abre JSON nativo somente leitura, cópia manual, sem persistência, alteração de schema anterior, IPC ou rede. Preservar ordem de coleta e bloqueios de timeout; não otimizar fontes ou efeitos sem evidência. 6 novos testes Python aprovados localmente (5 contratos e 1 validador); 8 testes C# preparados, pendentes no Windows; previsão 1094 testes. Gates privilegiados permanecem pendentes.

## DESK-08J — investigação da latência de segurança

DESK-08H/I: validação Windows 04/12/2026 21:35:40 UTC, branch feature/ensaio-portatil-recursos, base 1fae812; SHA-256 do relatório integral `27ee8df9562b5d70b166bda41e1f7fa21b2e21a8139429364a45cd2a75c1e824`; 1094 testes (325 PowerShell, 432 Python, 337 C#), 30 etapas aprovadas, 28 arquivos, entradas preservadas, compilação sem erros/avisos. Mantenedor apresentou histórico de dois ciclos manuais (8039 e 5737 ms) sem timeout e relatório individual do último: status 319, environment 134, security 5020, network 13, hardware 72, software 2, events 24, startup 1, network_details 15, defender 119 ms; resíduo 18 ms. Dez fontes retornaram, sem inferir saúde; security representa 87,5% da espera observada, não atribuição de CPU/I/O. Aceite prático do relatório confirmado no cenário observado.

DESK-08J (candidato): detalhar internamente os tempos das três consultas existentes de segurança (WSC antivírus, WSC firewall e BitLocker), sem nova chamada, cache, paralelismo, elevação ou redução de cobertura. Medir com relógio monotônico no worker; retorno não comprova disponibilidade e falha de chamada permanece distinta. Publicar detalhes somente quando a espera do worker terminou com sucesso e a evidência é coerente; prazo ou cancelamento não publica detalhes tardios. JSON local de duração passa a schema 2 com DetalhesSeguranca (nulo se indisponível), sem alterar schema do histórico exportável, estado ou regras de segurança. Não somar subtempos ao total. Preservar prazo externo de 20 s, consultas, avaliação e bloqueios. 3 novos testes Python aprovados localmente (2 contratos e 1 validador); 6 casos C# preparados, pendentes no Windows; previsão 1103 testes. Nenhuma redução de duração demonstrada; gates de serviço, ACL, WMI laboratorial e desempenho permanecem pendentes.

## DESK-09A/B — ações nas páginas

DESK-08J: validação Windows de 04/12/2026 21:47:32 UTC (recebida em 07/12/2026), branch feature/ensaio-portatil-recursos, base 1fae812; SHA-256 do relatório integral `6da324cb3ea395559709842c611561f3453dcabe6178c051e3e6beedf2f7badc`; 1103 testes (325 PowerShell, 435 Python, 343 C#), 30 etapas, 30 arquivos, entradas preservadas, compilação sem avisos/erros. Em 07/12 o mantenedor confirmou abertura normal e solicitou retirar a barra superior provisória, distribuindo ações nas páginas. Não forneceu os valores DetalhesSeguranca; não declarar o gargalo interno identificado nem desempenho otimizado.

DESK-09A/B (candidato): mover atualização para Dashboard/Diagnóstico, exportação para Diagnóstico, janela de testes ativos para a seção de rede, salvar/abrir histórico e duração para Histórico, intervalos 0/5/15 para Configurações. Rodapé nativo com estado da coleta; laboratório nativo oculto por padrão, opt-in explícito `--laboratorio` nesta compilação de desenvolvimento, sem acesso pelo renderer. Controles nativos antigos ficam colapsados como guardas transitórios. Retirar rótulos internos de versão das áreas visíveis; não alterar a legenda DWM. Novo ADR-0011 limita o canal local a nove intenções sem argumentos, com origem exata, readiness, janela ativa, exclusão de objetos adicionais, serialização e rechecagem nativa; diálogo de arquivo/rede permanece nativo e exige decisão adicional. Sem executor, shell, elevação, IPC de serviço, novas consultas, persistência, remediação ou mudança de política. 8 novos testes Python (contratos), 116 testes do desktop, 76 do validador, 45 do contexto, verificação do build legado e fixture de Chromium aprovados localmente; previsão 1111 testes consolidados. Windows/WebView2 real, diálogos e teste de integração do canal pendentes. Não é versão de distribuição.


## DESK-09C/D — consultas e triagem de suporte

DESK-09A/B: relatório Windows de 07/12/2026 13:53:36 UTC, branch feature/ensaio-portatil-recursos, base 1fae812; SHA-256 do relatório integral `caa48cfd00cf50ccd608b9ac2f44551a4346ed5a5a5ca9386a44d001e5401ae8`; 1111 testes (325 PowerShell, 443 Python, 343 C#), 30 etapas, 48 arquivos alterados, entradas preservadas, compilação sem avisos/erros. Mantenedor confirmou 7/7 critérios funcionais: barra antiga ausente, atualização no Dashboard, exportação e diálogo de rede em Diagnóstico, histórico e duração, monitoramento em Configurações, rodapé e navegação/temas/redimensionamento. Não comprova testes hostis do canal, distribuição, desempenho integral ou operações privilegiadas. Integração Git pendente.

DESK-09C/D (candidato): Central de soluções rápidas com nove cartões; atualização da coleta e abertura do diálogo de rede reaproveitam as intenções nativas refresh/network existentes, e atalhos locais exibem Segurança e Diagnóstico/inventários sem nova consulta. Cinco cartões permanecem indisponíveis (spooler, Defender update, limpeza DNS, Windows Update, horário). Triagem da última coleta terminal usa as 14 regras existentes, ordena crítico, atenção e desconhecido, com horário, valor e orientação; não introduz limiares, score, causa presumida, remediação ou autoridade. Limpa prioridades ao iniciar nova coleta, não usa arquivos históricos, recusa resumo inválido ou contagens divergentes, preserva estados desconhecidos e explicita timeout. 8 novos testes Python de contratos; 124 testes Python do desktop e fixture Chromium aprovados localmente. Previsão 1119 testes consolidados (325 PowerShell, 451 Python, 343 C#). Windows/WebView2 e homologação prática pendentes; sem alteração C#, catálogo nativo, motor legado, serviço, ACL, WMI, persistência ou políticas de segurança.

## DESK-09E/F — observações locais consecutivas

DESK-09C/D: validação Windows 07/12/2026 14:38:21 UTC, branch feature/ensaio-portatil-recursos, base 1fae812; SHA-256 do relatório `4c9dc59e3b4b3f317fa67c61e9ab50af28b96b63abbbe0740f2570ef8f5645da`, 1119 testes (325 PS, 451 Python, 343 C#), 30 etapas, 50 arquivos acumulados, hashes de entrada preservados, compilação sem avisos/erros. Homologação funcional 7/7 declarada pelo mantenedor em mensagem separada. Integração pendente.

DESK-09E/F (candidato): Segurança apresenta mudanças das quatro regras SEC entre duas coletas locais consecutivas, e Soluções rápidas lista condições de atenção/críticas repetidas nas duas amostras. Desconhecido é disponibilidade de evidência, não perda/recuperação; ausência de mudança não comprova ausência de ameaça. Comparação somente após resumo terminal coerente, em ordem temporal; timeout, resumo inválido ou contagens divergentes interrompem a sequência. Nova coleta oculta comparações anteriores; histórico importado não participa. Apenas projeção volátil de IDs/estados e horário, sem nova coleta, novos limiares, persistência, rede, ação administrativa, inferência causal ou alteração do Defender. ADR-0009 continua proposta. 9 novos testes Python estáticos, 133 testes Python desktop e fixtures JS em Node aprovados localmente; previsão 1128 testes Windows (325 PS, 460 Python, 343 C#).


## DESK-09G/H — central de alertas e observações Defender

DESK-09E/F: validação Windows 07/12/2026 15:41:08 UTC, branch feature/ensaio-portatil-recursos, base 1fae812; SHA-256 do relatório `4e872a07c3353d572b987cb91a0ced1adf6e02777eb996551ac11af0f3756cc7`; 1128 testes (325 PS, 460 Python, 343 C#), 30 etapas, 52 arquivos acumulados, entradas preservadas e compilação sem avisos/erros. Homologação funcional 4/4 declarada pelo mantenedor em mensagem separada. Integração Git pendente.

DESK-09G/H (candidato): Central de alertas no Dashboard substitui quatro cartões provisórios duplicados; apresenta crítico, atenção e não confirmado em ordem de prioridade a partir das 14 regras existentes, somente após resumo terminal coerente. Timeout explicitado; nova coleta e inconsistência ocultam evidência anterior. Segurança acrescenta orientação conforme modo do Defender, sem tratar modos diferentes de Normal como falha automática, e compara modo e quatro indicadores booleanos (serviço, antivírus, tempo real, adulteração) entre amostras consecutivas válidas em memória. Distingue desconhecido de falso; lacuna ou timeout interrompe comparação, mudança não demonstra incidente ou reparo. Sem novos coletores, novas regras nativas, limiares, persistência, comandos, rede, elevação, alteração do Defender ou alegação de eficácia. 10 novos testes Python de contrato; 143 testes Python desktop e fixtures JS em Node aprovados localmente (DOM fictício, `node tests/desktop_alert_fixtures.js` a partir da raiz). Previsão 1138 testes Windows (325 PS, 470 Python, 343 C#). Windows e homologação real pendentes; armazenamento protegido, serviço e remediações continuam bloqueados pelos gates; ADR-0009 segue proposta.

## 2026-12-07 — DESK-10A

DESK-09G/H: relatório Windows de 07/12/2026 15:52:39 UTC, branch feature/ensaio-portatil-recursos, base 1fae812; SHA-256 do relatório integral `63e9aaa52844cdebda7ed205391be760febe3c10fcb672d03c1194fc896e589d`; 1138 testes (325 PS, 470 Python, 343 C#), 30 etapas, entradas preservadas, compilação sem erros/avisos, mantenedor confirmou 5/5 critérios funcionais em mensagem separada. Integração Git pendente.

DESK-10A (candidato): salvamento automático local opcional, desligado a cada abertura. Consentimento e seleção nativos de JSON em unidade fixa, novo (salva última coleta) ou existente (acrescenta apenas próximos ciclos), com 20 registros e 32 KiB. Ordem UTC estritamente decrescente, sem duplicatas, mesma estrutura DESK-08E. Verificação de bytes esperados antes da substituição via arquivo temporário exclusivo e flush, e releitura após substituição; divergência observada, erro de I/O ou conteúdo inválido interrompe a persistência e sinaliza falha sem modificar a classificação do diagnóstico. Não constitui garantia contra corridas, adulteração, falha de energia ou ACL; não há recuperação protegida. Histórico salvo é não autenticado e só aparece em painel separado por abertura explícita. Sem carregamento automático, preferências persistentes, rede, elevação, serviço, remediação ou novos coletores. Um novo comando fechado auto-history, sem argumentos, exige confirmação nativa para ativar. 7 novos testes Python (6 contratos e 1 validador), 149 testes desktop, 77 do validador, 45 do contexto IA, fixture JS e build legado aprovados localmente; aviso ResourceWarning preexistente no mock. 8 novos testes C# puros preparados, não executados; previsão 1153 testes Windows (325 PS, 477 Python, 351 C#). Base local reconstruída de 1fae812 e nove patches; não equivale à cópia Windows. Compilação, arquivo físico, WebView2 e homologação pendentes; gate de armazenamento protegido/serviço permanece em VM.

## DESK-10B/C

DESK-10A: relatório Windows de 07/12/2026 17:24:37 UTC, branch feature/ensaio-portatil-recursos, base 1fae812; SHA-256 do relatório integral `e7b4a5ecac1c5736f222a73f7d24a78b9b6fe8de5369ffdd6cc4a6a8f35221b0`; 1153 testes (325 PS, 477 Python, 351 C#), 30 etapas, 58 arquivos, entradas preservadas, build sem avisos/erros. Mantenedor confirmou 8/8 critérios funcionais em mensagem separada. Não comprova concorrência hostil, ACL, crash ou serviço; integração Git pendente.

DESK-10B/C (candidato): preferências estritamente visuais (tema escuro/claro, efeitos completo/equilibrado/estático) em chave versionada no perfil WebView2 local existente, somente no documento exato da aplicação. Salvar e restaurar padrões por clique explícito; restauração visual na abertura; schema canônico fechado, máximo 128 caracteres, rejeita extras, duplicatas e formatos inválidos. Erro ou valor inválido mantém padrões, não apaga automaticamente. Confirmação por releitura não prova durabilidade, autenticação ou resistência a adulterção. Script isolado sem novos comandos nativos, rede, caminhos, diagnósticos, políticas ou autoridade. Monitoramento e salvamento automático seguem desligados a cada abertura; intervalo preferido persistente adiado. Configurações mostra estado de histórico da sessão e limites de 20 coletas/32 KiB, sem verificar continuamente o arquivo. 6 novos testes Python de contrato, 155 testes desktop e fixture Node aprovados localmente; previsão 1159 testes Windows (325 PS, 483 Python, 351 C#). Perfil real WebView2, compilação e homologação pendentes; armazenamento protegido e serviço permanecem reservados à VM.

## SVC-01C — host de leitura (laboratório)

SVC-01C (candidato, base 03e7786): fronteira de ciclo de vida em memória para uma sessão de monitoramento injetada. Valida política antes de criar a sessão, uso único, observação separada de coleta e cancelamento, suprime amostra anterior durante coleta/parada/falha, exporta checkpoint em bytes somente após término sem falha. Não executa SCM, WMI, IPC, persistência física, elevação ou remediação. Desktop e motor legado não mudam. Oito casos C# preparados (Windows pendente) e três novos testes Python de contratos/validador. Previsão: 1170 testes (325 PS, 486 Python, 359 C#), condicionada à validação Windows. Não aprova gates de produção.


## SVC-01D/E — processo de laboratório

SVC-01C: relatório Windows de 07/12/2026 18:04:23 UTC, branch feature/servico-windows, base 03e7786, SHA-256 `06a76499bcefc89f4b9b90990b6b2ffec7d296a7dc914140ec4d80666a0eaead`; 1170 testes (325 PS, 486 Python, 359 C#), 30 etapas, 17 arquivos, entradas preservadas, compilação sem avisos/erros; mantenedor confirmou abertura, diagnóstico e fechamento (3/3). Integração Git pendente. Nenhum gate de instalação aprovado.

SVC-01D/E (candidato): processo filho descartável do próprio executável ReadTests, ativado exclusivamente por argumento fechado --monitoring-lab-child e streams redirecionados; usa MonitoringHostLab e três fontes fictícias fixas. Um byte inicia, um byte solicita parada; emite marcadores fixos de até duas coletas e de checkpoint terminal validado em memória. Primeira espera usa cadência real de 1 s exclusiva da fixture, segunda aguarda parada; prazo de 15 s no filho e 20 s no pai. EOF e comando inválido encerram sem sucesso; limpeza limitada ao filho criado pelo teste. Sem SCM, WMI, rede, arquivos de histórico, privilégio ou integração com desktop. Streams herdados não são IPC autenticado; não comprovam monitoramento sem logon, serviço residente ou identidade dedicada. Seis casos C# multiprocesso preparados, três novos testes Python; previsão 1179 testes (325 PS, 489 Python, 365 C#). Windows e homologação pendentes.


## SVC-03A/B — identidade e consulta de laboratório

SVC-01D/E: relatório Windows 07/12/2026 18:12:31 UTC, SHA-256 `ec64ff331ad2434dc955312bca257e0e160e4ff8b73a6596f2f6776be8db0566`; 1179 testes (325 PS, 489 Python, 365 C#), 30 etapas, 21 arquivos consistentes, build sem avisos/erros, bundle desktop igual ao SVC-01C. Seis casos multiprocesso aprovados. Sem nova homologação manual ou instalação; integração pendente.

SVC-03A/B (candidato): modelo sintético de identidade de leitura separado do modelo de mesmo logon DESK-04. Cliente interativo autorizado, não elevado, identidade/logon/sessão/PID/instância esperados; serviço hipotético LocalService, sessão 0, SID de serviço exato e habilitado, evidências independentes de token, conexão local, ACL, vínculo de processo, implantação protegida e privilégio mínimo. Evidências ausentes ou negativas negam antes da decodificação do contrato IPC v1. Somente GetStatus e GetCapabilities retornam Simulated correlacionado; nenhum transporte ou verificação real de token, ACL ou implantação; não é autorização de produção. Sem alteração da UI, SCM, rede, arquivos de histórico ou remediação. Oito casos C# preparados e três testes Python adicionais; previsão 1190 testes (325 PS, 492 Python, 373 C#). SVC-G02/03 e demais gates permanecem abertos.

## SVC-03C/05I/01F — composição do serviço de leitura (candidato)

SVC-03A/B: relatório Windows de 07/12/2026 18:24:02 UTC, branch feature/servico-windows, base 03e7786, SHA-256 `f6fc6898dafcbd1c2e1e939c58f247c88718b1722a522e5e1bf7b33af4692d88`; 1190 testes (325 PS, 492 Python, 373 C#), 30 etapas, 26 arquivos consistentes, entradas preservadas, compilação sem avisos/erros, bundle desktop igual ao SVC-01D/E. Oito casos de identidade sintética aprovados; integração pendente, sem nova homologação manual ou autorização de instalação.

SVC-03C/05I/01F (candidato): `ServiceReadChannelLab` usa evidência sintética fora da mensagem, antes de ler um frame IPC v1 em streams separados de laboratório. Uma troca por instância, prazo cooperativo total de cinco segundos e resposta correlacionada; GetStatus projeta observação local tipada da sessão injetada, Unavailable sem leitura aceita e Simulated quando há leitura fictícia; GetCapabilities mantém resposta simulada sem observação. O frame v1 não transporta métricas nem novas operações. A observação é uma amostra anterior aceita, não saúde em tempo real; sem autoridade do SO. Falha, cancelamento ou framing inválido não confirmam troca; descartar canal.

`MonitoringRuntimeLab` possui uma sessão por vez e o store de duas gerações em memória. Apenas host próprio encerrado sem falha pode publicar bytes do checkpoint; valida conteúdo, sequência, política, watermark e âncora esperada antes e depois. Sem amostra nova, mantém gerações. Nova sessão recupera apenas o atual validado e retoma sequência, sem expor dados anteriores como atuais; falha/ambiguidade ou relógio regressivo bloqueiam, sem promover anterior ou criar sessão vazia como fallback. Cópias diagnósticas são destacadas. Âncora, evidência e histórico existem somente na memória do mesmo processo, não são prova de autenticação ou persistência após reinício. O filho descartável SVC-01D/E passa pela mesma composição e confirma publicação terminal antes do marcador de sucesso, mantendo limites e protocolo existentes.

Sem mudança no runtime portátil, contrato IPC v1, provedores reais, dependências, rede, arquivos de histórico, SCM, ACL, elevação ou remediação. Doze novos casos C# preparados, não executados localmente; cinco novos testes Python (quatro contratos e um ledger), 165 testes desktop e 81 do validador aprovados localmente. Previsão Windows: 1207 testes (325 PowerShell, 497 Python, 385 C#), 30 etapas. Base reconstruída a partir de ZIP 03e7786 e três patches; não equivale ao HEAD Windows. Gates SVC-G02/03/04/05/06 abertos; integração real exige VM. Não confundir composição de laboratório com executável de serviço residente.

## SVC-01G/02H — executável dedicado e ensaio de máquina (candidato)

SVC-03C/05I/01F: relatório Windows de 07/12/2026 19:22:21 UTC, branch feature/servico-windows, base 03e7786, SHA-256 do relatório `3d156e9bf32b340be58f0e22927434e020d847e7bff155a0a038d021cca2f157`; 1207 testes (325 PS, 497 Python, 385 C#), 30 etapas aprovadas, 34 arquivos consistentes, entradas preservadas, build sem avisos/erros, bundle desktop igual ao SVC-03A/B. Doze casos de composição aprovados; sem nova homologação manual ou integração Git. Nenhum gate de serviço real fechado.

SVC-01G/02H (candidato): novo projeto executável `SentinelCore.ServiceLab` (net10.0-windows, win-x64, framework-dependent). O worker sintético SVC-01D/E/01F foi movido para esse projeto, sem alterar o protocolo fechado, limite de duas coletas ou prazos. Os seis casos multiprocesso existentes passam a lançar o apphost dedicado de caminho fixo copiado pelo build de ReadTests, sem referência de assembly ao executável nem fallback ao próprio runner. A entrada padrão, modos desconhecidos e argumentos adicionais são recusados. Nenhuma referência ao projeto na UI; sem lançamento implícito, SCM, autostart, serviço residente, transporte autenticado, ACL ou remediação.

A entrada separada `--machine-session-lab-authorized` prepara uma única coleta real de máquina em VM descartável autorizada. Exige Windows, sessão interativa não zero e identidade autenticada não SYSTEM/não elevada (não atesta que o ambiente seja uma VM). Reutiliza o pacote System.Management 10.0.15 já adotado e o provedor local revisado; vincula uma sessão à política 60/20/300 s, histórico de duas entradas/60 min, solicita parada após o primeiro registro terminal, devolve apenas o resumo minimizado em stdout, sem persistência. Prazo de coleta é cooperativo, não garante encerramento em 20 s se WMI bloquear. Cancelamento externo não publica resultado; cobertura parcial e falha não são sucesso. Códigos: 0 completo, 2 cancelamento, 3 entrada/identidade recusada, 4 resultado incompleto, 5 falha interna. Não executar na estação real nem automaticamente; somente VM com snapshot e autorização específica. Não demonstra token LocalService, sessão 0 ou funcionamento sem logon.

Sete novos casos C# preparados (três recusas do binário real, quatro casos de sessão com fontes fictícias); os seis casos de processo anteriores também exercitam o binário novo. Cinco novos testes Python (quatro contratos, um ledger). Validação local: 169 desktop, 82 validador e 45 contexto, build legado --check e pscheck aprovados; relatório anterior aceito só como evidência histórica. SDK .NET ausente; compilação do novo projeto, cópia MSBuild e testes C# ainda dependem do Windows. Previsão: 1219 testes (325 PS, 502 Python, 392 C#), 30 etapas. O hash do pacote desktop no relatório não abrange o executável de laboratório. Base reconstruída do ZIP 03e7786 e quatro patches anteriores, não equivale ao HEAD real. Gates SVC-G02/03/04/05/06 permanecem abertos.

## SVC-01G/02H-FIX1 — cópia de artefatos

SVC-01G/02H-FIX1: relatório Windows de 07/12/2026 19:35:31 UTC, SHA-256 `91e32bd8d35cd125baad76f1dc6f9f13ca3867206acad687f32a72519ea0ac98`, 29/30 etapas aprovadas; 325 PowerShell e 502 Python passaram, desktop compilou sem avisos/erros e manteve bundle anterior, mas desktop_read_tests falhou antes de executar C# (MSB3024, destino de Copy resolvido como pasta sem nome de arquivo). Não homologado. Correção candidata: retornar somente TargetDir do projeto ServiceLab; enumerar artefatos no projeto consumidor, copiar por DestinationFolder com RecursiveDir qualificado e validar presença dos arquivos essenciais na origem e destino. Sem dependência de metadado personalizado entre projetos, sem alteração do runtime, política ou ledger de testes; reforçado o teste Python de contrato existente. Aguardando build e testes C# no Windows; previsão inalterada de 1219 testes. Nenhum gate de VM ou serviço real fechado.

## SVC-05J — checkpoint físico de laboratório

SVC-01G/02H-FIX1: relatório Windows de 07/12/2026 19:44:56 UTC, SHA-256 `aba2e68df9850421cadc1ebbf94b2f5e6649ad902f7f0ffb4cd48b2b664f0ef8`; 1219 testes (325 PS, 502 Python, 392 C#), 30 etapas aprovadas, 42 arquivos consistentes, entradas preservadas, build desktop sem avisos/erros e bundle inalterado. Sete casos novos e seis multiprocesso aprovados; erro MSB3024 não voltou a ocorrer. Sem nova homologação funcional manual, integração Git, coleta WMI real ou instalação.

SVC-05J (candidato): experimento físico somente em ReadTests, com dados fictícios e diretório temporário novo de nome aleatório. Duas posições alternadas com geração binária de 8 bytes e checkpoint limitado a 4 MiB, staging CreateNew, Flush(true), releitura, Move sem sobrescrita na primeira ocupação e Replace na reutilização. Compara antes/depois com âncora de fixture mantida em memória fora dos arquivos. Valida a linhagem, recusa geração antiga, corrupção, relógio regressivo, staging remanescente e ausência de evidência; não promove predecessor. O teste remove apenas os três arquivos que criou e o diretório vazio. Não é adaptador de produção, não há ACL, prova de durabilidade em crash, proteção contra corrida/reparse, âncora durável, concorrência entre processos, integração com ServiceLab ou ProgramData. Não implementar adaptador protegido antes de SVC-05F e gate VM. Oito casos C# preparados; três novos testes Python de contratos/ledger. Previsão Windows: 1230 testes (325 PS, 505 Python, 400 C#), 30 etapas. SDK .NET ausente neste ambiente; nenhuma execução C# local.


## Preparacao de artefatos do servico — SVC-01H/08A

SVC-01H / SVC-08A (candidato, 08/12/2026): comprovacao do build e preparacao do pacote de laboratorio. O checkpoint SVC-05J foi integrado na main e1f7c00 (8c01dc3), 1230 testes e 30 etapas anteriormente aprovados, sem novos gates de VM. Nova etapa service_lab_build: duas compilacoes isoladas de ServiceLab no mesmo caminho temporario, SDK .NET 10, hash de todos os arquivos e dependencias; build nao incremental de ReadTests, avisos como erros, compara pacote habitual e copia de testes antes de executar C# com --no-build. Reconfere ambos depois dos testes e registra sha256_service_lab_bundle no relatorio schema 2; registrador e contexto verificam a copia. Relatorios historicos permanecem legiveis. A reproducibilidade isolada nao compara PDBs de caminhos absolutos distintos. Sem alteracao de executaveis fonte, UI, WMI, SCM, ACL, IPC ou instalacao; nao comprova seguranca de implantacao, assinatura ou identidade. Previsao Windows: 1242 testes (325 PS, 517 Python, 400 C#) e 31 etapas. SDK local ausente; Windows pendente.


## SVC-08B/C — transferencia verificavel de laboratorio

SVC-01H/08A: relatorio Windows 08/12/2026 17:26:21 UTC, branch feature/integracao-servico, base e1f7c00, SHA-256 `c7a52a2d88cc0c5eaf461908ce435fe56d6f0fb3686dd50571369d89a026c49d`; 1242 testes (325 PS, 517 Python, 400 C#), 31 etapas, 21 arquivos consistentes, entradas preservadas. ServiceLab bundle `c43b439ba2874d9e14cb7e588197dff0141d9f6c2c704088c34246d05cc10894`, SDK 10.0.404, reproducibilidade isolada aprovada. Bundle desktop mudou em relacao ao checkpoint anterior, sem falha de build ou reproducibilidade; causa nao comprovada. Sem nova homologacao manual, integracao Git ou gate real.

SVC-08B/C (candidato, 08/12/2026): transferencia privada do pacote ServiceLab verificado. `tools/service_lab_transfer.py export` exige SHA-256 externo do relatorio integral schema 2, 31 etapas aprovadas na ordem esperada, ledger ServiceLab e C#, testes Python, branch/HEAD/status e impressoes digitais atuais, pacote habitual e copia de testes iguais. Cria exclusivamente `relatorios/desenvolvimento/ServiceLab-transfer.zip` sem sobrescrever; inclui apenas bytes do pacote e manifesto minimizado (sem relatorio integral). Reabre e verifica o ZIP e reconfere o contexto antes de confirmar; falha remove somente a saida criada. `verify` verifica sem extrair; `verify-extracted` confere copia extraida manualmente em diretorio novo. Ambos exigem hashes esperados obtidos independentemente do ZIP. Inventario de arquivos, ordem Windows canonica, limites 512 arquivos/64 MiB de payload, ZIP sem compressao, nomes Windows restritos e rejeicao de duplicatas, caminhos ambiguos e links/reparse observados. Diretorios vazios nao compoem o hash. Nao e assinatura, autenticacao de origem, protecao contra corrida maliciosa, instalador ou prova de ACL; uso privado por mantenedor, sem execucao, rede, WMI, SCM, remediacao ou publicacao. Quinze testes Python adicionais com bytes ficticios; previsao 1257 testes (325 PS, 532 Python, 400 C#), 31 etapas. Nenhum gate de VM fechado.


## DESK-11A/B — recorrências de eventos e orientação de investigação (candidato)

Base Windows `23acb9061f3fd9c2ea35dd7edbce1681d16207cc`, revalidação em 08/12/2026 17:49:57 UTC: 1257 testes (325 PowerShell, 532 Python, 400 C#), 31 etapas, working tree limpa, SHA-256 do relatório `9907b38351db571b8ced1591f160b856f2c2403db1590a37684fb5e6963264e1`, fingerprint técnico `f470169440e4a21e4a0f1792dd0e58b79c1bb8d6af73782106d0278af7a50c49`. Binários recompilados têm novos hashes; o ZIP ServiceLab de SVC-08C permanece evidência histórica, não pacote desta execução.

Reutiliza a amostra local DESK-05C1 dos últimos sete dias (até 100 eventos por canal Sistema/Aplicativo). Agrupa por canal, provedor e ID, exige pelo menos dois horários distintos na precisão de milissegundos; sem unir amostras sobrepostas. Ordena pelo nível mais grave, quantidade de horários e horário recente. Diagnóstico mostra até dez grupos antes da paginação, respeitando filtros; Central de alertas resume a amostra completa independentemente dos filtros. Orientações fixas para reinicializações inesperadas, relato de erro do sistema, falhas de serviço e aplicativo, com alternativa genérica. Cobertura parcial, indisponibilidade e nova coleta explicitadas; não preserva grupos anteriores. Recorrência não comprova mesma causa, aplicativo, serviço ou incidente; zero não comprova ausência de falhas. Sem novas consultas, novas regras de saúde, persistência, rede, IPC, comandos, alteração de serviços ou remediação. Mantém as 14 condições e gates de VM.

Nove testes Python estáticos adicionais e fixtures JS executadas localmente em Node com DOM fictício. 180 testes Python desktop aprovados; build legado --check e pscheck aprovados. Previsão Windows: 1266 testes (325 PowerShell, 541 Python, 400 C#), 31 etapas. Build .NET e homologação visual/funcional pendentes. Node não é requisito novo da validação consolidada.

## DESK-11C/D/E — contexto temático, prioridades e resumo de investigação (candidato)

DESK-11A/B: relatório Windows de 08/12/2026 17:58:54 UTC, branch feature/inteligencia-diagnostico, base 23acb9061f3fd9c2ea35dd7edbce1681d16207cc, SHA-256 integral `55bb21506f4cf56ee37bffe662bf406f6ac9d0c587d5a4d4f49f88eff08108a9`; 1266 testes (325 PS, 541 Python, 400 C#), 31 etapas aprovadas, 16 arquivos consistentes, entradas iguais, build sem avisos/erros. Fingerprint técnico `58061f281f610fcfb3589a4f8ea41655f88ac9f88ed22c04ff7534d48225b1fd`; pacote desktop `2703c48b6cdc6cf51a660a42bcbafa56b504710ba30eff8cbcc9e5f2f0ce8e8f`; ServiceLab e legado preservados. Mantenedor confirmou 5/5 critérios funcionais (resumo no dashboard, seção de recorrências, filtros, limpeza na coleta, temas e fechamento); não declarou contagens de eventos reais específicas. Integração Git pendente.

DESK-11C: associação exclusivamente temática de grupos recorrentes do canal System com alertas nativos atuais: Service Control Manager (IDs 7000, 7001, 7009, 7011, 7023, 7024, 7031, 7034) com SVC-001/002/003; Microsoft-Windows-DNS-Client 1014 com NET-004. Não confirma o serviço, incidente, falha de resolução atual ou causa. Reutiliza a amostra DESK-11A/B já validada, sem filtros da tela e sem agregar eventos de ciclos diferentes. Só no fechamento de ciclo consistente, sem timeout; horário da amostra e da regra dentro do limite temporal conservador [consolidado menos duração, consolidado], não prova início exato nem simultaneidade. Cobertura parcial explícita; ausência de associação não exclui relação. DESK-11D: ordena Soluções rápidas pela gravidade nativa (crítico, atenção, desconhecido), depois recorrência nas duas últimas coletas válidas em ordem temporal, depois presença de contexto temático; empates mantêm ordem do catálogo. Nenhum peso altera as 14 regras nem suas contagens. DESK-11E: resumo na Central de alertas com total de alertas, não confirmadas e primeira prioridade; painel de até três prioridades com evidência, horário, recorrência, até três grupos temáticos por regra e orientação existente. Lista completa preservada. Limpa ao iniciar nova coleta ou resumo inválido/inconsistente. Timeout não compara contexto; desconhecido não recebe associação nem conselho de reparo. Sem nova consulta, comando, intenção nativa, exportação, persistência, rede, IPC, elevação ou remediação. Gates de VM permanecem abertos.

Nove testes Python de contrato adicionais; 189 testes Python desktop e duas fixtures Node (recorrência e investigação) aprovados localmente, com DOM fictício; build legado --check e pscheck aprovados. Previsão Windows: 1275 testes (325 PS, 550 Python, 400 C#), 31 etapas. Compilação .NET e homologação funcional pendentes. Node não é nova dependência da validação consolidada.


## DESK-11F/G/H — tendências e condições em três coletas locais (candidato)

DESK-11C/D/E: relatório Windows de 08/12/2026 18:12:33 UTC, branch feature/inteligencia-diagnostico, base 23acb9061f3fd9c2ea35dd7edbce1681d16207cc, SHA-256 integral `09220653eaf4a91bb2430f0d163872d85ada0413b26627913bce765ec2a2baca`; 1275 testes (325 PS, 550 Python, 400 C#), 31 etapas aprovadas, 20 arquivos consistentes, entradas iguais, build sem avisos/erros. Fingerprint técnico `dba3f6b530c15548f922ce3ca1f734c06148e0d423b70fe826e03515296ee47c`; pacote desktop `4f1398703bf2b79016ff0c924db6985c15c4388ec2dc914306c9aa2bcf61150d`; ServiceLab e legado preservados. Mantenedor confirmou 5/5 critérios funcionais (resumo, prioridades, segunda coleta, contexto quando existente, regressão). Não declarou valores específicos nem associação real observada. Total DESK-11A/E: 10/10 critérios declarados; integração Git pendente.

DESK-11F: reutiliza o fechamento de ciclo consistente do DESK-11C/D/E; uma janela separada e volátil retém somente as três últimas coletas locais consecutivas, com percentuais minimizados e estados das 14 regras. Não altera o histórico existente de 20 registros, exportações, arquivo importado ou relatório. Ciclo inválido, inconsistente, sem regras conhecidas, com timeout ou horário de conclusão não crescente interrompe a sequência; intervalo de conclusão superior a 20 min inicia nova janela. Cada observação exige horário dentro do limite conservador [consolidado menos duração, consolidado], ordem estritamente crescente, pelo menos 5 min da primeira à última e até 20 min entre adjacentes; valor/estado desconhecido ou horário inválido impede comparação daquela métrica/regra. Percentuais inteiros 0–100 e horário coincidente com a regra básica. Não comprova simultaneidade, cobertura contínua ou causa.

DESK-11G: CPU/RAM crescentes ou disco livre decrescente em três medições monotônicas (igualdade intermediária permitida) e variação total desfavorável de pelo menos 10 pontos percentuais recebem indicador informativo. Exibe valores, variação e período; não calcula previsão, taxa por hora, média ou nova severidade. Mantém os limiares das 14 regras e ordem das recomendações. DESK-11H: compara estados conhecidos de cada regra na mesma janela: três alertas; sem alerta após dois alertas; alerta apenas no meio; alerta apenas na última amostra. Outros padrões não classificados; não equivale a reparo, causa ou persistência contínua. Central de alertas resume contagens e cobertura; Histórico mostra detalhes separados. Oculta durante nova coleta; não usa arquivo importado. Nenhuma consulta adicional, timer, intenção nativa, rede, privilégio, nova persistência ou remediação. Gates de VM permanecem abertos.

Nove testes Python estáticos adicionais; 198 testes Python desktop e três fixtures Node locais (recorrência, investigação e tendência) com DOM fictício aprovados. Node não é dependência nova da validação Windows. Previsão: 1284 testes (325 PS, 559 Python, 400 C#), 31 etapas. Build .NET e homologação funcional pendentes. Otimização de coletores não incluída: requer evidências de duração antes de alterar consultas.


## DESK-12A/B/C/D — desempenho (candidato)

DESK-12A/B: três ciclos manuais na estação do mantenedor (5954/5906/5976 ms), BitLocker 5014/5029/5010 ms com falha (84,4% agregado); dois eventos 5858 com 0x80041003, associação temporal sem identificação confirmada do PID. DESK-12C/D (candidato): espera local de 15 min após negativa explícita da própria consulta BitLocker, manual/periódica, sem armazenar saúde; SEC-004 desconhecido, tentativa no próximo ciclo após expiração ou reabertura; demais consultas intactas. Duração local schema 3, distingue `acesso_negado` e `adiada_acesso_negado` só no detalhe BitLocker. Sem elevação, persistência, mudança de ACL, serviço ou remediação. Não promete cobertura equivalente durante a espera nem ganho no primeiro ciclo; custo de CPU/RAM/I/O não medido. 8 novos C# preparados e 1 Python de ledger; previsão 1293 testes, 31 etapas. Homologação e comparação DESK-12E pendentes. Ver `docs/evidencias/DESK-12A_B_C_D.md`.

## PROT-04B/05B/06B — revisão passiva de proteção

PROT-04B/05B/06B (candidato, 08/12/2026): revisão passiva da postura de proteção, sem scanner ou monitoramento comportamental de produção. PROT-04B apresenta cobertura separada de quatro regras SEC e cinco indicadores suplementares Defender (modo e quatro flags); só usa fechamento local consistente, sem timeout, com horários válidos. Regras SEC exigem horário entre consolidado menos duração e consolidado; Defender é consultado depois de report.ConsolidadoUtc e antes da mensagem terminal, exigindo horário entre consolidado e consolidado mais duração. São limites conservadores, não horários exatos de início/fim nem simultaneidade. PROT-05B destaca condições nativas adversas e lacunas separadamente; indicadores falsos no modo Normal recebem revisão, modo não Normal pode ser legítimo e WSC sem alerta não identifica o antivírus principal. Nenhum novo alerta nativo, limiar, suspeita de malware ou inferência causal. PROT-06B orientações fixas de revisão com TI, sem alteração de perfil/política, notificações de SO ou resposta. Dashboard resume cobertura; Segurança mostra motivos; oculta na nova coleta e invalidação; arquivo importado não participa. Sem nova consulta, scanner, rede, timer, persistência, permissão, alteração do Defender ou ações reais. ADR-0009 segue proposta; perfis e sinais anteriores continuam inertes; PROT-02/03 (fontes, direitos e cadeia de confiança), PROT-04/05 (inspeção e comportamento reais), PROT-06 (perfis efetivos), PROT-07/08 e gates de VM não encerrados. 7 novos testes Python de contrato, 205 testes Python desktop aprovados localmente; fixture Node com DOM fictício aprovada. Previsão Windows: 1300 testes (325 PS, 567 Python, 408 C#), 31 etapas; build .NET e homologação Windows pendentes. Node não é dependência nova da validação consolidada.

Ver `docs/evidencias/PROT-04B_05B_06B.md`.

## PROT-04C/D - integridade de arquivo sob demanda

PROT-04C/D (candidato, 08/12/2026; base 503a5a8): PROT-06B integrado conforme Git/contexto do mantenedor, 1300 testes historicos e 5/5 criterios funcionais; impressao tecnica e bundles iguais ao relatorio segundo contexto Windows. PROT-04C adiciona leitura de um arquivo benigno e autorizado, caminho absoluto digitado/colado na janela nativa (sem dialogo de navegacao, argumentos do renderer ou selecao automatica). Recusa lexica de UNC, dispositivos, ADS, segmentos ambiguos, nomes DOS e caminho maior que 259 caracteres; exige DriveType.Fixed, verifica atributos da raiz, ancestrais e alvo (recusa reparse, offline, device e flags de recall observados), tamanho maximo 16 MiB, FileMode.Open/FileAccess.Read/FileShare.Read. Reconfere caminho, comprimento e mtime; verificacoes por caminho sao best effort, nao garantem identidade por handle, ausencia de corridas, redirecionamentos SUBST ou isolamento contra arquivos hostis. Leitura pode gerar efeitos normais do SO/antivirus. PROT-04D calcula SHA-256 incremental em blocos de ate 64 KiB, sem publicar hash parcial; comparacao opcional com 64 hex de referencia informada pelo usuario (sem autenticacao da referencia, sem veredito). Modal exclusivo pausa monitoramento e bloqueia fechamento enquanto worker ativo; prazo de 20 s e cancelamento cooperativos, nao hard timeout. Resultados somente no modal, limpam ao alterar entrada ou repetir; sem armazenamento, exportacao, rede intencional, execucao, elevacao, alteracao do alvo, scanner, reputacao, assinatura digital ou resposta. Diagnostico e 14 regras preservados; sem nova coleta automatica. ADR-0009 segue proposta; confianca de assinatura, cadeia/revogacao, fontes, comportamento, perfis, resposta, homologacao VM e distribuicao pendentes. 4 novos testes Python de contrato, 1 novo teste do ledger e 8 novos casos C# deterministas (nao executados localmente). 209 testes Python desktop e 88 do validador aprovados localmente; build legado --check e pscheck aprovados. Previsao Windows 1313 testes (325 PS, 572 Python, 416 C#), 31 etapas. Compilacao C# e homologacao Windows pendentes. Ver docs/evidencias/PROT-04C_D.md.

## PROT-04E/F - avaliacao Authenticode local (candidato)

PROT-04E/F (candidato, 08/12/2026; base 6de250ce074c69d75d3425b07684195965bbd559): PROT-04D integrado na main conforme Git/contexto do mantenedor; 1313 testes historicos e 5/5 criterios; impressao tecnica e bundles iguais ao relatorio segundo contexto Windows. PROT-04E integra chamada opcional WinVerifyTrust, WINTRUST_ACTION_GENERIC_VERIFY_V2, WTD_CHOICE_FILE, UI_NONE e HWND -1, WTD_STATEACTION_IGNORE, CACHE_ONLY_URL_RETRIEVAL, REVOCATION_CHECK_NONE e DISABLE_MD2_MD4. Apenas extensoes .exe/.dll, um arquivo benigno e autorizado, mesmo handle aberto somente leitura para SHA-256, caminho completo requerido pela API, controles e limite de 16 MiB preservados. Nao garante identidade contra corridas de caminho, isolamento hostil, ausencia de trafego de terceiros/OS ou revogacao atual; nao pesquisa catalogos explicitamente. PROT-04F projeta retorno zero como aceita pela politica local, nao localizada pelo provedor, digest invalido, rejeitada em codigos explicitos e indeterminada nos demais; formato fora do escopo e nao solicitada distintos. Codigo de retorno hex quando disponivel. Nao extrai publicador/certificado, nao comprova cadeia independente, carimbo de tempo, todas as assinaturas ou ausencia de malware. Opt-in desmarcado por padrao em nova janela, mudanca de entrada limpa resultado, cancelamento e prazo de 20 s cooperativos; chamada nativa sincrona pode exceder prazo, resultado tardio descartado e modal permanece bloqueando sobreposicao ate retorno. Sem nova coleta automatica, persistencia, envio intencional, elevacao, execucao do alvo ou remediacao. Sem mudanca em regras, IPC ou servico. 3 novos testes Python desktop e 1 de ledger, 8 novos casos C# deterministas preparados. Testes locais: 212 desktop Python, 89 validador, 18 registrador, 45 contexto aprovados; build legado --check e pscheck OK. Previsao Windows: 1325 testes (325 PS, 576 Python, 424 C#), 31 etapas. Sem SDK .NET neste ambiente; compilacao, chamada nativa Windows e homologacao pendentes. ADR-0009 segue proposta; publicador, cadeia/revogacao, catalogos, inteligencia, eficacia, isolamento hostil, VM e distribuicao pendentes. Ver docs/evidencias/PROT-04E_F.md.

## PROT-04G/H — detalhes do signatário (candidato)

Base a5710a4971001234fe3b72ed7af71ec0ab5e8bba, PROT-04F integrado na main segundo Git/contexto do mantenedor (1325 testes e 5/5 critérios históricos). PROT-04G mantém a política local Authenticode e usa WTD_STATEACTION_VERIFY, WTHelperProvDataFromStateData, WTHelperGetProvSignerFromChain (primeiro signatário, não countersigner) e WTHelperGetProvCertFromChain (certificado índice zero). Extrai apenas após retorno zero; ponteiros emprestados consumidos enquanto o estado permanece aberto; WTD_STATEACTION_CLOSE em finally antes de liberar o caminho e handle. Falha de fechamento recusa a leitura; auxiliares ausentes ou certificado indisponível não mudam o código de confiança. PROT-04H copia DER limitado a 64 KiB e exibe subject e emissor declarados (256 caracteres mais marcador de corte, controles e caracteres de formatação removidos), datas declaradas UTC e SHA-256 do certificado, distinto do hash do arquivo. Sem consulta independente de cadeia, revogação atual, carimbo de tempo, pesquisa explícita de catálogos ou todas as assinaturas; o subject não comprova identidade jurídica nem ausência de malware. Escopo anterior preservado: EXE/DLL opt-in, arquivo benigno local até 16 MiB, mesmo handle de leitura, prazo cooperativo 20 s, modal volátil e sem remediação, rede intencional, instalação ou persistência. Não garante isolamento de arquivos hostis, ausência de corrida de caminho ou tráfego do SO. APIs auxiliares podem variar por versão do Windows; chamadas nativas e compatibilidade ainda precisam de homologação. 578 testes Python locais aprovados (213 desktop, 90 validador), build legado --check e pscheck aprovados; 6 novos casos C# preparados, não executados. Previsão Windows: 1333 testes (325 PS, 578 Python, 430 C#), 31 etapas. Sem SDK .NET ou Windows neste ambiente. Impressão técnica do ZIP reconstruído 445516f00506617b1d5279761525615e6de7aa4b3ea4b4d405c8d0626b604ecc diverge da impressão Windows 301dbdbcd44ff054aaed530a9a39a93645cc366902779b8e3d88e188a5d6869f; motivo não comprovado. Conferir aplicação e validação no repositório Windows original. ADR-0009 permanece proposta. Ver docs/evidencias/PROT-04G_H.md.

## 2026-12-08 — PROT-04I e fundação parcial J/K/L

Candidato PROT-04I e fundação parcial J/K/L: catálogo nativo de registros locais pesquisáveis, indicação conservadora do caminho a partir de DisplayIcon literal .exe, confirmação explícita do alvo sugerido, seleção manual por diálogo, resumo e detalhes expansíveis, paleta solicitada pelo painel com fallback de alto contraste. Metadados de caminho só no modal, sem exportação; não comprova executável principal. Sem ícones reais, lote, arrastar/soltar ou aumento de 16 MiB. Sem leitura automática de executáveis, execução, rede intencional ou remediação. Windows e homologação pendentes. Base reconstruída do ZIP a5710a4 e quatro patches posteriores; merge DOC-03D declarado pelo mantenedor sem hash pós-merge fornecido. Ver evidência; não confundir cópia com HEAD Windows.


## 2026-12-09 — PROT-04J/L: complemento visual (candidato)

Candidato PROT-04J/L: catálogo aberto automaticamente ao entrar no modal, lista pesquisável com ícones locais elegíveis e fallback genérico; botão de análise do aplicativo, confirmação do arquivo associado, caminho somente nos detalhes e seletor manual secundário. Identificação do executável ainda limitada a DisplayIcon literal .exe índice zero; sem garantia de alvo principal ou cobertura integral de apps. Limite da análise 16 MiB e prazo cooperativo 20 s mantidos. Sem rede intencional, execução do aplicativo, remediação ou lote. Windows pendente. Fechamento PROT-04I informado; base Git Windows pós-merge não recebida. Python 589/589, desktop 218/218, validador 92/92, build legado --check e PSCheck OK. Quatro novos casos C# preparados, não executados; sem SDK .NET/Windows. Previsão 1356 testes, 31 etapas. Ver docs/evidencias/PROT-04J_L.md.


## 2026-12-09 — PROT-04J/L refinamento visual

- Relatório Windows do primeiro candidato: 1356 testes, 31 etapas, base a5fb4c6, compilação sem erros ou avisos. Capturas confirmam listagem (23 registros, 10 ícones locais) e seleção com/sem alvo sugerido; botões desabilitados brancos no tema escuro. Sem aceite funcional integral.
- Correção candidata: reutilizar template ToolbarButtonStyle nos quatro botões do modal e retirar cores locais, preservando estados e tema claro/alto contraste nativos. Dois testes Python adicionais; nova validação e homologação antes do fechamento.

## PROT-04K/L — resolução, orçamento e progresso (candidato)

PROT-04K/L (candidato): fonte adicional InstallLocation + nome exato do registro + .exe, somente em raízes de programas locais, até 128 consultas de atributos/3 s cooperativos, sem enumeração ou execução; conflito positivo com DisplayIcon bloqueia a sugestão. Confirmação do arquivo e origem explícita; SHA-256 até 64 MiB, buffer de 64 KiB, progresso por bytes e prazo cooperativo de 20 s. Authenticode permanece até 16 MiB; acima disso, se solicitado em EXE/DLL, estado limite_tamanho sem chamada ao provedor; SHA-256 permanece independente. Não comprova executável principal, ausência de malware, cobertura total ou segurança contra corridas de caminho. Candidato Windows pendente.

Base recebida: ZIP git archive ced875aab52456bbbfb073cc4f44cd1dcc790939 (comentário do ZIP coincide), contexto main limpa, pais a5fb4c6 e 8c010e0; manifesto PROT-04J-L-CHECKPOINT presente e 1358 testes/7 critérios anteriores declarados. O gerador antigo não reconhecia o merge com barra PROT-04J/L; correção restrita aos aliases J/L e K/L e IDs canônicos com hífen. A impressão digital de bytes do ZIP extraído em Linux (7c3ecb43f28768c477a024dc2654665c5c1aa50c0f8dede8631e4a43302f2e24) difere da do checkout Windows declarada (ff754511824c7354d643e0823be462d41e1ab848bca711161de2c015020e4ad5); causa não demonstrada, sem equiparar arquivo ZIP a checkout byte a byte. Verificar patch e validar no checkout real.

Aplicar candidato PROT-04K/L em branch dedicada sobre main ced875a limpa; validar no Windows, conferir relatório integral e homologar associação, ambiguidades, progresso, cancelamento, limites e custo de leitura. Não aumentar limite Authenticode antes de ensaio próprio. Depois fechar manifesto, commit, merge e novo contexto. Cobertura Store/portáteis e PROT-04M lote continuam pendentes.

## PROT-04M-A — fundação e ensaio de recursos

PROT-04M-A (candidato): planejamento puro de lote por índices selecionados, em ordem do catálogo, máximo de quatro sugestões distintas por caminho lexical e reserva conservadora de 256 MiB (4 × 64 MiB). Sem alvo, duplicado e limite são explícitos; sugestões aguardam confirmação e não são identidade ou autorização. Sem leitura em lote, UI de seleção múltipla, assinatura em lote ou exportação. Laboratório opt-in separado mede seis leituras reais de arquivos temporários benignos de 32/64 MiB no Windows, pelo leitor existente, com prazo cooperativo de 20 s por leitura e sem Authenticode. Gate de desempenho e validação Windows pendentes.

Ver `docs/evidencias/PROT-04M-A.md` para o ensaio, critérios e limites.

## PROT-04M-B — execução limitada e janela de lote

PROT-04M-B (candidato): janela modal de seleção múltipla com ícones, pesquisa que limpa seleção, seleção de sugestões visíveis, revisão de caminhos e confirmação explícita (Não por padrão). Executa SHA-256 sequencialmente, até quatro caminhos distintos, 64 MiB por arquivo e 256 MiB reservados, prazos cooperativos de 20 s por alvo e 60 s por lote. Progresso geral por alvos finalizados e individual por bytes; cancelamento preserva resultados completos anteriores e marca interrupções e exclusões. Sem Authenticode em lote, exportação, execução de aplicativos ou remediação. Resultados voláteis. Windows e interface pendentes.

Ver `docs/evidencias/PROT-04M-B.md` para evidências e roteiro.

## 2026-12-09 — UPD-01A/B: fundação e prévia offline

- Base ZIP fc42537, contexto pós-merge PROT-04M. Priorização da beta e atualização integrada solicitadas pelo mantenedor.
- UPD-01A/B (candidato): catálogo de releases em memória com versão canônica vX.Y.Z ou vX.Y.Z-beta.N, comparação numérica, canais estável/beta, exclusão de rascunhos, rejeição de respostas incompletas/ambíguas e notas em texto simples limitado. Configurações abre modal nativo de simulação offline com três cenários e versão de desenvolvimento distinta da versão fictícia. Sem HTTP, download, instalação, persistência, alteração de versão, elevação ou publicação. 12 testes C# preparados; homologação Windows pendente.
- Ver ADR-0012 e evidência UPD-01A-B. Sem commit no Windows, release, instalação ou push.

### 09/12/2026 — critério REL-01

Mantenedor ressaltou risco de perder usuários na primeira experiência se a ferramenta expuser opções incompletas e depender de retorno manual ao GitHub. Registrar gate de escopo fechado, revisão de controles públicos e jornada instalação–uso–atualização–recuperação antes da primeira release; não alterar o estado de homologação deste candidato.


## 2026-12-09 — UPD-02/03 candidato

UPD-02/03 (candidato offline): contrato de transporte com origem fixa, consentimento, páginas sequenciais de 25 entradas, até 3 consultas (página terminal vazia obrigatória), limite agregado 50 registros/256 KiB, falhas e cancelamento; prazo cooperativo de 10 s. Manifesto de laboratório JSON fechado, RSA-PSS/SHA-256 com chave externa de fixture, versão/canal/repositório/artefato/plataforma/tamanho/hash/validade/geração vinculados, hash sequencial de stream limitado a 512 MiB. Sem HTTP real, chave de produção, persistência confiável de geração, Authenticode de distribuição ou instalação. 24 testes C# preparados; Windows pendente. DOC: prefixo UPD reconhecido nos merges e modo tarefa. REL-01 e DESK-07: matriz de prontidão e preparação documental, sem pacote criado. Base 70f6ed2; sem rede real ou alterações administrativas. Ver evidência do candidato e matriz de prontidão.

## 09/12/2026 — UPD-02B/DESK-07A/DOC-05 (candidato)

Base ZIP com comentário 4498b3acb2783b0fa706cc411d9ba3720368f47b, contexto main limpa, pais 70f6ed2 e 089f881; manifesto UPD-02-CHECKPOINT com 9/9 critérios declarados e 1433 testes históricos. A integração UPD-02/03 está concluída, registros anteriores de pendência são históricos. Cópia extraída em Linux não contém histórico Git original nem builds do Windows.

UPD-02B candidato: adaptador HTTP nativo isolado, origem e páginas fixas, GET sem credenciais, cookies ou redirects, TLS padrão, proxy do sistema sem credenciais explicitamente fornecidas, cabeçalhos/bytes limitados e cancelamento cooperativo. Codificação comprimida recusada, status ou mídia inválidos e falhas não viram conclusão de atualização. O handler real é apenas configurado, nunca conectado a uma ação; testes injetam resposta fictícia. Sem consulta real, credenciais, chave de produção, estado antirrollback durável ou instalação. 8 testes C# preparados para Windows.

DESK-07A candidato: `tools/package_desktop_private.py` prepara publish autocontido x64 sem trimming em cópia descartável, mediante opção explícita para restore; inventário limitado, ausência de links e arquivos indevidos, ZIP privado com SHA-256 e verificação de conteúdo. Não executado com dotnet real; pacote, dependências, avisos, direitos, assinatura, WebView2 externo, arquitetura real e Windows limpo exigem revisão/homologação. Não distribuir nem assinar. DOC-05 candidato: validacao.json integral único, contagem do contexto em memória; resumos históricos não apagados nem atualizados. Gates de REL-01, remediação, rede real, confiança durável e publicação mantidos. Evidência em `docs/evidencias/UPD-02B_DESK-07A_DOC-05.md`.


## 2026-12-09 — DESK-13A / UPD-03B / DESK-07A

Base recebida dbc4d86, merge DOC-05 reconhecido e manifesto 9/9. DESK-13A/UPD-03B (candidatos): fundação nativa de estimativas de temporários e recomendações de otimização sobre metadados fictícios; checkpoint de confiança com âncora externa e sucessor autenticado, sem armazenamento físico; revisão DESK-07A preserva avisos conhecidos do runtime. 620 testes Python locais aprovados, 22 novos testes C# preparados; previsão Windows 1479 testes/31 etapas. Sem coletor de temporários real, UI nova, exclusão, otimização ativa, rede real, restore/publish privado, instalação ou publicação. Ver `docs/evidencias/DESK-13A_UPD-03B.md`.

## 2026-12-09 — DESK-13B/C (candidato)

DESK-13B/C (candidato): análise explícita de metadados no primeiro nível de Windows\Temp e LocalAppData\Temp do usuário atual, sem conteúdo nem mutação. Somente .tmp/.temp com criação e modificação há pelo menos 7 dias, até 10000 entradas por categoria e 15 s cooperativos no modal; exclusões conservadoras, cobertura parcial e indisponível explícitas. Recomendações usam as três métricas do último diagnóstico, sem nova amostra, energia/política desconhecidas. 624 testes Python locais aprovados; 12 novos testes C# preparados (inclusive fixtures físicas descartáveis), previsão Windows 1495 testes/31 etapas. Sem execução de limpeza, otimização ativa, persistência de confiança, rede real, empacotamento ou publicação. Ver `docs/evidencias/DESK-13B-C.md`.

## 2026-12-09 — DESK-13B/C corretivo 01

DESK-13B/C: validação Windows de 09/12/2026 falhou em desktop_read_tests (30/31 etapas; 325 PS, 624 Python, 539 casos C# passaram antes da interrupção; build sem erros/avisos). SHA-256 do relatório c226d4393be27bc2dd29717dcae3a6eb112a6ed503b5485e9d2eb688af8f2c26. Caso 06: CheckDirectoryPath rejeitou UNC conforme projetado, mas InvalidDataException não estava no filtro Expected do coletor. Corretivo inclui esse tipo explícito, preserva guardas e cancelamento e reforça caso 06 com caminho lexical inválido e projeção indisponível vazia. Sem relaxamento de proteção ou execução de manutenção. Revalidação Windows completa pendente; previsão 1495 testes/31 etapas.

## 2026-12-09 — DESK-13D/E (candidato)

- DESK-13D/E (candidato): base ede3b1fa4267f591b1460be68901d59118530848, DESK-13B/C integrado conforme ZIP, contexto e manifesto de 1495 testes/12 critérios. Análise ampliada opt-in de até dois níveis abaixo das mesmas raízes, sem conteúdo, com orçamento compartilhado de 10000 entradas por categoria, prazo cooperativo de 15 s e exclusões conservadoras. Repetição de guardas de diretório e falha de enumeração invalidam a categoria; cobertura parcial para limites e entradas desconhecidas. Laboratório isolado de revisão e execução fictícia com IDs inventados, seleção destacada, 128 alvos/1 GiB, confirmação de uso único, expiração de dois minutos e revalidação de metadados fictícios. Sem exclusão, otimização ativa, autorização de produção, persistência, rede ou pacote real. Ver docs/evidencias/DESK-13D-E.md.
- Validação Windows e homologação pendentes; decisão de limitar profundidade e preservar escopo inicial padrão.

## 2026-12-09 — DESK-13F (candidato)

DESK-13F (candidato): base 10ddd2376fb7f2fc5f5c9287995e891689bb0a38; DESK-13D/E integrado conforme ZIP, contexto e manifesto (1512 testes, 12/12 critérios). Laboratório exclusivamente no executável ReadTests: metadados por handles de leitura de atributos em NTFS local, cadeia de diretórios mantida aberta sem compartilhamento de exclusão, caminho final conferido, volume e IDs de arquivo/diretório, tamanho, datas e atributos rechecados; hardlinks recusados. Ensaio de substituição e restauração por renomeação de arquivos criados pelo teste, sem sobrescrita. Não é contenção comprovada contra corrida adversarial, identidade durável, autorização, backup de produção ou executor de limpeza. Sem mudança na UI, exclusão real, otimização ativa, rede, pacote ou publicação. Ver docs/evidencias/DESK-13F.md.

Próxima ação: Validar DESK-13F no Windows local NTFS, sem elevação; enviar validacao.json integral e homologar regressão da interface. Se aprovado, fechar checkpoint local; próxima etapa: revisar contenção relativa por handles, plano real somente leitura e condições de execução/recuperação em laboratório isolado. Não liberar exclusões ou mutações reais, confiança persistente, rede, restore/publish ou publicação sem gates e autorização.

## 2026-12-09 — DESK-13G/H (candidato)

DESK-13G/H (candidato): base e2965e9ddeb4fc97ab92ffc9a0c54a44426b9237, DESK-13F integrado conforme ZIP, contexto e manifesto (1525 testes e 8/8 critérios). Revisão explícita e volátil de até 128 candidatos observados na mesma análise, nomes de folhas sanitizados, categoria, nível, tamanho lógico, seleção múltipla informativa e contagem total; sem caminhos completos, exportação, conteúdo ou autorização. Mudança de escopo ou nova análise invalida revisão. Laboratório ReadTests separado ensaia disposição por handle exclusivo de slots fixos próprios em NTFS, comparação de identidade/metadados e ausência confirmada após fechar o handle; falha ou ausência não confirmada não é sucesso. Sem executor de produção, exclusão de dados preexistentes, rollback de exclusão, otimização ativa, rede, pacote ou publicação. Ver docs/evidencias/DESK-13G-H.md.

## 2026-12-09 — DESK-13I/J candidato

DESK-13I/J (candidato): base 34cd652caaab73b406baa1d95608996695cbdd9b, DESK-13G/H integrado conforme ZIP/contexto/manifesto (1541 testes, 12/12 critérios). Composição exclusivamente em ReadTests: seleção fechada de até dois slots próprios, snapshots físicos, autorização de laboratório de uso único vinculada à seleção, revalidação por handle exclusivo, disposição e confirmação de ausência. Resultado por alvo distingue bloqueio prévio, recusa nativa, indeterminado, removido, cancelado e não iniciado; apenas ausência confirmada contabiliza tamanho lógico, sem afirmar espaço liberado. Indeterminado/cancelamento interrompem novos alvos, sem retry. Não é autorização de produção, rollback, contenção adversarial comprovada ou executor acessível pela UI. Handoff pós-merge por contexto; ZIP pontual. Ver docs/evidencias/DESK-13I-J.md.

Validação Windows e regressão pendentes.

## 2026-12-09 — DESK-13K/L candidato

DESK-13K/L (candidato): base declarada 53137195f7013361396b7b9e3db40d9f28a9e581; reconstrução do ZIP 34cd652 com os dois patches DESK-13I/J, manifesto e relatório vinculados (1554 testes, 8/8 critérios). Política de admissão somente em ReadTests: identidade e política fictícias explícitas, sessão interativa não elevada, apenas escopo CurrentUser, seleção fechada de três slots, tetos propostos de 32 alvos/64 MiB, autorização única de dois minutos, orçamento cooperativo de 30 s, comparação de identidade, raiz e metadados por alvo, recusa sela revisão, exclusão mútua de admissão no processo. Evidência física somente leitura em duas raízes NTFS descartáveis independentes; não chama disposição, não integra executor nem UI, não comprova token real, política corporativa, exclusão mútua entre processos ou contenção adversarial. Sem exclusão de dados preexistentes, otimização ativa, rede, pacote ou publicação. Ver docs/evidencias/DESK-13K-L.md.

Validação Windows e regressão pendentes.

## 2026-12-09 — DESK-13M/N candidato

DESK-13M/N (candidato): base declarada 9e2d453681bf27f3e50f60c653edd30204f69b45; reconstrução do ZIP 34cd652 com os quatro patches DESK-13I/J e DESK-13K/L, manifesto e relatório anterior vinculados (1569 testes, 8/8 critérios). Laboratório exclusivamente ReadTests: reutiliza evidência real de token Windows não elevado, SID de usuário e logon, sessão não zero e grupo Interactive habilitado, sem impersonação; compara evidência fresca e token do processo filho vivo. Reserva exclusiva por named pipe local descartável com DACL de logon, primeira instância, sem conexão nem transporte; filho de teste com bootstrap fixo por stdin, colisão recusada enquanto reserva retida, liberação e término de filho próprio. Sem integração com PolicyReview ou executor, mutex de produção, comprovação de política corporativa, exclusão de dados reais, otimização ativa, rede, pacote ou publicação. Ver docs/evidencias/DESK-13M-N.md.

Validação Windows e regressão pendentes.

## 2026-12-09 — DESK-13M/N corretivo 01

DESK-13M/N corretivo 01: relatório Windows de 09/12/2026 falhou em desktop_read_tests antes do primeiro caso novo (30/31 etapas, 325 PS, 642 Python, 605 C# aprovados antes da interrupção; compilação desktop sem erros/avisos; SHA-256 95f5e0570070c6934d38b3f3904884005104c2cda427fa00ba9282b9f3d104f6). Mensagem Acesso negado, sem stack trace. Causa provável identificada no código: WindowsPrincipal.IsInRole duplica internamente token primário, mas handle corrente tinha apenas Query. Solicitar Query | Duplicate somente no token próprio, sem alterar privilégios ou impersonar; manter verificação Interactive, igualdade de evidências, sessão e ausência de token de thread. Referência: https://learn.microsoft.com/en-us/windows/win32/api/securitybaseapi/nf-securitybaseapi-duplicatetokenex. Revalidação Windows integral pendente; previsão inalterada de 1582 testes/31 etapas. Sem alteração da UI, DACL da reserva, escopo ou liberação de limpeza.

## 2026-12-09 — DESK-13O/P candidato

DESK-13O/P (candidato): base declarada 51b20c09ad92912ce144e6fddc2c0ff370ee8348; reconstrução do ZIP 34cd652 com sete patches DESK-13I/J, K/L e M/N (incluindo corretivo 01), manifesto e relatório anterior vinculados (1582 testes, 8/8 critérios). Composição exclusivamente ReadTests: identidade real do token próprio, consentimento e política de fixture, revisão de uso único, reserva local por GUID da revisão, snapshot físico conferido no handle exclusivo antes da admissão por alvo, relógio UTC e orçamento monotônico cooperativo, disposição e confirmação de ausência. Reserva mantida até a projeção final; qualquer alvo sem confirmação ou cancelamento interrompe novos alvos, sem retry; bytes lógicos apenas de remoção confirmada. Dois slots descartáveis fechados; falha de confirmação simulada pela supressão de evidência após disposição. Sem política corporativa comprovada, mutex comum entre revisões independentes ou usuários, executor de produção, exclusão de dados preexistentes, otimização ativa, rede, pacote ou publicação. Ver docs/evidencias/DESK-13O-P.md.

Validação Windows e regressão pendentes.

## 2026-12-10 — DESK-13Q/R candidato

DESK-13Q/R (candidato): base ZIP 96e9b350155434e901635f049c5c3ef709ceaa3d, 553 entradas e CRC íntegro; manifesto DESK-13O vinculado ao relatório de 1595 testes e regressão 8/8, merge confirmado. Hash técnico bruto do ZIP (7c2ce4dbab8d3ca684de2040abe6bf6b11c18e1453f8197e5abc7754616a9b76) diverge do checkout Windows (1c9f24ab441db753c1f0b1c100f346215bd2e0694dd8ada062c8fb3c91560707); sem afirmar igualdade. Candidato desktop somente leitura e sem chamada da UI: raiz CurrentUser restrita a UserProfile\AppData\Local\Temp, rejeita redirecionamento, caminhos não locais, sobreposição Windows, reparse points e volumes não NTFS locais; mantém cadeia de diretórios por handles de atributos sem share-delete, confirma caminho final e identidade física. Reserva de fixture agora derivada da identidade volume/índice da raiz, comum entre revisões independentes; guardas retidas durante operação de fixture e rechecadas por alvo. Reserva física e disposição continuam exclusivas de ReadTests. Caso de raiz real distingue evidência verificada de indisponibilidade. Sem autorização corporativa confiável, reserva de produção, contenção adversarial comprovada, executor de produção ou liberação de dados preexistentes. Ver docs/evidencias/DESK-13Q-R.md.

Próxima ação: validação Windows integral e conferência da evidência de raiz real; não habilitar exclusões.

## 2026-12-10 — DESK-13S/T candidato

DESK-13S/T (candidato): base declarada 0cf352e00299b29ccc813cda1537028bffbcf989; ZIP 96e9b35 íntegro + dois patches Q/R aplicados sem conflitos; manifesto Q vinculado ao relatório (1610 testes, regressão 8/8). Hash técnico bruto local cf1d67942efb10b672328b78f034e1f471fd1037447f1d3c0317adf46591196c difere do Windows 7a7ed8a60ba851b7299747e3bd40a56e5261ad1f63b2d596ff7b800f5ac6e5e1. Candidato desktop sem chamada da UI: verificador de política assinada RSA-PSS SHA-256, domínio de dados próprio, SID de usuário, geração mínima externa, validade e recusa por padrão; consentimento não substitui política. Identidade do token próprio sem elevação/impersonação e pré-admissão por reserva nativa de escopo físico, guardas retidas pelo chamador, rechecagem de identidade e tempo, selagem em recusa/cancelamento. Entrada de produção permanentemente recusada nesta versão: sem âncora provisionada, estado antirrollback, fonte protegida ou atualização/revogação de política. Exercícios de pré-admissão em raízes descartáveis, sem disposição ou chamada de executor. Colisão da nova reserva ensaiada no mesmo processo; testes anteriores de processos distintos referem-se ao namespace de laboratório. Sem contenção adversarial, limpeza de dados preexistentes, otimização ativa, rede, pacote ou publicação. Ver docs/evidencias/DESK-13S-T.md.

## 2026-12-10 — DESK-13U/V candidato

DESK-13U/V (candidato): base declarada d36a45398ab685d968a9d192e8fd4c782692ce03; ZIP 96e9b35 e quatro patches Q/R e S/T reconstruídos sem conflitos; manifesto S vinculado ao relatório (1625 testes, regressão 8/8). Hash técnico bruto local 46b925d4deba5bbf9d42eb4cd788d0ae7c09e8db8b0f0a864a7d2debae81437f diverge do Windows 689687ce726a033dad20d051453b04bafdee375777eb3a6a3bb9877cbfba658f. Fonte candidata somente leitura: HKLM 64-bit SOFTWARE\Policies\SentinelCore\Maintenance, valor binário único PolicyEnvelopeV1 limitado a 4096 bytes, dono e DACL conservadores em chaves ancestrais, duas leituras iguais, formato fechado, âncora e piso provenientes da fonte administrativa, assinatura RSA-PSS existente. Sem provisionamento, escrita de registro, integração GPO/Intune, prova de proteção adversarial ou antirrollback durável contra administrador/VM; formato e descritores testados com fixtures, leitura real da fonte ainda não homologada. Política pessoal proposta: administração local explícita, offline, mesma precedência de recusa; política corporativa pelo administrador, ausência/invalidez sem fallback. Revisão física candidata somente de arquivos diretamente na raiz, 32 alvos/64 MiB lógicos, metadados por handle sem conteúdo/DELETE, hardlinks e aliases recusados, seleção única, dois minutos de validade, reserva nativa, 30 s cooperativos, política fresca exata antes e depois de observar cada alvo, recusa/cancelamento selam revisão. Teste entre processos da reserva nativa com raiz descartável; resultado de observação não autoriza disposição posterior. Sem vínculo com UI, executor de produção, exclusão real, otimização ativa, rede, pacote ou publicação. Ver docs/evidencias/DESK-13U-V.md.

Validação Windows e regressão pendentes.

## 2026-12-10 — DESK-13W/X candidato

DESK-13W/X (candidato): base declarada 0d57388f8245cac758834e3bb2d82f99f2a12503; reconstrução do ZIP 96e9b35 e seis patches Q/R, S/T e U/V; manifesto U vinculado ao relatório (1640 testes, regressão 8/8). Hash técnico bruto local 4e6631a00660ce7c1e686d91608e9e36382232e56d027310f7dd97f3e505941b diverge do Windows 6580ff72f04f1fbde5d43ce7c2934353b4a5a6e3fea2b6145ef31a95e8de1f0d; hash local incluindo gerados 33ecdf5254d2d642a2f15c3b9cad619a8bfa0baa0b6a02be15589eeb0ace7023. Plano de provisionamento offline: pin, SID e piso administrativos independentes, envelope validado, matrícula inicial somente com ausência explicitamente confirmada, sucessor assinado com geração/piso estritamente crescentes em relação ao predecessor, revogação assinada, cópia destacada e precondição por digest. Não escreve Registro, não provisiona chave ou estado, não prova antirrollback durável, atomicidade de publicação, leitura real ou revogação administrativa. Candidato de disposição usa a revisão vinculada existente e a mesma função de metadados físicos no handle exclusivo com DELETE/READ_ATTRIBUTES; revalida identidade, política e reserva antes e no handle, confirma ausência somente por ERROR_FILE_NOT_FOUND com raiz revalidada, soma bytes lógicos confirmados, interrompe em qualquer resultado não confirmado e sela sem retry. Disposição e execução compiladas somente no ReadTests pelo símbolo SENTINELCORE_EXECUTOR_FIXTURE; sem entrada de produção ou UI, sem exclusão de dados preexistentes. Testes com slots fixos criados pelo próprio teste, sem elevação. Manter bloqueio real e preparar homologação isolada de provisionamento e executor; sem otimização ativa, rede, pacote ou publicação. Ver docs/evidencias/DESK-13W-X.md.

Validação Windows e regressão pendentes.

## 2026-12-11 — DESK-13Y/Z candidato

DESK-13Y/Z (candidato): base declarada da9e04234cf2c6a3ab3d7416e0af6de3a1d81fb1; ZIP 96e9b35 e oito patches Q/R, S/T, U/V e W/X reconstruídos, manifesto W vinculado ao relatório (1655 testes, 8/8). Hash técnico bruto local 0596ae3743a5429fb8450ddf1c95fc9833de1cbed37aa62532e25d5c4b398b61 (inclui gerados) diverge do Windows 666a8fa126944361de60e3b8246dbfdb380254575e306162742105cf234f8de5. Provisionador separado, compilado como dependência de build de ReadTests sem execução automática, não distribuído no desktop: prévia ou publicação isolada explícita com chave HKLM 64-bit preexistente e protegida, administrador, pin/SID/piso e digest do predecessor independentes, reserva cooperativa, uma escrita REG_BINARY, flush e leitura de confirmação. Sem criação de chave, alteração de ACL, elevação automática, fallback ou retry; resultado indeterminado exige revisão. Testes de publicação somente em memória; não executar escrita real até autorização específica e ambiente isolado. Proteção contra rollback por administrador, GPO concorrente, restauração de hive/VM, atomicidade CAS e durabilidade absoluta não comprovadas. UI somente leitura: captura física no momento da análise para linhas CurrentUser de primeiro nível com nome não sanitizado e metadados concordantes, reabertura explícita e comparação de snapshots (até 32/64 MiB), cancelamento cooperativo, resultado volátil invalidado por seleção ou nova análise. Sem vínculo a uma autorização de remoção, sem habilitar disposição no desktop; LoadProduction permanece recusado. Ver docs/evidencias/DESK-13Y-Z.md.

## 2026-12-11 — DESK-13Y/Z corretivo 01

DESK-13Y/Z corretivo 01 (11/12/2026): validação Windows de 11/12/2026 falhou exclusivamente em python_tests (659/660 Python, 325 PowerShell e 683 C# aprovados, 30/31 etapas, build desktop sem erros/avisos, entradas estáveis, sem bypass). SHA-256 do relatório integral com falha: 33f2393ba5263451a193f30d8f840e0f8ec0439aaed2197185e165d6ac8d7361. A asserção test_visual_check_never_dispatches_mutation procura mensagem acentuada em fonte UTF-8 lido com codificação padrão; reprodução local com CP1252 confirmou a falha. Especificado encoding UTF-8 nas oito leituras do módulo de testes, sem relaxar asserções ou alterar C#, UI, autorização ou executor. Os dois testes específicos passaram sob padrão CP1252 simulado; 30 testes de manutenção, build --check e PSCheck passaram localmente. Nova validação Windows integral e homologação visual pendentes. Sem autorização para executar provisionador ou exclusão real.
