# DESK-53 — Quarentena gerenciável, backup externo, feed assinado

Base: `54b5aca` (DESK-52). Pedido do mantenedor em 2026-12-25.

## O que entrou
- **Quarentena gerenciável** (`QuarantineManager.cs`/`QuarantineWindow.cs`):
  lista itens do antivírus e sessões de limpeza pelos manifestos
  (nome, veredito/escopo, tamanho, data, origem), restaura pelo Desfazer
  consentido existente e exclui permanentemente só com confirmação
  irreversível explícita, reconferindo SHA-256 (antivírus) ou removendo
  só arquivos listados no manifesto (limpeza). Nunca automático/por idade.
- **Backup externo** (`RansomwareBackup.cs`): destino escolhido pelo
  usuário (ex.: disco externo), snapshots em subpasta dedicada
  `SentinelCore-BackupRansomware`, destino dentro/contendo a pasta
  protegida recusado, mesmo disco declarado na confirmação, restauração
  externa preservando arquivos atuais diferentes.
- **Feed assinado** (`SignatureFeed.cs`, schema 2): ECDSA P-256/SHA-256,
  chave pública embutida, privada fora do repositório (custódia do
  mantenedor no notebook; rotação exige nova release). Feed sem
  assinatura válida é recusado (fail-closed), inclusive cópia local
  antiga sem assinatura, com aviso visível. Assinar com
  `tools/assinar_feed.py <chave-privada.pem>` (openssl). Feed oficial
  republicado assinado na versão 2026.12.25.1 (só EICAR).

## Limites honestos
- Exclusão permanente é irreversível; restaurar item sinalizado pode
  trazer arquivo perigoso de volta (aviso na janela).
- Backup externo no mesmo disco não protege contra esse disco; destino
  removível precisa estar conectado para criar/restaurar.
- Assinatura do feed prova origem/integridade do feed, não que um
  arquivo sem assinatura correspondente esteja limpo. Binários seguem
  não assinados (SignPath submetido, aguardando resposta).
