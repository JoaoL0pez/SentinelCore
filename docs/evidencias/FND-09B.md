# FND-09B — Conferência local de reprodutibilidade do build desktop

## Escopo e critérios

- Base Windows informada: `7b24ad4d6dff041972d97eeda6e67c7c668d8c95` (FND-09A integrada).
- Duas compilações Release limpas, com snapshot fixo dos fontes Desktop/Core, caminho temporário idêntico e SDK .NET 10; comparação de todos os arquivos do pacote, não só do apphost.
- Não copiar bin/obj preexistentes, não escrever no build habitual, não executar o desktop temporário; falhar se o SDK ou hash divergir ou o pacote estiver incompleto.
- Etapa `desktop_reproducibility` após build habitual aprovado; falha/timeout reprova o relatório. Conferência final do pacote habitual detecta mudanças durante os testes. Limite de 300 s apenas para a nova etapa e a suíte Python; demais comandos do validador mantêm 120 s.
- Testes Python de fixture não compilam .NET; execução real em Windows ainda necessária. Regressão funcional desktop separada.

## Limites

Conferência local no mesmo ambiente e caminho, não garante igualdade com o build habitual ou outras máquinas, SDKs, caches, feeds ou versões. Restore pode consultar feeds configurados. Não é assinatura, proteção contra concorrência hostil, publicação, teste em VM ou CI. Não altera fontes do aplicativo, motor legado, permissões ou remediações.

Validação Windows e homologação pendentes.

<!-- validacao:FND-09B -->
## Validacao registrada — FND-09B

**Data:** 2026-12-03\
**Estado:** Validação técnica Windows aprovada e regressão funcional desktop 8/8 confirmada pelo mantenedor; evidência pré-commit\
**Branch e base antes do commit:** feature/fnd-09b-build-desktop / 7b24ad4d6dff041972d97eeda6e67c7c668d8c95\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório integral validacao.json de 2026-12-03T18:34:41.112655+00:00: 710 testes (325 PowerShell, 192 Python e 193 C#), 30 etapas aprovadas, compilação sem erros ou avisos.
- SHA-256 técnico: 89a841410f91c983ad0c2a3feac20298181c2d2596d1ce0c8639ebc181040140; entradas antes/depois iguais: f987144a9449ea6a9b4a4130fe5e66121b086e96e0b2fef6d4934655711dcef5.
- SHA-256 StationCare.ps1: c60fa0f50b82f27d820f8abe139bdf231f9a622591f02a815bfa9560ade7b193; executável desktop habitual: e528a6ae3b1be7f50390c5f8af7939b3637751fd36a8490c418bebecbf6bee61; pacote desktop habitual: 2552947615a82033b0e177ac84120e4a4105527ca9d4bae33e223d72b980e8ed.
- Nove testes Python adicionais em relação à FND-09A; 192 testes Python em 117,627 s, OK. Dez arquivos alterados ou novos; Git antes/depois idêntico. Bypass restrito ao processo conforme relatório.
- Etapa desktop_reproducibility aprovada (DESKTOP_REPRO_OK), SDK 10.0.404, SHA-256 comum dos dois builds temporários: 4b80842f0c5293ae88c51f6cd4284a7677e3b584fa315eac64e41f245be6c31c. Não se afirma igualdade com o pacote habitual. Validador aprovou a conferência final de integridade.
- Etapa build_reproducibility aprovada (BUILD_CHECK_OK); parser oficial PowerShell 5.1, regressões e build desktop aprovados. Motor legado com SHA-256 igual ao relatório anterior.
- Homologação funcional de regressão desktop declarada pelo mantenedor em 03/12/2026, separada da validação técnica.
- Homologação 01/08: Aplicativo inicia sem solicitar UAC.
- Homologação 02/08: Dashboard e as 14 regras de diagnóstico funcionam.
- Homologação 03/08: Detalhes do Microsoft Defender permanecem funcionais.
- Homologação 04/08: Inventários e diagnósticos complementares permanecem funcionais.
- Homologação 05/08: Exportação HTML e JSON funciona normalmente.
- Homologação 06/08: Laboratório de operações permanece exclusivamente simulado.
- Homologação 07/08: Operações administrativas reais permanecem indisponíveis.
- Homologação 08/08: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração FND-09B à main e conferência integral do vínculo ao relatório no Windows pendentes; revisar diff e integridade pós-merge.
- Reprodutibilidade desktop limitada ao mesmo ambiente e caminho temporário, snapshot e SDK; não garante igualdade com build habitual, outros computadores, caches, feeds ou versões. Restore pode consultar feeds configurados. Não comprova assinatura, autenticidade ou proteção contra concorrência hostil.
- Testes em VM e CI pendentes; planejar homologação isolada em FND-09C e CI em SEC-01C.
- Impressão digital conjunta da base reconstruída localmente diverge da cópia Windows; SHA-256 do motor coincide. Homologação manual restrita à regressão desktop.
- FND-08 permanece parcial; demais pendências históricas de segurança, remediação, persistência, paridade e publicação preservadas. Nenhuma operação real autorizada ou habilitada.

**Proxima acao:** Conferir prévia e aplicação do registrador vinculado ao relatório integral, revisar diff, integrar FND-09B à main e conferir contexto pós-merge. Iniciar FND-09C: preparar matriz e procedimento de homologação em VM isolada com critérios e evidências, sem presumir disponibilidade de VM ou testes executados; manter CI para avaliação em SEC-01C e remediações reais condicionadas à autorização.
<!-- /validacao:FND-09B -->
