# DESK-17D-01 — Corretivo documental: retenção da fonte ≠ resultado

Base: cópia pós-DESK-17D (snapshot local `bac8422`, base candidata
não formalizada, **não validada no Windows**). Nenhum código de
produção alterado; nenhum gate aberto.

## Ressalva corrigida

A declaração/checklist do 17D dizia "retenção da fonte/resultado"
e "retenção volátil de até 5 minutos" sem distinguir os dois
planos, podendo sugerir que o SentinelCore apaga/expira os
registros na fonte. Correção:

- 5 minutos = só a cópia volátil do resultado no SentinelCore
  (descarte ao expirar/fechar/Clear/Dispose/nova vistoria, sem
  persistência/exportação/envio).
- Registros na fonte (histórico do Defender, Central de
  Segurança) seguem a retenção própria do Windows/Defender; o
  SentinelCore não os apaga, expira nem controla.
- Janela de consulta de 30 dias/limite de 50 não é garantia de
  retenção da fonte nem prova de ausência fora dela.

Atualizados `docs/evidencias/DESK-17D.md` (checklist A e declaração
D), `docs/DESK-17.md`, CHANGELOG e teste de fronteira
`test_desk17d_limited_homologation_declaration` exigindo a
distinção. Declaração limitada inalterada no mérito; homologação
visual/funcional e validação Windows não executadas.
