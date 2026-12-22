# DESK-17B — Histórico de detecções do Defender (candidato)

Base candidata não formalizada: cópia pós-DESK-17A+01 (snapshot local
`bc914be`), **não validada no Windows**. Merge só após validação Windows
integral na base exata e revisão cruzada sem bloqueador.

## Fonte documentada antes de codificar

- Microsoft Learn, provedor WMIv2 do Defender: namespace local
  `root\Microsoft\Windows\Defender`; `MSFT_MpThreatDetection` representa
  o estado detalhado de uma ameaça (detecções ativas e passadas, uma por
  ocorrência) e `MSFT_MpThreat` o histórico resumido por ameaça, com
  `ThreatID` (sint64, chave), `ThreatName` e `SeverityID`
  (0 desconhecida, 1 baixa, 2 moderada, 3 alta, 4 grave). A documentação
  de revisão de resultados do Defender Antivirus indica as duas classes
  via WMI e os cmdlets equivalentes `Get-MpThreatDetection`/`Get-MpThreat`.
- Campos de `MSFT_MpThreatDetection` usados: `ThreatID`,
  `InitialDetectionTime`, `ThreatStatusID` (0 desconhecido, 1 detectada,
  2 limpa, 3 quarentena, 4 removida, 5 permitida, 6 bloqueada,
  102 falha-quarentena, 103 falha-remocao, 104 falha-permissao,
  105 abandonada, 107 falha-bloqueio), `CleaningActionID` e
  `ActionSuccess`. `CleaningActionID` só é traduzido em 1/2/3
  (limpar/quarentena/remover), únicos valores inequívocos entre as
  enumerações publicadas; os demais viram `desconhecida`, sem chute.
- Campos **nunca consultados**: `Resources` (caminho do item),
  `DomainUser` e `ProcessName`. A projeção é fechada nas próprias
  consultas WQL (sem `SELECT *`), portanto caminho pessoal, usuário e
  processo não entram no processo por padrão.
- Permissão/elevação: a coleta roda no privilégio do usuário. Se a
  fonte negar acesso, o resultado é `indisponivel`
  `acesso-negado-elevacao-nao-solicitada` — elevação nunca é pedida
  para coletar. Com antivírus de terceiros (Defender em modo Passive,
  EDR Block ou SxS Passive) o histórico do Defender pode estar vazio
  ou ausente: resultado `indisponivel`
  `defender-passivo-antivirus-terceiros`, nunca "sem ameaças". Modo
  desconhecido também é `indisponivel` declarado.
- Alternativa avaliada e não usada nesta subetapa: canal de eventos
  `Microsoft-Windows-Windows Defender/Operational` (1116/1117/1118).
  A classe WMI entrega estado estruturado sem parsing de mensagem
  localizada; o canal fica como fonte complementar futura se a classe
  se mostrar instável na validação Windows.

## Coletor

`ReadDefenderHistory.cs`, somente leitura, fixture primeiro: janela
fechada de 30 dias declarada no snapshot (`InicioUtc`), limite de 50
itens com `Truncado` e motivo `limite-de-itens`, ordenação
determinística (mais recente primeiro), teto bruto de leitura,
timeout de enumeração de 8 s e prazo total de 12 s com cancelamento
cooperativo no padrão `ReadDefender`/`ReadEvents`. Fonte com estado
próprio: `consultada`, `parcial` (linha inválida, catálogo parcial ou
truncamento) ou `indisponivel` com motivo. Item minimizada: horário,
nome da ameaça conforme o Defender (nome com cara de caminho é
descartado), severidade declarada, estado fechado, ação que o
**Defender** já tomou e sucesso dessa ação. Histórico vazio consultado
é fato da janela, nunca veredito de computador limpo. Nenhuma escrita,
verificação iniciada, remoção, quarentena, restauração ou rede;
prova por teste de fronteira Python e ledger C# com linhas sintéticas
benignas (nenhuma amostra real, nenhum arquivo pessoal).

## Testes e limites

Ledger C# novo `DefenderHistoryTests`: 14 casos (projeção minimizada,
fonte fixa sem campos pessoais, vazio honesto, janela de 30 dias,
limite/truncamento, passivo de terceiros, modo desconhecido, acesso
negado sem elevação, fonte ausente, linha inválida parcial, catálogo
ausente, nome-caminho descartado, enums fechados, cancelamento).
C#/PowerShell/WPF não compilados nem executados no Linux; coleta real
somente leitura e validação Windows integral pendentes no novo
notebook, sem alvo pessoal como teste. Sem homologação declarada.
