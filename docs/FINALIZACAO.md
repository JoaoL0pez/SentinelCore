# Finalização — lista fechada até a versão estável

Estado em 2026-12-25: `v0.1.0-rc.4` é a base pública mais recente
(commit `ca47e93`), com validação Windows integral e homologação
visual registradas na evidência do DESK-54. O DESK-55 fecha o
registro honesto de assinatura/SEC-01A, homologa ações reais em
fixtures descartáveis e prepara a estável aguardando assinatura.
Isto continua sendo RC, não versão estável: nenhuma tag ou release
`v0.1.0` foi criada.

## O que falta para acabar

1. **Assinatura digital** — candidatura à SignPath Foundation
   submetida em 2026-12-25, aguardando resposta; nada assinado
   (ver `docs/ASSINATURA_SIGNPATH.md`). Se aprovada: configurar
   organização/projeto/política, segredo fora do repositório,
   trocar a trava de `.github/workflows/signpath.yml` pela ação
   oficial, assinar instalador e executável a partir do artifact
   do GitHub Actions, conferir assinatura e hashes e só então
   publicar release assinada.
2. **SEC-01A** — legado removido da árvore atual no DESK-52,
   créditos de Pedro e Davi mantidos, contatos enviados em
   2026-12-25 aguardando resposta como cortesia, histórico Git
   anterior ainda contém o material removido, silêncio não é
   autorização e não há fechamento jurídico declarado
   (ver `docs/SEC-01A.md`).
3. **Build automatizado** — verde em 2026-12-25 (run 51741150592);
   gatilho por tag ativado (DESK-48) e disparo manual mantido. É a
   origem dos artefatos para a futura assinatura.
4. **Perfil residual de teste** `C:\Users\SC21BTest` no notebook de
   validação: reconferido no DESK-55 em 2026-12-25, perfil ainda
   carregado (`Loaded=True`) e notebook sem reiniciar desde
   2026-12-22; remover só após reinício, com verificação, sem
   forçar exclusão.
5. **Máquina antiga** — verificar branch/status/log antes de qualquer
   sincronização de mão única; não criar uma segunda `main`.
6. **Versão estável `v0.1.0`** — somente depois da assinatura ou
   por decisão expressa do mantenedor de lançar sem ela, com os
   limites e a ressalva SEC-01A declarados nas notas. Rascunho das
   notas em `docs/RELEASE_V0.1.0_RASCUNHO.md`. A ordenação
   beta < rc < estável já está implementada e testada (DESK-42).

## Checklist da estável (aguardando assinatura)

- [ ] Resposta da SignPath registrada (aprovação ou recusa) em
      `docs/ASSINATURA_SIGNPATH.md`, sem declarar assinatura antes
      de ela existir e ser conferida.
- [ ] Se aprovada: workflow de assinatura ativo com slugs e
      segredo fora do repositório; artifact do GitHub Actions
      assinado; assinatura do instalador e do executável conferida
      (publicador exibido: SignPath Foundation).
- [ ] Validação Windows integral verde (5 etapas) na base exata da
      estável, relatório preservado com tamanho e SHA-256.
- [ ] Homologação visual/funcional das telas da base exata, sem
      homologar além da evidência.
- [ ] Revisão cruzada sem bloqueador técnico.
- [ ] Notas `v0.1.0` conferidas contra o código validado (escopo,
      limites, binários assinados ou não, ressalva SEC-01A).
- [ ] Instalador `.exe` + ZIP portátil + `SHA256SUMS.txt` em
      Releases, assets conferidos após publicar.
- [ ] Atualizador: caminho rc -> estável conferido (sem downgrade).
- [ ] Perfil residual removido após reinício ou pendência declarada.
- [ ] Decisão expressa do mantenedor registrada se lançar sem
      assinatura ou com a ressalva SEC-01A aberta.

## Critérios de lançamento

- Integrado não é validado, e validado não é autorizado para
  execução real nem para lançamento: cada estado exige a sua
  evidência na base exata.
- Nenhuma alegação nas notas além do que a base validada faz;
  antivírus em evolução, não completo, ao lado do Defender.
- Sem tag/release estável antes dos itens acima ou da decisão
  expressa do mantenedor.

## Pós-estável (roadmap de implantação)

- **DESK-47/50 — Popup opcional de aviso de atualização**: implementado
  no DESK-50 (opção desligada por padrão na janela de atualizações;
  consulta no máximo 1x/dia às releases oficiais somente com o aceite;
  popup informativo sem baixar nem instalar nada automaticamente).
  Ver `docs/evidencias/DESK-50-POPUP-UPDATE.md`.
- **Identidade visual própria (polimento anti-padrões genéricos de IA)**:
  executado no DESK-54 — superfícies sólidas foscas (grafite/papel
  quente), sem gradiente azul-petróleo, feixes, low-poly, glass ou glow
  neon; acento âmbar só como assinatura, raios variados por componente,
  hierarquia tipográfica consistente, tema claro quente com contraste e
  logo placa/escudo/núcleo sem hexágono/olho. Roadmap contínuo:
  homologação visual em temas/larguras, revisão de ícones por função,
  estados vazios acionáveis e copy humana progressiva em cada tela.
