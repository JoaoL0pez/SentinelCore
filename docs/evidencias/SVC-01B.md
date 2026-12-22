# SVC-01B — protótipo de monitoramento (candidato)

Base Windows observada: 731b23fb10f9ab5d0a0b94374573478fbb828b4d, branch feature/svc-01a-arquitetura, com patch SVC-01A já aplicado e tecnicamente aprovado. Homologação de A não informada. Este patch é complementar, não substitui A.

## Aceite pendente
- Dez casos nativos novos exigidos pelo validador; nenhum aprovado sem execução.
- Sem referência do Desktop ao protótipo, SCM, rede, dados reais, persistência ou executor.
- Revisão da publicação GitHub, produto geral e direção PROT incorporadas; não adotam licença nem habilitam proteção.
- Executar DOC-02 integral no Windows, homologação consolidada e registro de evidência antes do merge.

Limites: deadline cooperativo, sem parada garantida de coletor bloqueado; estado último resultado é histórico, não prova saúde atual. Cópia reconstruída localmente não comprova equivalência de impressão digital ao Windows.

## Evidência local do candidato
- Build legado `--check` e PSCheck aprovados.
- 66 testes Python do validador e 20 testes Python de leitura/isolamento aprovados; ResourceWarning preexistente do mock.
- SDK .NET e Windows ausentes no ambiente local; não compilado nem executado o C#; suíte integral e testes Windows pendentes.
- Relatório histórico SVC-01A (não é validação deste candidato): SHA-256 `727905838183e209c3547ab08e228f3e96b0e19b86316a982ed5feb60bd8b9e3`; 713 testes e 30 etapas aprovadas, sem homologação manual.

## Revisão local ampliada
Suíte Python integral executada na cópia de trabalho: 197 testes, todos aprovados. Build legado --check e PSCheck aprovados novamente. Não há SDK .NET, PowerShell ou ambiente Windows disponível; os dez novos testes C# e regressão Windows seguem pendentes. ADR-0009 é proposta paralela exclusivamente documental e não modifica o protótipo.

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
