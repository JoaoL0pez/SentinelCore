# Roadmap — SentinelCore

## Estado e pendências — DESK-79 (02/01/2027)

Registro documental datado de 02/01/2027. `main` pública em
`556f95636423bcf50abb41afe698cbc61990f182`, com os PRs #4–#19
mergeados. Merges mais recentes: **PR #15 DESK-73**
(estado/roadmap e pendência do PVR, 859 testes), **PR #16 DESK-74**
(acessibilidade do anel, 866 testes), **PR #17 DESK-75** (SDK .NET
10.0 via `global.json`, 872 testes), **PR #18 DESK-76** (Node 22
fixado no CI, 877 testes) e **PR #19 DESK-77** (lockfile NuGet,
884 testes; tree da `main` pós-merge
`d2fbbd4a4dada7e38df681d0468d7a3ec89a222d`). A **DESK-78** (pin do
Inno Setup 6.7.3) está validada no Windows 5/5, suíte de 893
testes, revisão cruzada sem bloqueador, em branch publicada
`desk78-inno-setup-pin` (head
`d4ffa067699207aa5a90ea2c30681a9c858e2704`, tree
`374fbc8f1a1a6168d7c642b3b9c53217ac3d4aa0`), **aguardando PR, sem
merge** nesta data; próximo passo é o PR da DESK-78 primeiro e só
depois este registro DESK-79 sobre a `main` pós-merge, conferindo a
tree. Nenhuma release nova saiu desses merges: o download atual
continua a prerelease **v0.1.0-rc.7** (RC7), não assinada
(*unsigned*), e a estável v0.1.0 não foi lançada. Estado detalhado
em [`docs/ESTADO_ATUAL.md`](docs/ESTADO_ATUAL.md).

| Pendência | Dono / próximo passo | Bloqueia |
|---|---|---|
| DESK-78 aguardando PR (branch publicada, sem merge) | Abrir o PR da DESK-78 primeiro; DESK-79 só depois, sobre a `main` pós-merge conferindo a tree | Merge do pin do Inno Setup 6.7.3 e deste registro |
| Private Vulnerability Reporting (PVR) não ativado | Mantenedor: GitHub **Settings → Security → Advanced Security → Enable**; depois atualizar o `SECURITY.md` (hoje: canal privado não confirmado) | Canal privado de relato de vulnerabilidade |
| Homologação interativa da janela única (foco, alto contraste, Narrator, DPI, temas) | Sessão interativa registrada | Janela única virar padrão (flag desligada; homologação interativa pendente) |
| Fixture elevada real (usuário comum, administrador distinto, UAC) | Sessão elevada controlada | Flag da janela única virar padrão |
| SignPath aguardando resposta | Aguardar retorno; nada assinado | Binários assinados / decisão de lançar sem assinar |
| SEC-01A sem fechamento jurídico | Sem fechamento registrado; silêncio não é autorização | Fechamento jurídico da proveniência |
| Estável v0.1.0 não lançada | Assinatura ou decisão expressa do mantenedor | Release estável (hoje só a RC7 prerelease) |

As seções abaixo são planejamento/histórico preservados, incluindo
o registro DESK-73; onde disserem “candidato/pendente” de item já
mergeado nos PRs #4–#19, vale a tabela acima e o topo de
`docs/ESTADO_ATUAL.md`.

## Estado e pendências — DESK-73 (31/12/2026)

`main` com os PRs #4–#14 mergeados (DESK-64 a DESK-72 e AUD-71;
suíte Python de 856 testes na DESK-72). Nenhuma release nova saiu
desses merges: o download atual continua a prerelease
**v0.1.0-rc.7** (RC7), não assinada (*unsigned*), e a estável
v0.1.0 não foi lançada. Estado detalhado em
[`docs/ESTADO_ATUAL.md`](docs/ESTADO_ATUAL.md).

| Pendência | Dono / próximo passo | Bloqueia |
|---|---|---|
| Private Vulnerability Reporting (PVR) não ativado | Mantenedor: GitHub **Settings → Security → Advanced Security → Enable**; depois atualizar o `SECURITY.md` (hoje: canal privado não confirmado) | Canal privado de relato de vulnerabilidade |
| Homologação interativa da janela única (foco, alto contraste, Narrator, DPI, temas) | Sessão interativa registrada | Janela única virar padrão (flag desligada; homologação interativa pendente) |
| Fixture elevada real (usuário comum, administrador distinto, UAC) | Sessão elevada controlada | Flag da janela única virar padrão |
| SignPath aguardando resposta | Aguardar retorno; nada assinado | Binários assinados / decisão de lançar sem assinar |
| SEC-01A sem fechamento jurídico | Sem fechamento registrado; silêncio não é autorização | Fechamento jurídico da proveniência |
| Estável v0.1.0 não lançada | Assinatura ou decisão expressa do mantenedor | Release estável (hoje só a RC7 prerelease) |

As seções abaixo são planejamento/histórico preservados; onde
disserem “candidato/pendente” de item já mergeado nos PRs #4–#14,
vale a tabela acima e o topo de `docs/ESTADO_ATUAL.md`.

Planejamento proposto em 30/11/2026, sem compromisso de datas. Versões posteriores dependem de homologação e licença. Base atual: StationCare 2.0.0.

## Primeira beta pública — prioridade revista em 09/12/2026

Repositório canônico previsto: `JoaoL0pez/SentinelCore`. Mantenedor informou criação privada e origin local configurado; nenhum push autorizado. Objetivo: download gratuito e fontes abertas com créditos, somente após direitos comprovados. Não é necessário concluir toda a proteção futura antes da beta de leitura; manter remediação e serviço de produção bloqueados. Versão `2.1.0-beta.1` é proposta, não versão atribuída ao binário. Não usar prazo como autorização de lançamento.

### Metodologia e próximo bloco — DESK-14 (22/12/2026)

Metodologia aprovada pelo mantenedor: blocos funcionais maiores e coerentes, entregas utilizáveis, reaproveitamento dos mecanismos de segurança existentes, sem laboratórios redundantes, testes específicos durante o desenvolvimento e validação consolidada no fechamento, documentação/patches consolidados preservando evidências e checkpoints. Prioridades até a primeira beta pública: 1) limpeza inteligente funcional; 2) otimização funcional; 3) soluções rápidas e reparos; 4) atualizador integrado ao GitHub; 5) instalador e versão portátil; 6) auditoria e preparação da release. Ver `docs/DESK-14.md`.

| ID | Prioridade | Entrega | Aceitação | Estado |
|---|---|---|---|---|
| DESK-14A | P0 | Integração da política e do executor de limpeza | Composição fechada reaproveitando autoridade assinada, admissão nativa, reserva, revisão vinculada e disposição de fixture; produção recusada sem provisionamento/rollback homologados; estado RAM "elevado" 75–84% sem alerta nem penalidade | Mergeado na main em 164103e (31/31, 1.681 testes reais); homologação no 14D |
| DESK-14B | P0 | Interface de confirmação e execução seletiva | Seleção visual explícita, confirmação única vinculada/expirável, escopo de limpeza CurrentUser (a autoridade assinada é provisionada na máquina/LocalMachine, mas nunca amplia o escopo dos alvos), limites e recusa por padrão; sem alvo pessoal preexistente em testes | Mergeado na main em 9de29d2 (31/31, 1.705 testes reais); homologação no 14D |
| DESK-14C | P0 | Progresso, cancelamento e resultados | Progresso por alvo, cancelamento cooperativo, resultado por alvo e bytes lógicos confirmados; indeterminado interrompe sem retry | Mergeado na main em 5acf0ef (31/31, progresso 12/12); homologação no 14D |
| DESK-14D | P0 | Homologação integrada e regressão | Validação consolidada Windows, critérios funcionais do bloco e regressão desktop; evidência e manifesto do checkpoint | Mergeado na main em f25137d (31/31, declaração limitada "fluxo com fixtures e produção recusada") |
| DESK-15A | P0 | Elegibilidade e plano de inicialização somente leitura | Só CurrentUser conhecido/consultado elegível; máquina/desconhecido/parcial inelegíveis com motivo; seleção vazia, sem escrita/recomendação/promessa | Candidato; validação Windows e revisão cruzadas pendentes |
| DESK-15B | P0 | Sessão vinculada com rollback exato em fixture | Confirmação vinculada/expirável, prova HKCU Run, snapshot/rollback byte a byte em fixture incluindo ausência, Desfazer próprio, produção Unavailable | Candidato; validação Windows e revisão cruzadas pendentes |
| DESK-15C | P0 | UI seletiva e medição antes/depois honesta | Seleção vazia sem recomendação, confirmação vinculada opaca, contagens de entradas antes/depois sem promessa de desempenho, Desfazer próprio, produção Unavailable | Candidato; validação Windows, revisão cruzada e homologação visual pendentes |
| DESK-15D | P0 | Homologação integrada limitada e regressão | Ressalvas 15C incorporadas, checklist A–D, declaração limitada fluxo com fixtures e produção recusada, visual não executada | Candidato; validação Windows e revisão cruzada pendentes |
| DESK-16A | P0 | Elegibilidade de reparos somente leitura | Catálogo fechado spooler/áudio/Explorer, identidade exata, estados fechados, iniciar≠reiniciar, Explorer irreversível sem Desfazer exato, seleção vazia, sem escrita/execução | Candidato; validação Windows e revisão cruzada pendentes |
| DESK-16B | P0 | Sessão one-shot de reparos em fixture | Confirmação vinculada, identidade Explorer completa, dependências ou ausência declarada, Desfazer de serviço verificado, Explorer sem Desfazer exato, produção Unavailable | Candidato; validação Windows e revisão cruzada pendentes |
| DESK-16C | P0 | UI seletiva honesta de reparos | Central de Soluções Rápidas, seleção vazia, inelegíveis com motivo, confirmação vinculada com resumo completo, resultado antes/depois honesto, Desfazer com painel confirmado, demais cartões indisponíveis com motivo, produção Unavailable | Candidato; validação Windows, revisão cruzada e homologação visual pendentes |
| DESK-16D | P0 | Homologação integrada limitada e regressão | Checklist A–D, declaração limitada fluxo com fixtures/produção recusada/sem coletor, coletor somente leitura pré-requisito futuro, visual não executada | Candidato; validação Windows e revisão cruzada pendentes |
| DESK-17A | P0 | Modelo fechado de vistoria de segurança somente leitura | SEC-001–SEC-012 estáveis, cobertura completa/parcial/indisponível, limiares declarados, passivo desconhecido não confirmado, cobertura completa só sem desconhecidos, desconhecido nunca saudável, sem score/limpo/protegido, prova de não-escrita | Candidato; validação Windows e revisão cruzada pendentes |
| DESK-17B | P0 | Histórico de detecções do Defender somente leitura | Fonte WMI documentada, projeção minimizada sem caminho pessoal, janela/limite/truncamento explícitos, indisponível honesto terceiros/elevação, sem remoção/quarentena/rede | Candidato; validação Windows e revisão cruzada pendentes |
| DESK-17C | P0 | UI de vistoria de segurança honesta somente leitura | Gesto explícito, progresso por fonte, alertas motivo/orientação Segurança do Windows, histórico descrito, resultado volátil, textos proibidos, complementar ao Defender | Candidato; validação Windows, revisão cruzada e homologação visual pendentes |
| DESK-17D | P0 | Homologação integrada limitada e regressão | Checklist A–D, declaração limitada vistoria somente leitura fixtures/fontes declaradas sem detecção própria/remoção/quarentena, ressalva retenção volátil 5 min, visual não executada | Candidato; validação Windows e revisão cruzada pendentes |
| DESK-18A | P0 | Modelo de verificação de versão somente leitura | Fonte fixture única, consentimento vinculado uso único, estados/cobertura/motivos fechados, sem nova só completa fresca, versão pública não atribuída indisponível, sem rede/download/instalação | Candidato; validação Windows e revisão cruzada pendentes |
| DESK-18B | P0 | Fonte declarada com fixtures | Transporte simulado URI fixa, terminal vazia, limites/prazo/rejeições motivos fechados, snapshot instável indisponível, HTTPS inalcançável, sem rede/download/instalação | Candidato; validação Windows e revisão cruzada pendentes |
| DESK-18C | P0 | UI honesta de verificação de versão | Dois gestos escopo/consentimento vinculado, resultado volátil 5 min, sem botão baixar/instalar, desconhecido nunca conclusão, sem rede | Candidato; validação Windows, revisão cruzada e homologação visual pendentes |
| DESK-18D | P0 | Homologação integrada limitada e regressão | Checklist A–D, declaração limitada verificação somente leitura fixtures/fontes sem download/instalação/rede de produção, visual não executada | Candidato; validação Windows e revisão cruzada pendentes |
| DESK-19A | P0 | ZIP portátil local endurecido | Inventário fechado, manifesto SHA-256 por arquivo, LEIA-ME uso/remoção, WebView2 declarado não baixado, reproduzível, sem publicar/assinar | Candidato; validação Windows e revisão cruzada pendentes |
| DESK-19B | P0 | Instalador por usuário sem admin (local/fixture) | Manifesto fechado, Inno lowest, destino LOCALAPPDATA, atalhos/HKCU, sem serviço/tarefa/elevação/assinar/publicar | Candidato; validação Windows e revisão cruzada pendentes |
| DESK-19C | P0 | Desinstalação só manifesto/atualização sem downgrade (fixture/local) | Remove só manifesto íntegro, dados preservados, downgrade recusado nunca silencioso, sem publicar | Candidato; validação Windows e revisão cruzada pendentes |
| DESK-19D | P0 | Homologação integrada limitada e regressão | Checklist A–D, declaração limitada gerado/testado localmente não assinado não publicado, execução real Windows e visual não executadas | Candidato; validação Windows e revisão cruzada pendentes |
| DESK-20B | P0 | Auditoria técnica de release (REL-01) | Matriz tela×ação, legado elevado fora do pacote beta recomendado, varredura cópia local sem valores e definitiva pendente canônica, SBOM local pendente confirmação, privacidade/textos honestos | Candidato; validação Windows e revisão cruzada pendentes |
| DESK-20C | P0 | Preparação do repositório/pacote (sem publicar) | Documentos públicos, proteção preparada não aplicada, receita pacote candidato, assinatura preparada sem decidir, README beta rascunho não publicar | Candidato; validação Windows e revisão cruzada pendentes |
| DESK-20D | P0 | Homologação limitada de auditoria/release | Checklist A–D e beta open source com estado honesto, declaração máxima condicionada a validação/revisão/jornada/checklist/autorização, jornada Windows limpo e visual não executadas | Candidato; validação Windows e revisão cruzada pendentes |

