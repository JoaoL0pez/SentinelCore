# DESK-17C-05 — Retenção volátil e cobertura fresca (corretivo candidato)

Base candidata não formalizada: cópia pós-DESK-17C-04 (snapshot local
`c9bdbf7`), não validada no Windows. Somente leitura mantido: sem
remoção, quarentena, rede, persistência ou push.

## Resíduos reauditados

1. **Retenção** — `Clear()` durante a coleta não impedia a publicação
   do resultado ao concluir; resultado concluído era retido sem
   expiração enquanto a janela ficasse aberta; iniciar nova vistoria
   mantinha textos do resultado anterior durante a confirmação (e se
   voltasse/expirasse); fechar limpava o fluxo, não os textos.
2. **Cobertura/histórico vazio** — cobertura completa (inclusive com
   histórico vazio `consultada`) era calculada só no instante da
   conclusão, sem frescor: resultado antigo continuava "completa".

## Correção

- Geração de coleta: `Clear`/`Dispose`/nova vistoria invalida a
  geração em andamento; conclusão de geração inválida não publica
  nem retém resultado (estado cancelado/idle conforme o caso).
- Retenção máxima de 5 minutos (frescor do 17A): `Result` expirado
  ou com horário futuro é descartado na leitura; janela expira e
  limpa os textos exibidos no mesmo prazo, descarta o resultado
  anterior já ao abrir a confirmação de nova vistoria e limpa
  textos/fluxo ao fechar. Nada é persistido/exportado/enviado.
- `EffectiveCoverage(result, agora)`: completa só fresca (≤5 min),
  postura completa, histórico `consultada` consistente sem
  truncamento, itens totalmente conhecidos e zero alertas de
  histórico. Histórico vazio `consultada` fresco pode ser completa
  como fato de coleta (sem conclusão sobre ameaças, 17C-04); vazio
  parcial/indisponível ou resultado stale rebaixa para parcial.
- Confirmação declara retenção temporária de até 5 minutos e descarte
  ao fazer outra vistoria.

## Testes

- Ledger C# `SecurityInspectionFlowTests` 24 → 25 casos: Clear
  durante coleta não publica, expiração em 5 minutos descarta,
  cobertura completa fresca e parcial stale com histórico vazio.
- Teste Python de fronteira novo (geração, retenção, limpeza da UI).
- Validador: linhas nativas 972 → 973, C# 884 → 885.

## Não executado

C#/PowerShell/WPF não compilados/executados no Linux; coleta real
somente leitura, validação Windows integral e homologação
visual/funcional pendentes. Sem homologação real.
