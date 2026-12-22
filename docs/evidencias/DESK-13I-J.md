# DESK-13I/J — composição de lote em fixture

DESK-13I/J (candidato): base 34cd652caaab73b406baa1d95608996695cbdd9b, DESK-13G/H integrado conforme ZIP/contexto/manifesto (1541 testes, 12/12 critérios). Composição exclusivamente em ReadTests: seleção fechada de até dois slots próprios, snapshots físicos, autorização de laboratório de uso único vinculada à seleção, revalidação por handle exclusivo, disposição e confirmação de ausência. Resultado por alvo distingue bloqueio prévio, recusa nativa, indeterminado, removido, cancelado e não iniciado; apenas ausência confirmada contabiliza tamanho lógico, sem afirmar espaço liberado. Indeterminado/cancelamento interrompem novos alvos, sem retry. Não é autorização de produção, rollback, contenção adversarial comprovada ou executor acessível pela UI. Handoff pós-merge por contexto; ZIP pontual. Ver docs/evidencias/DESK-13I-J.md.

## Limites e gates de produção

Autorização apenas do laboratório, relógio UTC injetado no início do lote; não há expiração durante execução, persistência ou política real. O estado bloqueado reúne identidade divergente, indisponibilidade e falhas prévias; recusa nativa não é sucesso. A ausência de nome após disposição não prova espaço liberado nem recuperação. Teste da regra de parada em indeterminado é puro, não falha de disco ou interrupção real injetada. Teardown das fixtures é separado do executor, nomes fixos, não recursivo. Não executar em ambiente hostil. Antes de produção: política explícita e autorização real, contenção de ancestrais/handles em concorrência, identidade e escopo de usuário, exclusão de reparse/hardlinks, tratamento de ACLs e falhas, exclusão mútua entre processos, limites de tempo/bytes, cancelamento e verificação pós-ação, testes isolados Windows/VM e autorização do mantenedor. Não prometer rollback de exclusão permanente.

## Validação

10 novos casos C# preparados, pendentes de Windows. Regressão da interface existente, sem novo controle.

## Evidência local

636 testes Python aprovados (104 do validador, 50 de contexto, 14 de manutenção incluídos); build legado --check e PSCheck aprovados. Previsão Windows: 325 PowerShell + 636 Python + 593 C# = 1554 testes, 31 etapas. SDK .NET e Windows indisponíveis localmente. Cópia reconstruída de ZIP, sem histórico Git original ou binários Windows.

## Evidência do checkpoint DESK-13I/J

DESK-13I/J: validação Windows 09/12/2026, 1554 testes (325 PowerShell, 636 Python, 593 C#), 31/31 etapas, compilação desktop sem erros/avisos, 22 caminhos e entradas estáveis, sem bypass de processo; base 34cd652caaab73b406baa1d95608996695cbdd9b; SHA-256 do relatório ea7198c5b5d3fbce3e4494583579b9983057085b56421588cd461a27744bf7da; 8/8 critérios de regressão declarados pelo mantenedor. Composição de autorização, remoção por handle e contabilização de resultados aprovada exclusivamente em fixtures ReadTests; integração pendente. Handoff por contexto, ZIP pontual. Sem executor de produção, exclusão de dados reais, rollback de exclusão, otimização ativa, rede, pacote ou publicação. Ver `docs/evidencias/DESK-13I-CHECKPOINT.md`. As previsões anteriores são históricas.
