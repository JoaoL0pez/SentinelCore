# DESK-21C-01 — Corretivo do coletor de reparos (candidato)

Base candidata: cópia pós-DESK-21C (snapshot local `efde06e`),
**não validada no Windows** nesta entrega; a validação verde do 21C no
notebook (HEAD `19d9643`, 31/31 etapas, 1.983 testes) não fechou o
bloqueador de desenho da revisão cruzada. Produção `Unavailable` sem
fallback; nenhum gate aberto.

## Bloqueador fechado

- Identidade Explorer completa: usuário, sessão, PID, início do
  processo (`ProcessStartedAt`, não posterior à coleta) e instância
  (`InstanceId`) são obrigatórios no raw e no detalhe coletado; início
  ou instância ausentes, início futuro ou linha ambígua do mesmo
  usuário/sessão tornam o item inelegível.
- Caminho canônico esperado: a coleta declara `ExpectedExplorerPath`
  absoluto local terminado em `\explorer.exe`, sem segmentos
  relativos/vazios; o processo só é o shell se o caminho for igual ao
  esperado (caixa ignorada). Qualquer outra pasta terminada em
  `explorer.exe` é desconhecida e inelegível.
- Dependências desconhecidas são inelegíveis: o coletor rebaixa o item
  no plano com motivo `dependencias-nao-observadas`, ação `nenhuma` e
  contagens recalculadas; dependências duplicadas também são
  desconhecidas. Ausência declarada nunca vira elegibilidade.
- Explorer ausente só é `iniciar-shell` elegível com busca completa e
  caminho canônico esperado completo; sem caminho completo é
  inelegível, sem PID/início/instância inventados.

Desconhecido nunca é elegível. Sem elevação, sem API real de
serviço/processo/registro, somente leitura e fixture-first; coletor
não autoriza execução e reparo real segue gate próprio, item a item.

## Testes e limites

- Ledger C# do coletor passa a 15 casos (3 novos de fronteira:
  identidade incompleta/ambígua, ausência sem caminho canônico e
  dependências duplicadas); validador e fixture Python atualizados
  (ledger 1.028 linhas; C# previsto 936 casos).
- Não executado nesta entrega (Linux, sem SDK .NET): compilação
  C#/WPF, testes C#, validação Windows integral e homologação
  visual/funcional. A prova é aplicar no notebook sobre `19d9643`,
  revalidar integralmente na nova base exata e revisão cruzada sem
  bloqueador antes de qualquer declaração acima de candidato.
- Previsão Windows: 1.986 testes (325 PowerShell + 725 Python + 936
  C#), 31 etapas — previsão, não resultado.
