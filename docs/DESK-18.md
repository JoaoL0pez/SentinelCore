# DESK-18 — Atualizador via GitHub (somente leitura/verificação)

Distribuição definida: GitHub open source, sem canal próprio; o
atualizador é conveniência opt-in, nunca requisito. Neste bloco só
verificação de versão somente leitura com fixtures e fontes
declaradas; nenhum download, instalação ou rede de produção.
Rede real, download, instalação aplicada e publicação/push são
gates separados com autorização expressa do mantenedor. Descoberta
não autoriza ação; desconhecido nunca é "atualizado".

## 18A — Modelo de verificação somente leitura (candidato)

`UpdateCheckFlow.cs` puro, sem WPF/rede: fonte fixture declarada em
memória como única fonte aceita, consentimento vinculado de uso
único (≤2 minutos, escopo com versão/canal/repositório oficial),
estados fechados nova/sem nova/indisponível, cobertura
completa/parcial/indisponível com motivos fechados, sem nova versão
só com cobertura completa e coleta fresca, versão pública não
atribuída como indisponível honesto sem consultar fonte, resultado
volátil de até 5 minutos e Dispose determinístico. Ver
`docs/evidencias/DESK-18A.md`.

## 18B — Fonte declarada com fixtures (candidato)

Contrato documentado antes de codar: o endpoint público seria
`GET https://api.github.com/repos/JoaoL0pez/SentinelCore/releases`
com paginação `per_page=25&page=N`, rate limit não autenticado por
IP (403/429) e campos consumidos apenas `tag_name`, `draft`,
`prerelease`, `body` (projeção minimizada; URLs/assets/comandos da
resposta ignorados). Neste subpasso nenhuma rede acontece:
`UpdateFixtureSource.cs` recebe páginas somente de provedor fixture
injetado em memória, entrega à fixture apenas a URI fixa compilada
(host/repositório/caminho/query constantes), exige página terminal
vazia (25×3), limites agregados de 50 registros/256 KiB, prazo
cooperativo de 10 s e rejeita com motivos fechados rate limit,
redirect, status, mídia, compressão, tamanho declarado divergente,
UTF-8 inválido, paginação inválida e snapshot instável entre
páginas (tag repetida ou página curta seguida de não vazia).
Snapshot incompleto é parcial e nunca vira "sem nova versão" no
fluxo 18A. O adaptador HTTPS de laboratório continua não conectado:
teste de fronteira prova que nenhum arquivo de runtime o
referencia. Sem download, instalação, token ou escrita. Ver
`docs/evidencias/DESK-18B.md`.

## 18C — UI honesta de verificação (candidato)

`UpdateWindow.cs` compõe o fluxo 18A com fonte fixture declarada e
`UpdateCheckUi.cs` (apresentação pura testável): nada roda ao abrir,
dois gestos com escopo exibido e consentimento vinculado emitido na
exibição (uso único, ≤2 minutos, canal/versão/repositório declarados),
cancelar/fechar sem publicar parcial, resultado volátil de até
5 minutos descartado ao expirar, trocar canal, iniciar outra
verificação ou fechar, sem persistência/exportação/envio. Sem botão
de baixar/instalar e sem rede: com a versão pública não atribuída, a
verificação é indisponível sem consultar fonte e o desconhecido nunca
é apresentado como conclusão de versão. Descoberta não autoriza ação.
Ver `docs/evidencias/DESK-18C.md`.

## 18D — Homologação integrada limitada (candidato)

Checklist A fixtures/fontes declaradas, B gates fora, C regressão e
D aceite documental/regressão, sem código de produção alterado.
Declaração máxima permitida só após validação Windows integral e
revisão cruzada sem bloqueador: "verificação de versão somente
leitura com fixtures e fontes declaradas; nenhum download,
instalação ou rede de produção". Homologação visual não executada.
Ver `docs/evidencias/DESK-18D.md`.
