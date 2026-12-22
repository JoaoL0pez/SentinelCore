# FND-10B — Inventário de compatibilidade e estratégia de transição

Base Windows informada: `4f37a0d5105e0f12cece58f92963a55d589d2c2c` (FND-10A integrada; 713 testes, 30 etapas e checklist 11/11 como evidência histórica).

## Escopo e critérios

- Inventário estático MIG-01 a MIG-07 em `docs/IDENTIDADE_COMPATIBILIDADE.md`, distinguindo dependências executáveis, ferramentas de validação, fixtures, dados, rótulos e documentação histórica.
- Consumidores externos não inspecionados; registro mínimo, estratégia proposta de troca coordenada ou adaptadores sujeitos a revisão específica, raiz única de dados, critérios de bloqueio e reversão.
- Nenhuma alteração de código, testes, ferramentas, artefatos, nomes físicos, lançadores, contratos ou créditos. Esperados 713 testes e 30 etapas na regressão Windows, com SHA-256 do motor e impressão digital técnica iguais à FND-10A.
- Revisão documental e regressão desktop sem elevação; não executar BATs, tarefas agendadas, motor elevado ou qualquer remediação real para validar esta entrega.

## Limites

Inventário externo, migração física, decisão sobre adaptadores, ensaios de transição, VM, CI, licença, marca, assinatura e publicação pendentes. Nenhuma alegação de compatibilidade em produção. Validação Windows e revisão documental pendentes.

<!-- validacao:FND-10B -->
## Validacao registrada — FND-10B

**Data:** 2026-12-03\
**Estado:** Validação técnica Windows aprovada e checklist de regressão desktop e revisão documental 6/6 confirmado pelo mantenedor; evidência pré-commit\
**Branch e base antes do commit:** feature/fnd-10b-compatibilidade / 4f37a0d5105e0f12cece58f92963a55d589d2c2c\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório integral validacao.json de 2026-12-03T19:29:47.771971+00:00: 713 testes (325 PowerShell, 195 Python e 193 C#), 30 etapas aprovadas, compilação sem erros ou avisos.
- SHA-256 técnico: 882318da288b3f9dfee73f4c7d6413f47969beed2f47f29c93341caef34b382a; entradas antes/depois iguais: 135978b514b060b0ac9dfa9dda47e4fb72ece8fee18afc2eea0c48da99905a78. Ambos coincidem com FND-10A.
- SHA-256 StationCare.ps1: 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0 (inalterado); executável desktop habitual: 67cebb671d0baa81d08ba90b59a4f05ac650dd3ddf6c66ac874b72191b523082; pacote desktop habitual: 720f4ed1b89274c834de73ea17238e29efe504c8a40de8edf09a1a9e92a2e88a. Os hashes desktop diferem da execução FND-10A apesar da impressão digital técnica igual; causa não confirmada.
- 195 testes Python em 100,240 s, OK. Quatro arquivos documentais alterados ou novos conforme escopo; Git antes/depois idêntico. Bypass restrito ao processo conforme relatório.
- Etapa build_reproducibility aprovada (BUILD_CHECK_OK), parser oficial PowerShell 5.1 e regressões aprovados.
- Etapa desktop_reproducibility aprovada (DESKTOP_REPRO_OK), SDK 10.0.404, SHA-256 comum dos dois builds temporários nesta validação: 88ce917e87d7fcb739ccba3d1e0e1456f388278d15b4da7122895e1069196283. Não se afirma igualdade com pacote habitual, entre execuções ou entre computadores.
- Inventário estático MIG-01 a MIG-07, estratégia de transição/reversão e critérios de bloqueio em docs/IDENTIDADE_COMPATIBILIDADE.md; consumidores externos não inspecionados e nenhum nome físico ou lançador alterado.
- Checklist declarado pelo mantenedor em 03/12/2026, separado do relatório técnico; sem execução dos BATs, motor elevado ou remediação real.
- Homologação 01/06: Aplicativo inicia sem solicitar UAC.
- Homologação 02/06: Dashboard funciona normalmente.
- Homologação 03/06: Operações administrativas reais permanecem indisponíveis.
- Homologação 04/06: Fechamento e reabertura funcionam normalmente.
- Homologação 05/06: Documento docs/IDENTIDADE_COMPATIBILIDADE.md apresenta os sete grupos MIG-01 a MIG-07.
- Homologação 06/06: Nomes físicos dos três artefatos legados permanecem preservados.

**Pendencias e limites:**

- Integração FND-10B à main e conferência integral do vínculo ao relatório no Windows pendentes; revisar diff e integridade pós-merge.
- Inventário de consumidores externos, decisão sobre migração coordenada ou adaptadores, ensaios de transição e reversão e migração física ainda não executados. Não se afirma compatibilidade em produção.
- Licença original, titularidade, disponibilidade de marca, assinatura e autorização de publicação não confirmadas. Nenhuma release ou redistribuição autorizada.
- Reprodutibilidade desktop limitada às duas compilações no mesmo ambiente e caminho temporário; hashes desktop habituais variaram entre validações com impressão digital técnica igual, causa não confirmada.
- Impressão digital conjunta da base reconstruída localmente diverge da cópia Windows; SHA-256 do motor coincide.
- Execução VM-01 a VM-13, CI, FND-03E, persistência nativa, paridade e demais gates de segurança permanecem pendentes. Nenhum serviço instalado ou remediação real habilitada.

**Proxima acao:** Conferir prévia e aplicação do registrador vinculado ao relatório integral, revisar diff, integrar FND-10B à main e conferir contexto pós-merge. Avaliar SVC-01A: desenho da arquitetura do serviço Windows, identidade, privilégio mínimo, fronteiras de confiança, ciclo de vida, modo portátil e ordem dos gates, consultando ADRs e fontes atuais; escopo documental, sem instalação de serviço ou remediação. Preservar pendências Foundation, licença, marca, assinatura, VM e CI.
<!-- /validacao:FND-10B -->
