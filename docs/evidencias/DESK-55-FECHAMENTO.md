# DESK-55 — fechamento: registro honesto, homologação em fixtures e estável preparada

Base: RC4 `ca47e9386d7a7b961650580c8658a9c67cbb3620`, tag
`v0.1.0-rc.4`, árvore limpa conferida no notebook
DESKTOP-4SORSGD antes do bloco.

## Registro honesto SignPath/SEC-01A

- SignPath: candidatura submetida em 2026-12-25, aguardando
  resposta; nada assinado. Corrigidas as divergências que ainda
  diziam "preparado, nada submetido" em `docs/FINALIZACAO.md` e
  `docs/ASSINATURA_SIGNPATH.md` (o README e o topo de
  `docs/ESTADO_ATUAL.md` já diziam submetida; entradas históricas
  datadas foram preservadas como registro da época).
- SEC-01A: legado removido da árvore atual no DESK-52, créditos de
  Pedro e Davi mantidos, contatos enviados em 2026-12-25 aguardando
  resposta como cortesia, histórico Git anterior ainda contém o
  material removido, silêncio não é autorização e nenhum fechamento
  jurídico é declarado (`README.md`, `docs/SEC-01A.md`,
  `docs/FINALIZACAO.md`, `docs/ASSINATURA_SIGNPATH.md`).

## Homologação de ações reais em fixtures descartáveis

Entrada gated `--desk55-homolog` no projeto de testes
(`Desk55Homologation.cs`), executada não elevada (`/RL LIMITED`,
tarefa removida depois) no notebook em 2026-12-25:
**19/19 verificações aprovadas**, log preservado fora do
repositório (`desk55-homolog.log`, 3.122 bytes, SHA-256
`1210aedd67230cdf77b503260c4e3911d16a1594e1f6c8f71279a612d64d8845`).
Fixtures próprias descartáveis; nenhum arquivo pessoal preexistente
foi alvo; tudo que foi criado foi restaurado ou removido e a
remoção foi conferida (menu ausente, nenhum valor Run de fixture).

Executado de verdade:

- Limpeza profunda do usuário em raízes fixture: estimativa por
  categoria (2 candidatos), executável e arquivo recente nunca
  candidatos, movimento para quarentena reversível com manifesto e
  Desfazer restaurando os caminhos aninhados.
- Limpeza do sistema em fixture: scan estimando Temp/Windows
  Update/logs CBS nas categorias fechadas; Lixeira e Windows.old
  somente relatório, sem categoria de exclusão.
- Inicialização HKCU fixture: valor Run único criado para o teste,
  desativado pela sessão de produção (StartupApproved), Desfazer
  removendo a aprovação criada e valor Run removido ao final.
- Antivírus fixture: varredura local de script inofensivo com
  SHA-256; exclusões por hash e caminho registradas em arquivo
  fixture com expiração, ativa aplicada, expirada nunca aplicada e
  registro removido.
- Reparos guiados: catálogo fechado conferido, comando arbitrário
  recusado e helper elevado recusando sessão não elevada.
- Menu do Explorador HKCU: instalado, comando conferido citando o
  caminho selecionado (`--analisar "%1"`) e removido.

Achado real e correção: a primeira execução tentou o reparo
`dns-flush` como não elevado e o Windows recusou
(`ipconfig /flushdns` exigiu elevação, exit 1, log local). O
catálogo declarava DNS e horário como não elevados; ambos passam a
declarar `Elevated: true` (botão mostra "(UAC)"), com o teste
DESK-54 atualizado. O comando em si foi conferido em sessão
elevada de diagnóstico (exit 0), mas o fluxo do aplicativo com UAC
não foi executado nesta homologação.

Não executado, sem homologar além da evidência:

- Helper elevado de limpeza do sistema contra as pastas reais do
  Windows (UAC/produção) — só scan em fixture.
- Reparos DNS/horário/SFC/DISM/rede/Store/Windows Update/fila de
  impressão pelo aplicativo — só catálogo/dry e recusa do helper.
- `AddExclusion`/`RemoveExclusion` de produção — alteraria a
  configuração real do usuário; exclusões foram homologadas no
  arquivo fixture pelos mesmos caminhos de salvar/carregar/aplicar.
- Nenhuma ação destrutiva real, nenhum arquivo pessoal como alvo.

## Perfil residual

`C:\Users\SC21BTest` reconferido em 2026-12-25: `Loaded=True` e
notebook sem reiniciar desde 2026-12-22T20:21:28-03:00. Nada foi
forçado; remoção continua pendente para depois de um reinício, com
verificação.

## Estável preparada, aguardando assinatura

Checklist e critérios em `docs/FINALIZACAO.md`, rascunho de notas
em `docs/RELEASE_V0.1.0_RASCUNHO.md` e workflow de assinatura
preparado (trava mantida até aprovação). Nenhuma tag ou release
estável `v0.1.0` foi criada; lançar sem assinatura só por decisão
expressa do mantenedor.

## Validação

Windows integral não elevado (`/RL LIMITED`) no notebook: 5/5
etapas aprovadas (Python 684, build desktop, reprodutibilidade,
ServiceLab e C# 1.140; total 1.824 testes), primeiro na árvore do
bloco e repetido na base exata commitada; relatório final
preservado fora do repositório com tamanho e SHA-256 na entrega do
bloco. Homologação visual não foi executada neste bloco (a da RC4
segue sendo a evidência visual mais recente); a homologação deste
bloco é a de ações reais em fixtures acima.
