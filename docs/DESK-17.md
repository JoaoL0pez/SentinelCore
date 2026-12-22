# DESK-17 — Vistoria de segurança/malware somente leitura

Escopo da beta: vistoria somente leitura com alertas, junto com o
Defender ou antivírus principal, nunca no lugar. Antivírus completo
(motor próprio, tempo real, quarentena, remoção) é update futuro
pós-beta, com gates PROT próprios.

## 17A — Modelo fechado de vistoria (candidato)

`SecurityInspection.cs` puro, sem WPF/WMI e sem nova coleta: consolida
snapshots existentes (Defender, WSC, BitLocker, UAC) em 12 achados de
IDs estáveis SEC-001–SEC-012, cada um com fonte, horário de coleta,
estado fechado (`ok`/`atencao`/`desconhecido`/`indisponivel`), motivo e
orientação. Cobertura completa/parcial/indisponível derivada das fontes
realmente consultadas e frescas (validade de 5 minutos); completa exige
zero achados desconhecido/indisponível (corretivo 17A-01); snapshot
expirado ou do futuro é desconhecido, nunca estado atual.

Limiares declarados (escolha de produto revisada, não fato do Windows):
assinatura acima de 7 dias, verificação rápida acima de 14 dias e
verificação completa acima de 30 dias geram atenção; idade desconhecida
é desconhecido, nunca ok. Modo Passive/EDR Block/SxS Passive é
desconhecido `modo-passivo-contexto-nao-confirmado` (corretivo 17A-01):
pode ser legítimo com outro antivírus principal, mas não é ok sem
confirmar esse principal, nem falha automática;
flags e idades do Defender não são avaliadas nesse modo. Sem score, sem
percentual, sem veredito de computador limpo/protegido e sem ação sobre
ameaça: nenhuma escrita, processo, rede, verificação iniciada, remoção
ou quarentena neste bloco.

Base candidata não formalizada (pós-16D, não validada no Windows);
merge só após validação Windows integral na base exata e revisão
cruzada sem bloqueador. Ver `docs/evidencias/DESK-17A.md` e `docs/evidencias/DESK-17A-01.md`.

## Próximas subetapas

- 17B: histórico de detecções do Defender, coletor somente leitura
  com fixture primeiro e minimização.
- 17C: UI de vistoria honesta.
- 17D: homologação integrada limitada e regressão.
