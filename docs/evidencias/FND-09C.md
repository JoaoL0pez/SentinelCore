# FND-09C — Preparação da homologação em VM

## Escopo e critérios de revisão

Base Windows informada: `84601febb2705dbb6a83cdf7f745acb4aa371bfc` (FND-09B integrada, 710 testes, 30 etapas e regressão desktop 8/8 como evidência histórica).

- Procedimento versionado em `docs/HOMOLOGACAO_VM.md`, referenciado no README e plano de testes.
- Matriz de ambientes, 13 casos numerados e critérios observáveis, com distinção entre consulta real, fixtures e gates bloqueados.
- Pré-requisitos de isolamento, autorização, snapshot/recuperação, dependências e preservação das políticas; nenhuma instrução para executar remediação real.
- Registro de evidência por perfil/commit e estados que não confundem ausência de execução com aprovação.
- Sem alterações em fontes, testes, ferramentas ou artefatos gerados; validação técnica esperada permanece 710 testes e 30 etapas.

## Limites

FND-09C prepara documentação; disponibilidade de VM e ensaios VM-01 a VM-13 não confirmados. Não altera o adiamento de FND-03E nem libera remediações. CI permanece SEC-01C; assinatura, implantação confiável e demais gates não encerrados. A revisão funcional local, se realizada, não comprova execução em VM. Validação Windows e revisão documental pendentes.

<!-- validacao:FND-09C -->
## Validacao registrada — FND-09C

**Data:** 2026-12-03\
**Estado:** Validação técnica Windows aprovada e regressão funcional reduzida e disponibilidade documental 5/5 confirmadas pelo mantenedor; execução em VM não realizada; evidência pré-commit\
**Branch e base antes do commit:** feature/fnd-09c-homologacao-vm / 84601febb2705dbb6a83cdf7f745acb4aa371bfc\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório integral validacao.json de 2026-12-03T18:55:06.405534+00:00: 710 testes (325 PowerShell, 192 Python e 193 C#), 30 etapas aprovadas, compilação sem erros ou avisos.
- SHA-256 técnico: 89a841410f91c983ad0c2a3feac20298181c2d2596d1ce0c8639ebc181040140; entradas antes/depois iguais: f987144a9449ea6a9b4a4130fe5e66121b086e96e0b2fef6d4934655711dcef5; ambos coincidem com o relatório FND-09B.
- SHA-256 StationCare.ps1: c60fa0f50b82f27d820f8abe139bdf231f9a622591f02a815bfa9560ade7b193; executável desktop habitual: 2c8fedbfa9fbb4f65b47be1df6b1ee89c22473481d8071a31195e1fdc94f760c; pacote desktop habitual: fe05a7712fc55533f9a22de7614ac536ceaaea2501bc18222beee7c4719bc950.
- 192 testes Python em 98,536 s, OK. Cinco arquivos documentais alterados ou novos; Git antes/depois idêntico. Bypass restrito ao processo conforme relatório.
- Etapa desktop_reproducibility aprovada (DESKTOP_REPRO_OK), SDK 10.0.404, SHA-256 comum dos dois builds temporários nesta validação: be3c30db5a8a65e74ec22c0983865e1825579826924fbed077a1d6c793743f58. Não se afirma igualdade com o pacote habitual nem com execuções anteriores.
- Etapa build_reproducibility aprovada (BUILD_CHECK_OK); parser oficial PowerShell 5.1, regressões e build desktop aprovados. Motor legado inalterado.
- Matriz de 13 casos VM-01 a VM-13 em docs/HOMOLOGACAO_VM.md, referenciada em README e plano de testes; critérios de isolamento, recuperação, evidência e gates explícitos. A entrega não inclui execução em VM.
- Checklist reduzido de regressão desktop e disponibilidade documental declarado pelo mantenedor em 03/12/2026, separado da validação técnica e sem comprovar execução em VM.
- Homologação 01/05: Aplicativo inicia sem solicitar UAC.
- Homologação 02/05: Dashboard funciona normalmente.
- Homologação 03/05: Operações administrativas reais permanecem indisponíveis.
- Homologação 04/05: Fechamento e reabertura funcionam normalmente.
- Homologação 05/05: Documento docs/HOMOLOGACAO_VM.md disponível para consulta.

**Pendencias e limites:**

- Integração FND-09C à main e conferência integral do vínculo ao relatório no Windows pendentes; revisar diff e integridade pós-merge.
- Disponibilidade de VM e execução dos 13 casos por perfil não confirmadas. FND-09C aprova apenas a preparação documental e a regressão reduzida; não encerra a homologação em VM. CI permanece pendente para SEC-01C.
- Reprodutibilidade desktop limitada às duas compilações no mesmo ambiente e caminho temporário; não implica igualdade entre computadores, com pacote habitual ou com execuções anteriores; hashes desktop variaram em relação à FND-09B.
- Impressão digital conjunta da base reconstruída localmente diverge da cópia Windows; SHA-256 do motor coincide.
- FND-03E adiada; FND-08 parcial; demais gates de segurança, persistência, paridade, licença, assinatura e publicação preservados. Nenhuma operação real autorizada ou habilitada.

**Proxima acao:** Conferir prévia e aplicação do registrador vinculado ao relatório integral, revisar diff, integrar FND-09C à main e conferir contexto pós-merge. Iniciar FND-10A: revisar identidade SentinelCore e mapear nomes, créditos e compatibilidade de artefatos, com escopo a confirmar nos fontes atuais; preservar créditos, contratos legados e gates de licença e publicação. Manter execução em VM e CI pendentes, sem liberar remediações reais.
<!-- /validacao:FND-09C -->
