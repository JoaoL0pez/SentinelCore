# PROT-04D-CHECKPOINT — Inspecao local e integridade SHA-256 de arquivo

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