| ID | Prioridade | Entrega | Aceitação | Estado |
|---|---|---|---|---|
| UPD-01 | P0 | Checkpoint de fundação A/B | Comparação de versões, canais, interface e cenários offline; sem instalação | 1406 testes, 31 etapas e 10/10 critérios funcionais confirmados; somente fundação e prévia offline; integrado em 70f6ed2 |
| UPD-01A | P0 | Versão, canais e catálogo de descoberta | Ver ADR-0012 e gates aplicáveis. | Aprovado no checkpoint UPD-01; catálogo fictício offline; integrado em 70f6ed2 |
| UPD-01B | P0 | Configurações, prévia de atualização e estados de falha | Ver ADR-0012 e gates aplicáveis. | Aprovado no checkpoint UPD-01; interface offline, 10 critérios do bloco; integrado em 70f6ed2 |
| UPD-02 | P0 | Consulta real opt-in ao GitHub oficial | Ver ADR-0012 e gates aplicáveis. | Laboratório UPD-02/03 integrado em 4498b3a; UPD-02B integrado no checkpoint DOC-05 (dbc4d86; 8 testes HTTPS com respostas fictícias e regressão 9/9 do bloco); rede real bloqueada |
| UPD-03 | P0 | Manifesto autenticado e verificação de pacote | Ver ADR-0012 e gates aplicáveis. | Aprovado no checkpoint UPD-02 no escopo de fixture; UPD-03B integrado no checkpoint DESK-13A (5af7eb1); chave de produção, âncora e estado duráveis, Authenticode e execução pendentes |
| DESK-07A/B | P0 | Pacote portátil autocontido e instalador | Ver ADR-0012 e gates aplicáveis. | Preparador integrado com fixtures no checkpoint DOC-05 (dbc4d86); revisão de avisos integrada com fixtures no checkpoint DESK-13A (5af7eb1); publish real, instalador, WebView2, Windows limpo e direitos pendentes |
| UPD-04 | P0 | Instalação consentida e recuperação | Ver ADR-0012 e gates aplicáveis. | Planejado; preservar configuração, separar processo, staging, rollback local controlado, testes em VM, sem bypass de políticas |
| SEC-01A/B/C/E/F/G + DOC-04 | P0 | Direitos, cadeia de distribuição, documentação e release | Ver ADR-0012 e gates aplicáveis. | Gates obrigatórios aplicáveis; auditoria integral, assinatura, políticas Windows, autorização expressa, sem push nesta etapa |
| DOC-05 | P1 | Relatório técnico integral único | Não gerar JSON resumido; preservar contagens em memória, evidência e históricos | 1452 testes, 31 etapas e 9/9 critérios confirmados; relatório integral único e contagens em memória homologados; integrado em dbc4d86 |
| DESK-13A | P0 | Fundação de limpeza e otimização | Estimativas seletivas de metadados fictícios, limites, cobertura e recomendações sem alteração | 1479 testes, 31 etapas e 8/8 critérios de regressão confirmados; fundação em laboratório integrada em 5af7eb1; execução real pendente |
| UPD-03B | P0 | Checkpoint de confiança de laboratório | Âncora externa, avanço de versão/geração autenticado, validade e relógio | 10 testes C# aprovados e integrados no checkpoint DESK-13A (5af7eb1); sem armazenamento protegido ou instalação |
| DESK-13B | P0 | Coletor de temporários somente leitura | Raízes fixas, primeiro nível, idade, cobertura e limites; sem conteúdo ou exclusão | 1495 testes, 31 etapas e 12/12 critérios funcionais confirmados após corretivo 01; análise de temporários de primeiro nível homologada somente leitura; integrado em ede3b1f; execução real bloqueada |
| DESK-13C | P0 | Análise de manutenção na interface | Seleção explícita, resultado volátil, cancelamento e recomendações da coleta anterior | Modal nativo homologado no checkpoint DESK-13B (12/12 critérios do bloco); integrado em ede3b1f; recomendações e análise sem alterações |
| DESK-13D | P0 | Análise ampliada de temporários | Opt-in, até dois níveis, orçamento único por categoria, sem conteúdo ou exclusão | 1512 testes, 31 etapas e 12/12 critérios funcionais confirmados; análise ampliada homologada somente leitura; integrado em 10ddd23; execução real bloqueada |
| DESK-13E | P0 | Revisão e execução fictícia de limpeza | IDs fictícios, confirmação única, expiração, revalidação e resultado por alvo | 7/7 testes C# do laboratório DESK-13E aprovados no checkpoint DESK-13D; integrado em 10ddd23; sem executor real |
| DESK-13F | P0 | Identidade física em laboratório NTFS | Metadados por handles, hardlinks recusados, substituição e restauração de fixtures; sem executor de produção | 1525 testes, 31 etapas e 8/8 critérios de regressão confirmados; identidade física NTFS aprovada em laboratório; integrado em e2965e9; execução real bloqueada |
| DESK-13G | P0 | Revisão visual de candidatos | Até 128 linhas da análise, seleção informativa, invalidação, nomes locais sem caminho | 1541 testes, 31 etapas e 12/12 critérios funcionais confirmados; revisão visual homologada somente leitura; integrado em 34cd652; execução real bloqueada |
| DESK-13H | P0 | Disposição por handle em fixture NTFS | Slots fixos, revalidação, handle exclusivo e ausência confirmada; sem fallback | 7/7 testes C# aprovados no checkpoint DESK-13G; exclusivo ReadTests, integrado em 34cd652; produção bloqueada |
| DESK-13I | P0 | Composição de autorização e remoção em fixture | Seleção fechada, autorização única, revalidação física, sem executor de produção | 1554 testes, 31 etapas e 8/8 critérios de regressão confirmados; composição de autorização e remoção aprovada exclusivamente em fixtures ReadTests; integrado em 5313719; execução real bloqueada |
| DESK-13J | P0 | Resultado e limites de execução | Estados por alvo, bytes lógicos confirmados, parada em indeterminado/cancelamento, gates de produção | 10/10 testes C# do bloco DESK-13I/J aprovados no checkpoint DESK-13I; resultados em laboratório, integrado em 5313719; produção bloqueada |
| DESK-13K | P0 | Política de admissão em laboratório | Identidade e política fictícias, escopo CurrentUser, autorização única e limites | 1569 testes, 31 etapas e 8/8 critérios de regressão confirmados; política de admissão aprovada exclusivamente em ReadTests; integrado em 9e2d453; execução real bloqueada |
| DESK-13L | P0 | Contenção e concorrência de admissão | Raízes físicas distintas, revalidação e exclusão mútua lógica no processo; sem disposição | 12/12 testes C# do bloco DESK-13K/L aprovados no checkpoint DESK-13K; comparação de raízes em leitura e admissão lógica no processo; integrado em 9e2d453; produção bloqueada |
| DESK-13M | P0 | Evidência real de identidade Windows em laboratório | Token não elevado, grupo Interactive, usuário/logon/sessão e processo filho vivo; comparação sem persistência | 1582 testes, 31 etapas e 8/8 critérios de regressão confirmados após corretivo 01; identidade Windows e reserva exclusiva aprovadas exclusivamente em ReadTests; integrado em 51b20c0; execução real bloqueada |
| DESK-13N | P0 | Reserva exclusiva entre processos de laboratório | Primeira instância local descartável, colisão, independência, liberação e término de filho próprio | 10/10 testes C# do bloco DESK-13M/N aprovados após corretivo 01 no checkpoint DESK-13M; reserva exclusiva em laboratório; integrado em 51b20c0; produção bloqueada |
| DESK-13O | P0 | Integração de identidade, política, reserva e disposição de fixture | Admissão por snapshot no handle exclusivo, autorização única e reserva até resultado | 1595 testes, 31 etapas e 8/8 critérios de regressão confirmados; fluxo integrado aprovado exclusivamente em fixtures ReadTests; integrado em 96e9b35; execução real bloqueada |
| DESK-13P | P0 | Verificação integrada e interrupção conservadora | Dois slots descartáveis, recusa, colisão, alteração, arquivo ocupado, cancelamento e indeterminado simulado | 10/10 testes C# do bloco DESK-13O/P aprovados no checkpoint DESK-13O; verificação integrada em laboratório, integrado em 96e9b35; produção bloqueada |
| DESK-13Q | P0 | Identidade física da raiz conhecida | CurrentUser, perfil padrão, cadeia NTFS por handles somente leitura, cobertura explícita | 1610 testes, 31 etapas e 8/8 critérios de regressão confirmados; raiz real CurrentUser verificada somente leitura e reserva comum aprovada em ReadTests; integrado em 0cf352e; execução real bloqueada |
| DESK-13R | P0 | Reserva comum por identidade física | Chave comum em revisões independentes, colisão entre processos, guardas até verificação | 12/12 testes C# do bloco DESK-13Q/R aprovados no checkpoint DESK-13Q; reserva comum em ReadTests, integrado em 0cf352e; produção bloqueada |
| DESK-13S | P0 | Política de autoridade assinada | Âncora externa, formato fechado, identidade, geração, validade e consentimento; recusa sem autoridade | 1625 testes, 31 etapas e 8/8 critérios de regressão confirmados; verificador de política assinada e pré-admissão nativa aprovados em fixtures; integrado em d36a453; execução real bloqueada |
| DESK-13T | P0 | Pré-admissão nativa de escopo | Token próprio, reserva por raiz física, guarda, orçamento e recusa; sem disposição | 12/12 testes C# do bloco DESK-13S/T aprovados no checkpoint DESK-13S; pré-admissão nativa em fixtures, integrado em d36a453; produção bloqueada |
| DESK-13U | P0 | Fonte candidata de política administrativa | HKLM somente leitura, envelope limitado, ACL, assinatura, piso externo e observação fresca; sem provisionamento | 1640 testes, 31 etapas e 8/8 critérios de regressão confirmados; fonte candidata e revisão física vinculada aprovadas em fixtures, reserva nativa entre processos aprovada; integrado em 0d57388; execução real bloqueada |
| DESK-13V | P0 | Revisão física vinculada à admissão | Primeira camada, 32 alvos/64 MiB, reserva entre processos, política fresca e selagem | 12/12 testes C# do bloco DESK-13U/V aprovados no checkpoint DESK-13U; seleção física e reserva entre processos em fixtures, integrado em 0d57388; sem disposição |
| DESK-13W | P0 | Plano de provisionamento administrativo | Pin e piso independentes, matrícula explícita, sucessor e revogação assinados, digest do predecessor | 1655 testes, 31 etapas e 8/8 critérios de regressão confirmados; plano administrativo offline e disposição integrada no mesmo handle aprovados em fixtures ReadTests; integração pendente; execução real bloqueada |
| DESK-13X | P0 | Candidato de disposição no mesmo handle | Revisão vinculada, política fresca, reserva, ausência confirmada e resultado por alvo | 12/12 testes C# do bloco DESK-13W/X aprovados no checkpoint DESK-13W; disposição integrada somente em ReadTests, integração pendente; produção bloqueada |
| DESK-13Y | P0 | Provisionador administrativo separado | Chave protegida existente, predecessor, publicação única e leitura de confirmação; sem execução real nesta etapa | 1668 testes, 31 etapas e 12/12 critérios funcionais confirmados após corretivo 01; provisionador separado e publicação em memória aprovados, conferência física da seleção homologada somente leitura; integração pendente; execução real bloqueada |
| DESK-13Z | P0 | Conferência física da seleção visual | Captura e revalidação dos snapshots selecionados; sem exclusão ou autorização | Conferência física visual homologada somente leitura no checkpoint DESK-13Y (12/12 critérios do bloco); integração pendente; sem autorização de remoção |
| REL-01 | P0 | Escopo fechado e prontidão de uso da primeira beta | Ver ADR-0012 e gates aplicáveis. | Matriz em docs/PRONTIDAO_RELEASE.md; fundação integrada em 5af7eb1; coletor/UI DESK-13B/C homologados somente leitura, integrado em ede3b1f; ampliação homologada somente leitura e planejamento fictício aprovado no checkpoint DESK-13D; integrado em 10ddd23; laboratório DESK-13F aprovado (10 testes específicos e regressão 8/8), integrado em e2965e9; DESK-13G/H aprovados no escopo de revisão somente leitura e disposição exclusiva de fixtures (13 testes específicos e 12/12 critérios funcionais), integrado em 34cd652; DESK-13I/J aprovados exclusivamente em fixtures ReadTests (10 testes específicos e 8/8 critérios de regressão), integrado em 5313719; DESK-13K/L aprovados exclusivamente em ReadTests (12 testes específicos e 8/8 critérios de regressão), integrado em 9e2d453; DESK-13M/N aprovados após corretivo 01 exclusivamente em ReadTests (10 testes específicos e 8/8 critérios de regressão), integrado em 51b20c0; DESK-13O/P aprovados exclusivamente em ReadTests (10 testes específicos e 8/8 critérios de regressão), integrado em 96e9b35; DESK-13Q/R aprovados (12 testes específicos e regressão 8/8), raiz real verificada somente leitura e reserva comum em fixture, integrado em 0cf352e; DESK-13S/T aprovados em fixtures (12 testes específicos e regressão 8/8), política assinada e pré-admissão nativa sem executor, integração pendente; política confiável, reserva de produção, execução segura e jornada instalação–uso–atualização/recuperação pendentes |

