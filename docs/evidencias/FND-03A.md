# Evidências técnicas — persistência de backup de registro

## Escopo
- Validação estrutural do JSON legado, ausência distinta de erro e publicação do candidato verificado no mesmo diretório.
- Testes com arquivos temporários e fixture de registro; nenhuma alteração no registro real ou em plano de energia.
- Critério: candidato inválido ou publicação bloqueada não substitui backup válido; arquivo inválido não é tratado como vazio; mutação por Set-RegSeguro não prossegue quando a leitura/gravação falha.

## Limites e aceite
- Parser e testes Windows dependem de execução pelo mantenedor.
- Não abrange recuperação após perda de energia, concorrência entre instâncias, autenticação de conteúdo, tipos completos, SID, plano de energia ou restauração real.
- FND-03 permanece em andamento; homologação de rollback em VM é etapa posterior.

<!-- validacao:FND-03A -->
## Validacao registrada — FND-03A

**Data:** 2026-11-30  
**Estado:** Validação técnica aprovada no Windows; testes de arquivos temporários e registro simulado; evidência pré-commit  
**Branch e base antes do commit:** feature/fnd-03a-backup / 92cb75c30fdea4fe00646107d8034b2d164f0d08  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Fontes: validacao.json de 2026-11-30T17:05:50.356288+00:00 e CONTEXTO_IA.md de 2026-11-30T17:06:23.438796+00:00 fornecidos pelo mantenedor.
- Onze etapas técnicas aprovadas com código de saída 0: build (2.747 linhas), PSCheck, Windows PowerShell 5.1, parser oficial, seis suítes PowerShell e testes Python.
- FND-02A: 8/8; FND-02B1: 12/12; FND-02B2: 14/14; FND-02B3: 16/16; FND-02B4: 18/18; FND-03A: 18/18; Python: 48/48 em 29,172 segundos. Total: 134 testes unitários (86 PowerShell e 48 Python).
- FND-03A: ausência distinta de arquivo inválido; primeira publicação verificada; substituição preservando entradas anteriores; snapshot desatualizado e duplicidades rejeitados; candidatos rejeitados preservam arquivo anterior; arquivo bloqueado impede substituição.
- Falha de gravação bloqueia mutação simulada de registro; falha de publicação preserva original e remove candidato; arquivo vazio, JSON não array, campos ausentes, backup aninhado e entrada nula rejeitados; backup corrompido impede chamadas de registro e é preservado; array vazio válido e preferência de erros preservada.
- Branch feature/fnd-03a-backup; HEAD pré-commit 92cb75c30fdea4fe00646107d8034b2d164f0d08. Contexto reconhece FND-02B4 no merge 92cb75c, implementação e036223.
- SHA-256 técnico correspondente: 583db3f7120c4735f6bf637b664d4600bcc1f8ff1376daaca828f1b18e8e2af4. SHA-256 do StationCare.ps1: 4fa1d08d59ae1807c7f8f2467c1db1065d1f58d0607641783e21211f526951ec.
- Impressão digital das entradas antes/depois igual: 5aba0003678c0c941c5c2aa5e04f401632566779b2176e6bef9b7bba707a0842. Build acrescentou StationCare.ps1 à lista de alterações esperadas; contexto reporta dez entradas alteradas.
- Bypass restrito ao processo indicado no relatório. Homologação funcional não executada; aceite desta entrega restrito à validação técnica. Não houve teste real de alteração ou restauração do registro.

**Pendencias e limites:**

- Integração da FND-03A à main ainda não confirmada; registro pré-commit.
- Escopo limitado à persistência de backup de registro e bloqueio simulado pelo Set-RegSeguro. Não comprova proteção de todas as operações, resistência a perda de energia, concorrência entre instâncias ou autenticidade do conteúdo.
- FND-03B: proteção das demais operações, incluindo plano de energia; FND-03C: tipos de registro e SID; FND-03D: restauração e falhas parciais; FND-03E: homologação controlada de backup e rollback.
- FND-02B4 já integrada conforme Git; a linha histórica FND-02 no roadmap ainda menciona integração pendente e deve ser reconciliada em revisão documental posterior. Remediação real permanece pendente.
- FND-04 a FND-10, homologação em domínio, licença/autorização, disponibilidade do nome, avisos Problems, DOC-04, integração automática do relatório ao manifesto e gravação documental transacional pendentes.

**Proxima acao:** Revisar o registro da FND-03A, efetuar commit e merge e confirmar integração pelo Git. Em seguida iniciar FND-03B (proteção das operações de alteração), consultando AGENTS.md e os fontes atuais; FND-03C a E, FND-04 a FND-10 e DOC-04 permanecem pendentes.
<!-- /validacao:FND-03A -->
