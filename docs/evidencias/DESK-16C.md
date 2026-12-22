# DESK-16C — UI seletiva honesta de reparos (candidato)

UI seletiva de reparos da **Central de Soluções Rápidas**
(`RepairFlow.cs` sem WPF + `RepairWindow.cs`), espelhando o desenho do
DESK-15C/D: seleção inicialmente vazia, sem recomendação automática,
somente itens elegíveis do plano 16A (catálogo fechado
spooler/áudio/Explorer, identidade exata, 1–3), inelegíveis desabilitados
com motivo explícito, confirmação vinculada opaca emitida só pelo gesto
da UI com prazo ≤ 2 min sem clonagem, recusa/fechar/perda de foco/
timeout sem executar, subconjunto confirmado com progresso monotônico e
reconciliação, resultado antes/depois por item (estado relido, nunca
"problema resolvido" nem causa comprovada), Desfazer próprio com painel
confirmado e aviso ao perder Desfazer ao mudar seleção/plano, Dispose
determinístico. **Produção recusada** (`Unavailable`, sem fallback):
execução real de reparo continua gate próprio pós-16D, item a item.

## Entrada pela Central e cartões indisponíveis

Cartões spooler, áudio e Explorer da Central abrem o fluxo seletivo
(ação nativa fixa `repairs`, sem argumentos do renderizador; também
botão na janela de manutenção). Demais cartões permanecem
indisponíveis com motivo explícito e gate próprio: Defender e Windows
Update (rede + autoridade administrativa), DNS (irreversível, sem
Desfazer honesto) e horário (sincronização sem Desfazer honesto).

## Limitação declarada: sem coletor

Não há coletor de estado de serviços/processo nesta versão: o plano 16A
nasce sem fontes nem observações e todo o catálogo aparece inelegível
com motivo `nao-observado` — ausência de dados nunca vira elegibilidade.
O fluxo completo (preparar → confirmar → executar → Desfazer) só é
exercitado em fixture nos testes; em produção, preparar cai em
`Unavailable` honesto sem painel sobre sessão inexistente.

## Resumo, resultado e Desfazer honestos

Resumo de confirmação por item com ação, estado atual, tipo de
inicialização, dependências ou ausência declarada, identidade Explorer
completa e aviso de impacto (fila de impressão, reprodução/dependentes,
irreversibilidade do shell), fechando com "reiniciar pode restabelecer;
não comprova causa nem garante correção". Resultado antes/depois deriva
somente do desfecho verificado da sessão. Desfazer só é oferecido se
algum serviço foi aplicado; sessão só com Explorer não promete Desfazer
que não existe, e Explorer aplicado é declarado sem Desfazer exato.

## Base e gates

**Base candidata não formalizada**: cópia pós-16B (snapshot local
`a22c1fd`), sem validação Windows nem reconciliação com HEAD canônico;
merge só após validação integral na base exata, revisão cruzada sem
bloqueador e nenhum gate aberto. Sem elevação, sem comando real, sem
rede do produto, sem arquivos pessoais como alvo, sem push/publicação.
Integrado ≠ validado ≠ autorizado para execução real.

## Testes e limites

Ledger C# novo `RepairFlowTests`: 17 casos (seleção vazia, cartões da
Central, produção recusada, inelegíveis com motivo, painel ≤ 2 min,
resumo completo, gesto único, subconjunto/progresso, resultado honesto,
Desfazer com painel confirmado, Explorer sem Desfazer, recusa, timeout,
cancelamento reconciliado, aviso de perda de Desfazer, Dispose durante
execução). Testes Linux e previsão Windows na nota de entrega;
C#/PowerShell/WPF não executados no Linux, homologação visual/funcional
não executadas, produção recusada demonstrada por teste de fronteira.