Ver ADR-0012. PROT-04M integrado (fc42537); expansão de cobertura/lotes permanece no roadmap e pode suceder à preparação da beta.

## Foundation — alvo 2.1.0
| ID | Prioridade | Entrega | Aceitação | Estado |
|---|---|---|---|---|
| FND-01 | P0 | Preservar baseline privado; verificar licença e nome | Referência original imutável, origem registrada e autorização documentada antes de publicação | Em andamento |
| FND-02 | P0 | Padronizar erros e resultados | Falhas e sucesso parcial identificáveis em UI, log e histórico; códigos de saída coerentes | Escopo planejado FND-02A e B1 a B4 integrado e homologado em leitura e/ou simulação; remediação real pendente |
| FND-03 | P0 | Backup e restauração | Falha ao salvar impede alteração; tipos preservados; falha de restauração mantém entradas pendentes; SID correto | Em andamento (FND-03A a D integradas; FND-03E adiada pelo mantenedor; homologação real pendente) |
| FND-04 | P0 | Segurança da comunicação e sessão | Entradas e identidade validadas; autorização, revogação, expiração, privilégio mínimo, permissões NTFS e arquivos protegidos | Em andamento (FND-04A integrada; FND-04B HTTP suspensa durante a transição desktop; requisitos B a E preservados e adaptados em DESK-04) |
| FND-05 | P0 | Limpeza e concorrência | Auditoria sem mutação, preservação de evidências, não atravessar reparse points, estado original de serviços preservado; mutex entre processos | Parcial / em andamento: FND-05A e FND-05B integradas; FND-05C aprovada em simulação (554 testes, 21 etapas, regressão desktop 7/7), integração pendente; execução e recuperação reais bloqueadas |
| FND-06 | P0 | Cancelamento e risco | Ações disruptivas exigem confirmação; tarefas não interrompíveis protegidas; progresso e resultado coerentes | Parcial: FND-06A/B integradas; FND-06C aprovada (610 testes, 24 etapas, regressão desktop 7/7), integração pendente; ciclo A–C aprovado no escopo de testes isolados e regressão desktop, sem homologação real de ações disruptivas ou recuperação |
| FND-07 | P1 | Diagnóstico e score | Regras únicas sem penalidade duplicada; desconhecido/não aplicável separados; severidade justificada; diagnóstico detalhado do Defender, atualidade de assinaturas e estados desconhecido/não aplicável | Parcial; FND-07A e FND-07B aprovadas nos respectivos escopos; FND-07B: 648 testes, 25 etapas e regressão desktop 8/8; integração pendente; lacunas de coleta e especificação de aplicabilidade e índice nativo permanecem |
| FND-08 | P1 | Relatórios e histórico | ID de execução, métricas estruturadas, versão de esquema, resultado por etapa e exportação anonimizada | Parcial; ciclo A/B/C validado (FND-08C: 689 testes, 28 etapas, regressão desktop 8/8); integração C pendente; persistência nativa, cobertura de outras subetapas e anonimização garantida pendentes |
| FND-09 | P1 | Testes e build | Parser oficial, regressões críticas, build reproduzível, testes em VM e CI planejada | Parcial; FND-09A e B integradas (7b24ad4, 84601fe); FND-09C validada (710 testes, 30 etapas, checklist 5/5), integração C pendente; ciclo A–C preparado; execução VM-01 a VM-13 e CI pendentes |
| FND-10 | P1 | Identidade SentinelCore | Nome e UI consistentes; créditos preservados; migração dos arquivos gerados documentada; publicação condicionada à licença | Parcial; FND-10A integrada (4f37a0d); FND-10B aprovada (713 testes, 30 etapas, checklist 6/6), integração pendente; identidade exibida, créditos e estratégia de migração documentados; consumidores externos, migração física, licença, marca e publicação pendentes |

Documentação incorporada à cópia de desenvolvimento. Baseline local confirmado em 7a1a5d4 (tag baseline-2.0.0); licença e nome continuam pendentes. FND-02A é uma entrega parcial, não uma release.

## Transição desktop — incremental, sem compromisso de datas

