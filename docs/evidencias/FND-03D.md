# Evidencias tecnicas - restauracao verificada

## Escopo
- Base informada: `9e6c8ed26d3dab36c738243b6c24c50b6ba28267`; script anterior SHA-256 `a965bd9a54c86245a9fe5019f46aedce350d79e9fd7cf91458b52ef2614caa1c`.
- Verificacao pos-acao de registro e plano; backup pendente mantido e resultado parcial quando aplicavel. Arquivos completos arquivados sem sobrescrita.
- `tests/FND-03D.ps1`: 22 verificacoes com arquivos temporarios e mocks; nenhuma mutacao real do Windows.

## Limites e aceite
- Validacao PowerShell 5.1 e registro das evidencias dependem do mantenedor. Teste da interface em mock nao e homologacao funcional de rollback.
- Preflight global conservador; nao migra backups ambiguos nem resolve multiplos SIDs. Conciliacao nao e transacao com o Windows, nem protecao contra adulteracao ou concorrencia. Chaves vazias e acoes irreversiveis nao sao revertidas.
- FND-03E: homologacao autorizada em VM descartavel com snapshot. Nao executar Desfazer ou manutencao real em producao.

## Conferencia complementar de saida
- Relatorio tecnico e execucao isolada exibiram resumo de 22 aprovacoes, mas apenas 12 linhas PASS. Causa nao comprovada; nao registrar aceite definitivo ate nova validacao.
- Ajuste restrito ao teste e ao validador: lista de nomes unicos, saida numerada de 01/22 a 22/22, contagem real e rejeicao de saida incompleta, duplicada, fora de ordem ou stderr. Nenhuma alteracao em src/; a homologacao visual simulada ja confirmada permanece evidência separada.

- Nova execucao em 30/11/2026, 18:19:04 UTC: FND-03D rejeitada (saida 1, GUID de plano de energia invalido); 52 testes Python e demais etapas aprovados. Inspecao do teste identificou colisao entre `$script:original` (GUID ficticio) e `$original` (texto JSON), no mesmo escopo. Nomes separados e validacao antecipada da fixture; falhas agora incluem quantidade de assercoes concluidas e posicao. Nenhuma alteracao no produto ou flexibilizacao da validacao de GUID. Nova execucao PowerShell 5.1 pendente.

<!-- validacao:FND-03D -->
## Validacao registrada — FND-03D

**Data:** 2026-11-30  
**Estado:** Validação técnica aprovada no Windows e homologação visual simulada confirmada; evidência pré-commit  
**Branch e base antes do commit:** feature/fnd-03d-restauracao / 9e6c8ed26d3dab36c738243b6c24c50b6ba28267  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Fontes: validacao.json de 2026-11-30T18:21:59.685070+00:00 e CONTEXTO_IA.md de 2026-11-30T18:24:07.590992+00:00 fornecidos pelo mantenedor, além da confirmação explícita dos 12 itens do checklist visual em mock.
- Catorze etapas técnicas aprovadas com código de saída 0: build (3.027 linhas), PSCheck, Windows PowerShell 5.1, parser oficial, nove suítes PowerShell e testes Python.
- FND-02A: 8/8; FND-02B1: 12/12; FND-02B2: 14/14; FND-02B3: 16/16; FND-02B4: 18/18; FND-03A: 18/18; FND-03B: 16/16; FND-03C: 34/34; FND-03D: 22/22; Python: 52/52 em 34,169 segundos. Total: 210 (158 PowerShell e 52 Python).
- A execução inicial informava 22 aprovações com apenas 12 linhas PASS; execução isolada reproduziu a divergência. Patch de conferência introduziu numeração, verificação de unicidade, ordem, quantidade e stderr, mais quatro testes Python. A execução de 18:19:04 UTC falhou com GUID de plano de energia inválido; inspeção identificou colisão de variáveis da fixture. Patch corretivo separou nomes e validou GUID de teste, sem alterar o produto. Nova execução contém 22 mensagens PASS distintas, numeradas de 01/22 a 22/22, e stderr vazio.
- FND-03D: restauração completa e parcial, valores e tipos originais, ausência original, idempotência, arrays e comparação sensível a maiúsculas, pendências preservadas e nova tentativa aprovados em simulação. Falha de energia, ativação não confirmada, plano já ativo, backup inválido, falha na publicação de pendências, falha no arquivamento e resultado inválido também testados.
- Homologação visual simulada: 12/12 itens confirmados pelo mantenedor — início do servidor mock, abertura da interface, página Backups e desfazer, backup fictício de registro e energia, confirmação, conclusão, mensagem parcial, resultados individuais de sucesso e falha, remoção da pendência de registro e preservação da pendência de energia. Não houve restauração real.
- Branch feature/fnd-03d-restauracao; HEAD pré-commit 9e6c8ed26d3dab36c738243b6c24c50b6ba28267; contexto reconhece FND-03C no merge 9e6c8ed, implementação 9ffd72f.
- SHA-256 técnico correspondente: c8ac820f9734ce9b5259e087db6f2e77e7465e68d395806fe8c870931c8003d7. SHA-256 do StationCare.ps1: e1840eacbaa516770cf2c76162e53aa4d4bcaa49596491c749e7c3102b90820b; igual ao da validação anterior à correção dos testes, preservando o produto homologado em mock.
- Impressão digital das entradas antes/depois igual: 3a0e52a7ee76f7e99cd2a4ce37b32c915b973f445002090579ebc0c59fe76c9f. Contexto posterior ao relatório, com 13 entradas alteradas e hashes correspondentes.
- Bypass restrito ao processo indicado no relatório. Homologação funcional real não executada; aceite restrito aos testes automatizados e interface em mock.

**Pendencias e limites:**

- Integração da FND-03D à main ainda não confirmada; registro pré-commit.
- FND-03E: homologação controlada de backup e rollback em VM descartável, isolada, com snapshot e autorização explícita. Não executar manutenção ou restauração em produção.
- Preflight conservador: backups ambíguos ou SIDs incompatíveis podem bloquear restauração integral; não migra backups legados ambíguos. Domínio, RDP e shells alternativos ainda não homologados.
- Conciliação de backup não é transação com o Windows; concorrência entre processos, autenticidade e permissões dos backups pendentes. Chaves vazias e operações irreversíveis não são restauradas.
- FND-02B4 integrada conforme Git; linha histórica FND-02 no roadmap ainda menciona integração pendente e requer reconciliação documental.
- FND-04 a FND-10, licença/autorização, disponibilidade do nome, avisos Problems, DOC-04, integração automática do relatório ao manifesto e gravação documental transacional pendentes.

**Proxima acao:** Revisar o registro da FND-03D, efetuar commit e merge e confirmar integração pelo Git. Em seguida preparar FND-03E (homologação controlada de backup e rollback em VM descartável com snapshot), consultando AGENTS.md e os fontes atuais; FND-04 a FND-10 e DOC-04 permanecem pendentes.
<!-- /validacao:FND-03D -->
