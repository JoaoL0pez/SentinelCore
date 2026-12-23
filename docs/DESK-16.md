# DESK-16 — Soluções rápidas / reparos

Catálogo fechado inicial: spooler de impressão (`servico:Spooler`),
serviço de áudio (`servico:Audiosrv`) e Explorer do usuário atual
(`processo:explorer.exe`). Fora do bloco, com gate próprio: limpeza de
DNS, sincronização de horário, atualização do Defender/Windows Update,
serviços além do catálogo, alteração de tipo de inicialização, parada
definitiva, processos de terceiros, SFC/DISM e reset de rede.

## 16A — Elegibilidade somente leitura (candidato)

`RepairPlan.cs` sem WPF: identidade exata byte a byte (alias de caixa é
duplicado/inelegível, nunca resolvido), estados fechados
(`em-execucao`/`parado` elegíveis; transitorios, desconhecido e
inesperado inelegíveis com motivo explícito) e tipos de inicialização
fechados (serviço só `automatico`/`automatico-atrasado`/`manual`;
`desabilitado` nunca elegível — corretivo DESK-16A-01 —, desconhecido/
inesperado inelegíveis; Explorer só `nao-aplicavel`), fonte consultada e escopo
exato exigidos (Explorer só `usuario-atual`), item ausente inelegível,
fora do catálogo contado e nunca elegível. Snapshot com validade de
sessão de no máximo 2 minutos; expirado ou futuro torna tudo
inelegível. Seleção inicialmente vazia, limites 1–3, sem recomendação
automática e sem promessa de correção ("reiniciar pode restabelecer;
não comprova causa").

Semântica honesta de ação: serviço parado = `iniciar` (nunca
"reiniciar"); em execução = `reiniciar`; Explorer = `iniciar-shell` /
`reiniciar-shell`. Explorer é **irreversível quanto ao estado anterior
exato**: janelas do shell fecham e não há Desfazer exato — relançar não
restaura janelas, posições ou estado da sessão. Avisos por item:
spooler pode interromper impressões e afetar a fila; áudio pode
interromper reprodução e afetar dependentes; estado do serviço é
restaurável, trabalho em curso não é garantido.

Prova de não-escrita/não-execução por teste de fronteira (sem APIs de
serviço/processo/registro no plano). Produção bloqueada; nenhuma
execução real neste bloco.

## Base e gates

Base canônica declarada: cópia pós-DESK-15D (snapshot local `3ca8746`),
**não validada no Windows** — DESK-15B/C/D e este candidato aguardam
validação Windows integral no novo notebook e reconciliação de base
antes de qualquer merge. Execução real de reparo, mesmo spooler/
Explorer, é gate próprio pós-16D, item a item, com autorização
específica e snapshot persistido validado. Integrado ≠ validado ≠
autorizado para execução real.

## 16B — Sessão one-shot em fixture (candidato)

`RepairSession.cs` sem WPF e sem API real de serviço/processo:
confirmação vinculada (sessão, digest seleção/ação/snapshot, principal,
escopo fechado, ≤ 2 min; inválida/expirada consome), snapshot exato,
releitura pré-ação, ação fixture iniciar/reiniciar só no subconjunto
confirmado, verificação por releitura, indeterminado sem retry,
cancelamento reconciliado e Dispose determinístico. Identidade Explorer
completa (usuário/sessão/caminho/processo) vinculada no digest, resumo e
verificação; dependências spooler/áudio no snapshot/confirmação ou
ausência declarada explicitamente. Desfazer one-shot só de serviços com
verificação de estado atual; Explorer declarado sem Desfazer exato.
Produção `Unavailable`; execução real segue gate pós-16D. Base candidata
não formalizada (cópia pós-16A+01, sem validação Windows).

## 16C — UI seletiva honesta (candidato)

`RepairFlow.cs` sem WPF + `RepairWindow.cs`, entrada pela Central de
Soluções Rápidas (cartões spooler/áudio/Explorer abrem o fluxo; Defender,
DNS, Windows Update e horário seguem indisponíveis com motivo e gate
próprio): seleção vazia, inelegíveis desabilitados com motivo,
confirmação vinculada com resumo ação/estado/avisos/dependências por
item, progresso monotônico, resultado antes/depois por item sem alegação
de correção, Desfazer com painel confirmado (só serviço aplicado;
Explorer sem Desfazer exato) e aviso ao perder Desfazer. Sem coletor de
estado nesta versão: plano sem observações, catálogo inelegível
`nao-observado`, nunca elegível por ausência de dados. Produção
`Unavailable`; execução real segue gate pós-16D. Base candidata não
formalizada (cópia pós-16B, sem validação Windows).

## 16D — Homologação integrada limitada (candidato)

Consolidação documental/regressão do conjunto 16A+01+16B+16C:
checklist A homologável com fixtures / B gates fora / C regressão /
D declaração limitada **"fluxo com fixtures, produção recusada e sem coletor de estado"**, válida só após validação Windows integral e
revisão cruzada sem bloqueador. Homologação visual não executada.
Coletor somente leitura de estado registrado como pré-requisito de
elegibilidade real futura (sem ele, `nao-observado`); coletor não
autoriza execução. Produção `Unavailable`; execução real segue gate
pós-16D, item a item. Ver `docs/evidencias/DESK-16D.md`.

## 21C — Coletor somente leitura (candidato, DESK-21)

`RepairStateCollector.cs` fixture-first normaliza linhas declaradas
dos serviços do catálogo e do Explorer do usuário atual para o
snapshot 16A, sem API real, sem elevação e sem escrita; desconhecido
nunca é elegível e cobertura `Complete`/`Partial`/`Unavailable` é
declarada com motivos. Produção segue `Unavailable` (nenhuma fonte
real ligada): o catálogo continua inelegível `nao-observado` na janela
e coletor não autoriza execução. Ver `docs/evidencias/DESK-21C.md`.

Corretivo 21C-01 (revisão cruzada): identidade Explorer exige
usuário/sessão/PID/início/instância e igualdade com o caminho canônico
esperado declarado; dependências desconhecidas/duplicadas e ausência
sem caminho canônico completo são inelegíveis. Ver
`docs/evidencias/DESK-21C-01.md`.
