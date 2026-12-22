# DOC-03 — Manual de geração de contexto para IA

Este é o manual versionado em `docs/GUIA_GERACAO_CONTEXTO_IA.md`. O contexto a compartilhar com outra IA é o arquivo gerado em `relatorios/desenvolvimento/CONTEXTO_IA.md`. Consulte `docs/CONTINUIDADE_IA.md` para o fluxo completo de desenvolvimento.

Na raiz do projeto (Python 3.10+ e Git):

```powershell
python tools/gerar_contexto_ia.py
python tools/gerar_contexto_ia.py --interativo
python tools/gerar_contexto_ia.py --modo tecnico
python tools/gerar_contexto_ia.py --modo tarefa --tarefa FND-02B
python tools/gerar_contexto_ia.py --modo completo
```

A saída local é `relatorios/desenvolvimento/CONTEXTO_IA.md`, ignorada pelo Git e substituída a cada geração. O modo resumido é padrão; os modos ampliam os documentos consultados. O modo tarefa usa um mapa explícito de módulos, não uma análise semântica. O modo completo inclui mais documentação, não é um backup nem uma cópia integral do código. Trechos e listas podem ser truncados; os limites de caracteres são aproximações, não contagens de tokens.

## Menu interativo

Use `--interativo` para escolher no terminal: 1 (resumido, padrão ao pressionar Enter), 2 (técnico), 3 (por tarefa; informe o ID, como FND-02B) ou 4 (completo). A opção 0 cancela sem sobrescrever a saída existente; Ctrl+C também cancela. Os comandos diretos continuam sem perguntas, adequados para automações. Não combine `--interativo` com `--modo` ou `--tarefa`. Cada geração bem-sucedida substitui o mesmo arquivo de saída.

## Evidência e integridade

Git atual (branch, HEAD, estado limpo/sujo, histórico de hashes e pais) é separado do último relatório técnico. As integrações reconhecidas são commits de merge no primeiro pai de `main`, com assunto no formato `merge: <ID> <descrição>` e ID válido FND, DOC, DESK, SVC, PROT, SEC ou UPD. A descrição não é exportada nem precisa coincidir com um catálogo. A ausência de reconhecimento não comprova ausência de integração; a presença não comprova aceite. Não altera Git nem executa testes ou manutenção.

DOC-03A: a seção de evidência documental consulta o manifesto da última entrega reconhecida na árvore do próprio merge, exigindo ID correspondente e base igual ao primeiro pai. A contagem de critérios numerados é uma declaração histórica do manifesto, não prova independente de execução ou aprovação atual. Manifestos ausentes, inválidos, incompletos ou em formatos legados exigem consulta manual. O relatório técnico permanece separado e não é reescrito.

A DOC-02 passa a gerar relatório schema 2, com SHA-256 de nomes relativos e bytes dos arquivos técnicos abrangidos: fontes PowerShell/HTML/JS/CSS em `src`, Python/PowerShell em `tools`, Python/PowerShell/JSON/TXT/CSV em `tests` e os três artefatos gerados. Links e diretórios ocultos/cache não são percorridos. A validação compara entradas antes/depois e o conjunto técnico após o build e após os testes, bloqueando aprovação em caso de mudança detectada. Não é uma garantia contra mudanças transitórias, adulteração do relatório ou dependências externas não abrangidas. Mudanças de bytes (inclusive CRLF) podem exigir nova validação. Relatórios schema 1 permitem comparar apenas o artefato quando há SHA-256, não confirmar todos os fontes. A coincidência do hash não substitui homologação funcional.

## Privacidade e continuidade

O contexto não inclui logs, backups, configurações, relatórios operacionais, dados brutos stdout/stderr, remotes ou e-mails Git. Inclui nomes de arquivos técnicos, identificadores Git, resumo de etapas e trechos dos documentos explicitamente selecionados. Revise o resultado antes de compartilhar: nenhum filtro garante que documentação escrita manualmente ou nomes de arquivos não contenham informação privada. Não enviar dados de estações nem segredos. A IA deve ler AGENTS.md, consultar o código relevante e distinguir hipóteses de evidências. Documentos podem refletir o estado pré-commit: confira Git atual no resumo.

Teste: `python tests/test_gerar_contexto_ia.py`. Validação completa: `python tools/validar_projeto.py` (opção de Bypass somente se autorizada, conforme DOC-02). Gere o contexto novamente após commit/merge, sem precisar repetir testes se o objetivo for apenas registrar o Git atual.

