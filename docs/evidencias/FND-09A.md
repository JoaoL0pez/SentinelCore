# FND-09A — Conferência de artefatos legados e build

Base declarada: 6082ea603c9b7b5b81bf6be373f6bde37cafab50. Escopo: gerador Python de StationCare.ps1 e dois BATs, e validação consolidada; sem mudanças nos artefatos existentes ou no desktop.

## Critérios

- `--check` compara bytes e não grava artefatos; arquivo ausente ou divergente impede aprovação e regeneração automática pelo validador.
- Build explícito preserva formato e, com entradas iguais, os mesmos bytes; as guardas de montagem não dependem de `assert`.
- Build após conferência deve preservar a impressão digital técnica; testes dependentes bloqueados em caso de falha.
- Sete testes Python do gerador e cinco da orquestração; validação completa Windows e homologação pendentes.
- Primeira validação Windows interrompida no limite de 120 s da suíte Python; execução isolada informada pelo operador: 181 testes em 128,560 s, OK. Ajuste incremental: somente `python_tests` passa a 300 s, com mensagem de timeout efetiva e falha preservada. Nova validação integral necessária.

## Limites

Não comprova reprodutibilidade do pacote .NET, autenticidade, assinatura, integridade contra concorrência hostil, geração transacional, CI ou testes em VM. A impressão digital técnica da base reconstruída pode divergir do checkout Windows. Nenhuma operação real autorizada ou habilitada.

<!-- validacao:FND-09A -->
## Validacao registrada — FND-09A

**Data:** 2026-12-03\
**Estado:** Validação técnica Windows aprovada e regressão funcional desktop 8/8 confirmada pelo mantenedor; evidência pré-commit\
**Branch e base antes do commit:** feature/fnd-09a-testes-build / 6082ea603c9b7b5b81bf6be373f6bde37cafab50\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório integral validacao.json de 2026-12-03T18:24:25.812410+00:00: 701 testes (325 PowerShell, 183 Python, 193 C#), 29 etapas aprovadas, compilação desktop sem erros ou avisos.
- SHA-256 técnico: bfe6fa2d7dbee5018b72e41ffdcbb4f576749b8b8815779f0f199f8f77b805ac; entradas antes/depois iguais: be144d0396cf5299a29534cf7987b98dabd5cc7254fdba1346cf3d990fcad77c.
- SHA-256 StationCare.ps1: c60fa0f50b82f27d820f8abe139bdf231f9a622591f02a815bfa9560ade7b193; executável desktop: f5cca9e1a036d165e01a6cad405f9def75b3fc1e79fe7792ebc42f8ba678fae4; pacote desktop: 83528379a344f93b83b3b6881e56d6fef610cb923c01622ef1520f4f2e19f75f.
- Doze testes Python adicionais em relação à FND-08C; dez arquivos alterados ou novos; Git antes/depois idêntico. Bypass restrito ao processo conforme relatório.
- Etapa build_reproducibility aprovada (BUILD_CHECK_OK); parser oficial PowerShell 5.1, regressões e build desktop aprovados. Motor legado com SHA-256 igual ao relatório anterior.
- Primeira validação falhou por timeout Python de 120 s; execução isolada posterior: 181 testes em 128,560 s, OK. Patch complementar ampliou exclusivamente python_tests para 300 s e acrescentou dois testes. Nova validação integral aprovada: 183 testes Python em 125,782 s, OK.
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

- Integração FND-09A à main e conferência integral do vínculo ao relatório no Windows pendentes; revisar diff e integridade pós-merge.
- Reprodutibilidade limitada a StationCare.ps1 e dois BATs; não comprova reprodutibilidade dos binários .NET, assinatura, autenticidade, integridade contra concorrência hostil ou geração transacional. Testes em VM e CI pendentes.
- Impressão digital conjunta da base reconstruída localmente diverge da cópia Windows; SHA-256 do motor coincide. Homologação manual restrita à regressão desktop.
- FND-08 permanece parcial; demais pendências históricas de segurança, remediação, persistência, paridade e publicação preservadas. Nenhuma operação real autorizada ou habilitada.

**Proxima acao:** Conferir prévia e aplicação do registrador vinculado ao relatório integral, revisar diff, integrar FND-09A à main e conferir contexto pós-merge. Iniciar FND-09B: avaliar reprodutibilidade e integridade do build desktop .NET, com escopo incremental a confirmar nos fontes atuais; manter testes em VM e CI como pendências até evidência efetiva.
<!-- /validacao:FND-09A -->
