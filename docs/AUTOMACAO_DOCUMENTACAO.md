# Registro automatizado de validações

## Fluxo de uma entrega nova

1. Criar uma branch por entrega, aplicar código e testes, executar a homologação.
2. Executar `python tools/registrar_validacao.py --contexto` para obter `branch` e `base_commit` (HEAD antes do commit da entrega).
3. Criar `docs/validacoes/<ID>.json` com `modo: ativo`, os dois campos acima e os campos de conteúdo do exemplo histórico FND-02A (sem `commit_implementacao` e `commit_integracao`). Informar somente resultados confirmados e limites; não incluir segredos.
4. Executar `python tools/registrar_validacao.py docs/validacoes/<ID>.json` para visualizar as diferenças sem gravar.
5. Conferir a prévia e repetir com `--aplicar`. Revisar `git diff`, depois realizar o commit e merge manualmente.

A ferramenta recusa manifestos ativos de outra branch, outro HEAD ou da main. O HEAD registrado é a base anterior ao commit, não o hash da implementação. O manifesto ativo deixa de ser aplicável após o commit. Um manifesto histórico, como FND-02A, confere se o commit da implementação é ancestral do commit de integração e se este está na main local; nunca modifica documentos, inclusive com `--aplicar`. Isso não comprova por si só a execução dos testes.

## Preservação de documentos

A ferramenta atualiza a última coluna da tarefa-pai no roadmap, as seções Baseline e Próxima ação no estado atual e blocos identificados por tarefa no diário e nas evidências. Repetir o mesmo manifesto no mesmo HEAD e branch não deve gerar mudanças adicionais. Registros manuais reconhecidos por títulos no diário ou por títulos de homologação nas evidências bloqueiam a gravação; a detecção não é semântica e pode exigir revisão humana. O campo baseline deve conter todas as informações de referência e limites vigentes, ou use baseline_acrescimo conforme DOC-02A. Não reutilizar o mesmo HEAD/branch para entregas distintas e independentes. Em checkpoint consolidado autorizado, usar um manifesto canônico por branch/relatório, com referências nas evidências individuais, sem duplicar a contagem da suíte. Se o patch de fechamento já contiver os documentos preparados, executar a prévia para verificar o vínculo ao relatório integral e a idempotência antes de integrar; não gravar novamente se nenhuma alteração for necessária.

Não executa testes, não verifica a veracidade dos resultados declarados, não cria commits, não altera código de execução, não atualiza ADR; CHANGELOG só é atualizado com os campos opcionais DOC-02A abaixo. A gravação é por arquivo, não uma transação conjunta; em caso de falha conferir o diff. A ferramenta exige Python 3.10+ e Git e não usa dependências externas.

## DOC-02A — campos opcionais para novas entregas

- `baseline_acrescimo`: texto de uma linha acrescentado ao baseline existente sem copiar todo o histórico. Use em vez de `baseline`, nunca ambos; repetir o mesmo acréscimo no final é idempotente. A informação deve registrar a entrega anterior integrada e o novo aceite conforme aplicável, sem declarar merge futuro como realizado.
- `changelog_pendente` e `changelog_final`: par de linhas completas, começando por `- ID: `. A entrada única deve estar em `## Não lançado` e corresponder exatamente a uma das duas linhas. A prévia inclui a alteração; se divergente, recusa antes da gravação. Não altera entradas históricas. Os campos são opcionais e devem ser informados em conjunto.
- `validacao_sha256`: SHA-256 dos bytes do arquivo integral `relatorios/desenvolvimento/validacao.json` (por exemplo, `Get-FileHash -Algorithm SHA256` no Windows). Quando fornecido, a ferramenta exige o relatório integral local com hash correspondente, schema 2 aprovado, branch/HEAD do manifesto, etapas aprovadas, entradas estáveis e impressão digital técnica atual igual, além do pacote desktop quando registrado. Confere novamente antes da gravação. Não autentica o relatório nem verifica a veracidade de cada declaração manual; preserve o original até o registro.

Os blocos novos usam quebras Markdown explícitas sem espaços ao fim da linha. Com esses campos, o fluxo habitual não necessita de script finalizador externo. Manifestos legados continuam aceitos; o modo histórico continua sem gravação. Prévia, revisão e `--aplicar` continuam obrigatórios no fluxo. Não executa testes ou commit; as gravações continuam por arquivo e não transacionais.