## DOC-02A — modo resumido seletivo

O comando padrão continua o mesmo. O modo resumido agora mostra até cinco merges reconhecidos, total de etapas e testes em etapas aprovadas quando disponíveis, até dez etapas não aprovadas, integridade técnica e de artefatos, homologação histórica e próxima ação documentada (que pode anteceder o merge). Não copia a lista completa dos arquivos nem trechos do baseline histórico. Para consultar o histórico e os módulos em detalhe, use `--modo tecnico`, `--modo tarefa --tarefa ID` ou `--modo completo`. As verificações de integridade não foram removidas; o resumo não substitui os arquivos e o relatório integral. A ação documentada é limitada a 1600 caracteres; revise o conteúdo antes do envio.

## DOC-03B — reconhecimento das novas frentes

DOC-03B, validada tecnicamente no Windows no checkpoint SVC-02B, corrige a omissão do checkpoint SVC-01B no contexto pós-merge. Reconhece SVC, PROT e SEC também no modo tarefa e menu, sem expor assunto de commit ou relaxar a validação do manifesto. Exemplo: `python tools/gerar_contexto_ia.py --modo tarefa --tarefa SVC-02A`. A evidência continua histórica, não uma homologação automática. A correção não altera commits antigos. DOC-05 (candidato): as contagens do modo resumido são calculadas em memória a partir de validacao.json integral; nenhum relatório JSON resumido é gerado.

A confirmação manual do reconhecimento no contexto pós-merge ainda é necessária; a regressão desktop 7/7 não a substitui.

## DOC-03C — manifestos de checkpoints consolidados (candidato)

Quando o manifesto canônico `<ID>.json` não existir na árvore do merge, admite-se `<ID>-CHECKPOINT.json` com ID interno correspondente. Se o arquivo canônico existir, sua invalidade não autoriza fallback. O vínculo usual continua exigindo a base igual ao primeiro pai. Exclusivamente para o sufixo consolidado, admite-se merge de dois pais com árvores idênticas entre si e ao merge, ancestral comum único igual à base declarada e manifesto ausente desse ancestral. Essa exceção cobre commits independentes do mesmo conteúdo antes do merge formal; não aceita árvores divergentes ou manifesto preexistente no ancestral. A fonte continua sendo o commit integrado, não a cópia local. Nenhuma homologação nova é inferida; o relatório técnico permanece independente. Verificação local em Git descartável; confirmação Windows e histórico real pendentes.

## DOC-03D — fluxo operacional prioritário (candidato)

Todos os modos apresentam `docs/FLUXO_OPERACIONAL.md` integral (limite 4500 caracteres) e a próxima ação de ESTADO_ATUAL antes de históricos. Ausência é explícita; fluxo vazio ou acima do limite recusa geração para evitar corte silencioso. Próxima ação de até 1600 caracteres, corte sinalizado; confira Git se o texto for anterior ao merge. Resumido passa de 6000 para 12000 caracteres; demais limites mantidos. Contexto essencial acima do orçamento é recusado, não cortado. Não exporta stdout/stderr nem dados de runtime. Gerar nos quatro modos, confirmar comandos e caminhos mesmo com documentos longos, testar retomada em novo chat após merge. Nenhuma aprovação técnica Windows ou homologação de novo chat inferida.

## PROT-04K/L — resolução, orçamento e progresso (candidato)

PROT-04K/L (candidato): fonte adicional InstallLocation + nome exato do registro + .exe, somente em raízes de programas locais, até 128 consultas de atributos/3 s cooperativos, sem enumeração ou execução; conflito positivo com DisplayIcon bloqueia a sugestão. Confirmação do arquivo e origem explícita; SHA-256 até 64 MiB, buffer de 64 KiB, progresso por bytes e prazo cooperativo de 20 s. Authenticode permanece até 16 MiB; acima disso, se solicitado em EXE/DLL, estado limite_tamanho sem chamada ao provedor; SHA-256 permanece independente. Não comprova executável principal, ausência de malware, cobertura total ou segurança contra corridas de caminho. Candidato Windows pendente.

Reconhece especificamente merges PROT-04J/L e PROT-04K/L, ou IDs com hífen, usando manifestos canônicos PROT-04J-L-CHECKPOINT e PROT-04K-L-CHECKPOINT; demais IDs continuam no formato anterior. Reconhecimento não comprova homologação.
