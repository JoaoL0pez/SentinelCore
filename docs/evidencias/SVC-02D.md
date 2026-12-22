# SVC-02D — retomada de sessão (candidato)

Recuperação em nova sessão laboratorial com sequência preservada, sem estado vivo antigo, captura após parada e sem rejeição do histórico; seis casos C# preparados.

Base e evidência técnica anterior em SVC-02C.md, relatório de 787 testes. Validação nativa e homologação pendentes. Sem persistência real, autorização de origem, serviço, rede ou remediação. Gates SVC-G02/G04 abertos.

Validação local do candidato: suíte Python 207/207 aprovada (4,913 s), `build.py --check` e PSCheck aprovados; motor SHA-256 `56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0`. SDK .NET e PowerShell oficial indisponíveis localmente. Previsão Windows: 811 testes (325 PowerShell, 207 Python, 279 C#), 30 etapas. Não é execução nativa nem homologação.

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
