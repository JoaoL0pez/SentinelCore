# DESK-20-FIX1 — Corretivo de compilação Windows (candidato)

Base: cópia pós-DESK-19D (snapshot local `85df9fd`, candidata não
formalizada). Origem: relatório de validação Windows
`validacao/validacao-desk19b.json` — compilação do desktop falhou
com 1 erro e 4 avisos; nenhum comportamento alterado neste corretivo.

## Correções

- CS0165 `ReadDefenderHistory.cs(189,65)`: `found` declarado e
  inicializado `(null, "desconhecida")` antes do `TryGetValue` em
  curto-circuito (`threatId is long key && ...`); quando fora do
  catálogo, `known` continua `(null, "desconhecida")` como antes.
- CS0219 `RepairFlow.cs`/`StartupFlow.cs`: `lastApplied` movido para
  dentro do bloco `#if SENTINELCORE_EXECUTOR_FIXTURE`, único lugar
  onde é usado (progresso monotônico da fixture); produção
  `Unavailable` inalterada.
- CS0169 `RepairSession.cs`/`StartupSession.cs`: campo `undoUsed`
  declarado só sob `#if SENTINELCORE_EXECUTOR_FIXTURE`, pois
  `UndoFixture` só existe nessa compilação; one-shot do Desfazer
  inalterado nos testes.

## Não executado

Compilação C#/WPF e validação Windows integral não executadas nesta
entrega (Linux, sem SDK .NET); a prova é a revalidação Windows sobre
a base exata. Sem homologação real declarada, nenhum gate aberto.