| ID | Prioridade | Entrega | Aceitação | Estado |
|---|---|---|---|---|
| DESK-01 | P0 | Arquitetura e continuidade | ADR, roadmap, requisitos de segurança e decisão de adiar acabamento visual registrados | Validada tecnicamente; integração à main pendente |
| DESK-02 | P0 | Shell desktop e mock | Janela WPF/WebView2, conteúdo local, dados fictícios, sem elevação e sem navegador externo | Integrada à main (11b9721); shell e mock homologados |
| DESK-03 | P0 | Contrato e integração do motor | Mensagens tipadas, progresso, resultados e diagnóstico de leitura; manter PS5.1 e modo automático | Em andamento (DESK-03A a E integradas; DESK-03E merge bb7120b; testes ativos, IPC e diagnóstico avançado pendentes; Smart App Control ativado em SEC-01F) |
| DESK-04 | P0 | Segurança e privilégios | IPC autenticado, ACL, identidade, sessão, parâmetros e testes negativos; adaptar FND-04B a E | Em andamento (DESK-04A integrada; DESK-04B integrada (ae93656); C1 integrada (c73c21f); C2A integrada (3943cc5); C2B integrada (ed91cf5); C3 integrada (f123fdb); D integrada (aacbbaa); E integrada (7460e28), aceita no escopo simulado; confiança de implantação e auditoria protegida pendentes) |
| DESK-05 | P0 | Paridade e regressão | Funções existentes migradas e verificadas, incluindo rotinas elegíveis de Soluções Rápidas; HTTP retirado apenas após aceite; remediação real condicionada a laboratório autorizado | Em andamento quanto à paridade integral; ciclo DESK-05A a F aprovado, A a E integradas e F (515 testes, 18 etapas, 10/10 critérios) com integração pendente; retirada do HTTP e remediações reais bloqueadas |
| DESK-06 | P1 | Identidade e acabamento visual | Design próprio, geometria luminosa, legibilidade, acessibilidade; prototipação e integração de leitura antecipadas, acabamento após consolidação funcional | Em andamento; V5 aprovada, DESK-06B1 pendente de validação |
| DESK-06B1 | P1 | Integração visual de leitura | Seis telas, dois temas, efeitos completos configuráveis, 14 regras nativas e amostra real, ações inativas | Validada tecnicamente e homologada no escopo de leitura; 416 testes, 18 etapas e 15 critérios funcionais; integração pendente |
| DESK-06C | P1 | Coerência visual de métricas | CPU/RAM/disco em uso; severidade da mesma amostra; unidade e capacidades reais; temas e desconhecido | Validação Windows 819 testes e visual 8/8 declarada; regressão técnica 835 testes com bundle idêntico, checkpoint SVC-02F; integração pendente |
| DESK-06D | P1 | Marca e identidade SentinelCore | Criar logo original, SVG/PNG/ICO, aplicação no canto superior esquerdo junto ao nome, ícone EXE/janela/taskbar e versões para GitHub; revisão de marca/direitos e aprovação visual | Aceite visual 7/7 da marca e 8/8 de D1/D2 declarados; validação consolidada 967 testes, 30 etapas; revisão de direitos pendente |
| DESK-06E | P1 | Inicialização visual | Splash original inspirado na experiência de abertura do Opera GX, com logo, movimento opcional/reduzido e transição vinculada ao carregamento real; sem atraso artificial, elevação ou rede | Validação técnica Windows aprovada (973 testes, 30 etapas); mantenedor declarou continuidade tranquila, sem aceite numerado; legenda branca relatada, acabamento adiado |
| DESK-07 | P1 | Distribuição desktop | Build, instalação/portabilidade, candidato EXE único pronto para uso se tecnicamente viável, alternativa pacote completo com dependências, testes Windows e DOC-04; publicação condicionada à licença | Pendente |
| DESK-08A | P1 | Atualização portátil de diagnóstico | Gesto nativo, mesmo pipeline, um ciclo por vez, sem relatório antigo, prazo excedido bloqueia repetição até reabertura | Técnico aprovado (981 testes); aceite prático pendente |
| DESK-08B | P1 | Histórico da sessão portátil | Até 20 resumos minimizados, estado e cobertura explícitos, sem persistência nem exportação de histórico | Técnico aprovado (981 testes); aceite prático pendente |
| DESK-08C | P1 | Cadência portátil opcional | Desligado por padrão; 5/15 min após ciclo, janela ativa, sem sobreposição; medir recursos | Técnico aprovado (989 testes); mantenedor confirmou coleta automática; medição de custo pendente |
| DESK-08D | P1 | Tendência de métricas na sessão | CPU/RAM usados, disco livre, horário/duração/origem, 20 registros voláteis | Técnico aprovado (989 testes); registros confirmados pelo mantenedor |
| DESK-08E | P1 | Arquivo portátil explícito | Exportar/abrir JSON minimizado, 20 registros/32 KiB, sem sobrescrita, arquivo não autenticado separado | Técnico aprovado (1003 testes); salvar/reabrir confirmado pelo mantenedor |
| DESK-08F | P1 | Gráficos de métricas | Série por ordem de coleta, escala 0–100, lacunas desconhecidas, arquivo separado | Técnico aprovado (1003 testes); gráficos confirmados pelo mantenedor |
| DESK-08G | P1 | Resumo offline de duração e cobertura | Validar arquivo exportado e resumir por origem; não autenticar nem inferir registros ausentes | Tecnico aprovado (1055 testes); resumo real pendente |
| DESK-08H | P1 | Duração por coletor | Relógio monotônico e estados explícitos, dez fontes, sem mudança de coleta | Técnico aprovado (1094 testes); relatório observado |
| DESK-08I | P1 | Inspeção local da duração | Último ciclo em memória, JSON nativo somente leitura, sem persistência | Técnico aprovado (1094 testes); relatório observado |
| DESK-08J | P1 | Duração por consulta de segurança | WSC antivírus/firewall e BitLocker, detalhes aninhados, sem alterar cobertura | Técnico aprovado (1103 testes); abertura confirmada; detalhes de latência pendentes |
| DESK-09A | P1 | Ações contextuais | Dashboard, Diagnóstico/Rede, Histórico e Configurações; canal fechado de intenções sem privilégio | Técnico aprovado (1111 testes); 7/7 critérios funcionais do bloco |
| DESK-09B | P1 | Rodapé e laboratório separado | Estado discreto; laboratório fora do fluxo normal; remoção dos rótulos internos | Técnico aprovado (1111 testes); 7/7 critérios funcionais do bloco |
| DESK-09C | P1 | Consultas na central de soluções | Reutilizar refresh/network e navegação local; manter cinco cartões bloqueados | Tecnico aprovado (1119 testes); 7/7 criterios do bloco; integracao pendente |
| DESK-09D | P1 | Triagem por evidência local | Priorizar estados nativos, desconhecidos explícitos, sem misturar histórico ou executar correções | Tecnico aprovado (1119 testes); 7/7 criterios do bloco; integracao pendente |

Ordem revisada: DESK-06A e DESK-06B1 em paralelo a DESK-05; retomada Foundation, integração funcional, acabamento DESK-06C e DESK-07 (distribuição final). FND-03E permanece adiada e não homologada. Nenhum marco implica release oficial.

## Monitoramento em segundo plano — direção de produto planejada

| ID | Prioridade | Entrega | Aceitação | Estado |
|---|---|---|---|---|
| SVC-01 | P0 | Arquitetura do serviço Windows | Identidade de serviço, ciclo de vida, privilégio mínimo, modo portátil preservado e modelo de ameaças | Parcial: SVC-01A desenho registrado; SVC-01B laboratório aprovado (725 testes, 30 etapas, regressão desktop 4/4); integração e revisão de produção pendentes; serviço real não instalado |
| SVC-01C | P0 | Fronteira de ciclo de vida do host | Sessão injetada, observação de estado, parada cooperativa e checkpoint terminal em bytes; sem SCM | 1170 testes e regressão 3/3 aprovados; integração pendente |
| SVC-01D/E | P0 | Processo independente em laboratório | Filho descartável com duas coletas fictícias, protocolo fechado, prazo e parada; sem SCM | 1179 testes aprovados, seis casos multiprocesso; integração pendente |
| SVC-01F | P0 | Composição do processo de laboratório | Filho descartável usa runtime e publicação terminal validada; sem serviço residente | 1207 testes aprovados; integração pendente |
| SVC-01G | P0 | Executável dedicado de laboratório | Build separado, worker migrado, testes lançam apphost fixo, padrão recusa | FIX1 aprovado no Windows (1219 testes); integração pendente |
| SVC-01H | P0 | Integridade do executavel dedicado | Dois builds limpos, hash de bundle, copia de testes verificada | Validacao Windows aprovada (1242 testes); integracao pendente |
| SVC-02 | P0 | Monitoramento contínuo | Coleta local somente de leitura, sem usuário conectado, com falhas explícitas e limites de frequência | Parcial: SVC-02A/B/C/D validadas em laboratório; SVC-02E/F 6+6 casos injetados aprovados, composição exclusiva; checkpoint 835 testes, regressão visual anterior 8/8 com bundle idêntico; WMI real, identidade dedicada e sessão zero pendentes |
| SVC-02G | P1 | Leitura WMI | Roteiro de VM | Harness validado tecnicamente; execução WMI em VM pendente |
| SVC-02H | P1 | Sessão única com provedor de máquina | Entrada explícita VM, registro terminal minimizado, sem persistência ou coleta residente | 1219 testes aprovados com fontes fictícias; VM/WMI real pendente |
| SVC-03 | P0 | Comunicação serviço/interface | IPC local autenticado e autorizado, ACL, validação de mensagens, sem execução arbitrária; depende de DESK-04 | Em andamento: SVC-03A/B aprovado em laboratório (1190 testes), SVC-03C aprovado em laboratório (1207 testes), transporte real pendente |
| SVC-03A/B | P0 | Identidade de serviço e consulta simulada | Cliente interativo, LocalService sessão 0, evidência mútua e autorização antes de decodificar; resposta fictícia | 1190 testes aprovados em laboratório; integração pendente |
| SVC-03C | P0 | Canal de leitura integrado ao host | Identidade fictícia antes de stream v1, resposta correlacionada e projeção local tipada; sem métricas no frame | 1207 testes aprovados; transporte real pendente |
| SVC-04 | P1 | Bandeja e notificações | Interface por sessão; fechar janela não interrompe serviço; notificações configuráveis | Planejado |
| SVC-05 | P1 | Histórico local | Retenção, limites de tamanho, ACL e minimização de dados | Parcial: SVC-05A/J com contratos, composição e E/S física de fixture aprovados (checkpoint 1230 testes); armazenamento protegido, âncora durável e SVC-G04 pendentes |
| SVC-05F | P1 | Identidade e armazenamento | Roteiro de VM | Critérios executáveis com fixtures; validação Windows pendente; SVC-G04 aberto |
| SVC-05G | P1 | Inspeção de recuperação | Política, geração, hashes e predecessor com âncoras fictícias; nunca promover backup | Laboratório aprovado no Windows (checkpoint 1019 testes); E/S física pendente |
| SVC-05H | P1 | Resultado de publicação | Distinguir candidato novo, anterior ou ambíguo mediante observações pós-operação; nenhuma escrita | Laboratório aprovado no Windows (checkpoint 1019 testes); E/S física pendente |
| SVC-05I | P1 | Composição de publicação e retomada | Host próprio encerrado, duas gerações em memória, inspeção antes/depois, sequência e bloqueio sem fallback | 1207 testes aprovados; E/S e ACL pendentes |
| SVC-05J | P1 | Ensaio físico de checkpoint em ReadTests | Duas posições temporárias, staging, releitura e negação de recuperação inválida | 1230 testes aprovados (8/8 casos fisicos); integracao Git pendente; sem ACL ou durabilidade homologada; SVC-G04 aberto |
| SVC-06 | P1 | Agendamento e políticas | Intervalos configuráveis; remediação automática fora do escopo inicial | Parcial: SVC-06A política de limites e backoff do loop validada no Windows (6/6 casos); SVC-06B configuração tipada validada tecnicamente (6/6); SVC-06C limites injetados validados no Windows (6/6); configuração protegida, agendamento real e política administrativa pendentes |
| SVC-07 | P0 | Consumo de recursos | Medir CPU, RAM, disco e impacto nas estações; limites, backoff e testes de longa duração | Parcial: SVC-07A/H com ensaios portateis limitados e checkpoint DESK-10C (1159 testes); SVC-G05 e orcamento de producao pendentes |
| SVC-07A | P1 | Evidência de recursos | Contrato agregado fechado, cobertura, unidades e consistência | Candidato offline |
| SVC-07B | P1 | Comparação de orçamento | Limites propostos por cenário, insuficiência e violação distintas; nunca aprovar gate | Candidato offline |
| SVC-07C | P1 | Observação do host portátil | PID e caminho fixo, handle de consulta, amostragem limitada, sem descendentes | Tecnico aprovado (1055 testes); observacao parcial de 60 s executada |
| SVC-07D | P1 | Evidência parcial de recursos | Deltas CPU/I/O, pico privado amostrado, lacunas explícitas; schema distinto e gate falso | Tecnico aprovado (1055 testes); observacao parcial de 60 s executada |
| SVC-07E | P1 | Descendentes portáteis | Coorte fechada por nome e ancestralidade; handles vivos; nenhuma atribuição exclusiva presumida | Técnico aprovado (1069 testes); observação parcial executada |
| SVC-07F | P1 | Observação durante diagnóstico | Soma de deltas e memória amostrada; rejeitar alteração da coorte; gate falso | Técnico aprovado (1069 testes); observação parcial executada |
| SVC-07G | P1 | Detalhamento de coorte | Host, WebView2 agregado e slots anônimos; schema 2 opcional | Tecnico aprovado (1080 testes); detalhes observados |
| SVC-07H | P1 | Progresso e comparação visual | stderr, modo Completo vs Desempenho em repouso; atribuição e gate pendentes | Tecnico aprovado (1080 testes); progresso observado, comparativo dispensado para continuidade |
| SVC-08 | P0 | Instalação e atualização | Instalação autorizada, atualização íntegra, parada e desinstalação controladas; pacote assinado antes de distribuição | Parcial: SVC-08A/C aprovadas (1257 testes e 31 etapas); pacote privado verificado; instalacao, atualizacao, assinatura e SVC-G06 pendentes |
| SVC-08A | P0 | Preflight de artefato de laboratorio | Evidencia de build antes dos gates de implantacao; sem instalador | Validacao Windows aprovada (1242 testes); gates reais abertos |
| SVC-08B | P0 | Exportacao privada de bundle validado | Relatorio integral, bytes e contexto atuais, sem sobrescrita | Validacao Windows aprovada (1257 testes); ZIP recebido e verificado |
| SVC-08C | P0 | Verificacao offline antes e apos extracao manual | Inventario e hashes externos, sem execucao | Verificacao independente do ZIP aprovada; extracao VM e assinatura pendentes |

