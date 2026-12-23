# DESK-24 — Limpeza real controlada (itens seguros, reversível)

Dev autorizou em 23/12/2026 liberar limpeza real controlada começando por itens seguros.

## Escopo fechado
- Somente Temp do usuário atual, primeiro nível, `.tmp`/`.temp`, criação e modificação há pelo menos 7 dias (`MaintenanceRead.Classify`).
- Seleção fisicamente conferida: 1–32 arquivos, até 64 MiB (`MaintenancePhysicalSelection`).
- Confirmação explícita na janela de manutenção antes de mover.
- Nada é excluído: arquivos são movidos para `%LOCALAPPDATA%\SentinelCore\QuarentenaLimpeza\<sessão>` com `manifesto.json`; desfazer move de volta.
- Fora: arquivos pessoais, Temp do Windows, subpastas, recentes, outras categorias, elevação.

## Rechecagens
Nome seguro sem travessia, duplicados recusados, classificação/tamanho/atributos relidos na hora de mover; divergência vira ignorado, nunca movido. Undo recusa sessão com travessia, destino existente ou tamanho divergente.

## Testes
Ledger C# novo DESK-24 com 8 casos sobre raízes fixture descartáveis (nenhum arquivo pessoal como alvo). Validação Windows integral pendente nesta entrega candidata.
