# SVC-08B/C — candidato

SVC-01H/08A: relatorio Windows 08/12/2026 17:26:21 UTC, branch feature/integracao-servico, base e1f7c00, SHA-256 `c7a52a2d88cc0c5eaf461908ce435fe56d6f0fb3686dd50571369d89a026c49d`; 1242 testes (325 PS, 517 Python, 400 C#), 31 etapas, 21 arquivos consistentes, entradas preservadas. ServiceLab bundle `c43b439ba2874d9e14cb7e588197dff0141d9f6c2c704088c34246d05cc10894`, SDK 10.0.404, reproducibilidade isolada aprovada. Bundle desktop mudou em relacao ao checkpoint anterior, sem falha de build ou reproducibilidade; causa nao comprovada. Sem nova homologacao manual, integracao Git ou gate real.

SVC-08B/C (candidato, 08/12/2026): transferencia privada do pacote ServiceLab verificado. `tools/service_lab_transfer.py export` exige SHA-256 externo do relatorio integral schema 2, 31 etapas aprovadas na ordem esperada, ledger ServiceLab e C#, testes Python, branch/HEAD/status e impressoes digitais atuais, pacote habitual e copia de testes iguais. Cria exclusivamente `relatorios/desenvolvimento/ServiceLab-transfer.zip` sem sobrescrever; inclui apenas bytes do pacote e manifesto minimizado (sem relatorio integral). Reabre e verifica o ZIP e reconfere o contexto antes de confirmar; falha remove somente a saida criada. `verify` verifica sem extrair; `verify-extracted` confere copia extraida manualmente em diretorio novo. Ambos exigem hashes esperados obtidos independentemente do ZIP. Inventario de arquivos, ordem Windows canonica, limites 512 arquivos/64 MiB de payload, ZIP sem compressao, nomes Windows restritos e rejeicao de duplicatas, caminhos ambiguos e links/reparse observados. Diretorios vazios nao compoem o hash. Nao e assinatura, autenticacao de origem, protecao contra corrida maliciosa, instalador ou prova de ACL; uso privado por mantenedor, sem execucao, rede, WMI, SCM, remediacao ou publicacao. Quinze testes Python adicionais com bytes ficticios; previsao 1257 testes (325 PS, 532 Python, 400 C#), 31 etapas. Nenhum gate de VM fechado.

Base local reconstruida do ZIP e1f7c00 e patch SVC-01H/08A; nao equivale ao HEAD Windows. Validacao local: 24/24 testes de build/transferencia (15 novos), 86/86 validador, 18/18 registrador, 45/45 contexto, build --check e pscheck aprovados. SDK .NET ausente; nenhuma compilacao Windows ou exportacao do bundle real executada neste ambiente.

### SVC-08B/C — transferencia privada, sem execucao

Apos aplicar o checkpoint, execute a validacao integral na mesma branch e mantenha os arquivos sem alteracoes. Revise o relatorio antes de exportar. Na raiz, terminal nao elevado:

```powershell
$rel = 'relatorios/desenvolvimento/validacao.json'
$hash = (Get-FileHash -LiteralPath $rel -Algorithm SHA256).Hash.ToLowerInvariant()
python tools/service_lab_transfer.py export --report-sha256 $hash
if ($LASTEXITCODE -ne 0) { throw 'Exportacao recusada' }
$r = Get-Content -LiteralPath $rel -Raw | ConvertFrom-Json
python tools/service_lab_transfer.py verify 'relatorios/desenvolvimento/ServiceLab-transfer.zip' --report-sha256 $hash --bundle-sha256 $r.sha256_service_lab_bundle
if ($LASTEXITCODE -ne 0) { throw 'Verificacao recusada' }
```

Guarde o hash do relatorio e o hash do bundle por canal independente do ZIP, junto a evidencia original revisada. Nao reutilizar relatorio anterior apos mudanca tecnica. Se o ZIP ja existir, preserve-o ou mova-o explicitamente antes de nova exportacao; nao ha sobrescrita automatica. Na VM autorizada, com uma copia confiavel da ferramenta, execute `verify` com os dois hashes esperados; somente apos sucesso extraia manualmente em pasta nova e use `verify-extracted <pasta> --report-sha256 <hash-do-relatorio> --bundle-sha256 <hash-do-bundle>`. Nao copiar hashes apenas do manifesto interno. Isso nao autoriza executar WMI ou instalar servico; seguir gates e roteiro VM separados. Hashes nao substituem assinatura nem implantacao protegida. A verificacao presume diretorio privado e ausencia de alteracoes concorrentes hostis; nao garante seguranca entre verificacao e uso.

## Fechamento SVC-08C — 08/12/2026

Relatorio Windows UTC 2026-12-08T17:36:42.891047+00:00, SHA-256 d4703eee7d31c5359d842df84f4917d11c3095f91274811ceac1863385a25e8e: 1257 testes (325 PowerShell, 532 Python, 400 C#), 31/31 etapas aprovadas, 24 arquivos consistentes, entradas estaveis, build desktop sem avisos/erros; SDK 10.0.404. 27 testes adicionais desde SVC-05J. ZIP recebido e verificado independentemente com tools/service_lab_transfer.py verify: SERVICE_LAB_TRANSFER_OK, nove arquivos, CRC sem erro, manifesto vinculado ao relatorio e bundle; SHA-256 ZIP 0b900611e90f1fb1faff19b84f96066350479aa52f645770b00d6cd20b09d60b; bundle c43b439ba2874d9e14cb7e588197dff0141d9f6c2c704088c34246d05cc10894. Sem extracao ou execucao de binarios nesta verificacao. Aprovacao restrita a build, testes e transferencia privada. Sem nova homologacao funcional, WMI real, LocalService, sessao 0, IPC de producao, ACL protegida, SCM, remediacao, assinatura ou publicacao. SVC-G02 a G07 permanecem abertos. Integracao Git pendente. Ver `docs/validacoes/SVC-08C-CHECKPOINT.json`.
