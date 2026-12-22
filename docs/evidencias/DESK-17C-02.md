# DESK-17C-02 — Corretivo: bloqueadores 1–3 fechados

Data: 22/12/2026. Base: cópia pós-DESK-17C-01 (snapshot local
`bae4c17`). Base candidata não formalizada, **não validada no
Windows**; merge só após validação Windows integral na base exata e
revisão cruzada sem bloqueador. A revisão cruzada apontou que os
bloqueadores 1–3 do 17C-01 não estavam fechados; cada frente foi
reauditada contra o código e as falhas reais encontradas foram
corrigidas com teste que prova o fechamento.

## Bloqueador 1 — identidade/fonte

Falhas reais no 17C-01: o nome de ameaça válido do Defender
(`Trojan:Win32/Exemplo`) era descartado porque qualquer `/` era
tratado como caminho — o item aparecia sem nome e a fonte ainda
podia ser `consultada`; identidade só era parcial se o `ThreatID`
faltasse no catálogo, não se o registro existisse mas estivesse
incompleto (nome inválido/caminho-like ou severidade desconhecida);
`ThreatID`/códigos só aceitavam `long`/`byte`, embora o WMI possa
entregar outras larguras integrais; detecção com horário futuro e
estado/ação/sucesso desconhecidos não rebaixavam a fonte.
Correção em `ReadDefenderHistory.cs`: formato fechado de nome de
ameaça (barra simples interna de família aceita; barra invertida,
espaço, `..`, barra inicial/final/dupla descartados), identidade
completa exige nome válido **e** severidade conhecida, duplicado
mesmo idêntico é ambíguo, motivo específico
`identidade-ameaca-incompleta-ou-ambigua`, integrais de qualquer
largura aceitos, linha futura excluída como parcial e campos
desconhecidos marcam parcial. Nome/severidade nunca inventados;
projeção minimizada inalterada.

## Bloqueador 2 — cobertura efetiva

Falhas reais: detecção ativa/falha no histórico não virava alerta
nem entrava no resumo (o resumo podia dizer cobertura completa e
"nenhum alerta" com item `detectada`); snapshot de histórico
inconsistente (ex.: `consultada` com truncamento/motivo) era aceito
como fato; histórico era aceito mesmo se o modo amostrado na mesma
vistoria não fosse `Normal`. Correção em
`SecurityInspectionFlow.cs`: `HistoryConsistent` valida schema,
janela fechada de 30 dias, coleta fresca, limite/ordenação, estados
fechados e coerência fonte/motivo/truncamento; inconsistente é
rebaixado a `parcial` com motivo e itens não exibidos; histórico só
é aceito com modo `Normal` amostrado na mesma vistoria, senão
`indisponivel` declarado; cobertura efetiva completa exige ainda
todos os itens com identidade/estado/ação/sucesso conhecidos;
alertas incluem fonte parcial/indisponível/inconsistente e itens
`detectada`/`permitida`/`falha-*`/desconhecidos/sucesso não
confirmado, com orientação para a Segurança do Windows; resumo
conta itens e alertas de histórico separadamente dos achados de
postura.

## Bloqueador 3 — confirmação/textos

Falhas reais: as linhas de escopo eram apenas texto estático acima
do botão — nenhum gesto de confirmação vinculado existia no fluxo;
e o texto dizia que o antivírus principal "não é consultado",
embora a categoria antivírus da Central de Segurança seja lida
(sem identificar o principal por nome). Correção: confirmação em
dois gestos na janela (painel de escopo → "Confirmar e fazer
vistoria" ou "Voltar sem fazer vistoria"); o fluxo só coleta com
`SecurityInspectionConfirmation` emitida pelo gesto, vinculada ao
texto de escopo vigente e válida por até 2 minutos — sem
confirmação, expirada ou de outro escopo, nada é coletado. Textos
corrigidos: categorias da Central de Segurança declaradas,
histórico apenas do Defender com limite de 50/truncamento rotulado,
passivo/desconhecido indisponível sem elevação, fonte que falha
nunca é ok, resultado temporário e nova vistoria substitui o
exibido. Textos proibidos mantidos por teste de fronteira.

## Testes

- Ledger C# `DefenderHistoryTests` 15 → 18 casos (larguras
  integrais + nome de família com barra mantido; identidade
  incompleta parcial com motivo; linha futura excluída e campos
  desconhecidos parciais).
- Ledger C# `SecurityInspectionFlowTests` 16 → 20 casos (sem
  confirmação/expirada/escopo divergente coleta nada; detecção
  ativa alerta, entra no resumo e cobertura não é completa;
  snapshot inconsistente rebaixado; histórico só com modo Normal
  da mesma vistoria).
- Python: 1 novo teste de fronteira do corretivo; validador linhas
  nativas 959 → 966, C# 871 → 878.
- Não executado: C#/PowerShell/WPF no Linux, coleta real somente
  leitura, validação Windows integral e homologação
  visual/funcional pendentes. Somente leitura mantido: sem remoção,
  quarentena, rede ou push. Sem homologação declarada.
