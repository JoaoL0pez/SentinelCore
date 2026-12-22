# Evidências técnicas — autenticação local

## Escopo
- Token RNG de 32 bytes, comparação exata e formato validado, sem token em query ou console. Fragmento removido pela UI. Ping autenticado e downloads por cabeçalho. Loopback, Host e Origin verificados; cancelar exige POST.
- Testes previstos: 25 verificações numeradas em PowerShell 5.1, 6 testes HTTP no mock e 1 teste de regressão do validador, mais a suíte anterior. Não executar manutenção.

## Limites e aceite
- Testes reais no Windows e interface ainda pendentes. O token permanece no argumento da elevação e inicialmente no lançamento do navegador. Expiração, validação de corpos e métodos, ACL, adulteração e concorrência ainda pendentes.
- FND-03E adiada por decisão expressa do mantenedor em 30/11/2026, sem homologação de rollback real. Retomar em estação de laboratório/reserva isolada com recuperação comprovada e autorização.

<!-- validacao:FND-04A -->
## Validacao registrada — FND-04A

**Data:** 2026-11-30  
**Estado:** Validação técnica aprovada no Windows; homologação de autenticação em mock e servidor real confirmada pelo mantenedor, sem remediação; evidência pré-commit  
**Branch e base antes do commit:** feature/fnd-04a-autenticacao / 56a618276eb3cdc24cf2246b806fbfd447bb674e  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Fontes: relatório validacao.json de 2026-11-30T18:36:49.450942+00:00 e contexto de 2026-11-30T18:36:49.904014+00:00, fornecidos pelo mantenedor; checklist funcional de 15 itens explicitamente confirmado na conversa.
- Quinze etapas técnicas aprovadas com saída 0: build (3.093 linhas), PSCheck, Windows PowerShell 5.1, parser oficial, dez suítes PowerShell e Python. 183 verificações PowerShell e 59 testes Python (32,201 s), total 242. FND-04A: 25/25 PASS numerados sem lacunas; stderr vazio.
- Autenticação simulada: credenciais aleatórias independentes, formato, comparação exata e sensível a maiúsculas, ausência/multiplicidade de cabeçalhos, rejeição de query, loopback, Host e Origin; shell estático público sem credenciais, ping autenticado, bloqueio de arquivos e ações não autenticadas, cancelamento GET sem mutação e leitura autenticada.
- Homologação mock (5/5): início do servidor, abertura via endereço fornecido, remoção do token da barra de endereço, navegação e download HTML.
- Homologação servidor real (10/10): início pelo BAT, elevação, abertura automática do navegador, remoção do token da barra de endereço, ausência do token no terminal do servidor, diagnóstico de leitura, download HTML, bloqueio de acesso direto à API sem token, bloqueio da página após F5, encerramento e nova abertura pelo BAT. Resultados declarados pelo mantenedor, sem captura de credenciais.
- F5 perde a credencial em memória da página, não comprova revogação nem expiração no servidor. O diagnóstico pode criar relatórios e histórico; não foi autorizada remediação.
- Branch feature/fnd-04a-autenticacao; HEAD pré-commit 56a618276eb3cdc24cf2246b806fbfd447bb674e; 18 entradas alteradas no contexto. FND-03D reconhecida no merge 56a6182 (implementação c0c1fa6).
- SHA-256 técnico: 31858be8f994bdb47b2a130192fa00c4f16a5414146ed18b234c7a21521d117c; StationCare.ps1: 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532. Contexto posterior ao relatório confirma impressões digitais iguais. Entradas antes/depois iguais: a412c8f1140d667ae168643761fb21e20b40b33d44a4ef637149c1e43b5f9a72.
- Bypass restrito ao processo, conforme relatório. Campo homologacao_funcional do relatório automático permanece nao executada; a confirmação funcional posterior está registrada separadamente neste manifesto. Não equivale a teste dinâmico completo de segurança.

**Pendencias e limites:**

- FND-04A ainda não integrada à main no momento do registro; confirmar após merge.
- FND-04B: expiração por inatividade real, limite absoluto, revogação e encerramento seguro; polling não deve manter sessão viva indefinidamente. F5 não revoga o token no servidor.
- Token ainda transita no argumento do processo elevado e no lançamento do navegador; não há garantia contra leitura por processos locais ou histórico/sincronização. Não registrar segredos.
- FND-04C a E: validar métodos/corpos/parâmetros, permissões NTFS, arquivos e reparse points, segurança dinâmica e regressões; concorrência entre processos pendente na FND-05.
- FND-03E adiada por decisão do mantenedor; retomar em estação reserva isolada com recuperação comprovada, backup externo e autorização. Não executar rollback ou manutenção em produção.
- Guia técnico ainda contém orientações antigas de recuperação do endereço pelo terminal e 30 min sem uso; revisar sem afirmar expiração homologada. Correção exclusivamente documental não invalida os testes técnicos.
- FND-05 a FND-10, DOC-04, licença/autorização e disponibilidade do nome pendentes; nenhuma release oficial.

**Proxima acao:** Revisar o registro da FND-04A, corrigir instruções desatualizadas do guia do técnico, efetuar commit e merge e confirmar integração pelo Git. Em seguida iniciar FND-04B (expiração e gerenciamento de sessões), consultando AGENTS.md e fontes atuais. FND-03E adiada; FND-04C a E, FND-05 a FND-10 e DOC-04 pendentes.
<!-- /validacao:FND-04A -->
