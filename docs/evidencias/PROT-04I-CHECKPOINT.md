# PROT-04I-CHECKPOINT — Inspeção simplificada e fundação parcial do catálogo J/K/L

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
