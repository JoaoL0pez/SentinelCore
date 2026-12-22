# DESK-17C-01 — Corretivo dos bloqueadores das ressalvas do 17B

Data: 22/12/2026. Base: cópia pós-DESK-17C (snapshot local `35602aa`).
Base candidata não formalizada, **não validada no Windows**; merge só
após validação Windows integral na base exata e revisão cruzada sem
bloqueador. As ressalvas do 17B não estavam detalhadas nos documentos
da cópia; os três bloqueadores abaixo foram reavaliados contra o
código 17B/17C nas frentes identidade/fonte, dependências/cobertura e
confirmação/textos, e cada divergência encontrada foi corrigida.

## Bloqueador 1 — identidade/fonte (17B)

Detecção dentro da janela cujo `ThreatID` não existia no catálogo
`MSFT_MpThreat` era apresentada como item normal de fonte
`consultada`, só com nome não informado e severidade desconhecida;
e `ThreatID` duplicado no catálogo com nome/severidade divergentes
era resolvido por último-vence silencioso. Correção em
`ReadDefenderHistory.cs`: identidade ausente do catálogo marca a
fonte `parcial`; duplicado divergente mantém o primeiro registro
(determinístico) e marca `parcial`. Nome/severidade continuam nunca
inventados e a projeção minimizada não muda.

## Bloqueador 2 — dependências/cobertura (17C)

O resumo declarava "Cobertura da vistoria: completa" usando só a
cobertura da postura (17A), mesmo com o histórico do Defender —
fonte dependente do modo do Defender — parcial, indisponível ou
truncado. Correção em `SecurityInspectionFlow.cs`:
`EffectiveCoverage` só é `completa` com postura completa **e**
histórico `consultada` sem truncamento; o resumo mostra cobertura
efetiva, postura e histórico separadamente.

## Bloqueador 3 — confirmação/textos (17C)

O texto inicial da janela afirmava ler "o histórico do Defender ou
do antivírus principal", mas o histórico é apenas do Defender e o
antivírus principal não é identificado nem consultado; e o gesto de
iniciar não tinha confirmação de escopo explícita. Correção:
`ConfirmationLines` declara fontes somente leitura, janela de 30
dias, histórico apenas do Defender, principal não identificado,
nada alterado, nenhuma verificação iniciada, nenhuma ação sobre
ameacas oferecida e resultado temporário sem salvar; a janela exibe
essas linhas antes do botão e o texto inicial foi corrigido.
Orientação do resumo trocou "verificar ou tratar itens" por
"revisar itens" na Segurança do Windows.

## Testes

- Ledger C# `DefenderHistoryTests` 14 → 15 casos (identidade
  duplicada divergente parcial, primeiro mantido; caso de catálogo
  ausente agora exige fonte parcial).
- Ledger C# `SecurityInspectionFlowTests` 14 → 16 casos (cobertura
  efetiva inclui histórico dependente; confirmação de escopo com
  fontes/limites e histórico só do Defender).
- Python: 1 novo teste de fronteira do corretivo.
- Não executado: C#/PowerShell/WPF no Linux, coleta real somente
  leitura, validação Windows integral e homologação
  visual/funcional pendentes. Somente leitura mantido: sem remoção,
  quarentena, rede ou push. Sem homologação declarada.