## Confiança e assinatura — estratégia preferencial a avaliar

| ID | Prioridade | Entrega | Aceitação | Estado |
|---|---|---|---|---|
| SEC-01A | P0 | Licença, autoria e proveniência | Auditar direitos do original e derivados, dependências, marca e permissões de código e binários; aprovar licença e créditos verificáveis, incluindo URL oficial; não publicar sem autorização | Pendente |
| SEC-01B | P0 | Modelo de distribuição e publicação no GitHub | Decidir open source ou binário gratuito de fonte privada; preservar créditos e orientar IA; revisar histórico, segredos, dependências, documentação e acesso; preparar publicação sem executar push público antes do aceite | Condicionado a SEC-01A |
| SEC-01C | P1 | CI verificável | Build e testes rastreáveis, artefatos e dependências verificáveis; GitHub Actions como opção, verificação de avisos obrigatórios, proteção de main e revisão de PR | Planejado |
| SEC-01D | P1 | Elegibilidade SignPath Foundation | Verificar condições atuais e solicitar aprovação somente se elegível e autorizado; alternativa comercial se necessário | A avaliar |
| SEC-01E | P0 | Assinatura automatizada | Assinar componentes próprios distribuídos e verificar cadeia, timestamp e integridade; sem chaves no repo | Planejado |
| SEC-01F | P0 | Smart App Control | Testar pacote final confiável com proteção ativada; sem exigir desativação | Pendente |
| SEC-01G | P0 | AppLocker e WDAC | Testar em laboratório com políticas corporativas autorizadas; documentar limites | Planejado |

SVC-01B tem protótipo isolado aprovado no Windows (10/10 casos); SVC de produção e SEC continuam planejamento, não implementação. SVC-01A detalha a arquitetura e a ordem dos gates no ADR-0008; revisão de produção pendente; preserva DESK-03/04 e os controles Foundation. Não instalar serviço privilegiado nem habilitar remediação antes dos controles e testes necessários. A publicação, instalação corporativa e assinatura de distribuição dependem das autorizações aplicáveis. Não prometer execução em qualquer política Windows. Ver ADR-0006 e [escopo de publicação e créditos](docs/PUBLICACAO_GITHUB.md).

## Automação do desenvolvimento

| ID | Prioridade | Entrega | Aceitação | Estado |
|---|---|---|---|---|
| DOC-01 | P1 | Registro de validações | Prévia, atualização documental, proteção de contexto Git e histórico | Homologado no Windows (14/14 testes, registro ativo e idempotência confirmados) |
| DOC-02 | P1 | Validação automatizada | Build, PSCheck, parser e testes com resultado consolidado | Homologado tecnicamente no Windows; DOC-02A aprovada (620 testes, 24 etapas, ferramentas 5/5); integração pendente |
| DOC-03D | P1 | Fluxo operacional e handoff prioritário | Caminhos e comandos em todos os modos; próxima ação antes de históricos; regressão do gerador e retomada em novo chat | Validacao Windows aprovada: 1337 testes, 31 etapas, 6/6 criterios funcionais confirmados; integracao e teste de retomada em novo chat pendentes |
| DOC-03 | P1 | Contexto para IA | Resumo local revisável, sem segredos ou dados de estações | DOC-03/A homologadas; DOC-03B validada tecnicamente no Windows, amplia reconhecimento a SVC/PROT/SEC; confirmação manual do contexto pós-merge e integração pendentes; DOC-03C candidata: vínculo de manifesto consolidado e merge de árvores idênticas, validação Windows pendente |
| DOC-04 | P1 | Empacotamento e publicação de releases | Dois caminhos no GitHub: release pronta para uso (EXE único se viável ou pacote completo) e fontes correspondentes para contribuição; créditos, avisos, exportação sanitizada, versão/tag, hashes, notas e procedimento GitHub Releases; publicação condicionada à licença e aos gates SEC | Planejado |

## Versões futuras (propostas)
- 2.2 Infrastructure: AD/GPO, DNS, DHCP, rede em camadas, serviços configuráveis.
- 2.3 Support: assistente por sintoma, periféricos, Central de Soluções Rápidas (spooler, DNS, Explorer, áudio, atualizações e outras rotinas autorizadas), confirmação pós-remediação e relatório antes/depois.
- 2.4 Inventory: hardware, conformidade, detecção de mudanças.
- 2.5 Integrations: GLPI, Zabbix/Grafana, MeshCentral; integrações opcionais.
- 3.x Central: ingestão autenticada de dados, histórico e dashboard. Sem execução remota arbitrária como escopo inicial.

Requisito de produto revisado (03/12/2026): SentinelCore continua complementar ao Defender e demais proteções na fase atual; proteção própria é objetivo futuro condicionado aos gates PROT, sem promessa de substituir antivírus/EDR. FND-07 amplia a leitura de estado e atualização do Defender; eventual solicitação de atualização oficial depende do catálogo autorizado DESK-04D/E, FND-06 e demais gates aplicáveis. Soluções Rápidas não antecipam remediação real. Ver docs/VISAO_DO_PRODUTO.md.

## Proteção de endpoints — SentinelCore Protection (nova direção planejada)

Produto único de propósito geral para Windows pessoal e corporativo, domínio ou workgroup; call center é apenas um dos ambientes possíveis. Modo local/offline preservado; internet opcional para inteligência de ameaças, sem telemetria obrigatória. A decisão anterior de não desenvolver detecção própria é revisada apenas para o escopo futuro abaixo; os gates SVC, DESK e Foundation permanecem. Ver [direção e requisitos de proteção](docs/PROTECAO_AMEACAS.md).

| ID | Prioridade | Entrega | Aceitação | Estado |
|---|---|---|---|---|
| PROT-01 | P0 | Arquitetura e ameaças | ADR dedicado, separação do serviço de saúde, motor, atualizador e executor; coexistência, licenças e privacidade | Proposta ADR-0009 registrada no checkpoint; regressão técnica aprovada; revisão de desenho antes da implementação pendente |
| PROT-02 | P1 | Inteligência de ameaças | Avaliar fontes, permissões de redistribuição, formatos, procedência, cobertura e falsos positivos; fixtures inertes | PROT-02A avaliação documental preliminar com regressão técnica aprovada; revisão de desenho, seleção, direitos e testes pendentes |
| PROT-02B | P1 | Contrato inerte | Exemplos de elegibilidade e rejeição | Candidato: 15 casos Python locais; Windows pendente |
| PROT-03 | P0 | Atualização segura online/offline | Pacotes de dados assinados, verificação de origem, versão, validade, limites e reversão controlada; rejeitar adulteração e downgrade | PROT-03A validado tecnicamente; PROT-03B primitiva de assinatura validada tecnicamente, sem cadeia de confianca ou atualizador |
| PROT-04 | P1 | Inspeção diária e sob demanda | Coletores e motor avaliados, sem remediação; agenda, cancelamento, orçamento de recursos e cobertura explícita | PROT-04A candidato: 22 casos Python locais de coordenação inerte; Windows pendente; motor e agendamento real pendentes |
| PROT-05 | P1 | Monitoramento comportamental | Sinais locais e correlação explicável de suspeitas de trojan/ransomware; alertas sem bloqueio inicial | Candidato PROT-05A: 14 casos inertes locais; Windows pendente |
| PROT-06 | P1 | Perfis e notificações | Essencial, equilibrado, rigoroso e ajustes limitados; respeitar política administrativa, privacidade e proteções existentes | Parcial: PROT-06A 16 casos inertes aprovados no Windows; perfis reais e notificações pendentes |
| PROT-06B | P1 | Revisão passiva de postura no desktop (PROT-04B/05B/06B) | Cobertura separada SEC/Defender, contexto de modo e lacunas, revisão informativa, sem novas consultas ou ações | PROT-04B/05B/06B aprovadas no escopo passivo: 1300 testes, 31 etapas, 5/5 criterios; integracao pendente; inspecao, comportamento e perfis reais pendentes |
| PROT-04D | P1 | Integridade de arquivo sob demanda (PROT-04C/D) | Um arquivo benigno local, leitura limitada, SHA-256, comparacao opcional, sem veredito nem resposta | PROT-04C/D aprovadas no escopo benigno: 1313 testes, 31 etapas, 5/5 criterios; integracao pendente; assinatura, isolamento hostil e deteccao pendentes |
| PROT-04F | P1 | Avaliacao Authenticode opcional (PROT-04E/F) | Retorno de politica local Windows, sem revogacao atual, estados explicitos, sem veredito | PROT-04E/F aprovadas em escopo benigno: 1325 testes, 31 etapas, 5/5 criterios; retorno zero e 0x800B0100 observados; integracao pendente; revogacao, catalogos, publicador e cadeia independente pendentes |
| PROT-04H | P1 | Metadados do signatário (PROT-04G/H) | Primeiro certificado exposto pelo mesmo estado de confiança; dados limitados, somente após retorno zero, fechamento do estado | PROT-04G/H aprovadas no escopo benigno: 1333 testes, 31 etapas, 5/5 criterios confirmados; signatario e certificado exibidos; integracao pendente; cadeia independente, revogacao, timestamp e catalogos pendentes |
| PROT-07 | P0 | Resposta autorizada | Quarentena reversível, integridade, autorização, falso positivo e recuperação; contenção automática somente após aceite específico | Planejado |
| PROT-08 | P0 | Homologação e distribuição | Laboratório isolado, eficácia, falsos positivos, desempenho, coexistência, segurança da cadeia de atualização e gates SEC | Planejado |
| PROT-04I | P1 | UX de segurança simplificada | Central integrada, seleção de arquivo local via diálogo, linguagem clara, detalhes avançados expansíveis, dois temas, acessibilidade | Fundação I aprovada no Windows: 1349 testes, 31 etapas, 6/6 critérios; fechamento informado pelo mantenedor, HEAD pós-merge a conferir |
| PROT-04J | P1 | Catálogo visual de aplicativos | Reutilizar inventário; nome, versão, fabricante e ícone local quando disponível; pesquisa; fallback genérico; cobertura explícita | Catálogo automático e ícones locais elegíveis aprovados no escopo observado: 1358 testes, 31 etapas, 7/7 critérios do refinamento; integrado no merge ced875a (contexto e ZIP); regressões específicas pendentes; cobertura ampliada e isolamento pendentes |
| PROT-04K | P1 | Resolução conservadora de executáveis | Identificar candidato local inequívoco; mostrar alvo real; não executar comando de registro/atalho; permitir seleção manual quando ambíguo | Resolução conservadora por DisplayIcon e InstallLocation + nome exato aprovada no escopo: 1372 testes, 31 etapas, 9/9 critérios do checkpoint; integração pendente; sem prova de executável principal ou cobertura total |
| PROT-04L | P1 | Inspeção individual por seleção visual | Reutilizar SHA-256 e Authenticode opt-in explícito, resultados simplificados e detalhes, progresso/cancelamento; revisar limite de 16 MiB com orçamento e ensaio | SHA-256 até 64 MiB, Authenticode até 16 MiB e progresso por bytes aprovados no escopo: 1372 testes, 31 etapas, 9/9 critérios do checkpoint; integração pendente; medições reais e ampliação Authenticode pendentes |
| PROT-04M | P1 | Inspeção em lote de aplicativos elegíveis | Consentimento, limites por arquivo e lote, sem sobreposição, progresso, cancelamento, relatório de cobertura e resultados desconhecidos; não é antivírus | M-A e M-B aprovados no escopo inicial: 1391 testes, 31 etapas, 11/11 critérios funcionais; lote SHA-256 sequencial de até quatro alvos/256 MiB; integração pendente; ampliação, assinatura em lote e exportação pendentes |

