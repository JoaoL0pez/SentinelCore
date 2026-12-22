# DESK-17C-03 — Corretivo: resíduos estreitos fechados

Data: 22/12/2026. Base: cópia pós-DESK-17C-02 (snapshot local
`44192b9`). Base candidata não formalizada, **não validada no
Windows**; merge só após validação Windows integral na base exata e
revisão cruzada sem bloqueador. A revisão apontou 3 pontos estreitos
restantes; cada frente foi reauditada contra o código e os resíduos
reais encontrados foram corrigidos com teste que prova o fechamento.

## 1 — identidade/fonte

Resíduo real: o formato de nome do 17C-02 aceitava caminho com barra
comum (`C:/Users/pessoa/ameaca` passava como nome de ameaça, pois só
barra invertida/espaço/`..` eram rejeitados) e a consistência do
histórico aceitava nome ainda mais fraco (sem barra invertida/espaço).
Correção: `IsValidThreatName` fechado `Categoria:Plataforma/Familia`
(categoria de uma letra = unidade rejeitada, uma única barra,
família sem subpastas, sufixo `!ml` válido do Defender aceito),
usado pelo coletor e por `HistoryConsistent`; nome caminho-like é
descartado e a fonte fica parcial, nunca exibido como identidade.
Linha de detecção duplicada exata também é ambígua: mantém a
primeira, não infla contagem/alerta/truncamento e marca parcial.

## 2 — cobertura/alertas do histórico

Resíduos reais: item conhecido em estado `detectada`/`abandonada`
podia deixar a cobertura efetiva `completa` (alerta existia, mas a
cobertura ignorava alertas de histórico); `abandonada` nem era
alerta; snapshot `consultada` com item desconhecido era aceito como
consistente; motivo de parcial/indisponível era texto livre; e a
apresentação de snapshot inconsistente ainda listava os itens nos
alertas/histórico e contava os itens no resumo. Correção: cobertura
completa exige zero alertas de histórico; `abandonada` é alerta;
`consultada` exige todo item totalmente conhecido; motivos fechados
por estado da fonte, truncamento só com motivo de limite e 50 itens
(e vice-versa), ordenação determinística e sem duplicado exato;
snapshot inconsistente não exibe itens em alerta/histórico/resumo
(0 descritos, 1 alerta de inconsistência).

## 3 — confirmação/textos

Resíduos reais: a confirmação era reutilizável dentro dos 2 minutos
(replay), não era vinculada à instância do fluxo e podia ser forjada
com o texto de escopo; na janela ela era emitida no clique final, de
modo que o painel podia ficar aberto indefinidamente sem expirar; e
o texto inicial da janela omitia Central de Segurança/BitLocker/UAC.
Correção: confirmação emitida ao exibir o painel de escopo, vinculada
à instância (`Vinculo`), de uso único consumido pelo `RunAsync`
(mesmo em cancelamento), invalidada ao voltar/fechar; forjada, de
outra instância, expirada ou reusada coleta nada; janela declara
expiração e pede reler o escopo. Textos: confirmação declara uso
único/expiração e que voltar/cancelar/fechar não publica parcial;
introdução da janela declara todas as fontes somente leitura.

## Testes

- Ledger C# `DefenderHistoryTests` 18 → 20 casos (caminho com barra
  descartado e formato estrito com `!ml` mantido; detecção duplicada
  parcial com item único).
- Ledger C# `SecurityInspectionFlowTests` 20 → 23 casos (detectada/
  abandonada conhecidas alertam e cobertura nunca completa;
  identidade caminho-like inconsistente oculta itens/contagem/alerta
  único; confirmação de uso único vinculada, replay e outra
  instância coletam nada).
- Python: 1 novo teste de fronteira do corretivo; validador linhas
  nativas 966 → 971, C# 878 → 883.
- Não executado: C#/PowerShell/WPF no Linux, coleta real somente
  leitura, validação Windows integral e homologação
  visual/funcional pendentes. Somente leitura mantido: sem remoção,
  quarentena, rede ou push. Sem homologação declarada.
