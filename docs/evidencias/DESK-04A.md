# Evidências — arquitetura de segurança

Base bb7120b; branch feature/desk-04a-arquitetura-seguranca. ADR-0007 e documentação; somente ferramentas de continuidade alteradas. Nenhum teste de IPC ou remediação real nesta etapa.

## Roteiro de revisão documental
1. Confirmar Desktop normal, Core reutilizável, Service de leitura e Broker temporário separados.
2. Confirmar identidade mútua, ACL, rejeição remota, isolamento de sessão e bloqueio de comandos arbitrários.
3. Confirmar autorização por operação, identidade efetiva/HKCU, replay, cancelamento, auditoria e proteção dos arquivos.
4. Confirmar gates DESK-04B a E, Foundation e SVC/SEC; nenhuma permissão real nesta etapa.
5. Conferir que 14 regras e comportamento de leitura continuam disponíveis após regressão Windows.

## Limites e aceite
Revisão documental não é homologação de segurança dinâmica. Testes Windows e revisão do mantenedor pendentes. SAC ativado e remediações reais continuam pendentes.

<!-- validacao:DESK-04A -->
## Validacao registrada — DESK-04A

**Data:** 2026-12-01  
**Estado:** Validação técnica aprovada, revisão documental aceita e regressão funcional breve confirmada (5/5 critérios); evidência pré-commit  
**Branch e base antes do commit:** feature/desk-04a-arquitetura-seguranca / bb7120b41c75a7b3163c15b697a368318fde7277  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Validação UTC 2026-12-01T14:13:01.503479+00:00: 18/18 etapas aprovadas; 326 testes (191 PowerShell, 85 Python e 50 C#); build PowerShell 3093 linhas, PSCheck, PS5.1 e parser aprovados; compilação desktop com 0 erros e 0 avisos.
- SHA-256 técnico b7b4553cc96824b5251170f2d486c99f95ba7fce18369a0ac724b6c6a3e031b8; entradas antes/depois 2b31ebc854bd306deb6aeed85a692591bf94b138b672623d4bdd2e5b9c95f13b; contexto UTC 2026-12-01T14:13:02.033043+00:00 confirma branch, HEAD e impressões digitais. Cópia reconstruída corresponde aos hashes técnico e de entradas.
- SHA-256 StationCare.ps1 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável 8b6081a812194510c573d38d34bf18607a9e08988ca4b3b7deec1096bfde02db; pacote desktop c579733a439481b9ca7de168b635e9f943531fc307363375e41746163d5f4ccd. Hashes registrados no relatório Windows; não comprovam assinatura ou confiança.
- Revisão 1/5 confirmada: mantenedor concorda com a separação entre Desktop, Core, Service e Broker.
- Revisão 2/5 confirmada: mantenedor concorda com autenticação mútua, ACLs, isolamento de sessão e bloqueio de comandos arbitrários.
- Revisão 3/5 confirmada: mantenedor concorda com autorização, auditoria, cancelamento e proteção dos dados.
- Revisão 4/5 confirmada: mantenedor concorda com as etapas de segurança e restrições do roadmap.
- Revisão 5/5 confirmada: aplicativo abre normalmente e mantém as 14 regras anteriores. Trata-se de regressão funcional breve, não de nova homologação integral ou dinâmica de segurança.
- ADR-0007 e índice atualizados para refletir aceite documental; estado da tarefa-pai atualizado. Nenhum código de execução alterado; mudanças técnicas restritas ao gerador de contexto e teste correspondente.

**Pendencias e limites:**

- Confirmar integração à main; DESK-04A não encerra DESK-04. DESK-04B a E ainda pendentes; contrato, transporte, identidade e autorização não homologados dinamicamente.
- Sem serviço Windows, broker, IPC real, ações privilegiadas ou remediações reais. Validar APIs, identidade, ACL, bootstrap e testes negativos antes de habilitar transporte ou operações.
- FND-03E adiada; backup e rollback reais pendentes em estação reserva isolada e autorizada. Testes ativos de rede, diagnóstico avançado, histórico e índice global pendentes.
- SVC e SEC planejados; Smart App Control ativado, assinatura, WDAC/AppLocker, licença/autorização, nome e elegibilidade SignPath pendentes. Não exigir desativação de controles; manter projeto privado e sem release oficial.

**Proxima acao:** Registrar DESK-04A, revisar diff, realizar commit/merge e confirmar integração pelo Git. DESK-04B: contrato versionado e framing em memória, mensagens tipadas, limites e testes negativos; somente leitura simulada, sem transporte real. DESK-04C a E, SVC, SEC e demais gates Foundation permanecem pendentes.
<!-- /validacao:DESK-04A -->
