# DESK-15B-01 — Corretivo preventivo (revisão cruzada)

Base: candidato DESK-15B. Sem enfraquecer fronteiras: produção
`Unavailable`, escrita real continua gate, rollback só em fixture.

## Bloqueadores corrigidos
1. Dispose concorrente sem teste/determinístico: posse exclusiva de
   operação (Apply/Undo concorrentes recusados sem tocar a fixture),
   Dispose idempotente e thread-safe que nunca espera nem lança, parada
   determinística entre itens (Apply: restante `Cancelled` reconciliado;
   Undo: `Blocked` sem novas escritas), nenhum callback de progresso após
   Dispose, `IsDisposed`/`WaitForOperationEnd` para observar o desfecho.
2. Undo sem verificar estado atual: antes de restaurar cada item, relê o
   valor atual e só restaura se for exatamente o alvo aplicado;
   divergência bloqueia sem escrever.

## Testes
Ledger da sessão 12 → 17 casos, incluindo Dispose concorrente em massa,
Dispose dentro do callback, Apply/Undo concorrentes com store bloqueante,
Dispose durante Apply em outra thread e divergência no Undo.
Validador: 831 → 836 linhas nativas; Python com teste de fronteira do
corretivo. C#/PowerShell não executados no Linux; validação Windows
integral pendente na base exata. Sem homologação.

## Ressalvas não bloqueantes registradas
- `WaitForOperationEnd` não deve ser chamado de dentro do callback de
  progresso (esperaria a própria operação até o timeout).
- Undo parcial por Dispose/divergência mantém `undoUsed` consumido:
  recuperação exige nova sessão/preparação, sem retry silencioso.
- Opacidade da confirmação segue no nível fluxo/sessão, não assembly
  (follow-up pré-produção já registrado).
