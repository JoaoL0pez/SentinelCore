# DESK-17A-01 — Evidência (corretivo candidato)

Corretivo sobre o candidato DESK-17A (snapshot local `b6730b0` na cópia
pós-16D). Base candidata não formalizada, não validada no Windows, sem
reconciliação com HEAD canônico; merge só após validação Windows
integral na base exata e revisão cruzada sem bloqueador.

## Bloqueadores corrigidos

1. **Cobertura completa indevida com desconhecidos**: `completa` agora
   exige todas as fontes cobertas **e** zero achados
   `desconhecido`/`indisponivel`. Fonte fresca com dado parcial ou item
   não avaliado (idade/modo/WSC desconhecidos, modo passivo) é
   cobertura `parcial`. Atenção conhecida não reduz cobertura.
2. **SEC-005 passivo não é ok**: modo Passive/EDR Block/SxS Passive é
   `desconhecido` com motivo `modo-passivo-contexto-nao-confirmado` —
   pode ser legítimo com outro antivírus principal, mas esse contexto
   não foi confirmado pela vistoria; não é falha automática nem
   saudável. Flags/idades seguem `nao-avaliado-modo-passivo`.

Ledger C# `SecurityInspectionTests`: 16 → 19 casos (passivo SEC-005
desconhecido/cobertura parcial, qualquer desconhecido nunca completa,
só atenção conhecida mantém completa).

## Não executado

C#/PowerShell/WPF não compilados/executados no Linux; validação
Windows integral e homologação pendentes. Sem remoção, quarentena,
rede, verificação iniciada ou ação sobre ameaça. Gates PROT-07/08
intactos; antivírus completo segue update futuro pós-beta.
