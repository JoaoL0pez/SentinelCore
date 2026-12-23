# Assinatura gratuita — SignPath Foundation (preparado, não enviado)

Estado: **preparado, nada enviado**. O envio da solicitação e a configuração
dependem do mantenedor (Dev).

## Por que SignPath
Projeto open source pode solicitar assinatura de código gratuita à SignPath
Foundation. Assinatura reduz avisos do SmartScreen; não prova segurança.

## O que já está pronto
- Repositório público open source (Apache-2.0), releases com `.exe`/ZIP e SHA256SUMS.
- Workflow manual `.github/workflows/signpath.yml` (somente `workflow_dispatch`,
  com trava que falha até a aprovação; nenhum gatilho automático).

## Passos do mantenedor (não executados)
1. Solicitar aprovação em signpath.org para o SentinelCore.
2. Após aprovação, configurar organização/projeto/política no SignPath.
3. Adicionar o segredo `SIGNPATH_API_TOKEN` no GitHub (nunca no repositório).
4. Substituir a trava do workflow pela ação oficial de submissão e assinar
   instalador e executável, conferindo assinatura e hashes antes da release.

Enquanto isso, releases seguem não assinadas, com aviso honesto de SmartScreen.
