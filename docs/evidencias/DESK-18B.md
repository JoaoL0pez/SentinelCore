# DESK-18B — Fonte declarada com fixtures (candidato)

Base candidata não formalizada: cópia local pós-DESK-18A (snapshot
`e902b38`), não validada no Windows, não é HEAD canônico.

Contrato documentado antes de codar (docs/DESK-18.md): endpoint
público de releases do GitHub, paginação `per_page=25&page=N`,
rate limit não autenticado e campos consumidos `tag_name`,
`draft`, `prerelease`, `body` em projeção minimizada.

Escopo somente fixture: `UpdateFixtureSource.cs` compõe o fluxo
18A com provedor de páginas fixture injetado em memória; URI fixa
compilada do repositório oficial entregue só à fixture para prova;
página terminal vazia obrigatória (25×3), limites agregados de
50 registros/256 KiB, prazo cooperativo de 10 s, cancelamento sem
publicar, rejeições com motivos fechados (rate limit, redirect,
status, mídia, compressão, tamanho, UTF-8 inválido, paginação,
snapshot instável entre páginas). Incompleto é parcial e nunca
"sem nova versão". Rede real fora do bloco: o adaptador HTTPS de
laboratório permanece inalcançável por qualquer caminho de
runtime, provado por teste de fronteira que varre os arquivos do
desktop. Nenhum download, instalação, token, escrita ou
persistência; descoberta não autoriza ação.

Testes: ledger C# novo `UpdateFixtureSourceTests` com 12 casos
(preparado, não executado no Linux); teste Python de fronteira
novo. Validação Windows integral, rede real e homologação
visual/funcional não executadas. Integrado ≠ validado ≠ autorizado
para rede/download/instalação.
