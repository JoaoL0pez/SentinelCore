# SVC-02B — candidato

Oito casos nativos de fontes injetadas; ordem, falhas independentes, normalização, cancelamento e exclusão. Nenhum provedor Windows real.

Base Windows 56d219f com SVC-02A/DOC-03B aplicados e aprovados tecnicamente (737 testes). Cópia local reconstruída; suíte Python completa 203/203 aprovada. Novos casos C# não executados; validação Windows e homologação do checkpoint pendentes. Nenhuma instalação, rede, remediação ou proteção real. Não somar a suíte comum por entrega.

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
