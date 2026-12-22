# SVC-02F — Composição do provedor (candidato)

BindSession valida limites e vincula uma única sessão, sem coleta direta concorrente ou fallback em recuperação inválida. Seis casos C# com fontes injetadas.

Base: checkpoint intermediário de 819 testes e regressão desktop 8/8; novos testes C# pendentes. Sem armazenamento físico, ACL, SCM, rede ou autorização de produção.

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
