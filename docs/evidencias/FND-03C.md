# Evidencias tecnicas - identidade e tipos de registro

## Escopo
- Base informada pelo mantenedor: main `2d06fd0acde2213cb06b959e93c487b3c9ae6b7e`; script anterior SHA-256 `838379d96925801d9cf569d5f51ed01f714502f261f2134ea4d4674e49a94808`.
- Novas entradas schema 2 com SID explicito e tipos validados; bloqueio de HKCU legado e ExpandString legado.
- Criterio conservador: token e proprietario do shell na mesma sessao, hive carregado; sem redirecionamento automatico. Preflight de restauracao; falha de registro mantem backup.

## Limites e aceite
- `tests/FND-03C.ps1`: 34 verificacoes simuladas; nenhuma mutacao real de registro. Suite anterior de persistencia usa fixtures HKLM para isolar o mecanismo de arquivo.
- Aprovacao Windows depende do relatorio do validador e do registro posterior. Nao autoriza manutencao, restauracao, teste de dominio ou publicacao.
- FND-03D trata rollback integral, plano de energia, verificacao de estado e resultados parciais; FND-03E verifica em VM. Concorrencia e autenticacao dos arquivos permanecem pendentes.

<!-- validacao:FND-03C -->
## Validacao registrada — FND-03C

**Data:** 2026-11-30  
**Estado:** Validação técnica aprovada no Windows; testes simulados de registro e identidade; evidência pré-commit  
**Branch e base antes do commit:** feature/fnd-03c-registro / 2d06fd0acde2213cb06b959e93c487b3c9ae6b7e  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Fontes: validacao.json de 2026-11-30T17:31:02.927095+00:00 e CONTEXTO_IA.md de 2026-11-30T18:00:30.572869+00:00 fornecidos pelo mantenedor.
- Treze etapas técnicas aprovadas com código de saída 0: build (2.929 linhas), PSCheck, Windows PowerShell 5.1, parser oficial, oito suítes PowerShell e testes Python.
- FND-02A: 8/8; FND-02B1: 12/12; FND-02B2: 14/14; FND-02B3: 16/16; FND-02B4: 18/18; FND-03A: 18/18; FND-03B: 16/16; FND-03C: 34/34; Python: 48/48 em 28,518 segundos. Total: 184 testes unitários (136 PowerShell e 48 Python).
- FND-03C: identidade interativa coincidente aceita; administrador alternativo, sessão zero, shell ausente ou ambíguo e hive de outro usuário rejeitados; HKCU resolvido para SID explícito; caminho de máquina independente do shell; caminhos relativos e nomes com wildcard rejeitados.
- Tipos: bits altos de DWORD e QWORD preservados; Binary inclusive vazio e MultiString preservados sem achatamento; ExpandString preservada literalmente em JSON; valores numéricos em texto, bytes inválidos e MultiString inválido rejeitados; Binary e MultiString sobrevivem à serialização JSON.
- Schema 2 exige identidade explícita de usuário. Backup HKCU legado e ExpandString legado bloqueados; backup legado ambíguo impede mutação e restauração em preflight. Mudança de identidade antes da escrita e restauração com outro SID bloqueadas nos cenários simulados. Primeira entrada de backup preservada em escritas repetidas; preferência do chamador preservada.
- Branch feature/fnd-03c-registro; HEAD pré-commit 2d06fd0acde2213cb06b959e93c487b3c9ae6b7e. Contexto reconhece FND-03B no merge 2d06fd0, implementação 4391856.
- SHA-256 técnico correspondente: 34210009d51dc4f7c6622a9cc592dd57ca8a2a4f2d046cfbe04720c33ed8b344. SHA-256 do StationCare.ps1: a965bd9a54c86245a9fe5019f46aedce350d79e9fd7cf91458b52ef2614caa1c.
- Impressão digital das entradas antes/depois igual: 16e43c39164752af27684ee4e8d3fb4f15b6c70bc2d4698d23a8959c6784828f. Contexto reporta 14 entradas alteradas; relatório de testes anterior ao contexto, com impressões digitais coincidentes.
- Bypass restrito ao processo indicado no relatório. Homologação funcional não executada; aceite restrito à validação técnica. Nenhuma mutação real de registro comprovada.

**Pendencias e limites:**

- Integração da FND-03C à main ainda não confirmada; registro pré-commit.
- Identidade baseada no proprietário do Explorer na sessão do processo e hive carregado, sem redirecionamento automático. Homologação real em domínio, RDP, shells alternativos e execução elevada com credenciais distintas pendente.
- Backups legados ambíguos devem ser preservados sem inferir SID ou tipo; backups com diferentes SIDs podem bloquear a restauração integral. FND-03D deve tratar preflight, falhas parciais, preservação de pendências, plano de energia e confirmação do estado restaurado.
- FND-03E: homologação controlada de backup e rollback em VM; não autoriza manutenção real ou restauração em produção. Concorrência entre processos, autenticidade e permissões dos backups continuam pendentes.
- FND-02B4 já integrada conforme Git; linha histórica FND-02 no roadmap ainda menciona integração pendente e requer reconciliação documental.
- FND-04 a FND-10, licença/autorização, disponibilidade do nome, avisos Problems, DOC-04, integração automática do relatório ao manifesto e gravação documental transacional pendentes.

**Proxima acao:** Revisar o registro da FND-03C, efetuar commit e merge e confirmar integração pelo Git. Em seguida iniciar FND-03D (restauração segura e resultados parciais), consultando AGENTS.md e os fontes atuais; FND-03E, FND-04 a FND-10 e DOC-04 permanecem pendentes.
<!-- /validacao:FND-03C -->