PROT é uma trilha futura, não um requisito para concluir o primeiro beta de diagnóstico. Nenhum motor, download de regras, serviço de proteção ou bloqueio é ativado por esta revisão.

## Critério de conclusão
Código revisado, testes registrados, documentação atualizada, riscos residuais informados, aceite do mantenedor. O número de versão segue SemVer conforme compatibilidade dos contratos públicos; reavaliar major se houver ruptura.

## Incrementos de segurança desktop — DESK-04
| ID | Prioridade | Entrega | Aceitação | Estado |
|---|---|---|---|---|
| DESK-04A | P0 | Fronteiras e ameaças | ADR-0007 revisado, componentes e gates explícitos, regressão técnica | Integrada à main (ec9db03); revisão e regressão aceitas |
| DESK-04B | P0 | Contrato de IPC | Mensagens tipadas, framing, limites, versão e operações de leitura simuladas; sem transporte real | Integrada à main (ae93656); 339 testes e 6/6 critérios de revisão aceitos; sem transporte real |
| DESK-04C | P0 | Identidade e ACL | Protótipo local de leitura, autenticação mútua, isolamento de sessão e testes negativos | Em andamento; C1 integrada; C2A integrada; C2B integrada; matriz C3 integrada (f123fdb); gate de produção aberto |
| DESK-04C1 | P0 | Política de identidade simulada e framing em stream | Fixtures de identidade mútua, sessão, evidência ausente e leitura limitada; nenhum pipe real | Integrada à main (c73c21f); 352 testes e 7/7 critérios; sem pipe real em C1 |
| DESK-04C2 | P0 | Transporte local e identidade Windows | Named pipe de laboratório, ACL, rejeição remota, identidade mútua vinculada ao SO, testes de sessão e impostores; sem privilégios | Em andamento; C2A integrada; C2B integrada; isolamento C3 aceito em laboratório; confiança de implantação pendente |
| DESK-04C2A | P0 | Transporte Named Pipe descartável em testes | DACL de logon, primeira instância, rejeição remota configurada, PID de ambas as pontas no próprio processo, framing e cancelamento | Integrada à main (3943cc5); 365 testes e 7/7 critérios; transporte no mesmo processo |
| DESK-04C2B | P0 | Identidade entre processos do mesmo logon | Bootstrap controlado no laboratório, PIDs e tokens reais, sessão, identificação e rejeições; nenhum dado real | Integrada à main (ed91cf5); 376 testes, revisão 7/7; processos distintos do mesmo logon; gate C2 não encerrado |
| DESK-04C3 | P0 | Matriz de isolamento e identidade de implantação | Ensaios com usuários/logons/sessões diferentes, cliente remoto e impostores reais; bootstrap e confiança de binário/serviço revisados antes de uso de produção | Validada tecnicamente e aceita em laboratório; 382 testes, ISO-01 a 07 confirmados no escopo testado; integrada à main (f123fdb); camada de rejeição remota e ISO-08 pendentes |
| DESK-04D | P0 | Autorização e catálogo | Política deny by default, catálogo sem parâmetros livres, aprovação específica, identidades separadas, replay e revogação | Validada tecnicamente e aceita em simulação; 397 testes, 7/7 critérios; integrada à main (aacbbaa); UAC e spooler reais pendentes |
| DESK-04E | P0 | Auditoria e segurança | Auditoria simulada, testes negativos, limites, concorrência, desconexão e revisão de armazenamento protegido; remediação real ainda condicionada | Integrada à main (7460e28); 410 testes e seis critérios técnicos confirmados; decisão visual posterior; persistência protegida pendente |
A implementação de serviço/broker e distribuição dependem dos gates definidos no ADR-0007. Não declarar DESK-03, DESK-04 ou Foundation integralmente encerradas.

Decisão de sequência confirmada pelo mantenedor em 01/12/2026: iniciar prototipação visual DESK-06A após integração da DESK-04E simulada, em paralelo à integração DESK-05. Protótipo de interface com dados fictícios e controles inativos não antecipa remediação real nem acabamento final; gates de segurança e Foundation mantidos.

## DESK-09E/F — observações locais consecutivas

