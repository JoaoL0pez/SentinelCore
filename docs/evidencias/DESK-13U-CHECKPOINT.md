# DESK-13U-CHECKPOINT — Fonte candidata de política e revisão física vinculada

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
