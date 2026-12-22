# DESK-04C2A — Transporte Windows de laboratório

Base c73c21f; C1 integrada com 352 testes e sete critérios aceitos. Escopo: transporte real descartável no próprio processo de testes, documentação e ferramentas de contexto/validação. Aguardando compilação e testes Windows, revisão do mantenedor e regressão de interface.

## Critérios previstos
- Dez novos testes C# reais do pipe em sessão Windows não elevada, com token de logon, colisão, direitos de escrita, PIDs, framing, desconexão e cancelamento. Três testes Python adicionais de ledger, contexto e isolamento.
- Validação técnica consolidada exige 18 etapas, 191 PowerShell, 94 Python e 80 C#; valores são metas, não resultados.
- Revisão de docs/TRANSPORTE_IPC_LAB.md; abrir Desktop sem elevação, preservar 14 regras e fechar sem erros.

## Limites e aceite
Nenhum serviço, broker, IPC de produção ou remediação. A DACL e modo de rejeição remota são configurados, mas a prova de acesso por outro usuário, sessão ou computador e identidade de processos distintos permanece em C2B. Falha de teste não permite relaxar controles. Sem homologação real até evidência Windows.

<!-- validacao:DESK-04C2A -->
## Validacao registrada — DESK-04C2A

**Data:** 2026-12-01  
**Estado:** Validação técnica aprovada e revisão documental e regressão funcional confirmadas (7/7 critérios); evidência pré-commit  
**Branch e base antes do commit:** feature/desk-04c2a-transporte-ipc / c73c21f5ea4571508ff9832dd00417d3a8e2e90b  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Validação UTC 2026-12-01T16:45:53.694860+00:00: 18/18 etapas aprovadas; 365 testes (191 PowerShell, 94 Python, 80 C#); build PowerShell 3093 linhas, PSCheck, PS5.1 e parser aprovados; compilação desktop com 0 erros e 0 avisos.
- SHA-256 técnico 93984b9c4740711b08c0587c895a74166fc4f863d329e32df9678dfe30af9cf4; entradas antes/depois 94b5da65da80280bf90f6a04ecd5b98757d174138e4d2612b2c5c312ef042543; contexto UTC 2026-12-01T16:45:59.471060+00:00 confirma branch, HEAD e impressão digital. Cópia reconstruída corresponde exatamente aos dois hashes.
- SHA-256 StationCare.ps1 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável da7e2dd4ae7c3153630143c663378d1b52d9b3bc071292627fe8347e323d6c48; pacote desktop 62cbc8efd0d0303b23d0d392b7bdc0fd9f83138fbdd5b7dd6419d2d2c89f1015. Hashes do executável e pacote declarados no relatório Windows, não comprovam assinatura ou confiança.
- Dez novos testes C# aprovados: token real não elevado com sessão não zero e SID de logon; colisão da primeira instância; negação de GENERIC_WRITE; handles locais e PIDs; round-trip simulado por pipe real; comprimento excessivo; truncamento após desconexão; correlação incorreta; cancelamento de conexão e leitura. Três novos testes Python aprovados no conjunto de 94.
- Revisão 1/7 confirmada pelo mantenedor: Concordo com a utilização de Named Pipes locais para comunicação IPC.
- Revisão 2/7 confirmada pelo mantenedor: Concordo com as restrições de acesso e permissões implementadas no laboratório.
- Revisão 3/7 confirmada pelo mantenedor: Concordo com os mecanismos de validação, cancelamento e rejeição de mensagens inválidas.
- Revisão 4/7 confirmada pelo mantenedor: Compreendo que os testes atuais utilizam o mesmo processo, sem autenticação completa entre processos distintos.
- Revisão 5/7 confirmada pelo mantenedor: Aplicativo abre normalmente, sem elevação administrativa.
- Revisão 6/7 confirmada pelo mantenedor: As 14 regras nativas de diagnóstico permanecem disponíveis.
- Revisão 7/7 confirmada pelo mantenedor: Aplicativo fecha sem erros.
- Revisão documental e regressão breve confirmadas; não constituem autenticação entre processos distintos ou homologação de transporte de produção.

**Pendencias e limites:**

- Confirmar integração à main; DESK-04C2A não encerra DESK-04C2, DESK-04C ou DESK-04. C2B pendente: bootstrap, identidade mútua vinculada ao SO, token/instância, testes de acesso de outros usuários, sessões e clientes remotos e impostores.
- PIPE_REJECT_REMOTE_CLIENTS configurado, não houve tentativa remota. DACL de logon e PIDs do próprio processo não comprovam integridade de binário, tipo de logon interativo ou isolamento efetivo entre processos/sessões. Prazos cooperativos por chamada; sem garantia de tempo total de sessão.
- DESK-04D/E: autorização, replay, revogação, auditoria, concorrência e limites operacionais. Sem serviço, broker, transporte de produção, operações privilegiadas ou remediação.
- FND-03E adiada; backup e rollback reais pendentes em estação reserva isolada e autorizada. Testes ativos de rede, histórico e índice global pendentes.
- SVC e SEC planejados; Smart App Control ativado, assinatura, WDAC/AppLocker, licença/autorização, nome e elegibilidade SignPath pendentes. Manter projeto privado e sem release oficial.

**Proxima acao:** Registrar DESK-04C2A, revisar diff, realizar commit e merge e confirmar integração pelo Git. DESK-04C2B: identidade Windows entre processos distintos, bootstrap confiável, vínculo ao token e à instância, isolamento e testes negativos em laboratório autorizado. DESK-04D/E, SVC, SEC e gates Foundation permanecem pendentes. Nenhuma operação privilegiada real.
<!-- /validacao:DESK-04C2A -->
