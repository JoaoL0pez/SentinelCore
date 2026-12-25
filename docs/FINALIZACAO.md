# Finalização — lista fechada até a versão estável

Estado em 2026-12-25: `v0.1.0-rc.1` publicada (prerelease), validação
Windows integral verde na base exata, homologação visual 34/34, push
direto do notebook sem bundle provado e build automatizado verde
(execução #4, run 51741150592). Isto é RC, não versão estável.

## O que falta para acabar

1. **Assinatura digital** — SignPath Foundation preparado em
   `docs/ASSINATURA_SIGNPATH.md`; nada submetido. A submissão é do
   mantenedor (Dev) e depende de SEC-01A e de build automatizado no
   GitHub Actions.
2. **SEC-01A** — direitos do código herdado sem licença confirmada;
   ver `docs/SEC-01A.md`. Contatos enviados em 2026-12-25 pelas
   issues dos repositórios de origem (Pedro nº 2, Davi nº 3);
   aguardando resposta — fechar só com resposta registrada,
   silêncio não é autorização.
3. **Build automatizado** — verde em 2026-12-25 (run 51741150592);
   gatilho por tag ativado (DESK-48) e disparo manual mantido. É a
   origem dos artefatos para a futura assinatura.
4. **Perfil residual de teste** `C:\Users\SC21BTest` no notebook de
   validação: reconferido em 2026-12-25, conta removida mas perfil
   ainda carregado e notebook sem reiniciar desde 2026-12-22; remover
   após reinício e confirmar a limpeza, sem forçar exclusão.
5. **Máquina antiga** — verificar branch/status/log antes de qualquer
   sincronização de mão única; não criar uma segunda `main`.
6. **Versão estável `v0.1.0`** — somente depois de 1 e 2, ou por
   decisão expressa do mantenedor de lançar sem eles, com os limites
   declarados nas notas. A ordenação beta < rc < estável já está
   implementada e testada (DESK-42).

## Critérios da estável

- Validação Windows integral verde na base exata, relatório preservado.
- Homologação visual/funcional das telas da base exata.
- Revisão cruzada sem bloqueador técnico.
- Notas conferidas contra o código validado (limites e escopo reais).
- Instalador `.exe` + ZIP portátil + `SHA256SUMS.txt` em Releases.
- Assinatura e SEC-01A resolvidos ou ressalva expressa do mantenedor.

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
