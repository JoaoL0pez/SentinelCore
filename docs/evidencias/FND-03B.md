# Evidências técnicas — proteção das alterações de configuração

## Escopo
- Backup do plano de energia no formato GUID legado, publicado sem sobrescrever o original, verificado antes do comando e confirmado por leitura do plano ativo depois.
- Ambos os caminhos de alteração de plano usam Set-PlanoSeguro; sem duplicação automática; criação de ponto de restauração não habilita proteção implicitamente.
- Testes de arquivos temporários e executor nativo simulado. Nenhum comando real de energia ou registro.

## Limites e aceite
- Parser e testes PowerShell 5.1 dependem do mantenedor. Falhas interrompem o caminho; alterações anteriores podem permanecer.
- Não abrange restauração real, SID, tipos de registro, concorrência, autenticação de backup, ações irreversíveis nem política corporativa de energia. Homologação de rollback em VM pendente.

<!-- validacao:FND-03B -->
## Validacao registrada — FND-03B

**Data:** 2026-11-30  
**Estado:** Validação técnica aprovada no Windows; arquivos temporários e comandos simulados; evidência pré-commit  
**Branch e base antes do commit:** feature/fnd-03b-protecao / b660538a299b968f98c0656d976a573f0875da5a  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Fontes: validacao.json de 2026-11-30T17:15:14.178130+00:00 e CONTEXTO_IA.md de 2026-11-30T17:15:18.280574+00:00 fornecidos pelo mantenedor.
- Doze etapas técnicas aprovadas com código de saída 0: build (2.805 linhas), PSCheck, Windows PowerShell 5.1, parser oficial, sete suítes PowerShell e testes Python.
- FND-02A: 8/8; FND-02B1: 12/12; FND-02B2: 14/14; FND-02B3: 16/16; FND-02B4: 18/18; FND-03A: 18/18; FND-03B: 16/16; Python: 48/48 em 37,051 segundos. Total: 150 testes unitários (102 PowerShell e 48 Python).
- FND-03B: ausência de backup diferenciada; primeira gravação antes da alteração verificada; original preservado em alteração posterior; plano já ativo não gera alteração nem backup; alvo inválido rejeitado; backup inválido bloqueia operação e é preservado.
- Falha de consulta, GUID ambíguo, snapshot desatualizado, backup bloqueado e mudança do plano antes da alteração impedem o prosseguimento nos cenários testados. Falha no comando nativo reportada, backup mantido, ativação não confirmada rejeitada. Ambos os caminhos de alteração bloqueiam mudança insegura e checkpoint respeita a política no teste.
- Branch feature/fnd-03b-protecao; HEAD pré-commit b660538a299b968f98c0656d976a573f0875da5a. Contexto reconhece FND-03A no merge b660538, implementação be934c2.
- SHA-256 técnico correspondente: f6f2965f3f3d886407177a7e1dcadc3bd0b927cd3ec4d5972e31cfbac0b31d35. SHA-256 do StationCare.ps1: 838379d96925801d9cf569d5f51ed01f714502f261f2134ea4d4674e49a94808.
- Impressão digital das entradas antes/depois igual: d6f425f429ed37b38b1796ff6192f6162131cc6dcfd809bf7933d1641b260836. Build acrescentou StationCare.ps1 às alterações; contexto reporta 13 entradas alteradas.
- Bypass restrito ao processo indicado no relatório. Homologação funcional não executada; aceite restrito à validação técnica. Não houve teste real de alteração ou restauração do plano de energia.

**Pendencias e limites:**

- Integração da FND-03B à main ainda não confirmada; registro pré-commit.
- Escopo limitado ao plano de energia e ao comportamento do checkpoint nos cenários testados. Não comprova proteção universal das operações, concorrência entre processos, autenticidade de backup ou recuperação após perda de energia. Uma falha pode deixar alterações anteriores realizadas.
- FND-03C: preservar tipos de registro e SID correto; FND-03D: restauração segura e falhas parciais; FND-03E: homologação controlada em VM de backup e rollback. Operações irreversíveis, política corporativa de energia e remediações reais permanecem fora do aceite.
- FND-02B4 já integrada conforme Git; linha histórica FND-02 no roadmap ainda menciona integração pendente e requer reconciliação documental.
- FND-04 a FND-10, homologação em domínio, licença/autorização, disponibilidade do nome, avisos Problems, DOC-04, integração automática do relatório ao manifesto e gravação documental transacional pendentes.

**Proxima acao:** Revisar o registro da FND-03B, efetuar commit e merge e confirmar integração pelo Git. Em seguida iniciar FND-03C (tipos de registro e SID do usuário), consultando AGENTS.md e os fontes atuais; FND-03D e E, FND-04 a FND-10 e DOC-04 permanecem pendentes.
<!-- /validacao:FND-03B -->
