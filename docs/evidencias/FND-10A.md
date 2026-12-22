# FND-10A — Identidade exibida e compatibilidade

Escopo: identidade de exibição do motor e UI legados, títulos de BAT, documentação e três testes Python. Desktop atual inalterado; fixture histórica adaptada. Nomes físicos, versão 2.0.0, parâmetros, caminhos de dados, esquemas, rótulos operacionais e créditos preservados. Ver `docs/IDENTIDADE_COMPATIBILIDADE.md`.

Critérios: build e conferência de bytes, parser oficial e regressão completa no Windows, título/marca do mock com dados fictícios, regressão desktop sem UAC, presença do mapa e preservação de AUTHORS. Não executar motor elevado para validar identidade.

Pendências: homologação Windows, migração física, licença/marca, assinatura/publicação, VM e CI. Nenhuma nova autorização administrativa.

<!-- validacao:FND-10A -->
## Validacao registrada — FND-10A

**Data:** 2026-12-03\
**Estado:** Validação técnica Windows aprovada e checklist de regressão desktop, mock legado e documentação 11/11 confirmado pelo mantenedor; evidência pré-commit\
**Branch e base antes do commit:** feature/fnd-10a-identidade / 3ac86c710cf5555f8914b0d28a91c162d7b479ef\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório integral validacao.json de 2026-12-03T19:20:27.119426+00:00: 713 testes (325 PowerShell, 195 Python e 193 C#), 30 etapas aprovadas, compilação sem erros ou avisos.
- SHA-256 técnico: 882318da288b3f9dfee73f4c7d6413f47969beed2f47f29c93341caef34b382a; entradas antes/depois iguais: 135978b514b060b0ac9dfa9dda47e4fb72ece8fee18afc2eea0c48da99905a78.
- SHA-256 StationCare.ps1: 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; executável desktop habitual: 96a8310c0aac58133b7ffea1022a26f206cfe3d40bd283c3dc708b223efff113; pacote desktop habitual: 8aae3b3377f77b3cf4bc3b593d0c5fff68f8189b200dc76306b8646021011d82. Motor atualizado conforme esperado; executável e pacote habitual coincidem com a validação anterior da branch sem patch.
- 195 testes Python em 80,742 s, OK. Quinze arquivos alterados ou novos conforme escopo; Git antes/depois idêntico. Bypass restrito ao processo conforme relatório.
- Relatórios anteriores da branch sem alterações não comprovaram a FND-10A; após nova aplicação, o relatório atual registra os 15 arquivos e três testes adicionais. Causa da aplicação anterior não confirmada.
- Etapa build_reproducibility aprovada (BUILD_CHECK_OK), parser oficial PowerShell 5.1 e regressões aprovados.
- Etapa desktop_reproducibility aprovada (DESKTOP_REPRO_OK), SDK 10.0.404, SHA-256 comum dos dois builds temporários nesta validação: c4c2285f54d0fddec367d6aed830671d88ea8737cee90d9902622aef4916845b. Não se afirma igualdade com o pacote habitual nem com execuções anteriores.
- Identidade exibida alinhada em fontes e artefatos gerados; nomes físicos StationCare, versão 2.0.0, parâmetros, caminhos de dados, esquemas e rótulos operacionais herdados preservados. Mapa em docs/IDENTIDADE_COMPATIBILIDADE.md.
- Checklist declarado pelo mantenedor em 03/12/2026, separado do relatório técnico; não comprova execução real do motor legado ou operações administrativas.
- Homologação 01/11: Desktop inicia sem solicitar UAC.
- Homologação 02/11: Dashboard e as 14 regras de diagnóstico funcionam.
- Homologação 03/11: Inventários e diagnósticos complementares funcionam.
- Homologação 04/11: Exportação HTML e JSON funciona normalmente.
- Homologação 05/11: Laboratório permanece exclusivamente simulado.
- Homologação 06/11: Operações administrativas reais permanecem indisponíveis.
- Homologação 07/11: Fechamento e reabertura funcionam normalmente.
- Homologação 08/11: Painel legado simulado apresenta o nome SentinelCore.
- Homologação 09/11: Título da aba do navegador apresenta SentinelCore.
- Homologação 10/11: Documento docs/IDENTIDADE_COMPATIBILIDADE.md disponível.
- Homologação 11/11: Créditos originais em AUTHORS.md preservados.

**Pendencias e limites:**

- Integração FND-10A à main e conferência integral do vínculo ao relatório no Windows pendentes; revisar diff e integridade pós-merge.
- Migração física ainda não executada: inventariar consumidores externos, definir transição e reversão, avaliar em ambiente autorizado e recuperável antes de alterar nomes ou lançadores.
- Licença original, titularidade, disponibilidade de marca, assinatura e autorização de publicação não confirmadas. Nenhuma release ou redistribuição autorizada.
- Homologação do painel limitada ao mock; BATs e motor elevado não executados para validar identidade. Não se afirma verificação visual dos novos relatórios HTML legados ou títulos do console/BAT em execução.
- Reprodutibilidade desktop limitada às duas compilações no mesmo ambiente e caminho temporário; não implica igualdade entre computadores ou execuções anteriores.
- Impressão digital conjunta da base reconstruída localmente diverge da cópia Windows; SHA-256 do motor coincide.
- Execução VM-01 a VM-13, CI, FND-03E, persistência nativa, paridade e demais gates de segurança permanecem pendentes. Nenhuma remediação real habilitada.

**Proxima acao:** Conferir prévia e aplicação do registrador vinculado ao relatório integral, revisar diff, integrar FND-10A à main e conferir contexto pós-merge. Avaliar FND-10B: inventário de referências e estratégia de transição dos nomes físicos, sem renomear ou criar lançadores até revisão e aceite específicos. Preservar créditos, contratos e gates de licença, marca e publicação; VM e CI pendentes; sem remediações reais.
<!-- /validacao:FND-10A -->
