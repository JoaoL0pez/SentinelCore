# DESK-17C-04 — Texto de histórico vazio (corretivo candidato)

Base candidata não formalizada: cópia pós-DESK-17C-03 (snapshot local
`1069b44`), não validada no Windows. Somente leitura mantido: sem
remoção, quarentena, rede ou push.

## Problema residual

O histórico vazio dizia "Nenhuma deteccao registrada pelo Defender na
janela consultada" — inclusive com fonte parcial, onde a mesma frase
era exibida — sugerindo ausência de ameaças a partir de um resultado
vazio, e o cabeçalho não declarava o limite de itens.

## Correção

Histórico vazio declara apenas janela/fonte/limite: cabeçalho com
fonte (`consultada`/`parcial`/`indisponivel`), janela de 30 dias desde
o início declarado, limite de 50 itens mais recentes, coleta e motivo
quando houver. O corpo é fato de coleta — "Resultado vazio nesta
coleta {fonte}: 0 itens retornados pela fonte do Defender na janela e
no limite declarados acima" (indisponível: "0 itens descritos") —
seguido de "Nenhuma conclusao sobre ameacas e extraida deste
resultado". Nenhum texto sugere computador limpo/protegido ou ausência
de ameaças/detecções.

Cobertura conforme as regras existentes, sem alteração: vazio
`consultada` com postura completa e zero alertas pode ser cobertura
completa; vazio `parcial`/`indisponivel` rebaixa a cobertura efetiva
para parcial (alerta de histórico contado como antes).

## Testes

- Ledger C# `SecurityInspectionFlowTests` 23 → 24 casos: vazio
  consultada/parcial/indisponível com fonte/janela/limite declarados,
  sem "Nenhuma deteccao"/"sem ameacas"/limpo/protegido, cobertura
  completa só no vazio consultada e parcial no vazio parcial.
- Teste Python de fronteira novo (tokens do texto novo e ausência dos
  textos removidos).
- Validador: linhas nativas 971 → 972, C# 883 → 884.

## Não executado

C#/PowerShell/WPF não compilados/executados no Linux; coleta real
somente leitura, validação Windows integral e homologação
visual/funcional pendentes. Sem homologação real.
