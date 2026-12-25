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
   ver `docs/SEC-01A.md`. Envio dos contatos aos autores autorizado
   pelo mantenedor em 2026-12-25 pelos canais públicos (issues dos
   repositórios de origem); fechar só com resposta registrada —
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

- **DESK-47 — Popup opcional de aviso de atualização**: opção desligada
  por padrão em Configurações; com o aceite do usuário, consulta limitada
  às releases oficiais ao abrir e popup informativo quando houver versão
  maior, sem baixar nem instalar nada automaticamente (o fluxo de
  atualização continua sendo o de duas etapas do DESK-26). Detalhe e
  critérios de aceitação no `ROADMAP.md`. Não bloqueia a estável.
