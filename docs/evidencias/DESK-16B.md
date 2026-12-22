# DESK-16B — Sessão one-shot de reparos em fixture (candidato)

Sessão one-shot de reparos somente em fixture descartável
(`RepairSession.cs`, sem WPF, sem nenhuma API real de serviço/processo),
produção recusada (`Unavailable`, sem fallback) e execução real como
gate próprio pós-DESK-16D, item a item. Confirmação vinculada (sessão,
digest da seleção/ação/snapshot, principal, escopo fechado da fixture,
validade ≤ 2 min; apresentação inválida/expirada consome a sessão),
snapshot exato conferido com o plano 16A, releitura pré-ação (divergência
bloqueia sem agir), ação fixture iniciar/reiniciar só no subconjunto
confirmado, verificação por releitura, indeterminado para sem retry,
cancelamento preserva aplicados, resultado reconciliado e Dispose
concorrente determinístico (padrão 15B-01).

## Ressalvas do 16A-01 incorporadas

1. **Identidade Explorer completa**: preparação exige usuário igual ao
   principal, sessão válida, caminho do shell (`\explorer.exe`) e
   processo presente quando em execução; identidade completa entra no
   digest, no resumo de confirmação e na verificação pós-ação
   (reiniciar-shell exige novo processo, mesmo usuário/sessão/caminho).
   Outro usuário, sessão inválida ou caminho divergente recusam.
2. **Dependências** de spooler/áudio fazem parte do snapshot, do digest
   e do resumo de confirmação por item; quando não observadas, a
   ausência é declarada explicitamente ("dependencias nao observadas -
   ausencia declarada"), nunca omitida. Divergência de dependências
   antes da ação ou no Desfazer bloqueia sem agir.
3. **Base candidata não formalizada**: cópia pós-16A+01 (snapshot local
   `b8de5c7`), sem validação Windows nem reconciliação com HEAD
   canônico; merge só após validação integral na base exata, revisão
   cruzada sem bloqueador e nenhum gate aberto.

## Desfazer honesto

Desfazer próprio one-shot em ordem inversa, somente serviços, relendo o
estado atual e só restaurando se for exatamente o alvo aplicado
(em execução, mesmo tipo de inicialização/dependências); divergência
bloqueia sem agir. Serviço que estava parado volta a parado; que já
estava em execução permanece em execução sem novo reinício. Explorer
aplicado é declarado `NoExactUndo` — irreversível quanto ao estado
anterior exato, nunca "restaurado"; sessão só com Explorer recusa o
Desfazer sem tocar a fixture.

## Correção de ligação

`RepairPlan.cs` não estava linkado no projeto de testes; incluído junto
com `RepairSession.cs` no `SentinelCore.ReadTests.csproj`.

## Testes e limites

Ledger C# novo `RepairSessionTests`: 15 casos (produção recusada,
identidade completa, dependências/ausência declarada, confirmação
vinculada consumida, iniciar/Desfazer, reiniciar/Desfazer exato,
Explorer sem Desfazer exato, divergências, cancelamento, indeterminado,
one-shot, Dispose determinístico e operação concorrente). Testes Linux
e previsão Windows na nota de entrega; C#/PowerShell/WPF não executados
no Linux, homologação não executada, produção recusada demonstrada por
teste de fronteira. Integrado ≠ validado ≠ autorizado para execução
real.
