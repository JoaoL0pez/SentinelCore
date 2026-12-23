# DESK-21C — Coletor somente leitura de estado dos reparos (candidato)

Base candidata: cópia pós-DESK-21-FIX2 (snapshot local `2eefb2f`),
**não validada no Windows** nesta entrega; a base validada no notebook
é o HEAD `de81d31` pós-DESK-21-FIX2 (31/31 etapas, 1.970 testes).
Produção `Unavailable` sem fallback; nenhum gate aberto.

## O que entra

- `RepairStateCollector.cs` sem WPF e sem API real de
  serviço/processo/registro: coletor somente leitura fixture-first que
  normaliza linhas brutas declaradas (serviços `Spooler`/`Audiosrv` e
  Explorer do usuário atual) para o snapshot do plano 16A, com mapas
  fechados de estado (`Running`/`Stopped`/transitórios) e de
  inicialização (`Auto` com atraso declarado/`Manual`/`Disabled`).
- Fonte fixture com prova de escopo fechado
  `fixture:coleta-reparos-somente-leitura`; escopo errado, falha da
  fonte e cancelamento coletam nada e resultam `Unavailable`.
- Cobertura fechada `Complete`/`Partial`/`Unavailable` com motivos
  explícitos; detalhe por item com dependências (ou ausência declarada,
  nunca "nenhuma") e identidade Explorer completa para a sessão 16B.
- Desconhecido nunca é elegível: estado/tipo fora do mapa, `Auto` sem
  atraso declarado, duplicado, alias de caixa, fonte não consultada,
  Explorer de outro usuário/sessão/caminho, busca incompleta sem
  ausência provada, coleta expirada/futura e excesso de linhas
  rebaixam para inelegível com motivo. Ausência do Explorer só é
  `parado` com busca completa declarada, sem caminho inventado
  (cobertura parcial declarada).
- Sem elevação: nenhuma fonte real ligada, nenhuma permissão pedida;
  produção `Unavailable` e a janela de reparos passa a consumir
  `CollectProduction` (catálogo inelegível `nao-observado`, como antes).
- Coletor não autoriza execução: reparo real segue gate próprio,
  item a item, com autorização específica.

## Testes e limites

- Ledger C# novo `DESK-21C repair state collector fixture: 12 tests`
  no fim do ReadTests; validador e fixture Python atualizados
  (ledger 1.025 linhas; C# previsto 933 casos).
- Teste de fronteira Python prova ausência de APIs reais/elevacão no
  coletor e o consumo de produção na janela.
- Não executado nesta entrega (Linux, sem SDK .NET): compilação
  C#/WPF, testes C#, validação Windows integral e homologação
  visual/funcional. A prova é aplicar no notebook sobre `de81d31`,
  revalidar integralmente na nova base exata e revisão cruzada sem
  bloqueador antes de qualquer declaração acima de candidato.
- Declaração máxima futura, após validação e revisão: "coleta de
  estado de reparos somente leitura com fixtures e produção
  indisponível; nenhuma elegibilidade real nem execução".
