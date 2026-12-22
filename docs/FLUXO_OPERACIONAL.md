# Fluxo operacional — SentinelCore

Procedimento do mantenedor (Windows, PowerShell, VS Code). Antes de orientar ou alterar, leia AGENTS.md, este arquivo, Git/contexto atual, roadmap e evidências pertinentes. O contexto não substitui os fontes. Priorize blocos grandes coerentes, com checkpoints independentes; pare nos gates de Windows/VM, privilégio, mutação, licença e publicação.

## Retomada e patches

- Projeto: `C:\Projetos\SentinelCore`.
- Patches novos/corretivos: `C:\Projetos\SentinelCore-Patches\Pendentes`.
- Arquivo histórico: `C:\Projetos\SentinelCore-Patches\Aplicados` (não substitui Git).
- No terminal, confira `git status`, `git branch --show-current`, `git log -5 --oneline`. Confira base, branch, estado sujo e patch esperado. Não recrie branch existente, não reaplique patch já aplicado nem descarte alterações. Crie branch dedicada (`git switch -c feature/<nome>`) somente sobre base limpa e correta.

```powershell
$patch = "C:\Projetos\SentinelCore-Patches\Pendentes\<arquivo>.patch"
Test-Path $patch
git -c core.whitespace=cr-at-eol apply --ignore-space-change --check --whitespace=error $patch
```

Só se existir e a conferência passar, execute:

```powershell
git -c core.whitespace=cr-at-eol apply --ignore-space-change --whitespace=error $patch
git status --short
git diff --check
git diff --stat
```

Confira o diff, inclusive novos arquivos. Falha ou divergência: pare, não force nem faça rollback destrutivo.

## Metodologia (22/12/2026)

Blocos funcionais maiores e coerentes, entregas utilizáveis, reaproveitando a segurança existente sem laboratórios redundantes; testes específicos no desenvolvimento e validação consolidada no fechamento, consolidando documentação/patch e preservando evidências. Patch com SHA-256, instruções, testes, limitações e critérios; gates de autorização, push/publicação e licenciamento inalterados.

## Validação e fechamento

- `Get-ExecutionPolicy -List`: se a política efetiva permitir scripts, use `python tools/validar_projeto.py`. Se Restricted impedir e MachinePolicy/UserPolicy forem Undefined, use `python tools/validar_projeto.py --permitir-bypass` somente quando autorizado pelo mantenedor, restrito aos testes revisados e ao processo. Nunca contorne GPO/Intune nem altere política permanente.
- Preserve e envie somente `relatorios/desenvolvimento/validacao.json` integral, após revisão de dados sensíveis; mantenha os bytes originais para o vínculo do manifesto. Homologação funcional separada, critério a critério; não suponha aprovação.
- `python tools/registrar_validacao.py --contexto`; crie manifesto ativo compatível com branch, HEAD e SHA-256 do relatório. Execute `python tools/registrar_validacao.py docs/validacoes/<ID>.json` e, após revisão, `--aplicar` se houver alterações necessárias. Revise diff, commit e merge local autorizado (`merge: <ID> <descricao>`); sem push/publicação automática.
- Após merge confirmado e árvore limpa, mova os patches concluídos (inclusive corretivos/fechamento) de Pendentes para Aplicados, sem sobrescrever arquivos existentes. Não mova antes de concluir o checkpoint.

## Handoff pós-merge

```powershell
git status
git branch --show-current
git log -5 --oneline
python tools/gerar_contexto_ia.py --modo completo
```

Somente quando houver necessidade técnica de nova base (checkpoint crítico, alteração externa, divergência ou reconstrução inviável):

```powershell
$commit = git rev-parse --short HEAD
git archive --format=zip --output="../SentinelCore_base_$commit.zip" HEAD
```

Revise e envie normalmente somente `relatorios/desenvolvimento/CONTEXTO_IA.md`. A IA deve reconstruir com o último ZIP íntegro e os patches exatos disponíveis, conferir o contexto e pedir novo ZIP apenas quando necessário; não equiparar cópia reconstruída ao Git original sem prova. Se houver divergência, não prossiga sobre base incerta. Se houver alterações não integradas, o ZIP de HEAD não as contém; preserve os patches e relate o estado. Não inclua segredos ou dados de estações. Próxima ação: use o estado atual e o roadmap, reconciliados com Git e evidências; não repita etapa já integrada.

## Direção de produto aprovada

Modo simplificado padrão e detalhes técnicos expansíveis; central de segurança integrada, catálogo pesquisável de aplicativos com ícones locais, seleção visual de executável elegível e lote futuro explícito. PROT-04I a M são planejados, não homologados. Preservar limites e gates; não confundir assinatura com ausência de malware.
