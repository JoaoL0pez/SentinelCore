# SEC-01A — auditoria de proveniência (DESK-51, 2026-12-25)

Método: clones públicos rasos de
`PedroJcodificador/otimizador-pc-windows` (commit `6e3eb72`) e
`davifreitax/stationcare-enterprise` (commit `db4c6e1`) comparados
à árvore do SentinelCore anterior a este bloco: (1) igualdade exata
por SHA-256 de arquivo; (2) sobreposição de linhas normalizadas
(minúsculas, espaços colapsados, mínimo 25 caracteres). Nenhum
código de terceiros é reproduzido neste documento. Sobreposição de
linha é indicador de expressão literal, não prova jurídica isolada;
comandos e nomes de API do Windows naturalmente coincidem.

Declaração do mantenedor (2026-12-25): o SentinelCore é
desenvolvimento próprio, iniciado por ele; os projetos de Pedro e
Davi foram consultados para análise da ideia, sem reutilização de
código deles no produto, e os créditos devem permanecer. A medição
abaixo é compatível com essa declaração para o aplicativo desktop
distribuído, e mostra onde a árvore histórica ainda guarda material
literal anterior.

## Produto distribuído (desktop)

- `desktop/` (C#/JS/HTML): 1 linha coincidente em 18.920 linhas
  normalizadas contra `src/ui.html` do Davi + script do Pedro —
  sobreposição desprezível (frase genérica).
- O executável embute `dashboard.html`/`dashboard.js` próprios
  (`render_desktop`); o `render_mock` derivado de `src/ui.html` é
  apenas fixture de regressão e não entra no binário.
- Instalador e ZIP portátil não contêm `src/`, `StationCare.ps1`
  nem o painel legado.

## Cópias exatas encontradas e removidas/reescritas neste bloco

- 7 capturas `docs/img/0*.png` idênticas às do Davi: removidas.
- `docs/ANALISE_SISTEMA_ORIGINAL.md` idêntico ao do Davi:
  reescrito como nota própria.
- `tools/pscheck.py` idêntico ao do Davi: reimplementado com
  código próprio, mesma interface de linha de comando.
- Seções legadas de `README.md`, `docs/ARQUITETURA.md`,
  `docs/GUIA_DO_TECNICO.md` e o histórico 2.0.0 do `CHANGELOG.md`
  continham, respectivamente, 71, 40, 34 e 16 linhas coincidentes
  com os documentos do Davi: substituídas por resumos próprios.
  Créditos a Pedro e Davi mantidos em `AUTHORS.md` e no `NOTICE`.

## Material literal restante (não distribuído no produto)

A árvore histórica do painel legado continua com alta
sobreposição literal ao StationCare do Davi (linhas normalizadas):
`src/01_base.ps1` 84%, `src/02_diagnostico.ps1` 75%,
`src/03_analise.ps1` 91%, `src/04_limpeza_otimizacao.ps1` 45%,
`src/05_rede_reparo_updates.ps1` 76%, `src/06_tarefas.ps1` 75%,
`src/07_servidor.ps1` 78%, `src/ui.html` 84%,
`tools/mock_server.py` 82% e o artefato gerado `StationCare.ps1`
78%. Contra o script do Pedro, a sobreposição é de 40% das linhas
dele, concentrada nesse mesmo legado. Reformatar ou renomear não
mudaria a expressão; por isso este bloco não declara esse material
reescrito.

## Conclusão e caminhos

- SEC-01A **não** é declarado fechado por esta auditoria: o legado
  literal acima segue na árvore pública e no histórico Git, sem
  licença confirmada dos autores (contatos enviados em 2026-12-25,
  aguardando resposta; silêncio não é autorização).
- Fechamento sem depender de resposta exige remover ou reescrever
  de forma limpa (clean-room) todo o painel legado (`src/`,
  `StationCare.*`, `tools/build.py`, `tools/mock_server.py`,
  fixture `render_mock`) e os testes PowerShell que o exercitam
  (325 casos), redesenhando o validador — bloco maior, com perda
  deliberada do painel histórico, a decidir pelo mantenedor.
- Alternativas: autorização escrita dos autores, ou manter a
  ressalva do `NOTICE` assumindo o risco de forma expressa.
