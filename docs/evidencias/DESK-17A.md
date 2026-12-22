# DESK-17A — Evidência (candidato)

Modelo fechado de vistoria de segurança somente leitura sobre a cópia
pós-DESK-16D (snapshot local `f6d6717`). Base candidata não formalizada,
não validada no Windows, sem reconciliação com HEAD canônico; merge só
após validação Windows integral na base exata e revisão cruzada sem
bloqueador.

## Entregue

- `SecurityInspection.cs` puro, sem WPF/WMI e sem nova coleta:
  consolida Defender/WSC/BitLocker/UAC em SEC-001–SEC-012 com fonte,
  horário, estado fechado, motivo e orientação por achado.
- Cobertura completa/parcial/indisponível das fontes consultadas e
  frescas (validade 5 min); fonte não consultada é indisponível,
  consultada sem dado ou expirada é desconhecido.
- Limiares declarados: assinatura > 7 dias, verificação rápida > 14
  dias, verificação completa > 30 dias geram atenção; no limiar é ok;
  idade desconhecida nunca é ok.
- Passivo legítimo: Passive/EDR Block/SxS Passive é contexto possível
  de outro antivírus principal; flags/idades do Defender ficam
  desconhecido `nao-avaliado-modo-passivo`, sem inferência causal com
  o WSC.
- Desconhecido nunca saudável: modo, idade, WSC e BitLocker sem dado
  são desconhecido/indisponível com motivo explícito.
- Sem score, sem percentual, sem veredito limpo/protegido, sem botão
  de ação sobre ameaça; declaração de complementaridade ao Defender.
- Prova de não-escrita por teste de fronteira Python: sem registro,
  processo, rede, arquivo, WMI novo, MpCmdRun, verificação iniciada,
  remoção ou quarentena no modelo.
- Ledger C# novo `SecurityInspectionTests`: 16 casos.

## Não executado

C#/PowerShell/WPF não compilados/executados no Linux; validação
Windows integral e homologação pendentes. Nenhuma coleta real nova,
nenhuma detecção própria, remoção ou quarentena. Gates PROT-07/08
intactos; antivírus completo segue update futuro pós-beta.
