# DESK-21-FIX1 — Corretivo do inventário do pacote portátil (candidato)

Base: cópia pós-DESK-20-FIX8 (snapshot local `26fcadb`, candidata não
formalizada). Origem: evidência `validacao/pacote21a.json` (notebook
`DESKTOP-4SORSGD`, HEAD reconstruído
`6d3dbacf96d2bc390e7939a6db6aa0503f9eeda7` pós-DESK-20-FIX8,
validação Windows verde 31/31 com 1.968 testes reais) — a geração do
pacote candidato local (DESK-21A) falhou na primeira tentativa:
`Unexpected runtime file: Microsoft.Web.WebView2.Core.xml`, nenhum ZIP
gerado, árvore limpa antes e depois.
Nenhum comportamento de produção alterado: só o inventário fechado do
packager privado, teste Python e documentação.

## Diagnóstico: inventário, não publish

- O publish autocontido inclui arquivos `.xml` de documentação dos
  pacotes (ex.: `Microsoft.Web.WebView2.Core.xml`) ao lado da DLL
  correspondente. O inventário fechado de
  `tools/package_desktop_private.py` já omitia `.pdb` (símbolos de
  desenvolvimento), mas não `.xml`, e recusava o arquivo como
  inesperado antes de gerar qualquer ZIP.
- XML de documentação não é código executável nem dado do usuário; é
  metadado de build do pacote, mesma classe do `.pdb` para o pacote
  candidato. Incluí-lo no ZIP só inflaria o artefato sem função em
  execução.

## Correção (lista fechada, sem relaxar o inventário)

- Omitido apenas `.xml` na raiz da árvore de publish pareado com uma
  DLL incluída de mesmo nome-base (ex.:
  `Microsoft.Web.WebView2.Core.xml` ↔ `Microsoft.Web.WebView2.Core.dll`,
  idem `Microsoft.Web.WebView2.Wpf.xml` e `System.Management.xml`).
- Continua recusado: `.xml` sem DLL correspondente (arbitrário/privado),
  `.xml` fora da raiz e qualquer outra classe fora da lista fechada
  existente (`.dll`/`.exe`/`.json`/`.config` declarados e avisos
  conhecidos). Manifesto, hashes, reprodutibilidade e gates inalterados.
- Teste de fronteira Python novo prova a omissão dos três XML
  pareados, a ausência de `.xml` no ZIP/inventário e a recusa do XML
  arbitrário e do aninhado.

## Não executado

Geração do ZIP portátil, instalador por usuário, reprodutibilidade 2x,
SBOM do pacote real, compilação C#/WPF, testes C# e validação Windows
integral não executadas nesta entrega (Linux, sem SDK .NET); a prova é
aplicar o corretivo no notebook, revalidar integralmente sobre a nova
base exata e regenerar o pacote candidato do DESK-21A. Sem
homologação real declarada, nenhum gate aberto (sem
instalar/assinar/publicar).