DESK-09E/F (candidato): Segurança apresenta mudanças das quatro regras SEC entre duas coletas locais consecutivas, e Soluções rápidas lista condições de atenção/críticas repetidas nas duas amostras. Desconhecido é disponibilidade de evidência, não perda/recuperação; ausência de mudança não comprova ausência de ameaça. Comparação somente após resumo terminal coerente, em ordem temporal; timeout, resumo inválido ou contagens divergentes interrompem a sequência. Nova coleta oculta comparações anteriores; histórico importado não participa. Apenas projeção volátil de IDs/estados e horário, sem nova coleta, novos limiares, persistência, rede, ação administrativa, inferência causal ou alteração do Defender. ADR-0009 continua proposta. 9 novos testes Python estáticos, 133 testes Python desktop e fixtures JS em Node aprovados localmente; previsão 1128 testes Windows (325 PS, 460 Python, 343 C#).


## DESK-09G/H — central de alertas e observações Defender

DESK-09G/H (candidato): Central de alertas no Dashboard substitui quatro cartões provisórios duplicados; apresenta crítico, atenção e não confirmado em ordem de prioridade a partir das 14 regras existentes, somente após resumo terminal coerente. Timeout explicitado; nova coleta e inconsistência ocultam evidência anterior. Segurança acrescenta orientação conforme modo do Defender, sem tratar modos diferentes de Normal como falha automática, e compara modo e quatro indicadores booleanos (serviço, antivírus, tempo real, adulteração) entre amostras consecutivas válidas em memória. Distingue desconhecido de falso; lacuna ou timeout interrompe comparação, mudança não demonstra incidente ou reparo. Sem novos coletores, novas regras nativas, limiares, persistência, comandos, rede, elevação, alteração do Defender ou alegação de eficácia. 10 novos testes Python de contrato; 143 testes Python desktop e fixtures JS em Node aprovados localmente (DOM fictício, `node tests/desktop_alert_fixtures.js` a partir da raiz). Previsão 1138 testes Windows (325 PS, 470 Python, 343 C#). Windows e homologação real pendentes; armazenamento protegido, serviço e remediações continuam bloqueados pelos gates; ADR-0009 segue proposta.

## Persistência portátil — DESK-10A

| ID | Entrega | Aceitação | Estado |
|---|---|---|---|
| DESK-10A | Salvamento automático local opcional por sessão | Arquivo novo/selecionado, atualização terminal, 20 registros, interrupção por alteração/erro, reabertura separada, desativação ao fechar | Tecnico aprovado (1153 testes); 8/8 criterios do bloco; integracao pendente |

Preferências persistentes, armazenamento protegido e integração do serviço não implementados neste candidato.

## DESK-10B/C — preferências visuais e estado do armazenamento

| ID | Entrega | Aceitação | Estado |
|---|---|---|---|
| DESK-10A | Histórico automático local | 1153 testes, 8/8 critérios | Homologado no cenário portátil; integração Git pendente |
| DESK-10B/C | Preferências visuais e estado do armazenamento | Salvar, reabrir, restaurar padrões, estado separado, nenhuma reativação | Tecnico aprovado (1159 testes); 7/7 criterios; integracao pendente |

Intervalo preferido persistente, armazenamento protegido e serviço continuam pendentes.


Fechamento DESK-10C-CHECKPOINT (07/12/2026): validacao tecnica Windows de 1159 testes (325 PowerShell, 483 Python, 351 C#), 30 etapas e 61 arquivos antes do registro; homologacoes declaradas em seis blocos (38 criterios no total). Consulte `docs/validacoes/DESK-10C-CHECKPOINT.json` e a evidencia gerada pelo registrador. Os registros de candidato anteriores sao historicos; o aceite aplica-se apenas aos cenarios declarados. Integracao Git pendente. Sem novo aceite de gates de servico, ACL, protecao, remediacao ou desempenho de producao.


SVC-01H/08A: relatorio Windows 08/12/2026 17:26:21 UTC, branch feature/integracao-servico, base e1f7c00, SHA-256 `c7a52a2d88cc0c5eaf461908ce435fe56d6f0fb3686dd50571369d89a026c49d`; 1242 testes (325 PS, 517 Python, 400 C#), 31 etapas, 21 arquivos consistentes, entradas preservadas. ServiceLab bundle `c43b439ba2874d9e14cb7e588197dff0141d9f6c2c704088c34246d05cc10894`, SDK 10.0.404, reproducibilidade isolada aprovada. Bundle desktop mudou em relacao ao checkpoint anterior, sem falha de build ou reproducibilidade; causa nao comprovada. Sem nova homologacao manual, integracao Git ou gate real.

SVC-08B/C (candidato, 08/12/2026): transferencia privada do pacote ServiceLab verificado. `tools/service_lab_transfer.py export` exige SHA-256 externo do relatorio integral schema 2, 31 etapas aprovadas na ordem esperada, ledger ServiceLab e C#, testes Python, branch/HEAD/status e impressoes digitais atuais, pacote habitual e copia de testes iguais. Cria exclusivamente `relatorios/desenvolvimento/ServiceLab-transfer.zip` sem sobrescrever; inclui apenas bytes do pacote e manifesto minimizado (sem relatorio integral). Reabre e verifica o ZIP e reconfere o contexto antes de confirmar; falha remove somente a saida criada. `verify` verifica sem extrair; `verify-extracted` confere copia extraida manualmente em diretorio novo. Ambos exigem hashes esperados obtidos independentemente do ZIP. Inventario de arquivos, ordem Windows canonica, limites 512 arquivos/64 MiB de payload, ZIP sem compressao, nomes Windows restritos e rejeicao de duplicatas, caminhos ambiguos e links/reparse observados. Diretorios vazios nao compoem o hash. Nao e assinatura, autenticacao de origem, protecao contra corrida maliciosa, instalador ou prova de ACL; uso privado por mantenedor, sem execucao, rede, WMI, SCM, remediacao ou publicacao. Quinze testes Python adicionais com bytes ficticios; previsao 1257 testes (325 PS, 532 Python, 400 C#), 31 etapas. Nenhum gate de VM fechado.


| ID | Prioridade | Entrega | Aceitação | Estado |
|---|---|---|---|---|
| DESK-11 | P1 | Inteligência de diagnóstico local | Recorrências, prioridades e tendências; sem novas consultas ou remediação | A/H aprovadas: 1284 testes, 31 etapas, 15/15 criterios declarados; integracao Git pendente; desempenho e gates de VM separados |

## DESK-11A/B — recorrências de eventos e orientação de investigação (candidato)

Reutiliza a amostra local DESK-05C1 dos últimos sete dias (até 100 eventos por canal Sistema/Aplicativo). Agrupa por canal, provedor e ID, exige pelo menos dois horários distintos na precisão de milissegundos; sem unir amostras sobrepostas. Ordena pelo nível mais grave, quantidade de horários e horário recente. Diagnóstico mostra até dez grupos antes da paginação, respeitando filtros; Central de alertas resume a amostra completa independentemente dos filtros. Orientações fixas para reinicializações inesperadas, relato de erro do sistema, falhas de serviço e aplicativo, com alternativa genérica. Cobertura parcial, indisponibilidade e nova coleta explicitadas; não preserva grupos anteriores. Recorrência não comprova mesma causa, aplicativo, serviço ou incidente; zero não comprova ausência de falhas. Sem novas consultas, novas regras de saúde, persistência, rede, IPC, comandos, alteração de serviços ou remediação. Mantém as 14 condições e gates de VM.

Nove testes Python estáticos adicionais e fixtures JS executadas localmente em Node com DOM fictício. 180 testes Python desktop aprovados; build legado --check e pscheck aprovados. Previsão Windows: 1266 testes (325 PowerShell, 541 Python, 400 C#), 31 etapas. Build .NET e homologação visual/funcional pendentes. Node não é requisito novo da validação consolidada.

## DESK-11C/D/E — contexto temático, prioridades e resumo de investigação (candidato)

DESK-11A/B: relatório Windows de 08/12/2026 17:58:54 UTC, branch feature/inteligencia-diagnostico, base 23acb9061f3fd9c2ea35dd7edbce1681d16207cc, SHA-256 integral `55bb21506f4cf56ee37bffe662bf406f6ac9d0c587d5a4d4f49f88eff08108a9`; 1266 testes (325 PS, 541 Python, 400 C#), 31 etapas aprovadas, 16 arquivos consistentes, entradas iguais, build sem avisos/erros. Fingerprint técnico `58061f281f610fcfb3589a4f8ea41655f88ac9f88ed22c04ff7534d48225b1fd`; pacote desktop `2703c48b6cdc6cf51a660a42bcbafa56b504710ba30eff8cbcc9e5f2f0ce8e8f`; ServiceLab e legado preservados. Mantenedor confirmou 5/5 critérios funcionais (resumo no dashboard, seção de recorrências, filtros, limpeza na coleta, temas e fechamento); não declarou contagens de eventos reais específicas. Integração Git pendente.

DESK-11C: associação exclusivamente temática de grupos recorrentes do canal System com alertas nativos atuais: Service Control Manager (IDs 7000, 7001, 7009, 7011, 7023, 7024, 7031, 7034) com SVC-001/002/003; Microsoft-Windows-DNS-Client 1014 com NET-004. Não confirma o serviço, incidente, falha de resolução atual ou causa. Reutiliza a amostra DESK-11A/B já validada, sem filtros da tela e sem agregar eventos de ciclos diferentes. Só no fechamento de ciclo consistente, sem timeout; horário da amostra e da regra dentro do limite temporal conservador [consolidado menos duração, consolidado], não prova início exato nem simultaneidade. Cobertura parcial explícita; ausência de associação não exclui relação. DESK-11D: ordena Soluções rápidas pela gravidade nativa (crítico, atenção, desconhecido), depois recorrência nas duas últimas coletas válidas em ordem temporal, depois presença de contexto temático; empates mantêm ordem do catálogo. Nenhum peso altera as 14 regras nem suas contagens. DESK-11E: resumo na Central de alertas com total de alertas, não confirmadas e primeira prioridade; painel de até três prioridades com evidência, horário, recorrência, até três grupos temáticos por regra e orientação existente. Lista completa preservada. Limpa ao iniciar nova coleta ou resumo inválido/inconsistente. Timeout não compara contexto; desconhecido não recebe associação nem conselho de reparo. Sem nova consulta, comando, intenção nativa, exportação, persistência, rede, IPC, elevação ou remediação. Gates de VM permanecem abertos.

Nove testes Python de contrato adicionais; 189 testes Python desktop e duas fixtures Node (recorrência e investigação) aprovados localmente, com DOM fictício; build legado --check e pscheck aprovados. Previsão Windows: 1275 testes (325 PS, 550 Python, 400 C#), 31 etapas. Compilação .NET e homologação funcional pendentes. Node não é nova dependência da validação consolidada.


## DESK-11F/G/H — tendências e condições em três coletas locais (candidato)

DESK-11C/D/E: relatório Windows de 08/12/2026 18:12:33 UTC, branch feature/inteligencia-diagnostico, base 23acb9061f3fd9c2ea35dd7edbce1681d16207cc, SHA-256 integral `09220653eaf4a91bb2430f0d163872d85ada0413b26627913bce765ec2a2baca`; 1275 testes (325 PS, 550 Python, 400 C#), 31 etapas aprovadas, 20 arquivos consistentes, entradas iguais, build sem avisos/erros. Fingerprint técnico `dba3f6b530c15548f922ce3ca1f734c06148e0d423b70fe826e03515296ee47c`; pacote desktop `4f1398703bf2b79016ff0c924db6985c15c4388ec2dc914306c9aa2bcf61150d`; ServiceLab e legado preservados. Mantenedor confirmou 5/5 critérios funcionais (resumo, prioridades, segunda coleta, contexto quando existente, regressão). Não declarou valores específicos nem associação real observada. Total DESK-11A/E: 10/10 critérios declarados; integração Git pendente.

DESK-11F: reutiliza o fechamento de ciclo consistente do DESK-11C/D/E; uma janela separada e volátil retém somente as três últimas coletas locais consecutivas, com percentuais minimizados e estados das 14 regras. Não altera o histórico existente de 20 registros, exportações, arquivo importado ou relatório. Ciclo inválido, inconsistente, sem regras conhecidas, com timeout ou horário de conclusão não crescente interrompe a sequência; intervalo de conclusão superior a 20 min inicia nova janela. Cada observação exige horário dentro do limite conservador [consolidado menos duração, consolidado], ordem estritamente crescente, pelo menos 5 min da primeira à última e até 20 min entre adjacentes; valor/estado desconhecido ou horário inválido impede comparação daquela métrica/regra. Percentuais inteiros 0–100 e horário coincidente com a regra básica. Não comprova simultaneidade, cobertura contínua ou causa.

DESK-11G: CPU/RAM crescentes ou disco livre decrescente em três medições monotônicas (igualdade intermediária permitida) e variação total desfavorável de pelo menos 10 pontos percentuais recebem indicador informativo. Exibe valores, variação e período; não calcula previsão, taxa por hora, média ou nova severidade. Mantém os limiares das 14 regras e ordem das recomendações. DESK-11H: compara estados conhecidos de cada regra na mesma janela: três alertas; sem alerta após dois alertas; alerta apenas no meio; alerta apenas na última amostra. Outros padrões não classificados; não equivale a reparo, causa ou persistência contínua. Central de alertas resume contagens e cobertura; Histórico mostra detalhes separados. Oculta durante nova coleta; não usa arquivo importado. Nenhuma consulta adicional, timer, intenção nativa, rede, privilégio, nova persistência ou remediação. Gates de VM permanecem abertos.

Nove testes Python estáticos adicionais; 198 testes Python desktop e três fixtures Node locais (recorrência, investigação e tendência) com DOM fictício aprovados. Node não é dependência nova da validação Windows. Previsão: 1284 testes (325 PS, 559 Python, 400 C#), 31 etapas. Build .NET e homologação funcional pendentes. Otimização de coletores não incluída: requer evidências de duração antes de alterar consultas.


## DESK-12 — desempenho

| ID | Prioridade | Entrega | Aceitação | Estado |
|---|---|---|---|---|
| DESK-12 | P1 | Otimizacao de latencia | Comparar ciclos manuais; preservar desconhecido e regras | A/E aprovadas no escopo local: 1293 testes, 31 etapas, 5/5 criterios, 908/1336 ms durante adiamento; integracao pendente; CPU/RAM/I/O e VM separados |

| Bloco | Estado |
|---|---|
| DESK-12A | Referência de três ciclos observada |
| DESK-12B | Gargalo identificado na estação; negativa registrada, causa exata da latência não comprovada |
| DESK-12C/D | 1293 testes e 5/5 criterios funcionais declarados |
| DESK-12E | 908/1336 ms em dois ciclos adiados; meta local atingida |

DESK-12A/B: três ciclos manuais na estação do mantenedor (5954/5906/5976 ms), BitLocker 5014/5029/5010 ms com falha (84,4% agregado); dois eventos 5858 com 0x80041003, associação temporal sem identificação confirmada do PID. DESK-12C/D (candidato): espera local de 15 min após negativa explícita da própria consulta BitLocker, manual/periódica, sem armazenar saúde; SEC-004 desconhecido, tentativa no próximo ciclo após expiração ou reabertura; demais consultas intactas. Duração local schema 3, distingue `acesso_negado` e `adiada_acesso_negado` só no detalhe BitLocker. Sem elevação, persistência, mudança de ACL, serviço ou remediação. Não promete cobertura equivalente durante a espera nem ganho no primeiro ciclo; custo de CPU/RAM/I/O não medido. 8 novos C# preparados e 1 Python de ledger; previsão 1293 testes, 31 etapas. Homologação e comparação DESK-12E pendentes. Ver `docs/evidencias/DESK-12A_B_C_D.md`.

DESK-12A/E: relatorio Windows UTC 2026-12-08T18:49:22.401702+00:00, SHA-256 1bd372aeb1458dc88f0d8091f1fcd30ceb6a78da9cfdbeeb2f929d66c4b00726; branch feature/otimizacao-desempenho, base b6ce991bd35f7226fbf6da5b7f9a01c3bd2a8b09. 1293 testes (325 PowerShell, 560 Python, 408 C#), 31/31 etapas, 20 arquivos consistentes, entradas estaveis, compilacao sem erros/avisos. Mantenedor confirmou 5/5 criterios funcionais. Meta exploratoria de latencia abaixo de 2 s atingida em duas coletas com adiamento (908 e 1336 ms; media 1122 ms contra 5945,33 ms em tres ciclos anteriores; reducao 81,13%). Nova tentativa: 6800 ms, BitLocker acesso_negado 5015 ms. Integracao Git pendente. Comparacao de latencia de uma estacao, tres amostras antes e duas adiadas depois; nao representa todos os ciclos, CPU, memoria, I/O ou outras estacoes. Primeira tentativa e nova tentativa apos expirar podem permanecer lentas. SEC-004 desconhecido durante negativa/adiamento; 14 regras mantidas, cobertura BitLocker indisponivel. Sem nova prova de protecao, servico, remediacao ou gate de VM.

## PROT-04C/D - candidato

PROT-04C/D (candidato, 08/12/2026; base 503a5a8): PROT-06B integrado conforme Git/contexto do mantenedor, 1300 testes historicos e 5/5 criterios funcionais; impressao tecnica e bundles iguais ao relatorio segundo contexto Windows. PROT-04C adiciona leitura de um arquivo benigno e autorizado, caminho absoluto digitado/colado na janela nativa (sem dialogo de navegacao, argumentos do renderer ou selecao automatica). Recusa lexica de UNC, dispositivos, ADS, segmentos ambiguos, nomes DOS e caminho maior que 259 caracteres; exige DriveType.Fixed, verifica atributos da raiz, ancestrais e alvo (recusa reparse, offline, device e flags de recall observados), tamanho maximo 16 MiB, FileMode.Open/FileAccess.Read/FileShare.Read. Reconfere caminho, comprimento e mtime; verificacoes por caminho sao best effort, nao garantem identidade por handle, ausencia de corridas, redirecionamentos SUBST ou isolamento contra arquivos hostis. Leitura pode gerar efeitos normais do SO/antivirus. PROT-04D calcula SHA-256 incremental em blocos de ate 64 KiB, sem publicar hash parcial; comparacao opcional com 64 hex de referencia informada pelo usuario (sem autenticacao da referencia, sem veredito). Modal exclusivo pausa monitoramento e bloqueia fechamento enquanto worker ativo; prazo de 20 s e cancelamento cooperativos, nao hard timeout. Resultados somente no modal, limpam ao alterar entrada ou repetir; sem armazenamento, exportacao, rede intencional, execucao, elevacao, alteracao do alvo, scanner, reputacao, assinatura digital ou resposta. Diagnostico e 14 regras preservados; sem nova coleta automatica. ADR-0009 segue proposta; confianca de assinatura, cadeia/revogacao, fontes, comportamento, perfis, resposta, homologacao VM e distribuicao pendentes. 4 novos testes Python de contrato, 1 novo teste do ledger e 8 novos casos C# deterministas (nao executados localmente). 209 testes Python desktop e 88 do validador aprovados localmente; build legado --check e pscheck aprovados. Previsao Windows 1313 testes (325 PS, 572 Python, 416 C#), 31 etapas. Compilacao C# e homologacao Windows pendentes. Ver docs/evidencias/PROT-04C_D.md.

## PROT-04E/F - avaliacao Authenticode local (candidato)

PROT-04E/F (candidato, 08/12/2026; base 6de250ce074c69d75d3425b07684195965bbd559): PROT-04D integrado na main conforme Git/contexto do mantenedor; 1313 testes historicos e 5/5 criterios; impressao tecnica e bundles iguais ao relatorio segundo contexto Windows. PROT-04E integra chamada opcional WinVerifyTrust, WINTRUST_ACTION_GENERIC_VERIFY_V2, WTD_CHOICE_FILE, UI_NONE e HWND -1, WTD_STATEACTION_IGNORE, CACHE_ONLY_URL_RETRIEVAL, REVOCATION_CHECK_NONE e DISABLE_MD2_MD4. Apenas extensoes .exe/.dll, um arquivo benigno e autorizado, mesmo handle aberto somente leitura para SHA-256, caminho completo requerido pela API, controles e limite de 16 MiB preservados. Nao garante identidade contra corridas de caminho, isolamento hostil, ausencia de trafego de terceiros/OS ou revogacao atual; nao pesquisa catalogos explicitamente. PROT-04F projeta retorno zero como aceita pela politica local, nao localizada pelo provedor, digest invalido, rejeitada em codigos explicitos e indeterminada nos demais; formato fora do escopo e nao solicitada distintos. Codigo de retorno hex quando disponivel. Nao extrai publicador/certificado, nao comprova cadeia independente, carimbo de tempo, todas as assinaturas ou ausencia de malware. Opt-in desmarcado por padrao em nova janela, mudanca de entrada limpa resultado, cancelamento e prazo de 20 s cooperativos; chamada nativa sincrona pode exceder prazo, resultado tardio descartado e modal permanece bloqueando sobreposicao ate retorno. Sem nova coleta automatica, persistencia, envio intencional, elevacao, execucao do alvo ou remediacao. Sem mudanca em regras, IPC ou servico. 3 novos testes Python desktop e 1 de ledger, 8 novos casos C# deterministas preparados. Testes locais: 212 desktop Python, 89 validador, 18 registrador, 45 contexto aprovados; build legado --check e pscheck OK. Previsao Windows: 1325 testes (325 PS, 576 Python, 424 C#), 31 etapas. Sem SDK .NET neste ambiente; compilacao, chamada nativa Windows e homologacao pendentes. ADR-0009 segue proposta; publicador, cadeia/revogacao, catalogos, inteligencia, eficacia, isolamento hostil, VM e distribuicao pendentes. Ver docs/evidencias/PROT-04E_F.md.

## PROT-04G/H — detalhes do signatário (candidato)

Base a5710a4971001234fe3b72ed7af71ec0ab5e8bba, PROT-04F integrado na main segundo Git/contexto do mantenedor (1325 testes e 5/5 critérios históricos). PROT-04G mantém a política local Authenticode e usa WTD_STATEACTION_VERIFY, WTHelperProvDataFromStateData, WTHelperGetProvSignerFromChain (primeiro signatário, não countersigner) e WTHelperGetProvCertFromChain (certificado índice zero). Extrai apenas após retorno zero; ponteiros emprestados consumidos enquanto o estado permanece aberto; WTD_STATEACTION_CLOSE em finally antes de liberar o caminho e handle. Falha de fechamento recusa a leitura; auxiliares ausentes ou certificado indisponível não mudam o código de confiança. PROT-04H copia DER limitado a 64 KiB e exibe subject e emissor declarados (256 caracteres mais marcador de corte, controles e caracteres de formatação removidos), datas declaradas UTC e SHA-256 do certificado, distinto do hash do arquivo. Sem consulta independente de cadeia, revogação atual, carimbo de tempo, pesquisa explícita de catálogos ou todas as assinaturas; o subject não comprova identidade jurídica nem ausência de malware. Escopo anterior preservado: EXE/DLL opt-in, arquivo benigno local até 16 MiB, mesmo handle de leitura, prazo cooperativo 20 s, modal volátil e sem remediação, rede intencional, instalação ou persistência. Não garante isolamento de arquivos hostis, ausência de corrida de caminho ou tráfego do SO. APIs auxiliares podem variar por versão do Windows; chamadas nativas e compatibilidade ainda precisam de homologação. 578 testes Python locais aprovados (213 desktop, 90 validador), build legado --check e pscheck aprovados; 6 novos casos C# preparados, não executados. Previsão Windows: 1333 testes (325 PS, 578 Python, 430 C#), 31 etapas. Sem SDK .NET ou Windows neste ambiente. Impressão técnica do ZIP reconstruído 445516f00506617b1d5279761525615e6de7aa4b3ea4b4d405c8d0626b604ecc diverge da impressão Windows 301dbdbcd44ff054aaed530a9a39a93645cc366902779b8e3d88e188a5d6869f; motivo não comprovado. Conferir aplicação e validação no repositório Windows original. ADR-0009 permanece proposta. Ver docs/evidencias/PROT-04G_H.md.

### Escopo de manutenção da primeira versão pública — requisito posterior (09/12/2026)

Após a pergunta do mantenedor sobre limpeza e otimização, foi proposta a inclusão de limpeza inteligente, otimização segura, Soluções Rápidas e reparos elegíveis no primeiro lançamento, além de diagnóstico e inspeção. Cada operação precisa de autorização, limites, análise prévia quando aplicável, backup e restauração de alterações reversíveis, verificação pós-ação e homologação em ambiente isolado. Não habilitar limpeza destrutiva ou remediação real nesta etapa; não prometer ganho de desempenho. Funcionalidades não homologadas não aparecem como disponíveis. REL-01 permanece bloqueado; o escopo completo de antivírus próprio, quarentena e serviço de produção pode ser posterior.

## DESK-47 — Popup opcional de aviso de atualização (roadmap de implantação, 25/12/2026)

Pedido do mantenedor (Dev): o aplicativo avisar, com popup, quando houver
nova versão disponível. Hoje a verificação é somente manual, pelo botão em
Configurações (DESK-26); nada é consultado ao abrir. Item de implantação
pós-estável — não bloqueia a `v0.1.0` nem altera o escopo da RC1.

Desenho a implementar (implementado no DESK-50; ver `docs/evidencias/DESK-50-POPUP-UPDATE.md`):

- **Opcional e desligado por padrão**: opção em Configurações
  ("Avisar quando houver nova versão"); sem o aceite do usuário, nenhuma
  consulta de rede acontece ao abrir o aplicativo.
- **Verificação limitada**: com a opção ligada, no máximo uma consulta por
  dia ao abrir, somente às releases oficiais `JoaoL0pez/SentinelCore`,
  reusando o atualizador do DESK-26 (sem token, sem telemetria, nenhum dado
  do usuário enviado).
- **Popup somente informativo**: se houver versão maior (ordenação
  beta < rc < estável, sem downgrade), popup discreto mostrando a versão
  atual e a nova, com "Atualizar agora", "Depois" e "Não mostrar esta
  versão". "Atualizar agora" entra no fluxo atual de duas etapas
  (confirmar, baixar, conferir tamanho/SHA-256 e só então abrir o
  instalador) — **nada é baixado ou instalado automaticamente**.
- **Sem insistência**: versão dispensada não volta a avisar; falha de rede
  ou resposta inválida não gera popup nem declaração de "atualizado" —
  desconhecido nunca é apresentado como em dia.
- **Aceitação**: testes dos estados (desligado não consulta; ligado sem
  novidade não avisa; novidade avisa uma vez; dispensada não repete;
  falha silenciosa), homologação visual do popup e validação Windows
  integral verde na base exata antes de declarar disponível.
