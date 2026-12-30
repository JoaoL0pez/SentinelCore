# DESK-65 — Backup com versão escolhível e retenção segura

Candidato local, sem release. Complementa DESK-33/53 e UX-4c sem
substituí-los.

## O que muda

- **Versões escolhíveis**: `ListVersions`/`ListExternalVersions`
  listam as versões da pasta protegida (local ou destino externo),
  mais recentes primeiro, com data de criação, completa ou **parcial**
  declarada, nº de arquivos e bytes. Teto de listagem de 50 versões.
- **Restaurar versão escolhida**: `RestoreVersion`/
  `RestoreExternalVersion` restauram a versão selecionada (não só a
  última), com as mesmas regras de sempre: consentimento explícito,
  verificação SHA-256 do manifesto antes de restaurar e preservação
  dos arquivos atuais diferentes em `pre-restore-<stamp>`. Versão
  parcial restaura o que contém, declarada parcial na escolha e na
  confirmação.
- **Id fechado**: o id da versão é o nome carimbado do snapshot
  (`yyyyMMdd-HHmmss[-n]`). Caminho, separador ou traversal é recusado
  antes de tocar o disco; versão inexistente resolve `null`, nunca
  inventada.
- **Retenção segura**: completa e parcial têm retenção independente —
  5 versões completas + a parcial mais recente. **Criar uma versão
  parcial nunca apaga uma completa**: na criação parcial, só parciais
  antigas além da mais recente são removidas. Na criação completa,
  completas além de 5 e parciais além da mais recente são removidas.
- **Última versão honesta**: verificar/restaurar "último" prefere a
  completa mais recente; parcial mais nova não esconde completa
  anterior. Sem nenhuma completa, usa a parcial mais recente.
- **Desconhecido nunca apagado**: diretório com manifesto ilegível
  não é listado como versão nem removido pela retenção.
- Janela nativa de escolha (`BackupVersionWindow`) nos fluxos local e
  externo; selecionar não é consentimento — a confirmação nativa
  quantificada (versão, completa/parcial, arquivos, bytes) continua
  obrigatória. Página integrada UX-4c ganha as ações
  `RestaurarVersaoLocal`/`RestaurarVersaoExterna` atrás da flag,
  consentimento nativo, id opaco do host.

## Limites declarados

- Manifesto é checksum, não autenticação: mesmo usuário pode alterar
  backup e manifesto juntos.
- Snapshot no mesmo disco não protege contra falha/ransomware nesse
  disco; backup não é garantia de recuperação.
- Limites fechados preservados: 512 arquivos, profundidade 8,
  256 MiB/arquivo, 2 GiB total; truncamento declarado.
- Homologação interativa da janela de escolha (foco, alto contraste,
  Narrator, DPI) pendente; testes são fixtures descartáveis não
  elevadas.
