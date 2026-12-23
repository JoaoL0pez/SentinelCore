# DESK-21-FIX2 — Reprodutibilidade do ZIP e avisos de terceiros (candidato)

Base: cópia pós-DESK-21-FIX1 (snapshot local `5891d16`, candidata não
formalizada). Origem: evidência `validacao/pacote21a2.json` (notebook
`DESKTOP-4SORSGD`, HEAD reconstruído
`d5ab68113a79416052fa57159ea59c019a8e7c5c` pós-DESK-21-FIX1, validação
Windows verde 31/31 com 1.969 testes reais) — o pacote candidato local
do DESK-21A foi gerado 2x com o mesmo tamanho/inventário (407 entradas,
405 idênticas), mas SHA-256 do ZIP diferente entre execuções, e o
inventário registrou `notices: []`.
Nenhum comportamento de produção alterado: só o packager privado
(`tools/package_desktop_private.py`), teste Python e documentação.

## Diagnóstico

- Reprodutibilidade: `SentinelCore.dll` diferiu em 79 bytes —
  timestamp PE, MVID e diretório de debug PDB com o caminho temporário
  aleatório `sc-private-*` embutido; `MANIFESTO.json` diferiu por
  consequência (hash da DLL). As demais 405 entradas, tamanhos e
  `source_sha256` foram idênticos. O ZIP já era determinístico para
  entrada idêntica (data fixa, ordem fechada); a entrada não era.
- Avisos: o publish autocontido não emitiu `LICENSE.txt`/
  `THIRD-PARTY-NOTICES.txt` preserváveis, e o pacote saiu sem nenhum
  aviso de terceiros, apesar de redistribuir runtime .NET,
  WebView2 e System.Management (SBOM da evidência: 8 componentes).

## Correção (sem relaxar inventário nem gates)

- Publish determinístico sem caminho PDB: `-p:Deterministic=true`,
  `-p:ContinuousIntegrationBuild=true`, `-p:DebugType=none`,
  `-p:DebugSymbols=false` (sem diretório de debug/símbolos na DLL; o
  `.pdb` já era omitido do pacote) e
  `-p:PathMap=<temp>=/_/sentinelcore` mapeando o diretório temporário
  aleatório para prefixo fixo em qualquer caminho restante.
- `AVISOS-DE-TERCEIROS.txt` gerado deterministicamente no ZIP a partir
  de `SentinelCore.deps.json` (componentes não-projeto com versão e
  tipo, ordenados), declarando WebView2 Runtime como pré-requisito
  externo fora do pacote, os avisos originais preservados do publish
  (quando existirem) e que os textos integrais de licença não estão
  incluídos nesta geração privada — completude dos avisos e revisão de
  direitos (SEC-01A) seguem pré-requisito de qualquer distribuição.
- Manifesto ganha `third_party_notices` conferido na verificação do
  ZIP; relatório do packager lista `notices`; LEIA-ME aponta o arquivo;
  colisão com arquivo gerado continua recusada.
- Teste de fronteira Python novo prova os argumentos determinísticos
  do publish (incl. PathMap do temp da execução), os componentes no
  aviso (sem o projeto), a declaração SEC-01A/não-distribuição, o
  manifesto e a recusa de colisão.

## Não executado

Regeneração do ZIP portátil 2x no Windows (prova byte-a-byte),
instalador por usuário, compilação C#/WPF, testes C# e validação
Windows integral não executadas nesta entrega (Linux, sem SDK .NET); a
prova é aplicar o corretivo no notebook sobre o HEAD `d5ab681`,
revalidar integralmente na nova base exata e regenerar o pacote
candidato do DESK-21A 2x conferindo SHA-256 idêntico e avisos
presentes. Sem homologação real declarada, nenhum gate aberto (sem
instalar/assinar/publicar).
