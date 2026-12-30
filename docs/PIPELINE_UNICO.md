# Pipeline único de validação e artefatos

- **Validate Windows** roda em push na `main`, tags `v*`, pull requests
  para a `main` e manualmente. Concorrência cancela só PR substituído;
  permissões mínimas (`contents: read`) e actions pinadas por SHA.
- **Build Windows** (tag `v*` ou manual, versão fechada) gera, do mesmo
  commit e do mesmo ZIP portátil: a definição do instalador por usuário
  (`SentinelCore.iss` + `MANIFESTO-INSTALADOR.json`, via
  `tools/installer_user.py --gerar-local`) e o `SHA256SUMS.txt` do ZIP.
  Os quatro arquivos sobem como um único artefato não assinado.
- Limites declarados: compilar o instalador com Inno Setup, assinar
  (SignPath) e publicar release continuam etapas próprias com gates;
  este pipeline não publica nada e hash não autentica o publicador.
- Publicação dos workflows exige rota com permissão de workflows
  (notebook/deploy key ou UI do dono); o GitHub App não a possui.
  Fechamento: run verde em PR e em push na `main`, skips só declarados
  com prova não elevada na mesma base.
