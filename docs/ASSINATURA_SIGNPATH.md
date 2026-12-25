# Assinatura gratuita — SignPath Foundation (preparado, não enviado)

Estado em 2026-12-25: **preparado, nada submetido**. A submissão é do
mantenedor (Dev). Enquanto isso, releases seguem não assinadas, com
aviso honesto de SmartScreen; assinatura não prova segurança.

## Condições da SignPath Foundation (conferidas em 2026-12-24)

Fonte: termos públicos da SignPath Foundation para projetos open
source (signpath.org/terms.html).

- Sem malware nem programas potencialmente indesejados.
- Licença OSI aprovada, sem dual-licensing comercial, para **todos**
  os componentes; nenhum componente proprietário.
- Projeto mantido ativamente, já lançado na forma que será assinada,
  com funcionalidade documentada na página de download.
- Equipe de assinatura é a equipe de desenvolvimento e dona do
  repositório; assinar só binários construídos do próprio código.
- MFA para todos os membros no GitHub e no SignPath; autores,
  revisores e aprovadores nomeados; revisão de contribuições externas.
- **Code signing policy** publicada na página do projeto e nas
  releases, com a atribuição "Free code signing provided by
  SignPath.io, certificate by SignPath Foundation" quando aprovado.
- Artefato construído por workflow do GitHub Actions em runner
  hospedado pelo GitHub e enviado como artifact antes da submissão;
  aprovação manual de aprovador nomeado a cada release.
- O publicador exibido será **SignPath Foundation**, não o projeto.

## Elegibilidade do SentinelCore hoje

| Condição | Estado |
| --- | --- |
| Repositório público, releases com `.exe`/ZIP | OK |
| Licença Apache-2.0 | OK para o código do mantenedor |
| Todos os componentes sem proprietário | **Bloqueado por SEC-01A** (`docs/SEC-01A.md`) |
| Build automatizado GitHub Actions | **OK**: execução #4 verde em 2026-12-25 (run 51741150592, 1 artefato); gatilho por tag ativado no DESK-48, disparo manual mantido |
| Code signing policy no README | Preparada (seção no README) |
| MFA da equipe | A confirmar pelo mantenedor |
| Aprovador nomeado por release | A definir na submissão |

## Texto de submissão (pronto para o mantenedor enviar)

> Project: SentinelCore — Windows diagnostics, maintenance,
> optimization and complementary security tool (works alongside
> Microsoft Defender; not a complete antivirus).
> Repository: https://github.com/JoaoL0pez/SentinelCore
> License: Apache-2.0 (see NOTICE for inherited-code attribution).
> Releases: per-user installer and portable ZIP with SHA256SUMS on
> GitHub Releases. Builds: GitHub Actions (windows-latest), artifact
> uploaded by the workflow before submission.
> Disclosure: SentinelCore evolved from two earlier public projects
> whose repositories had no LICENSE file; credits are preserved in
> AUTHORS.md/NOTICE and we have contacted the original authors to
> confirm the original license or obtain written authorization for
> the inherited parts under Apache-2.0 (tracked in docs/SEC-01A.md).
> We request free code signing via SignPath Foundation and will
> complete that confirmation before signing any release.

Não enviar antes de resolver SEC-01A ou declarar a ressalva na
submissão (o texto acima já a declara); esconder o ponto pode custar
a aprovação. Submissão continua sendo ato do mantenedor: MFA no
GitHub/SignPath e aprovador nomeado por release precisam estar
ativos antes do envio.

## Depois da aprovação (mantenedor)

1. Criar organização/projeto/política no SignPath e instalar o app do
   GitHub da SignPath no repositório.
2. Adicionar o segredo `SIGNPATH_API_TOKEN` no GitHub (nunca no repo).
3. Substituir a trava de `.github/workflows/signpath.yml` pela ação
   oficial `signpath/github-action-submit-signing-request` com os
   slugs configurados, submetendo o artifact do build automatizado.
4. Assinar instalador e executável, conferir assinatura e hashes,
   e só então publicar a release assinada.
