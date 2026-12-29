# DESK-62 — Segurança do desfazer da limpeza de sistema

Relato público (LinkedIn, Marlon Ferreira, 2026-12-28): o helper elevado
`--desfazer-limpeza-sistema` lia `manifesto.json` da quarentena em
`C:\ProgramData\SentinelCore\QuarentenaSistema` sem assinatura/ACL e o
`Undo` genérico só validava o destino dentro da raiz do `baseKind`
(ex.: `C:\Windows`), sem revalidar categoria nem extensões bloqueadas.
Um usuário comum poderia forjar uma sessão `system-*` e, no próximo
desfazer com UAC, plantar uma DLL em `C:\Windows\System32`.

## Confirmação no código (base RC6 `11c3b45`)

Confirmado. `DeepCleanup.Undo` aceitava qualquer categoria/baseKind do
manifesto, sem `SystemCategoryById`, sem `BlockedExtensions`, sem hash;
a quarentena de sistema era criada com ACL herdada de ProgramData.

## Correção

- Manifesto schema 2 com SHA-256 por arquivo (usuário e sistema).
- Desfazer de sistema separado (`UndoSystem`), fail-closed: schema,
  sessão e escopo conferidos; categoria precisa existir no catálogo
  fechado, `baseKind` precisa ser o da categoria, destino precisa ficar
  dentro da raiz da própria categoria, extensão precisa estar na lista
  da categoria e executáveis (`.exe/.dll/.sys/...`) são sempre
  recusados; hash e tamanho conferidos antes de mover qualquer arquivo;
  um item inválido recusa a sessão inteira.
- Sessões legadas (schema 1, sem hash) não são desfeitas com elevação.
- ACL protegida em `ProgramData\SentinelCore` e `QuarentenaSistema`:
  dono Administradores, herança cortada, escrita só
  Administradores/SYSTEM, leitura para Usuários (a interface sem
  elevação continua listando sessões). Árvore pré-existente com dono
  usuário comum é recusada, nunca adotada. Sessão e arquivos
  quarentenados recebem a mesma proteção.
- Desfazer do usuário também revalida categoria/padrão/extensão/hash.
- Ancestrais com reparse point (junction/symlink) recusados na origem
  e no destino; `:` (ADS), ponto/espaço final recusados no caminho.

## Testes

- Novos: `SystemUndoSecurityTests` (8 checks) — DLL forjada fora da
  categoria, executável dentro da categoria, extensão fora da lista,
  manifesto legado, hash adulterado, baseKind divergente, sessão
  válida restaura, sessão de usuário forjada recusada. Fixtures
  descartáveis, sem tocar ProgramData/Windows reais; verificação de
  ACL exige execução elevada no Windows e não roda na fixture.
- Validador atualizado (ledger DESK-62, total C# 1.156 → 1.164).
- Python local: `tests.test_validar_projeto` verde (129 testes).
- Não executado ainda: build/testes C# e validação Windows 5/5
  (notebook offline em 2026-12-28) — não publicar release sem isso.

## Bloco 1 de estabilização — integração e junction (28/12/2026)

Integração DESK-60 (`939eca1`) + DESK-63 + DESK-62 numa única linha,
fechando o bloqueador do revisor e AUD-02 da auditoria:

- Cadeia de diretórios segurada por handle: cada componente desde a
  raiz do volume é aberto com `FILE_FLAG_OPEN_REPARSE_POINT`, recusado
  se for reparse point/device/offline, com caminho final conferido
  exatamente e sem share-delete enquanto segurado. Junction em
  `ProgramData\SentinelCore`, `QuarentenaSistema`, sessão ou ancestral
  de categoria/destino é recusada antes de criar/endurecer/mover e a
  ACL do alvo da junction nunca é tocada.
- ACL aplicada e lida pelo handle (`SetSecurityInfo`/`GetSecurityInfo`),
  DACL protegida e não nula exigida, dono Administradores/SYSTEM,
  escrita só Administradores/SYSTEM, leitura para Usuários, ACE herdada
  recusada. Verificação cobre quarentena, sessão, subpastas e manifesto.
- Hash/tamanho revalidados antes de consultar o destino e de novo
  imediatamente antes de cada `File.Move`, com a cadeia do destino
  segurada por handle e sem sobrescrever destino existente.
- Blocklist de executáveis ampliada (`.msix/.appx/.hta/...`) e arquivo
  sem extensão recusado no desfazer elevado.
- Helper elevado retorna código estruturado: 0 concluído, 2 parcial,
  1 recusado; a interface mostra parcial sem declarar sucesso total.
- Testes DESK-62 ampliados de 8 para 12 checks (pacote instalador,
  sem extensão, ADS e junction recusada sem tocar o alvo); ledger C#
  1.164 → 1.168. Suíte Python local completa verde: 702/702.
- Residual declarado: SHA-256 é checksum sem chave — a fronteira é a
  ACL forte + revalidação por categoria; TOCTOU residual é o intervalo
  entre a última revalidação e o `File.Move` por caminho, mitigado por
  cadeia de destino segurada, quarentena somente-admin e não-sobrescrita.

### Reforço pós-revisão independente (Bloco 1)

- Política de ACL exata e fechada: dono Administradores/SYSTEM, DACL
  protegida presente e exatamente três ACEs de permissão
  (Administradores/SYSTEM controle total, Usuários somente leitura),
  sem ACE herdada, de negação, SID extra ou máscara extra; DACL
  nula/vazia nunca passa. Verificação cobre também cada arquivo
  guardado da sessão.
- Criação de diretório protegido atômica já com o descritor de
  segurança final (`CreateDirectoryW` + `SECURITY_ATTRIBUTES`), sem
  janela de ACL herdada; folha plantada na corrida cai na abertura
  conferida e é recusada por reparse/dono, nunca adotada.
- Desfazer elevado é somente verificação: não cria nem re-endurece as
  raízes antes de validar; árvore plantada é recusada sem mutação.
- Inventário exato da sessão no desfazer (arquivo extra ou ausente
  recusa tudo), manifesto com teto de 8 MiB e nome único (hardlink
  recusado), arquivo guardado/origem com hardlink nunca movido nem
  re-ACLado, `bytes` por item limitado sem overflow.
- `sessionId` de sistema com 128 bits aleatórios e formato fechado
  validado em todos os pontos de entrada de produção (mata ADS,
  travessia e apelidos); manifesto gravado com `CREATE_NEW` (symlink
  plantado recusado) e `ultima-sessao.txt` com reparse recusado.
- Arquivo quarentenado de dono usuário comum tem o dono trocado para
  Administradores com `SeTakeOwnership`/`SeRestore` habilitados só ao
  redor da escrita da ACL e estado do token restaurado depois.
- Scan de sistema recusa categoria com ancestral reparse point.
- Testes DESK-62 ampliados de 12 para 16 checks (inventário extra,
  hardlink, formato de sessão, política exata de ACL); ledger C#
  1.168 → 1.172.
- Residuais declarados: hash continua checksum sem chave dependente
  da ACL forte; `File.Move` por caminho mantém janela TOCTOU mitigada
  (cadeias seguradas, quarentena somente-admin, não-sobrescrita, hash
  imediatamente antes); parcial não é retomável automaticamente;
  leitura para Usuários expõe nomes/manifesto a usuários locais por
  desenho da listagem; ACL exata pode recusar (fail-closed) em
  ambientes com GPO que adicione ACEs. Prova em Windows real
  (ACL/junction/conta padrão/admin distinto) é critério de fechamento
  do bloco e não é declarada sem evidência.
