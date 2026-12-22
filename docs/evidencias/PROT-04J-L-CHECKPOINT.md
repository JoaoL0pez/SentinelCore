# PROT-04J-L-CHECKPOINT — Catálogo visual e refinamento dos botões (escopo parcial J/L)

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
