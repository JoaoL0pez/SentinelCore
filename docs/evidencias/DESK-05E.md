# DESK-05E — Laboratório nativo de operações

Estado: implementação candidata, validação Windows e homologação pendentes.
Base informada pelo mantenedor: `a8e903eae8ccb218b44ab53fa22de6a9a57fd79e`. Base de trabalho reconstruída do snapshot `8fefba7` e patches posteriores homologados; verificar compatibilidade com Git no Windows.

## Escopo
- Controle nativo abre janela de laboratório somente mediante gesto explícito; nenhuma simulação automática.
- Catálogo fechado: spooler e Defender, sem parâmetros livres. Seis cenários fixos: aprovação, ausência de aprovação, política nega, expiração, revogação e repetição. Identidades e tempo fictícios, sem tokens, SID, UAC, broker, IPC, execução, persistência, rede ou coleta nova.
- Reuso dos dois modelos puros em memória; testes do projeto limitam vínculos de fonte aos dois arquivos, sem referência ao projeto Core. Nenhuma modificação dos modelos. Auditoria sequencial limitada, snapshot destacado, encerramento ao fechar. Sem exportação nem histórico real.
- Controles de Soluções Rápidas existentes permanecem inativos. Nenhuma autorização real inferida.

## Aceite proposto
1. Abrir aplicativo não elevado; botão nativo Laboratório de operações disponível após inicialização do painel.
2. Abrir janela sem executar simulação, com aviso explícito; selecionar operação e cenário antes de habilitar simulação.
3. Aprovação fictícia para ambos os exemplos exibe simulação, não sucesso de reparo.
4. Cenários sem aprovação, política negada, expiração e revogação exibem recusa.
5. Repetição exibe primeira utilização simulada e segunda negada.
6. Auditoria ordenada em memória, sem dados reais ou persistência; fechar e reabrir inicia instância vazia.
7. Controles reais continuam inativos, sem UAC, mudanças de serviço ou Defender, nem mensagens do renderer.
8. Regressão dos diagnósticos, inventários, eventos, inicialização, rede e relatórios; fechar/reabrir normalmente.

## Limites
Aprovação fictícia nunca é autorização real. Saturação fecha a instância conforme modelo; nenhum descarte ou reutilização de concessões. FND-03E, ISO-08, bootstrap, política, auditoria protegida, Foundation e laboratório real autorizado permanecem pendentes. Sem release ou distribuição.

Previsão: 510 testes (191 PowerShell, 136 Python, 183 C#), 18 etapas. Não declara execução ou homologação Windows.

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
