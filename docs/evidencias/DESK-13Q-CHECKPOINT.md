# DESK-13Q-CHECKPOINT — Identidade física da raiz e reserva comum por escopo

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
