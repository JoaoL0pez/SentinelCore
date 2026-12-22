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

## 17B — Histórico de detecções do Defender (candidato)

`ReadDefenderHistory.cs` somente leitura, fixture primeiro: fonte WMI
documentada antes de codificar (`MSFT_MpThreatDetection` +
`MSFT_MpThreat` no namespace local do Defender), projeção fechada e
minimizada nas consultas (nunca `Resources`, `DomainUser` ou
`ProcessName` — sem caminho pessoal por padrão), janela fechada de
30 dias, limite de 50 itens com truncamento explícito, ordenação
determinística, timeout/cancelamento cooperativos e fonte com estado
próprio (`consultada`/`parcial`/`indisponivel`). Antivírus de terceiros
(Defender passivo) e acesso negado são `indisponivel` declarado —
elevação nunca é pedida para coletar e histórico vazio nunca é
veredito de computador limpo. Sem escrita, verificação iniciada,
remoção, quarentena ou rede. Ver `docs/evidencias/DESK-17B.md`.

## 17C — UI de vistoria honesta (candidato)

`SecurityInspectionFlow.cs` sem WPF + `SecurityInspectionWindow.cs`:
vistoria somente leitura só por gesto explícito, progresso por fonte
(Defender, WSC/BitLocker, UAC, histórico), cancelamento sem resultado
parcial publicado, falha de fonte como desconhecido/parcial, resumo
com cobertura/horários/contagens, alertas com motivo/fonte/orientação
para a Segurança do Windows, histórico apenas descrito e detalhes
técnicos expansíveis. Resultado volátil na janela, sem persistência
nova. Textos proibidos por contrato: sem veredito de computador
limpo/protegido, sem score/percentual e sem ação sobre ameaça;
complementar ao Defender/antivírus principal, nunca substituto.
Ver `docs/evidencias/DESK-17C.md`. Corretivos 17C-01/17C-02/17C-03/17C-04/17C-05:
identidade do catálogo completa/ambígua, cobertura efetiva com
histórico consistente e alertas de histórico, confirmação em dois
gestos vinculada ao escopo; ver `docs/evidencias/DESK-17C-02.md` e `docs/evidencias/DESK-17C-03.md` (nome fechado anti-caminho, cobertura sem alertas de histórico, confirmação de uso único vinculada; 17C-04: histórico vazio declara só fonte/janela/limite e 0 itens retornados, sem conclusão sobre ameaças — ver `docs/evidencias/DESK-17C-04.md`; 17C-05: retenção máxima de 5 minutos, Clear/Dispose/nova vistoria sem publicação e cobertura completa só fresca — ver `docs/evidencias/DESK-17C-05.md`).

## 17D — Homologação integrada limitada (candidato)

Consolidação documental/regressão do conjunto 17A+01+17B+17C+01–05,
sem código de produção alterado e nenhum gate aberto. Checklist
A fixtures/fontes declaradas, B gates fora, C regressão e D aceite
em `docs/evidencias/DESK-17D.md`. Declaração limitada permitida só
após validação Windows integral e revisão cruzada sem bloqueador:
"vistoria somente leitura com fixtures e fontes declaradas; nenhuma
detecção própria, remoção ou quarentena", com ressalva de retenção
volátil de até 5 minutos **só do resultado** — registros na fonte
(Defender/Central de Segurança) seguem a retenção própria do
Windows/Defender, sem apagamento/expiração pelo SentinelCore, e a
janela de consulta de 30 dias não é garantia de retenção da fonte
(17D-01). Homologação visual não executada.
