# Guia do técnico

## Checkpoint DESK-13Y/Z — 11/12/2026

DESK-13Y/Z: validação Windows 11/12/2026 após corretivo 01, 1668 testes (325 PowerShell, 660 Python, 683 C#), 31/31 etapas, compilação desktop sem erros/avisos, 27 caminhos e entradas estáveis, sem bypass de processo; base da9e04234cf2c6a3ab3d7416e0af6de3a1d81fb1; SHA-256 do relatório 65bfba145b8e0304c97177d71941a342da69f4a40e5085899a0cfb421c6191fc; 12/12 critérios funcionais declarados pelo mantenedor em 11/12/2026. Provisionador separado compilado, lógica de publicação aprovada em memória e conferência física da seleção homologada na UI somente leitura; integração pendente. Sem publicação real no Registro, leitura administrativa real homologada, antirrollback durável, autorização de remoção, executor de produção, exclusão de dados preexistentes, otimização ativa, rede, pacote ou publicação de release. Ver docs/evidencias/DESK-13Y-CHECKPOINT.md. Registros de candidato e corretivo abaixo são históricos.

## Retomada da9e042 — DESK-13Y/Z

DESK-13Y/Z (candidato): base declarada da9e04234cf2c6a3ab3d7416e0af6de3a1d81fb1; ZIP 96e9b35 e oito patches Q/R, S/T, U/V e W/X reconstruídos, manifesto W vinculado ao relatório (1655 testes, 8/8). Hash técnico bruto local 0596ae3743a5429fb8450ddf1c95fc9833de1cbed37aa62532e25d5c4b398b61 (inclui gerados) diverge do Windows 666a8fa126944361de60e3b8246dbfdb380254575e306162742105cf234f8de5. Provisionador separado, compilado como dependência de build de ReadTests sem execução automática, não distribuído no desktop: prévia ou publicação isolada explícita com chave HKLM 64-bit preexistente e protegida, administrador, pin/SID/piso e digest do predecessor independentes, reserva cooperativa, uma escrita REG_BINARY, flush e leitura de confirmação. Sem criação de chave, alteração de ACL, elevação automática, fallback ou retry; resultado indeterminado exige revisão. Testes de publicação somente em memória; não executar escrita real até autorização específica e ambiente isolado. Proteção contra rollback por administrador, GPO concorrente, restauração de hive/VM, atomicidade CAS e durabilidade absoluta não comprovadas. UI somente leitura: captura física no momento da análise para linhas CurrentUser de primeiro nível com nome não sanitizado e metadados concordantes, reabertura explícita e comparação de snapshots (até 32/64 MiB), cancelamento cooperativo, resultado volátil invalidado por seleção ou nova análise. Sem vínculo a uma autorização de remoção, sem habilitar disposição no desktop; LoadProduction permanece recusado. Ver docs/evidencias/DESK-13Y-Z.md.

## Checkpoint DESK-13W/X — 11/12/2026

DESK-13W/X: validação Windows 10/12/2026, 1655 testes (325 PowerShell, 657 Python, 673 C#), 31/31 etapas, compilação desktop sem erros/avisos, 28 caminhos e entradas estáveis, sem bypass de processo; base 0d57388f8245cac758834e3bb2d82f99f2a12503; SHA-256 do relatório 1fdaecb2c7cd7349f60ebb168c8443a2d55f55c16b7251306bad90900da96991; 8/8 critérios de regressão declarados pelo mantenedor em 11/12/2026. Plano de provisionamento offline e disposição no mesmo handle aprovados exclusivamente com fixtures, disposição compilada somente em ReadTests; integração pendente. Sem escrita administrativa, publicação protegida, antirrollback durável, leitura real da política homologada, executor de produção, seleção física na UI, exclusão de dados preexistentes, otimização ativa, rede, pacote ou publicação. Ver docs/evidencias/DESK-13W-CHECKPOINT.md. Registro de candidato abaixo é histórico.

## Retomada 0d57388 — DESK-13W/X

DESK-13W/X (candidato): base declarada 0d57388f8245cac758834e3bb2d82f99f2a12503; reconstrução do ZIP 96e9b35 e seis patches Q/R, S/T e U/V; manifesto U vinculado ao relatório (1640 testes, regressão 8/8). Hash técnico bruto local 4e6631a00660ce7c1e686d91608e9e36382232e56d027310f7dd97f3e505941b diverge do Windows 6580ff72f04f1fbde5d43ce7c2934353b4a5a6e3fea2b6145ef31a95e8de1f0d; hash local incluindo gerados 33ecdf5254d2d642a2f15c3b9cad619a8bfa0baa0b6a02be15589eeb0ace7023. Plano de provisionamento offline: pin, SID e piso administrativos independentes, envelope validado, matrícula inicial somente com ausência explicitamente confirmada, sucessor assinado com geração/piso estritamente crescentes em relação ao predecessor, revogação assinada, cópia destacada e precondição por digest. Não escreve Registro, não provisiona chave ou estado, não prova antirrollback durável, atomicidade de publicação, leitura real ou revogação administrativa. Candidato de disposição usa a revisão vinculada existente e a mesma função de metadados físicos no handle exclusivo com DELETE/READ_ATTRIBUTES; revalida identidade, política e reserva antes e no handle, confirma ausência somente por ERROR_FILE_NOT_FOUND com raiz revalidada, soma bytes lógicos confirmados, interrompe em qualquer resultado não confirmado e sela sem retry. Disposição e execução compiladas somente no ReadTests pelo símbolo SENTINELCORE_EXECUTOR_FIXTURE; sem entrada de produção ou UI, sem exclusão de dados preexistentes. Testes com slots fixos criados pelo próprio teste, sem elevação. Manter bloqueio real e preparar homologação isolada de provisionamento e executor; sem otimização ativa, rede, pacote ou publicação. Ver docs/evidencias/DESK-13W-X.md.

## Checkpoint DESK-13U/V — 10/12/2026

DESK-13U/V: validação Windows 10/12/2026, 1640 testes (325 PowerShell, 654 Python, 661 C#), 31/31 etapas, compilação desktop sem erros/avisos, 23 caminhos e entradas estáveis, sem bypass de processo; base d36a45398ab685d968a9d192e8fd4c782692ce03; SHA-256 do relatório d4424054caa33691ab7a2d0b5ac1cf839ea279f5afecfa34cd84e84ac4511a3c; 8/8 critérios de regressão declarados pelo mantenedor em 10/12/2026. Formato e descritores de política administrativa, revogação assinada em fixture, revisão física somente leitura e reserva nativa entre processos distintos na mesma sessão aprovados; integração pendente. Sem leitura real da fonte homologada, provisionamento, antirrollback durável, seleção física da UI, disposição no mesmo handle de produção, exclusão de dados preexistentes, otimização ativa, rede, pacote ou publicação. Ver `docs/evidencias/DESK-13U-CHECKPOINT.md`. Registro de candidato abaixo é histórico.

## Retomada d36a453 — DESK-13U/V

DESK-13U/V (candidato): base declarada d36a45398ab685d968a9d192e8fd4c782692ce03; ZIP 96e9b35 e quatro patches Q/R e S/T reconstruídos sem conflitos; manifesto S vinculado ao relatório (1625 testes, regressão 8/8). Hash técnico bruto local 46b925d4deba5bbf9d42eb4cd788d0ae7c09e8db8b0f0a864a7d2debae81437f diverge do Windows 689687ce726a033dad20d051453b04bafdee375777eb3a6a3bb9877cbfba658f. Fonte candidata somente leitura: HKLM 64-bit SOFTWARE\Policies\SentinelCore\Maintenance, valor binário único PolicyEnvelopeV1 limitado a 4096 bytes, dono e DACL conservadores em chaves ancestrais, duas leituras iguais, formato fechado, âncora e piso provenientes da fonte administrativa, assinatura RSA-PSS existente. Sem provisionamento, escrita de registro, integração GPO/Intune, prova de proteção adversarial ou antirrollback durável contra administrador/VM; formato e descritores testados com fixtures, leitura real da fonte ainda não homologada. Política pessoal proposta: administração local explícita, offline, mesma precedência de recusa; política corporativa pelo administrador, ausência/invalidez sem fallback. Revisão física candidata somente de arquivos diretamente na raiz, 32 alvos/64 MiB lógicos, metadados por handle sem conteúdo/DELETE, hardlinks e aliases recusados, seleção única, dois minutos de validade, reserva nativa, 30 s cooperativos, política fresca exata antes e depois de observar cada alvo, recusa/cancelamento selam revisão. Teste entre processos da reserva nativa com raiz descartável; resultado de observação não autoriza disposição posterior. Sem vínculo com UI, executor de produção, exclusão real, otimização ativa, rede, pacote ou publicação. Ver docs/evidencias/DESK-13U-V.md.

## Checkpoint DESK-13S/T — 10/12/2026

DESK-13S/T: validação Windows 10/12/2026, 1625 testes (325 PowerShell, 651 Python, 649 C#), 31/31 etapas, compilação desktop sem erros/avisos, 22 caminhos e entradas estáveis, sem bypass de processo; base 0cf352e00299b29ccc813cda1537028bffbcf989; SHA-256 do relatório c6fc3a7b2a7b91747d98e3c68d10d7c1d597ef54b77869133830ef55f44b8405; 8/8 critérios de regressão declarados pelo mantenedor em 10/12/2026. Verificação de política assinada e pré-admissão nativa aprovadas em fixtures, sem chamada da UI; integração pendente. Autoridade de produção ausente e entrada real recusada; reserva nova ensaiada no mesmo processo. Sem fonte protegida, estado antirrollback durável, revogação real, executor de disposição de produção, exclusão de dados preexistentes, otimização ativa, rede, pacote ou publicação. Ver `docs/evidencias/DESK-13S-CHECKPOINT.md`. Registro de candidato abaixo é histórico.

## Retomada 0cf352e — DESK-13S/T

DESK-13S/T (candidato): base declarada 0cf352e00299b29ccc813cda1537028bffbcf989; ZIP 96e9b35 íntegro + dois patches Q/R aplicados sem conflitos; manifesto Q vinculado ao relatório (1610 testes, regressão 8/8). Hash técnico bruto local cf1d67942efb10b672328b78f034e1f471fd1037447f1d3c0317adf46591196c difere do Windows 7a7ed8a60ba851b7299747e3bd40a56e5261ad1f63b2d596ff7b800f5ac6e5e1. Candidato desktop sem chamada da UI: verificador de política assinada RSA-PSS SHA-256, domínio de dados próprio, SID de usuário, geração mínima externa, validade e recusa por padrão; consentimento não substitui política. Identidade do token próprio sem elevação/impersonação e pré-admissão por reserva nativa de escopo físico, guardas retidas pelo chamador, rechecagem de identidade e tempo, selagem em recusa/cancelamento. Entrada de produção permanentemente recusada nesta versão: sem âncora provisionada, estado antirrollback, fonte protegida ou atualização/revogação de política. Exercícios de pré-admissão em raízes descartáveis, sem disposição ou chamada de executor. Colisão da nova reserva ensaiada no mesmo processo; testes anteriores de processos distintos referem-se ao namespace de laboratório. Sem contenção adversarial, limpeza de dados preexistentes, otimização ativa, rede, pacote ou publicação. Ver docs/evidencias/DESK-13S-T.md.

## Checkpoint DESK-13Q/R — 10/12/2026

DESK-13Q/R: validação Windows 10/12/2026, 1610 testes (325 PowerShell, 648 Python, 637 C#), 31/31 etapas, compilação desktop sem erros/avisos, 20 caminhos e entradas estáveis, sem bypass de processo; base 96e9b350155434e901635f049c5c3ef709ceaa3d; SHA-256 do relatório 99528eca27cc088b3e22a08344d0b975477caf506a97e82fea647f65c1df1fcc; 8/8 critérios de regressão declarados pelo mantenedor em 10/12/2026. Caso 04/12 confirmou metadados físicos da raiz real CurrentUser no Windows, somente leitura. Reserva por identidade física comum a revisões independentes aprovada exclusivamente em ReadTests; integração pendente. Sem política corporativa comprovada, reserva de produção, contenção adversarial comprovada, executor de produção, exclusão de dados preexistentes, otimização ativa, rede, pacote ou publicação. Ver `docs/evidencias/DESK-13Q-CHECKPOINT.md`. Registro de candidato abaixo é histórico.

## Retomada 96e9b35 — DESK-13Q/R

DESK-13Q/R (candidato): base ZIP 96e9b350155434e901635f049c5c3ef709ceaa3d, 553 entradas e CRC íntegro; manifesto DESK-13O vinculado ao relatório de 1595 testes e regressão 8/8, merge confirmado. Hash técnico bruto do ZIP (7c2ce4dbab8d3ca684de2040abe6bf6b11c18e1453f8197e5abc7754616a9b76) diverge do checkout Windows (1c9f24ab441db753c1f0b1c100f346215bd2e0694dd8ada062c8fb3c91560707); sem afirmar igualdade. Candidato desktop somente leitura e sem chamada da UI: raiz CurrentUser restrita a UserProfile\AppData\Local\Temp, rejeita redirecionamento, caminhos não locais, sobreposição Windows, reparse points e volumes não NTFS locais; mantém cadeia de diretórios por handles de atributos sem share-delete, confirma caminho final e identidade física. Reserva de fixture agora derivada da identidade volume/índice da raiz, comum entre revisões independentes; guardas retidas durante operação de fixture e rechecadas por alvo. Reserva física e disposição continuam exclusivas de ReadTests. Caso de raiz real distingue evidência verificada de indisponibilidade. Sem autorização corporativa confiável, reserva de produção, contenção adversarial comprovada, executor de produção ou liberação de dados preexistentes. Ver docs/evidencias/DESK-13Q-R.md.

## Checkpoint DESK-13O/P — 10/12/2026

DESK-13O/P: validação Windows 09/12/2026, 1595 testes (325 PowerShell, 645 Python, 625 C#), 31/31 etapas, compilação desktop sem erros/avisos, 21 caminhos e entradas estáveis, sem bypass de processo; base 51b20c09ad92912ce144e6fddc2c0ff370ee8348; SHA-256 do relatório 5627ebe29e933df04208e80b71a4062e3493a0d5c542383dee631d380a5fa107; 8/8 critérios de regressão declarados pelo mantenedor em 10/12/2026. Fluxo integrado de identidade real, política de fixture, autorização, reserva, disposição e verificação aprovado exclusivamente em ReadTests; integração pendente. Reserva por revisão, não por escopo; indeterminação simulada, sem comprovação de política corporativa, contenção de raízes reais, executor de produção, exclusão de dados preexistentes, otimização ativa, rede, pacote ou publicação. Ver `docs/evidencias/DESK-13O-CHECKPOINT.md`. Registro de candidato abaixo é histórico.

## Retomada 51b20c0 — DESK-13O/P

DESK-13O/P (candidato): base declarada 51b20c09ad92912ce144e6fddc2c0ff370ee8348; reconstrução do ZIP 34cd652 com sete patches DESK-13I/J, K/L e M/N (incluindo corretivo 01), manifesto e relatório anterior vinculados (1582 testes, 8/8 critérios). Composição exclusivamente ReadTests: identidade real do token próprio, consentimento e política de fixture, revisão de uso único, reserva local por GUID da revisão, snapshot físico conferido no handle exclusivo antes da admissão por alvo, relógio UTC e orçamento monotônico cooperativo, disposição e confirmação de ausência. Reserva mantida até a projeção final; qualquer alvo sem confirmação ou cancelamento interrompe novos alvos, sem retry; bytes lógicos apenas de remoção confirmada. Dois slots descartáveis fechados; falha de confirmação simulada pela supressão de evidência após disposição. Sem política corporativa comprovada, mutex comum entre revisões independentes ou usuários, executor de produção, exclusão de dados preexistentes, otimização ativa, rede, pacote ou publicação. Ver docs/evidencias/DESK-13O-P.md.

## Checkpoint DESK-13M/N — 09/12/2026

DESK-13M/N após corretivo 01: validação Windows 09/12/2026, 1582 testes (325 PowerShell, 642 Python, 615 C#), 31/31 etapas, compilação desktop sem erros/avisos, 17 caminhos e entradas estáveis, sem bypass de processo; base 9e2d453681bf27f3e50f60c653edd30204f69b45; SHA-256 do relatório 05c272f3352962d81be278a5bdff62b9035c7f2fd064c667ab09ca9a5e2a7a1a; 8/8 critérios de regressão declarados pelo mantenedor. Identidade real Windows e reserva exclusiva entre processos aprovadas exclusivamente em ReadTests; integração pendente. Falha inicial de acesso ao token próprio corrigida com Query e Duplicate, sem elevação; causa provável sem stack trace. Sem integração da reserva à remoção, política corporativa comprovada, mutex de produção, exclusão de dados reais, otimização ativa, rede, pacote ou publicação. Ver `docs/evidencias/DESK-13M-CHECKPOINT.md`. Registro de candidato abaixo é histórico.

## DESK-13M/N — corretivo 01

DESK-13M/N corretivo 01: relatório Windows de 09/12/2026 falhou em desktop_read_tests antes do primeiro caso novo (30/31 etapas, 325 PS, 642 Python, 605 C# aprovados antes da interrupção; compilação desktop sem erros/avisos; SHA-256 95f5e0570070c6934d38b3f3904884005104c2cda427fa00ba9282b9f3d104f6). Mensagem Acesso negado, sem stack trace. Causa provável identificada no código: WindowsPrincipal.IsInRole duplica internamente token primário, mas handle corrente tinha apenas Query. Solicitar Query | Duplicate somente no token próprio, sem alterar privilégios ou impersonar; manter verificação Interactive, igualdade de evidências, sessão e ausência de token de thread. Referência: https://learn.microsoft.com/en-us/windows/win32/api/securitybaseapi/nf-securitybaseapi-duplicatetokenex. Revalidação Windows integral pendente; previsão inalterada de 1582 testes/31 etapas. Sem alteração da UI, DACL da reserva, escopo ou liberação de limpeza.

## Retomada 9e2d453 — DESK-13M/N

DESK-13M/N (candidato): base declarada 9e2d453681bf27f3e50f60c653edd30204f69b45; reconstrução do ZIP 34cd652 com os quatro patches DESK-13I/J e DESK-13K/L, manifesto e relatório anterior vinculados (1569 testes, 8/8 critérios). Laboratório exclusivamente ReadTests: reutiliza evidência real de token Windows não elevado, SID de usuário e logon, sessão não zero e grupo Interactive habilitado, sem impersonação; compara evidência fresca e token do processo filho vivo. Reserva exclusiva por named pipe local descartável com DACL de logon, primeira instância, sem conexão nem transporte; filho de teste com bootstrap fixo por stdin, colisão recusada enquanto reserva retida, liberação e término de filho próprio. Sem integração com PolicyReview ou executor, mutex de produção, comprovação de política corporativa, exclusão de dados reais, otimização ativa, rede, pacote ou publicação. Ver docs/evidencias/DESK-13M-N.md.

## Checkpoint DESK-13K/L — 09/12/2026

DESK-13K/L: validação Windows 09/12/2026, 1569 testes (325 PowerShell, 639 Python, 605 C#), 31/31 etapas, compilação desktop sem erros/avisos, 17 caminhos e entradas estáveis, sem bypass de processo; base 53137195f7013361396b7b9e3db40d9f28a9e581; SHA-256 do relatório 9f5994e1232dd774ce1d258f509b28a01e769d67e2b60d097ef4a853629be5c2; 8/8 critérios de regressão declarados pelo mantenedor. Política de admissão lógica e comparação de raízes físicas em leitura aprovadas exclusivamente em ReadTests; integração pendente. Identidades, política e relógios fictícios; concorrência restrita ao processo. Sem executor de produção, exclusão de dados reais, otimização ativa, rede, pacote ou publicação. Ver `docs/evidencias/DESK-13K-CHECKPOINT.md`. Registro de candidato abaixo é histórico.

## Retomada 5313719 — DESK-13K/L

DESK-13K/L (candidato): base declarada 53137195f7013361396b7b9e3db40d9f28a9e581; reconstrução do ZIP 34cd652 com os dois patches DESK-13I/J, manifesto e relatório vinculados (1554 testes, 8/8 critérios). Política de admissão somente em ReadTests: identidade e política fictícias explícitas, sessão interativa não elevada, apenas escopo CurrentUser, seleção fechada de três slots, tetos propostos de 32 alvos/64 MiB, autorização única de dois minutos, orçamento cooperativo de 30 s, comparação de identidade, raiz e metadados por alvo, recusa sela revisão, exclusão mútua de admissão no processo. Evidência física somente leitura em duas raízes NTFS descartáveis independentes; não chama disposição, não integra executor nem UI, não comprova token real, política corporativa, exclusão mútua entre processos ou contenção adversarial. Sem exclusão de dados preexistentes, otimização ativa, rede, pacote ou publicação. Ver docs/evidencias/DESK-13K-L.md.

## Checkpoint DESK-13I/J — 09/12/2026

DESK-13I/J: validação Windows 09/12/2026, 1554 testes (325 PowerShell, 636 Python, 593 C#), 31/31 etapas, compilação desktop sem erros/avisos, 22 caminhos e entradas estáveis, sem bypass de processo; base 34cd652caaab73b406baa1d95608996695cbdd9b; SHA-256 do relatório ea7198c5b5d3fbce3e4494583579b9983057085b56421588cd461a27744bf7da; 8/8 critérios de regressão declarados pelo mantenedor. Composição de autorização, remoção por handle e contabilização de resultados aprovada exclusivamente em fixtures ReadTests; integração pendente. Handoff por contexto, ZIP pontual. Sem executor de produção, exclusão de dados reais, rollback de exclusão, otimização ativa, rede, pacote ou publicação. Ver `docs/evidencias/DESK-13I-CHECKPOINT.md`. Registro de candidato abaixo é histórico.

## Retomada 34cd652 — DESK-13I/J

DESK-13I/J (candidato): base 34cd652caaab73b406baa1d95608996695cbdd9b, DESK-13G/H integrado conforme ZIP/contexto/manifesto (1541 testes, 12/12 critérios). Composição exclusivamente em ReadTests: seleção fechada de até dois slots próprios, snapshots físicos, autorização de laboratório de uso único vinculada à seleção, revalidação por handle exclusivo, disposição e confirmação de ausência. Resultado por alvo distingue bloqueio prévio, recusa nativa, indeterminado, removido, cancelado e não iniciado; apenas ausência confirmada contabiliza tamanho lógico, sem afirmar espaço liberado. Indeterminado/cancelamento interrompem novos alvos, sem retry. Não é autorização de produção, rollback, contenção adversarial comprovada ou executor acessível pela UI. Handoff pós-merge por contexto; ZIP pontual. Ver docs/evidencias/DESK-13I-J.md.

## Checkpoint DESK-13G/H — 09/12/2026

DESK-13G/H: validação Windows 09/12/2026, 1541 testes (325 PowerShell, 633 Python, 583 C#), 31/31 etapas, compilação desktop sem erros/avisos, 21 caminhos e entradas estáveis, sem bypass de processo; base e2965e9ddeb4fc97ab92ffc9a0c54a44426b9237; SHA-256 do relatório 264f4f93f2b5e76b020aece03aec5719fe91f2fff3afa7a8ecbb1a2699c5d730; 12/12 critérios funcionais declarados pelo mantenedor. Revisão visual homologada somente leitura; disposição por handle e verificação de ausência aprovadas exclusivamente em fixtures ReadTests; integração pendente. Sem executor de produção, exclusão de dados reais, rollback de exclusão, otimização ativa, rede, pacote ou publicação. Ver `docs/evidencias/DESK-13G-CHECKPOINT.md`. Registro de candidato abaixo é histórico.

## Retomada e2965e9 — DESK-13G/H

DESK-13G/H (candidato): base e2965e9ddeb4fc97ab92ffc9a0c54a44426b9237, DESK-13F integrado conforme ZIP, contexto e manifesto (1525 testes e 8/8 critérios). Revisão explícita e volátil de até 128 candidatos observados na mesma análise, nomes de folhas sanitizados, categoria, nível, tamanho lógico, seleção múltipla informativa e contagem total; sem caminhos completos, exportação, conteúdo ou autorização. Mudança de escopo ou nova análise invalida revisão. Laboratório ReadTests separado ensaia disposição por handle exclusivo de slots fixos próprios em NTFS, comparação de identidade/metadados e ausência confirmada após fechar o handle; falha ou ausência não confirmada não é sucesso. Sem executor de produção, exclusão de dados preexistentes, rollback de exclusão, otimização ativa, rede, pacote ou publicação. Ver docs/evidencias/DESK-13G-H.md.

Acesse Soluções rápidas → Limpeza e otimização → Análise de manutenção; analise uma ou ambas categorias. Se houver candidatos, use Revisar candidatos observados. Clique nas linhas para selecionar/desselecionar; observe soma e contagem. Se não houver candidatos a opção permanece desabilitada. Alterar seleção de categorias/profundidade ou iniciar nova análise limpa a revisão. Não compartilhe captura com nomes pessoais. Não há botão de exclusão.

## Checkpoint DESK-13F — 09/12/2026

DESK-13F: validação Windows 09/12/2026, 1525 testes (325 PowerShell, 630 Python, 570 C#), 31/31 etapas, compilação sem erros/avisos, 17 caminhos e entradas estáveis, sem bypass de processo; base 10ddd2376fb7f2fc5f5c9287995e891689bb0a38; SHA-256 do relatório 7b6ec70215290bc7d5ba42a3c2a887ff65e5462a54829f8b2e85d845dcda609b; 8/8 critérios de regressão declarados pelo mantenedor. Identidade física NTFS e ensaio de substituição/restauração de fixtures aprovados exclusivamente no executável de testes, integração pendente. Sem executor de produção, exclusão de dados reais, otimização ativa, rede, pacote ou publicação. Ver `docs/evidencias/DESK-13F-CHECKPOINT.md`. Registro de candidato abaixo é histórico.

## Retomada 10ddd23 — DESK-13F

DESK-13F (candidato): base 10ddd2376fb7f2fc5f5c9287995e891689bb0a38; DESK-13D/E integrado conforme ZIP, contexto e manifesto (1512 testes, 12/12 critérios). Laboratório exclusivamente no executável ReadTests: metadados por handles de leitura de atributos em NTFS local, cadeia de diretórios mantida aberta sem compartilhamento de exclusão, caminho final conferido, volume e IDs de arquivo/diretório, tamanho, datas e atributos rechecados; hardlinks recusados. Ensaio de substituição e restauração por renomeação de arquivos criados pelo teste, sem sobrescrita. Não é contenção comprovada contra corrida adversarial, identidade durável, autorização, backup de produção ou executor de limpeza. Sem mudança na UI, exclusão real, otimização ativa, rede, pacote ou publicação. Ver docs/evidencias/DESK-13F.md.

Não há opção nova na janela. O laboratório é executado pelo validador, com arquivos benignos de 8 bytes em diretório temporário criado pelo próprio teste. Não apontar para pastas reais nem executar como administrador.

## Checkpoint DESK-13D/E — 09/12/2026

DESK-13D/E: validação Windows 09/12/2026, 1512 testes (325 PowerShell, 627 Python, 560 C#), 31/31 etapas, compilação sem erros/avisos, 22 caminhos e entradas estáveis, sem bypass de processo; base ede3b1fa4267f591b1460be68901d59118530848; SHA-256 do relatório 0ff3ada9e20f0f09b256624d95a8f392132070a85e26f151f711fed11aac302a; 12/12 critérios funcionais declarados pelo mantenedor. Análise ampliada de temporários homologada somente leitura; planejamento e execução fictícia aprovados em laboratório, integração pendente. Sem exclusão real, otimização ativa, persistência protegida de confiança, consulta HTTPS ou pacote real. Ver `docs/evidencias/DESK-13D-CHECKPOINT.md`. Registros de candidato abaixo são históricos.

## Retomada ede3b1f — DESK-13D/E

DESK-13D/E (candidato): base ede3b1fa4267f591b1460be68901d59118530848, DESK-13B/C integrado conforme ZIP, contexto e manifesto de 1495 testes/12 critérios. Análise ampliada opt-in de até dois níveis abaixo das mesmas raízes, sem conteúdo, com orçamento compartilhado de 10000 entradas por categoria, prazo cooperativo de 15 s e exclusões conservadoras. Repetição de guardas de diretório e falha de enumeração invalidam a categoria; cobertura parcial para limites e entradas desconhecidas. Laboratório isolado de revisão e execução fictícia com IDs inventados, seleção destacada, 128 alvos/1 GiB, confirmação de uso único, expiração de dois minutos e revalidação de metadados fictícios. Sem exclusão, otimização ativa, autorização de produção, persistência, rede ou pacote real. Ver docs/evidencias/DESK-13D-E.md.

Após validação, na janela Análise de manutenção, marque Incluir até dois níveis de subpastas para ampliar a consulta. Desmarcar restaura o primeiro nível e invalida o resultado; a caixa começa desmarcada. Uma categoria pode ficar indisponível por falha de enumeração ou rechecagem. Não conceda permissões nem eleve o aplicativo para obter resultados. O laboratório de execução não tem interface.

## Checkpoint DESK-13B/C — 09/12/2026

DESK-13B/C após corretivo 01: validação Windows 09/12/2026, 1495 testes (325 PowerShell, 624 Python, 546 C#), 31/31 etapas, compilação sem erros/avisos, 27 caminhos e entradas estáveis, sem bypass de processo; base 5af7eb139a9abebe58910eabdabaf18caa201a5e; SHA-256 do relatório aprovado ad6f8f9dd19db8e20b7d59f239d77c311f808767b69adf2b4ecb8225d9d588bd; 12/12 critérios funcionais declarados pelo mantenedor. Coletor de temporários e modal de manutenção homologados no escopo somente leitura; integração pendente. Sem exclusão, otimização ativa, persistência protegida de confiança, consulta HTTPS ou pacote real. Ver `docs/evidencias/DESK-13B-CHECKPOINT.md`. Os registros de candidato e falha abaixo são históricos.

## Retomada 5af7eb1 — DESK-13B/C (candidato)

DESK-13B/C (candidato): análise explícita de metadados no primeiro nível de Windows\Temp e LocalAppData\Temp do usuário atual, sem conteúdo nem mutação. Somente .tmp/.temp com criação e modificação há pelo menos 7 dias, até 10000 entradas por categoria e 15 s cooperativos no modal; exclusões conservadoras, cobertura parcial e indisponível explícitas. Recomendações usam as três métricas do último diagnóstico, sem nova amostra, energia/política desconhecidas. 624 testes Python locais aprovados; 12 novos testes C# preparados (inclusive fixtures físicas descartáveis), previsão Windows 1495 testes/31 etapas. Sem execução de limpeza, otimização ativa, persistência de confiança, rede real, empacotamento ou publicação. Ver `docs/evidencias/DESK-13B-C.md`.

Após validação técnica, abrir Soluções rápidas → Análise de manutenção…; a seleção padrão é usuário atual, Windows opcional. A janela abre sem varredura; clicar Analisar temporários, conferir cobertura/tamanho lógico e mudar categorias para limpar o resultado. Cancelar durante consulta quando possível; aguardar retorno antes de fechar. Energia/política não consultadas. Não alterar permissões para obter contagem; zero conhecido, parcial e indisponível são estados diferentes.

## Checkpoint DESK-13A — 09/12/2026

DESK-13A/UPD-03B/DESK-07A: validação Windows 09/12/2026, 1479 testes (325 PowerShell, 620 Python, 534 C#), 31/31 etapas, compilação sem erros/avisos, 26 caminhos e entradas estáveis, sem bypass de processo; base dbc4d86fb495ae9b9c3cc90e2137d0f57ef39876; SHA-256 do relatório 31994888901bf74f4d315d64a4c408f4141da7627e698c9fe746cb86e61ea3fe; 8/8 critérios de regressão declarados pelo mantenedor. Fundação de manutenção sobre fixtures, checkpoint de confiança com âncora externa e revisão de avisos do empacotador aprovados em laboratório; integração pendente. Sem coletor ou UI novos, remediação, persistência protegida, consulta HTTPS ou pacote real. Ver `docs/evidencias/DESK-13A-CHECKPOINT.md`. Registros de candidato abaixo são históricos.

## Retomada dbc4d86 — manutenção e confiança (candidatos)

DESK-13A/UPD-03B (candidatos): fundação nativa de estimativas de temporários e recomendações de otimização sobre metadados fictícios; checkpoint de confiança com âncora externa e sucessor autenticado, sem armazenamento físico; revisão DESK-07A preserva avisos conhecidos do runtime. 620 testes Python locais aprovados, 22 novos testes C# preparados; previsão Windows 1479 testes/31 etapas. Sem coletor de temporários real, UI nova, exclusão, otimização ativa, rede real, restore/publish privado, instalação ou publicação. Ver `docs/evidencias/DESK-13A_UPD-03B.md`.

## Checkpoint DOC-05 — 09/12/2026

UPD-02B/DESK-07A/DOC-05: validação Windows 09/12/2026, 1452 testes (325 PowerShell, 615 Python, 512 C#), 31/31 etapas, compilação sem erros/avisos, 27 caminhos e entradas estáveis, sem bypass de processo; base 4498b3acb2783b0fa706cc411d9ba3720368f47b; SHA-256 do relatório 3dc46615b1c732483d7d01859594cc113cf6bf864c94ad7bfd460e3d3267adf2; 9/9 critérios de regressão e relatório/contexto declarados pelo mantenedor. DOC-05 homologado no fluxo; HTTPS e empacotador aprovados com fixtures, sem consulta ou pacote real; integração pendente. Ver `docs/evidencias/DOC-05-CHECKPOINT.md`. Registros de candidato abaixo são históricos; não equivalem a aprovação de rede ou distribuição real.

## Desenvolvimento: relatório único e distribuição privada (candidato)

A validação passa a gerar somente validacao.json integral. Revise antes de enviar; não modifique o arquivo vinculado pelo hash. Não use um resumo antigo como evidência atual. A interface de atualizações continua offline. Não executar publish privado, consulta ao GitHub ou manutenção real nesta etapa; o preparador DESK-07A exige gate próprio.

## Checkpoint UPD-02/03 — 09/12/2026

UPD-02/03: validação Windows 09/12/2026, 1433 testes (325 PowerShell, 604 Python, 504 C#), 31/31 etapas, compilação sem erros/avisos, 22 caminhos e entradas estáveis; base 70f6ed2916bf6f4aa0c7bf88421bf68a0e852e6d; SHA-256 do relatório 80f99bf42cb497f9cafc6a3be8dfc601ce40daf8053711b1393ccbae1dc793a6; 9/9 critérios de regressão e contexto declarados pelo mantenedor. Transporte e manifesto de laboratório offline, 24 novos testes C#; sem rede ou instalação real; integração pendente. Ver `docs/evidencias/UPD-02-CHECKPOINT.md`. Registros de candidato abaixo são históricos; DESK-07 e REL-01 ainda não homologados como produto.

## UPD-02/03 — validação interna

Nenhuma alteração na janela UPD-01. A validação consolidada inclui 24 casos C# adicionais de transporte e manifesto com dados em memória; nenhum pacote é baixado ou executado. Não testar atualização real, publish ou remediação nesta etapa. Consulte `docs/PRONTIDAO_RELEASE.md` para requisitos de manutenção e distribuição.

## Atualizações do aplicativo — prévia offline

No desktop de desenvolvimento, Configurações → Atualizações do aplicativo abre uma janela de simulação. A versão da compilação exibida não é a versão pública; a versão fictícia é v2.1.0-beta.1. Selecione canal beta e simule o catálogo de exemplo para ver v2.1.0-beta.2 e notas; no canal estável o mesmo exemplo não tem versão superior. Os cenários sem nova versão e indisponível são distintos. Trocar o canal limpa o resultado. Nenhuma consulta real, download ou instalação está habilitada. Não confundir com atualização do Windows ou Defender.

## Fluxo recomendado de atendimento

1. **Abra o painel** (`StationCare.bat`) e confira a **Visão geral**: tempo ligado, último desligamento, RAM e disco já costumam indicar o caminho.
2. **Rode a Análise de problemas** com o número do chamado. Em 20 a 40 segundos ela lista o problema, a evidência e o que fazer.
3. **Aplique as correções automáticas** que fizerem sentido. Se uma delas reinicia a máquina, o usuário recebe aviso de 2 minutos e o botão **Cancelar reinício agendado** fica disponível.
4. **Auditoria de limpeza (FND-05A)**: consulta metadados de temporários do Windows e do perfil do processo, sem exclusão. O tamanho observado não é promessa de espaço recuperável.
5. **Diagnóstico completo** no fim do atendimento: anexe o relatório HTML ao chamado.

**Manutenção completa e modo automático estão suspensos durante FND-05A.** Não agende ou execute manutenção real para teste. Use diagnóstico separadamente.

## Leitura rápida dos sinais

| Sinal | Causa mais comum | Ação |
|---|---|---|
| Ligado há 5 dias ou mais | Inicialização Rápida: "Desligar" não reinicia o Windows | Reiniciar; orientar o usuário a usar **Reiniciar** |
| Último desligamento inesperado | Queda de energia, botão, superaquecimento | Verificar nobreak, fonte e ventilação |
| RAM acima de 85% | Abas/programas abertos ou memória insuficiente | Ver os maiores consumidores; avaliar upgrade para 16 GB |
| Pente único | Memória sem dual channel | Adicionar pente igual |
| Disco ocupado e fila alta | HD mecânico ou atualização em andamento | Aguardar; se for constante, trocar por SSD |
| Tela azul `0x133` / `0xD1` | Driver de armazenamento ou de rede | Atualizar drivers e firmware do SSD |
| Tela azul `0x1A` / `0x50` | Memória RAM | Correção "Diagnóstico de Memória" |
| Câmera bloqueada por política | GPO/Intune | Tratar com quem administra o domínio |
| Câmera "em uso" | Outro app segurando a câmera | Fechar o app listado |
| IP 169.254.x.x | DHCP não respondeu | Cabo/Wi-Fi; correção "Renovar o endereço IP" |
| Fila de impressão travada | Spooler preso | Correção "Reiniciar o serviço de impressão" |

## Recomendações da tela Inicialização

- **Manter**: antivírus, VPN, agentes de gestão (Intune, SCCM, RMM) e drivers. Desativar pede confirmação extra.
- **Pode desativar**: atualizadores, launchers e apps pessoais (Spotify, Steam, Discord, WhatsApp…).
- **Avaliar**: OneDrive, Teams, Zoom e acesso remoto. Mantenha se a empresa usa.

Tudo que for desativado volta pela tela **Backups e desfazer**.

## Riscos por módulo

| Módulo | Risco | Observação |
|---|---|---|
| Diagnóstico, Análise, Rede (sem reset), Inventário | Somente leitura | Pode rodar a qualquer momento |
| Auditoria de limpeza | Somente leitura dos alvos | Exclusão, Lixeira, DISM e alteração de serviços bloqueados; logs/histórico normais do motor permanecem |
| Otimização, Inicialização | Baixo, reversível | Backup automático + ponto de restauração |
| Reset de rede | Moderado | **Derruba acesso remoto**; exige reiniciar |
| Atualizações | Moderado | Ponto de restauração antes; não reinicia sozinho |

## Problemas com o próprio painel

| Sintoma | Solução |
|---|---|
| "Permissão de administrador negada" | Execute com uma conta administradora ou peça a credencial ao responsável |
| O navegador não abriu | Se nenhuma tarefa estiver em execução, encerre a instância anterior pela janela do servidor e abra pelo `.bat` novamente. O terminal não exibe o token. |
| "Acesso não autorizado" no navegador | A credencial só permanece na memória da aba. Encerre a instância anterior e abra pelo `.bat` novamente. Não compartilhe o token. |
| "Sem conexão" no topo | Verifique se o servidor ainda está em execução. Se necessário e sem tarefa ativa, encerre a instância anterior e abra pelo `.bat`. A expiração efetiva por inatividade ainda não foi homologada (FND-04B). |
| Ponto de restauração não criado | O Windows permite 1 a cada 24 h, ou a proteção está desativada por política. As demais ações seguem normalmente |
| Atualizações não encontradas | A máquina pode depender do WSUS da empresa; verifique a conectividade com o servidor |
| Acentos estranhos no relatório | O `StationCare.ps1` precisa estar em UTF-8 **com BOM**: não salve o arquivo por editores que removam o BOM |

Logs de cada sessão: **Relatórios e histórico › Logs** (pasta `logs\`).

### Relatórios (FND-04A)
HTML e CSV são baixados pelo botão Baixar com autenticação. Abra o HTML baixado localmente; links diretos com token na URL não são mais suportados.

## FND-05B — instâncias do painel legado

O painel legado cooperante permite uma única instância por estação. Se a exclusividade estiver indisponível, não tente contornar o bloqueio ou encerrar processos à força. Verifique se há tarefa ativa e encerre normalmente a instância anterior. O código 3 não comprova que outra instância esteja ativa (também pode indicar falha de acesso ou colisão). O desktop de leitura não participa desse bloqueio. Limpeza real, modo composto e automático continuam suspensos.

## FND-05C — execução controlada em laboratório

O modelo de compensação é exercitado pelos testes, não pelo painel. Não iniciar nem parar BITS/wuauserv para reproduzir cenários. Limpeza real, manutenção composta e modo automático continuam bloqueados. A execução real depende de recuperação comprovada, autorização e controles de risco.

## FND-06A — cancelamento

O botão Cancelar aparece somente nas consultas classificadas; após solicitar, aguarde o resultado. Não force o encerramento da janela ou do processo. O painel recusa encerrar enquanto houver tarefa; a parada forçada pelo painel não existe mais. Consultas podem concluir antes de observar o pedido. Não inicie manutenção real para homologação.

## FND-06B — confirmação de risco

Antes de solicitar correções, otimização, alteração da inicialização, rede, reparos, busca/instalação de atualizações ou restauração, leia os avisos e confirme autorização e janela adequada. O servidor recusa pedidos sem confirmação tipada, inclusive clientes diretos. Não faça reset de rede durante acesso remoto nem reinicie uma PA em atendimento. Cancelar reinício também exige confirmação; verifique a estação, pois o comando não comprova autoria ou estado posterior. Não execute essas ações para homologação nesta etapa. Limpeza real, manutenção completa, modo automático e ações administrativas do desktop continuam bloqueados. A confirmação não equivale a autorização independente.

## FND-06C — resultado terminal

No painel legado, pedido de cancelamento não significa tarefa interrompida. Aguarde `Cancelado` quando o checkpoint for observado; se o pedido chegar tarde, prevalece o resultado real reportado pelo fluxo e aparece aviso de interrupção não confirmada. Apenas `sucesso` encerra a barra em 100%; `Parcial`, `Falha` e `Cancelado` preservam o percentual de etapa (estimativa, não tempo restante). Consulte log e histórico; arquivos eventualmente produzidos antes de cancelar não são apagados. Não execute manutenção real para validar este incremento. O desktop continua sem elevação e com laboratório exclusivamente simulado.

## Microsoft Defender — consulta informativa (FND-07A)

Abra Segurança e aguarde os detalhes locais. Compare, quando permitido ao usuário comum, com Segurança do Windows ou `Get-MpComputerStatus` somente leitura. Dados desconhecidos e consulta indisponível não comprovam ausência de proteção. Modo passivo pode ser legítimo: confirme a proteção principal e a política corporativa. Idade local não garante assinatura atual; nenhuma atualização ou verificação é disparada. Não altere proteção, políticas ou permissões para obter dados. O relatório exportado ainda contém apenas as regras e agregados anteriores.

## FND-07B — índice heurístico legado

A pontuação 0–100 resume penalidades, não o número de problemas individuais. Um grupo de CPU/RAM, uptime, reinício pendente, PnP, inicialização ou volume do sistema desconta apenas a maior severidade; todas as evidências continuam disponíveis. Um crítico pode aparecer com índice 88 e deve receber atenção conforme a evidência. Ausência de penalidades conhecidas não prova saúde; coletas incompletas e itens não aplicáveis não são OK. Inicialização Rápida é informativa; amostra curta de carga ou uptime isolado não justifica crítico. Compare apenas índices com a mesma política de cálculo. Nenhuma nova operação real foi liberada; desktop continua sem índice global.

## Histórico de execuções (FND-08A)

No painel legado, Relatórios e histórico exibe o UUID de cada novo registro, e “Histórico sem ID” para entradas anteriores. A duração e a classificação terminal continuam disponíveis; as métricas de diagnóstico distinguem zero de indisponível. Outros módulos têm resumo terminal genérico. Não confundir o UUID com identificação do técnico ou comprovação de sucesso de remediação. Não compartilhar arquivos antigos ou logs como se fossem anônimos. Não executar o motor elevado para homologar esta entrega: usar fixtures e regressão desktop.

## Exportar histórico minimizado (FND-08B)

No painel legado, em Relatórios e histórico, escolha **Baixar histórico minimizado** para baixar `historico-minimizado.json`. A exportação é explícita; não envia dados externamente e não modifica registros. Até 60 linhas recentes, somente registros versionados válidos; confira contagens de omissão. UUID e horários permitem correlacionar a execução com a linha exibida no painel. Revise o JSON antes de compartilhar: não é anonimização garantida, e relatórios técnicos anteriores continuam identificáveis. Desktop sem alteração.

## Subetapas do histórico (FND-08C)

No JSON minimizado, `subetapas` pode conter os resultados retornados por DISM, SFC e CHKDSK, vinculados ao UUID da execução. Nulo indica ausência de evidência nesse contrato, não ausência de trabalho. Não execute reparo para testar esta entrega; a validação usa fixtures e comandos simulados. O estado de cada etapa não certifica que o problema foi resolvido.

## Desktop — atualização e histórico volátil (DESK-08A/B candidato)
Abra sem elevação. Aguarde a coleta inicial terminar; use Atualizar diagnóstico na barra superior. Durante a coleta, as medições anteriores deixam de ser exibidas e o relatório não pode ser exportado. Ao finalizar, consulte Histórico: até 20 resumos, em ordem de conclusão mais recente, com horário e contagens das 14 condições; não é histórico de intervenções. Se houver prazo excedido, a atualização ficará bloqueada nesta abertura; feche normalmente antes de tentar outra sessão. Não mate processos WMI nem altere políticas. Fechar descarta o histórico; exportar salva apenas relatório atual solicitado, não a série. Sem monitoramento autônomo.

## Monitoramento portátil (DESK-08C/D candidato)
Após coleta inicial, botão Auto permite desligar, 5 ou 15 minutos. Deixe janela ativa para testar; minimização, perda de foco, menu ou diálogo impedem início automático; retornar não dispara coletas atrasadas. Histórico mostra amostra, duração, origem e variação em pontos percentuais; desconhecido não é zero. Timeout bloqueia novas coletas e desliga Auto; zero regras conhecidas também desliga Auto. Fechar descarta histórico e configuração. Medir CPU/RAM do aplicativo e duração de ciclos em Windows, sem elevar nem habilitar serviço.

## Histórico exportável (DESK-08E/F candidato)
Após concluir uma coleta, use Histórico… na barra superior e Salvar histórico da sessão. Escolha nome JSON novo em unidade fixa local. Feche/reabra o aplicativo, conclua coleta inicial, use Abrir histórico salvo; confira a seção Arquivo histórico não autenticado. A sessão nova não recebe dados antigos. Arquivo inválido é recusado e o arquivo anterior visível permanece. Gráficos mostram amostras da sessão e do arquivo separadamente, não uma série temporal contínua. Não usar como evidência de auditoria protegida.


## SVC-07A/B — avaliação de recursos (candidato)
SVC-07A/B: avaliador offline de evidência agregada e orçamentos propostos, com JSON fechado, limites, distinção entre desconhecido e zero, critérios de suficiência e falhas explícitas; 14 testes Python de fixtures. Não coleta contadores, não instala serviço, não aprova SVC-G05. Previsão 1033 testes consolidados. Consulte [ensaio de recursos](ENSAIO_RECURSOS.md).

## SVC-07C/D e DESK-08G — observação portátil (candidato)

SVC-07C/D e DESK-08G (candidato): observação explícita do processo principal do desktop por PID e caminho do build, consultas Win32 de leitura com handle único e direitos mínimos, janela de 60–3600 s e amostragem de 2 s. Relatório parcial separado do schema agregado, sem PID/caminho, sem descendentes WebView2, sem aprovação de gate. Resumo offline de arquivo portátil: duração mediana/máxima por origem, timeout e lacunas de cobertura; dados não autenticados, sem inferência de ciclos omitidos. 22 novos testes Python de fixtures aprovados localmente; Windows e ensaio real pendentes; previsão 1055 testes. Sem mudança do runtime, serviço, WMI, ACL ou legado. Consulte [ensaio de recursos](ENSAIO_RECURSOS.md).


## SVC-07E/F — observação de coorte portátil

SVC-07C/D e DESK-08G: relatório Windows de 04/12/2026 19:44:43 UTC, SHA-256 `b565b3323f0565d1ad9a6bffc7a08989005e2dc475efc480421e784c644768cf`, base 1fae812, branch feature/ensaio-portatil-recursos; 1055 testes (325 PowerShell, 401 Python, 329 C#), 30 etapas aprovadas, 16 arquivos e entradas preservadas, compilação sem erros/avisos. Observação real do host informada pelo mantenedor via captura do terminal: 60 s, 31 amostras, CPU 468,75 ms (7,812 millicores), pico privado 103313408 bytes, escrita lógica 1568 bytes, maior lacuna 2016 ms, zero lacunas >5 s. Cobertura e gate falsos; repouso solicitado, carga não instrumentada, resumo de histórico real não confirmado. Não é homologação integral.

SVC-07E/F (candidato): ferramenta separada `tools/medir_arvore_portatil.py` para coorte fixa de host Release e descendentes WebView2 observados por metadados Toolhelp. Somente leitura, PID raiz explícito e caminho exato; filhos por nome, ancestralidade e ordem de criação, handles vivos e coorte igual antes/depois de cada amostra. Nenhuma autenticação de fornecedor/exclusividade, identificação de processo no JSON, contagem de ciclos, persistência automática ou aprovação de gate. Mudança de coorte, erro ou regressão individual invalida a janela. 14 novos testes Python de fixtures aprovados localmente; previsão 1069 testes; Windows pendente. Serviço, ACL, WMI de laboratório, SVC-G05 e publicação permanecem bloqueados. Consulte [ensaio de recursos](ENSAIO_RECURSOS.md).


## SVC-07G/H — discriminação de consumo e progresso

SVC-07E/F: relatório Windows de 04/12/2026 20:11:59 UTC, SHA-256 `7c407134d31c461c15ddd9cbed772a31fd7d21825639dc673fba67cacb81956d`, base 1fae812, branch feature/ensaio-portatil-recursos; 1069 testes (325 PowerShell, 415 Python, 329 C#), 30 etapas aprovadas, 18 arquivos e entradas preservadas, compilação sem erros/avisos. Observação real informada por captura: 120033 ms, 61 amostras, 6 descendentes WebView2, CPU 113093,75 ms (942,187 millicores), pico privado 456777728 bytes, escrita lógica 243056604 bytes, maior lacuna 2132 ms e zero lacunas >5 s. Diagnóstico ativo solicitado, não instrumentado. Atribuição, cobertura e gate falsos; não extrapolar I/O por hora, nem comparar diretamente com o ensaio de host em repouso.

SVC-07G/H (candidato): opções `--details` (schema de coorte 2, host, grupo WebView2 e slots anônimos por janela) e `--progress` (stderr a cada aproximadamente 10 s, stdout somente JSON). Sem opções, preservar schema 1 e saída anterior. Picos de grupo computados por rodada, não soma dos picos individuais. 11 novos testes Python de fixtures aprovados localmente; previsão 1080 testes, execução Windows pendente. Comparar duas janelas de 120 s em repouso, mesmo dashboard, modo Completo e modo Desempenho existente; não alterar padrão visual nem coletores antes de evidência comparável. Não provar causalidade, atribuição exclusiva, consumo total ou gate SVC-G05. Serviço, WMI laboratorial e ACL reais permanecem bloqueados.


## Duração da última coleta — DESK-08H/I (candidato)

Após a coleta, abra Histórico > Duração da última coleta. O JSON somente leitura pode ser selecionado e copiado manualmente, sem dados brutos das fontes. Não representa CPU, I/O ou saúde. Consulte [ensaio de recursos](ENSAIO_RECURSOS.md).

## DESK-08J — observação interna da segurança

Após a compilação, abra o desktop sem elevação, desligue Auto, aguarde o diagnóstico inicial e faça uma atualização manual. Abra Histórico > Duração da última coleta e copie o JSON schema 2. Esperam-se três itens em DetalhesSeguranca (wsc_antivirus, wsc_firewall, bitlocker), ou nulo se não houver conclusão coerente. Não execute ações de segurança nem altere políticas.

## DESK-09A/B — navegação de ações (candidato)

Esta seção substitui as instruções anteriores de uso da barra superior. Abra sem elevação, aguarde o diagnóstico e use Atualizar diagnóstico em Dashboard ou Diagnóstico; Exportar relatório em Diagnóstico; Testes ativos de rede na seção Configuração de rede (o diálogo nativo ainda exige iniciar o teste); Histórico contém salvar/abrir JSON e Detalhes técnicos · duração da última coleta. Em Configurações > Monitoramento, Desligado, 5 minutos e 15 minutos mantêm a política anterior; não há serviço. O rodapé exibe o estado da leitura.

O laboratório de operações simuladas fica oculto em abertura normal. Para desenvolvimento explícito, fechar a instância e usar `Start-Process -FilePath ".\desktop\SentinelCore.Desktop\bin\Release\net10.0-windows\win-x64\SentinelCore.exe" -ArgumentList "--laboratorio"`. Continua sem executor real e sem elevação; não é remoção do binário para distribuição.


## DESK-09C/D — central de soluções (candidato)

Abra Soluções rápidas depois de concluir a coleta. Confira prioridades e condições não confirmadas, use Atualizar diagnóstico para obter nova amostra, Ver segurança e Ver diagnóstico para consultar detalhes, ou Abrir testes de rede para abrir o diálogo nativo (não inicie sondas sem alvo e autorização). Os cinco demais cartões estão indisponíveis. A triagem não indica causa raiz, não executa reparos e não utiliza arquivos históricos. Durante coleta as prioridades anteriores desaparecem; em timeout não insistir em nova coleta sem reabrir o aplicativo. Nenhuma alteração administrativa é necessária para essa homologação.

## DESK-09E/F — observações locais consecutivas

DESK-09E/F (candidato): Segurança apresenta mudanças das quatro regras SEC entre duas coletas locais consecutivas, e Soluções rápidas lista condições de atenção/críticas repetidas nas duas amostras. Desconhecido é disponibilidade de evidência, não perda/recuperação; ausência de mudança não comprova ausência de ameaça. Comparação somente após resumo terminal coerente, em ordem temporal; timeout, resumo inválido ou contagens divergentes interrompem a sequência. Nova coleta oculta comparações anteriores; histórico importado não participa. Apenas projeção volátil de IDs/estados e horário, sem nova coleta, novos limiares, persistência, rede, ação administrativa, inferência causal ou alteração do Defender. ADR-0009 continua proposta. 9 novos testes Python estáticos, 133 testes Python desktop e fixtures JS em Node aprovados localmente; previsão 1128 testes Windows (325 PS, 460 Python, 343 C#).

Homologação Windows: abrir Segurança e Soluções rápidas após primeira coleta (aguardando comparação); atualizar uma vez e conferir os dois painéis, inclusive estado vazio se não houver mudança; iniciar nova coleta e verificar atualização. Não alterar proteções do Windows para fabricar eventos. Arquivo importado não altera a comparação local.


## DESK-09G/H — central de alertas e observações Defender

DESK-09G/H (candidato): Central de alertas no Dashboard substitui quatro cartões provisórios duplicados; apresenta crítico, atenção e não confirmado em ordem de prioridade a partir das 14 regras existentes, somente após resumo terminal coerente. Timeout explicitado; nova coleta e inconsistência ocultam evidência anterior. Segurança acrescenta orientação conforme modo do Defender, sem tratar modos diferentes de Normal como falha automática, e compara modo e quatro indicadores booleanos (serviço, antivírus, tempo real, adulteração) entre amostras consecutivas válidas em memória. Distingue desconhecido de falso; lacuna ou timeout interrompe comparação, mudança não demonstra incidente ou reparo. Sem novos coletores, novas regras nativas, limiares, persistência, comandos, rede, elevação, alteração do Defender ou alegação de eficácia. 10 novos testes Python de contrato; 143 testes Python desktop e fixtures JS em Node aprovados localmente (DOM fictício, `node tests/desktop_alert_fixtures.js` a partir da raiz). Previsão 1138 testes Windows (325 PS, 470 Python, 343 C#). Windows e homologação real pendentes; armazenamento protegido, serviço e remediações continuam bloqueados pelos gates; ADR-0009 segue proposta.

## DESK-10A — salvamento automático local (candidato)

Em Histórico, depois da primeira coleta, escolha Ativar salvamento automático. Sim cria arquivo novo com a última coleta; Não seleciona JSON existente para acrescentar os próximos ciclos; Cancelar não ativa. Use uma pasta local de teste, sem sincronização ou dados importantes. Atualize o diagnóstico e abra o arquivo salvo pelo botão Abrir histórico salvo. Até 20 registros; desativar ou fechar encerra o consentimento, sem apagar o arquivo. Reabra o aplicativo e selecione o mesmo arquivo para continuar, se desejar. Se aparecer Salvamento interrompido, preserve o arquivo e verifique formato, ordem, permissões e modificações externas antes de reativar. Não confundir histórico com diagnóstico atual ou backup protegido.

## DESK-10B/C — preferências visuais (candidato)

Em Configurações, escolha tema e efeitos, clique Salvar preferências visuais e feche/reabra. A aparência deve retornar, mas monitoramento e salvamento automático devem iniciar desligados. Restaurar padrões visuais aplica escuro/completo e remove somente a chave de preferências. Caso a gravação ou remoção não seja confirmada, o painel sinaliza a falha. Não modifique o perfil WebView2 manualmente em produção. Armazenamento local informa estado e limites do histórico; não comprova integridade do arquivo em tempo real.


Fechamento DESK-10C-CHECKPOINT (07/12/2026): validacao tecnica Windows de 1159 testes (325 PowerShell, 483 Python, 351 C#), 30 etapas e 61 arquivos antes do registro; homologacoes declaradas em seis blocos (38 criterios no total). Consulte `docs/validacoes/DESK-10C-CHECKPOINT.json` e a evidencia gerada pelo registrador. Os registros de candidato anteriores sao historicos; o aceite aplica-se apenas aos cenarios declarados. Integracao Git pendente. Sem novo aceite de gates de servico, ACL, protecao, remediacao ou desempenho de producao.

## SVC-01C — validação sem instalação

Executar `python tools/validar_projeto.py --permitir-bypass` somente com autorização existente para os testes PowerShell. O grupo SVC-01C usa fontes fictícias; não iniciar WmiReadLab, não instalar serviço, não executar remediação e não alterar permissões. Confirmar abertura e fechamento normal do desktop sem elevação; não há nova interface nesta entrega. O checkpoint em bytes é apenas um contrato de laboratório.


## SVC-01D/E — processo de laboratório

SVC-01C: relatório Windows de 07/12/2026 18:04:23 UTC, branch feature/servico-windows, base 03e7786, SHA-256 `06a76499bcefc89f4b9b90990b6b2ffec7d296a7dc914140ec4d80666a0eaead`; 1170 testes (325 PS, 486 Python, 359 C#), 30 etapas, 17 arquivos, entradas preservadas, compilação sem avisos/erros; mantenedor confirmou abertura, diagnóstico e fechamento (3/3). Integração Git pendente. Nenhum gate de instalação aprovado.

SVC-01D/E (candidato): processo filho descartável do próprio executável ReadTests, ativado exclusivamente por argumento fechado --monitoring-lab-child e streams redirecionados; usa MonitoringHostLab e três fontes fictícias fixas. Um byte inicia, um byte solicita parada; emite marcadores fixos de até duas coletas e de checkpoint terminal validado em memória. Primeira espera usa cadência real de 1 s exclusiva da fixture, segunda aguarda parada; prazo de 15 s no filho e 20 s no pai. EOF e comando inválido encerram sem sucesso; limpeza limitada ao filho criado pelo teste. Sem SCM, WMI, rede, arquivos de histórico, privilégio ou integração com desktop. Streams herdados não são IPC autenticado; não comprovam monitoramento sem logon, serviço residente ou identidade dedicada. Seis casos C# multiprocesso preparados, três novos testes Python; previsão 1179 testes (325 PS, 489 Python, 365 C#). Windows e homologação pendentes.


## SVC-03A/B — identidade e consulta de laboratório

SVC-01D/E: relatório Windows 07/12/2026 18:12:31 UTC, SHA-256 `ec64ff331ad2434dc955312bca257e0e160e4ff8b73a6596f2f6776be8db0566`; 1179 testes (325 PS, 489 Python, 365 C#), 30 etapas, 21 arquivos consistentes, build sem avisos/erros, bundle desktop igual ao SVC-01C. Seis casos multiprocesso aprovados. Sem nova homologação manual ou instalação; integração pendente.

SVC-03A/B (candidato): modelo sintético de identidade de leitura separado do modelo de mesmo logon DESK-04. Cliente interativo autorizado, não elevado, identidade/logon/sessão/PID/instância esperados; serviço hipotético LocalService, sessão 0, SID de serviço exato e habilitado, evidências independentes de token, conexão local, ACL, vínculo de processo, implantação protegida e privilégio mínimo. Evidências ausentes ou negativas negam antes da decodificação do contrato IPC v1. Somente GetStatus e GetCapabilities retornam Simulated correlacionado; nenhum transporte ou verificação real de token, ACL ou implantação; não é autorização de produção. Sem alteração da UI, SCM, rede, arquivos de histórico ou remediação. Oito casos C# preparados e três testes Python adicionais; previsão 1190 testes (325 PS, 492 Python, 373 C#). SVC-G02/03 e demais gates permanecem abertos.

## SVC-03C/05I/01F — composição do serviço de leitura (candidato)

SVC-03A/B: relatório Windows de 07/12/2026 18:24:02 UTC, branch feature/servico-windows, base 03e7786, SHA-256 `f6fc6898dafcbd1c2e1e939c58f247c88718b1722a522e5e1bf7b33af4692d88`; 1190 testes (325 PS, 492 Python, 373 C#), 30 etapas, 26 arquivos consistentes, entradas preservadas, compilação sem avisos/erros, bundle desktop igual ao SVC-01D/E. Oito casos de identidade sintética aprovados; integração pendente, sem nova homologação manual ou autorização de instalação.

SVC-03C/05I/01F (candidato): `ServiceReadChannelLab` usa evidência sintética fora da mensagem, antes de ler um frame IPC v1 em streams separados de laboratório. Uma troca por instância, prazo cooperativo total de cinco segundos e resposta correlacionada; GetStatus projeta observação local tipada da sessão injetada, Unavailable sem leitura aceita e Simulated quando há leitura fictícia; GetCapabilities mantém resposta simulada sem observação. O frame v1 não transporta métricas nem novas operações. A observação é uma amostra anterior aceita, não saúde em tempo real; sem autoridade do SO. Falha, cancelamento ou framing inválido não confirmam troca; descartar canal.

`MonitoringRuntimeLab` possui uma sessão por vez e o store de duas gerações em memória. Apenas host próprio encerrado sem falha pode publicar bytes do checkpoint; valida conteúdo, sequência, política, watermark e âncora esperada antes e depois. Sem amostra nova, mantém gerações. Nova sessão recupera apenas o atual validado e retoma sequência, sem expor dados anteriores como atuais; falha/ambiguidade ou relógio regressivo bloqueiam, sem promover anterior ou criar sessão vazia como fallback. Cópias diagnósticas são destacadas. Âncora, evidência e histórico existem somente na memória do mesmo processo, não são prova de autenticação ou persistência após reinício. O filho descartável SVC-01D/E passa pela mesma composição e confirma publicação terminal antes do marcador de sucesso, mantendo limites e protocolo existentes.

Sem mudança no runtime portátil, contrato IPC v1, provedores reais, dependências, rede, arquivos de histórico, SCM, ACL, elevação ou remediação. Doze novos casos C# preparados, não executados localmente; cinco novos testes Python (quatro contratos e um ledger), 165 testes desktop e 81 do validador aprovados localmente. Previsão Windows: 1207 testes (325 PowerShell, 497 Python, 385 C#), 30 etapas. Base reconstruída a partir de ZIP 03e7786 e três patches; não equivale ao HEAD Windows. Gates SVC-G02/03/04/05/06 abertos; integração real exige VM. Não confundir composição de laboratório com executável de serviço residente.

## SVC-01G/02H — executável dedicado e ensaio de máquina (candidato)

SVC-03C/05I/01F: relatório Windows de 07/12/2026 19:22:21 UTC, branch feature/servico-windows, base 03e7786, SHA-256 do relatório `3d156e9bf32b340be58f0e22927434e020d847e7bff155a0a038d021cca2f157`; 1207 testes (325 PS, 497 Python, 385 C#), 30 etapas aprovadas, 34 arquivos consistentes, entradas preservadas, build sem avisos/erros, bundle desktop igual ao SVC-03A/B. Doze casos de composição aprovados; sem nova homologação manual ou integração Git. Nenhum gate de serviço real fechado.

SVC-01G/02H (candidato): novo projeto executável `SentinelCore.ServiceLab` (net10.0-windows, win-x64, framework-dependent). O worker sintético SVC-01D/E/01F foi movido para esse projeto, sem alterar o protocolo fechado, limite de duas coletas ou prazos. Os seis casos multiprocesso existentes passam a lançar o apphost dedicado de caminho fixo copiado pelo build de ReadTests, sem referência de assembly ao executável nem fallback ao próprio runner. A entrada padrão, modos desconhecidos e argumentos adicionais são recusados. Nenhuma referência ao projeto na UI; sem lançamento implícito, SCM, autostart, serviço residente, transporte autenticado, ACL ou remediação.

A entrada separada `--machine-session-lab-authorized` prepara uma única coleta real de máquina em VM descartável autorizada. Exige Windows, sessão interativa não zero e identidade autenticada não SYSTEM/não elevada (não atesta que o ambiente seja uma VM). Reutiliza o pacote System.Management 10.0.15 já adotado e o provedor local revisado; vincula uma sessão à política 60/20/300 s, histórico de duas entradas/60 min, solicita parada após o primeiro registro terminal, devolve apenas o resumo minimizado em stdout, sem persistência. Prazo de coleta é cooperativo, não garante encerramento em 20 s se WMI bloquear. Cancelamento externo não publica resultado; cobertura parcial e falha não são sucesso. Códigos: 0 completo, 2 cancelamento, 3 entrada/identidade recusada, 4 resultado incompleto, 5 falha interna. Não executar na estação real nem automaticamente; somente VM com snapshot e autorização específica. Não demonstra token LocalService, sessão 0 ou funcionamento sem logon.

Sete novos casos C# preparados (três recusas do binário real, quatro casos de sessão com fontes fictícias); os seis casos de processo anteriores também exercitam o binário novo. Cinco novos testes Python (quatro contratos, um ledger). Validação local: 169 desktop, 82 validador e 45 contexto, build legado --check e pscheck aprovados; relatório anterior aceito só como evidência histórica. SDK .NET ausente; compilação do novo projeto, cópia MSBuild e testes C# ainda dependem do Windows. Previsão: 1219 testes (325 PS, 502 Python, 392 C#), 30 etapas. O hash do pacote desktop no relatório não abrange o executável de laboratório. Base reconstruída do ZIP 03e7786 e quatro patches anteriores, não equivale ao HEAD real. Gates SVC-G02/03/04/05/06 permanecem abertos.

## SVC-05J — ensaio físico não privilegiado

SVC-05J (candidato): experimento físico somente em ReadTests, com dados fictícios e diretório temporário novo de nome aleatório. Duas posições alternadas com geração binária de 8 bytes e checkpoint limitado a 4 MiB, staging CreateNew, Flush(true), releitura, Move sem sobrescrita na primeira ocupação e Replace na reutilização. Compara antes/depois com âncora de fixture mantida em memória fora dos arquivos. Valida a linhagem, recusa geração antiga, corrupção, relógio regressivo, staging remanescente e ausência de evidência; não promove predecessor. O teste remove apenas os três arquivos que criou e o diretório vazio. Não é adaptador de produção, não há ACL, prova de durabilidade em crash, proteção contra corrida/reparse, âncora durável, concorrência entre processos, integração com ServiceLab ou ProgramData. Não implementar adaptador protegido antes de SVC-05F e gate VM. Oito casos C# preparados; três novos testes Python de contratos/ledger. Previsão Windows: 1230 testes (325 PS, 505 Python, 400 C#), 30 etapas. SDK .NET ausente neste ambiente; nenhuma execução C# local.

Após a validação consolidada, retomar SVC-02G/H (WMI em VM autorizada), SVC-03 (identidade/transporte real) e SVC-05F (ACL/identidade dedicada) sem fechar gates por este ensaio.

## Fechamento da fase de laboratório — 07/12/2026

Relatório Windows UTC 2026-12-07T20:06:25.549097+00:00, SHA-256 `2d7a09e08ca61015b7e8c421fae6f741f6b84b16ca19da2bd174d7bf1757da2e`: 1230 testes (325 PowerShell, 505 Python, 400 C#), 30/30 etapas, 46 arquivos antes do fechamento, entradas e Git estáveis, build desktop sem erros/avisos e reproduzível (SDK 10.0.404). Oito casos físicos SVC-05J aprovados. Integração Git pendente. Aprovação restrita a fixtures e processo finito de laboratório. Sem WMI real, token dedicado, sessão 0, transporte autenticado, ACL de produção, âncora durável, crash real, SCM, remediação ou publicação. Gates SVC-G02 a G07 permanecem abertos. O hash do bundle desktop não cobre ServiceLab. Consulte `docs/validacoes/SVC-05J-CHECKPOINT.json`. Registrar manifesto no Windows original e integrar na main local sem push. Gerar ZIP e contexto pós-merge. Retomar SVC-02G/H em VM autorizada com snapshot e conta padrão, antes de identidade dedicada, IPC, ACL, consumo e instalação; não executar ensaio WMI na estação real.


## SVC-01H/08A — preflight sem elevacao

SVC-01H / SVC-08A (candidato, 08/12/2026): comprovacao do build e preparacao do pacote de laboratorio. O checkpoint SVC-05J foi integrado na main e1f7c00 (8c01dc3), 1230 testes e 30 etapas anteriormente aprovados, sem novos gates de VM. Nova etapa service_lab_build: duas compilacoes isoladas de ServiceLab no mesmo caminho temporario, SDK .NET 10, hash de todos os arquivos e dependencias; build nao incremental de ReadTests, avisos como erros, compara pacote habitual e copia de testes antes de executar C# com --no-build. Reconfere ambos depois dos testes e registra sha256_service_lab_bundle no relatorio schema 2; registrador e contexto verificam a copia. Relatorios historicos permanecem legiveis. A reproducibilidade isolada nao compara PDBs de caminhos absolutos distintos. Sem alteracao de executaveis fonte, UI, WMI, SCM, ACL, IPC ou instalacao; nao comprova seguranca de implantacao, assinatura ou identidade. Previsao Windows: 1242 testes (325 PS, 517 Python, 400 C#) e 31 etapas. SDK local ausente; Windows pendente.

Na raiz, em terminal Windows nao elevado, com o desktop fechado:

```powershell
python tools/validar_projeto.py --permitir-bypass
```

A etapa service_lab_build tem prazo externo de 420 s; cada build interno 120 s. Nao executar manualmente os modos WMI, instalar servico ou alterar ACL na estacao. Para diagnostico apenas de build, `python tools/check_service_lab_build.py` (nao executa ServiceLab). Divergencia, arquivo ausente ou extra na copia de testes bloqueia aprovacao; nao apagar arquivos automaticamente. Conferir relatorio integral e hashes antes de transportar a build para VM. Evidencia local nao e assinatura nem prova de origem confiavel para instalacao privilegiada. A VM continua obrigatoria para os ensaios reais.


SVC-01H/08A: relatorio Windows 08/12/2026 17:26:21 UTC, branch feature/integracao-servico, base e1f7c00, SHA-256 `c7a52a2d88cc0c5eaf461908ce435fe56d6f0fb3686dd50571369d89a026c49d`; 1242 testes (325 PS, 517 Python, 400 C#), 31 etapas, 21 arquivos consistentes, entradas preservadas. ServiceLab bundle `c43b439ba2874d9e14cb7e588197dff0141d9f6c2c704088c34246d05cc10894`, SDK 10.0.404, reproducibilidade isolada aprovada. Bundle desktop mudou em relacao ao checkpoint anterior, sem falha de build ou reproducibilidade; causa nao comprovada. Sem nova homologacao manual, integracao Git ou gate real.

SVC-08B/C (candidato, 08/12/2026): transferencia privada do pacote ServiceLab verificado. `tools/service_lab_transfer.py export` exige SHA-256 externo do relatorio integral schema 2, 31 etapas aprovadas na ordem esperada, ledger ServiceLab e C#, testes Python, branch/HEAD/status e impressoes digitais atuais, pacote habitual e copia de testes iguais. Cria exclusivamente `relatorios/desenvolvimento/ServiceLab-transfer.zip` sem sobrescrever; inclui apenas bytes do pacote e manifesto minimizado (sem relatorio integral). Reabre e verifica o ZIP e reconfere o contexto antes de confirmar; falha remove somente a saida criada. `verify` verifica sem extrair; `verify-extracted` confere copia extraida manualmente em diretorio novo. Ambos exigem hashes esperados obtidos independentemente do ZIP. Inventario de arquivos, ordem Windows canonica, limites 512 arquivos/64 MiB de payload, ZIP sem compressao, nomes Windows restritos e rejeicao de duplicatas, caminhos ambiguos e links/reparse observados. Diretorios vazios nao compoem o hash. Nao e assinatura, autenticacao de origem, protecao contra corrida maliciosa, instalador ou prova de ACL; uso privado por mantenedor, sem execucao, rede, WMI, SCM, remediacao ou publicacao. Quinze testes Python adicionais com bytes ficticios; previsao 1257 testes (325 PS, 532 Python, 400 C#), 31 etapas. Nenhum gate de VM fechado.

### SVC-08B/C — transferencia privada, sem execucao

Apos aplicar o checkpoint, execute a validacao integral na mesma branch e mantenha os arquivos sem alteracoes. Revise o relatorio antes de exportar. Na raiz, terminal nao elevado:

```powershell
$rel = 'relatorios/desenvolvimento/validacao.json'
$hash = (Get-FileHash -LiteralPath $rel -Algorithm SHA256).Hash.ToLowerInvariant()
python tools/service_lab_transfer.py export --report-sha256 $hash
if ($LASTEXITCODE -ne 0) { throw 'Exportacao recusada' }
$r = Get-Content -LiteralPath $rel -Raw | ConvertFrom-Json
python tools/service_lab_transfer.py verify 'relatorios/desenvolvimento/ServiceLab-transfer.zip' --report-sha256 $hash --bundle-sha256 $r.sha256_service_lab_bundle
if ($LASTEXITCODE -ne 0) { throw 'Verificacao recusada' }
```

Guarde o hash do relatorio e o hash do bundle por canal independente do ZIP, junto a evidencia original revisada. Nao reutilizar relatorio anterior apos mudanca tecnica. Se o ZIP ja existir, preserve-o ou mova-o explicitamente antes de nova exportacao; nao ha sobrescrita automatica. Na VM autorizada, com uma copia confiavel da ferramenta, execute `verify` com os dois hashes esperados; somente apos sucesso extraia manualmente em pasta nova e use `verify-extracted <pasta> --report-sha256 <hash-do-relatorio> --bundle-sha256 <hash-do-bundle>`. Nao copiar hashes apenas do manifesto interno. Isso nao autoriza executar WMI ou instalar servico; seguir gates e roteiro VM separados. Hashes nao substituem assinatura nem implantacao protegida. A verificacao presume diretorio privado e ausencia de alteracoes concorrentes hostis; nao garante seguranca entre verificacao e uso.

## Fechamento SVC-08C — 08/12/2026

Relatorio Windows UTC 2026-12-08T17:36:42.891047+00:00, SHA-256 d4703eee7d31c5359d842df84f4917d11c3095f91274811ceac1863385a25e8e: 1257 testes (325 PowerShell, 532 Python, 400 C#), 31/31 etapas aprovadas, 24 arquivos consistentes, entradas estaveis, build desktop sem avisos/erros; SDK 10.0.404. 27 testes adicionais desde SVC-05J. ZIP recebido e verificado independentemente com tools/service_lab_transfer.py verify: SERVICE_LAB_TRANSFER_OK, nove arquivos, CRC sem erro, manifesto vinculado ao relatorio e bundle; SHA-256 ZIP 0b900611e90f1fb1faff19b84f96066350479aa52f645770b00d6cd20b09d60b; bundle c43b439ba2874d9e14cb7e588197dff0141d9f6c2c704088c34246d05cc10894. Sem extracao ou execucao de binarios nesta verificacao. Aprovacao restrita a build, testes e transferencia privada. Sem nova homologacao funcional, WMI real, LocalService, sessao 0, IPC de producao, ACL protegida, SCM, remediacao, assinatura ou publicacao. SVC-G02 a G07 permanecem abertos. Integracao Git pendente. Ver `docs/validacoes/SVC-08C-CHECKPOINT.json`.


## DESK-11A/B — recorrências de eventos e orientação de investigação (candidato)

Reutiliza a amostra local DESK-05C1 dos últimos sete dias (até 100 eventos por canal Sistema/Aplicativo). Agrupa por canal, provedor e ID, exige pelo menos dois horários distintos na precisão de milissegundos; sem unir amostras sobrepostas. Ordena pelo nível mais grave, quantidade de horários e horário recente. Diagnóstico mostra até dez grupos antes da paginação, respeitando filtros; Central de alertas resume a amostra completa independentemente dos filtros. Orientações fixas para reinicializações inesperadas, relato de erro do sistema, falhas de serviço e aplicativo, com alternativa genérica. Cobertura parcial, indisponibilidade e nova coleta explicitadas; não preserva grupos anteriores. Recorrência não comprova mesma causa, aplicativo, serviço ou incidente; zero não comprova ausência de falhas. Sem novas consultas, novas regras de saúde, persistência, rede, IPC, comandos, alteração de serviços ou remediação. Mantém as 14 condições e gates de VM.

1. Abrir o desktop sem elevação e aguardar diagnóstico. Conferir Central de alertas e Diagnóstico → Eventos do Windows.
2. Conferir grupos por canal/provedor/ID, dois ou mais horários distintos, contagem e prioridade quando existentes. Se não houver grupos, registrar como não observado, sem provocar falhas.
3. Alterar canal, nível e período; a lista respeita os filtros, o resumo do Dashboard permanece relativo à amostra integral. Paginação individual não altera os grupos.
4. Atualizar diagnóstico; dados anteriores ficam ocultos durante a nova coleta; estado de cobertura explícito.
5. Conferir que as 14 condições permanecem separadas, alternar tema e fechar normalmente. Não criar eventos, alterar serviços ou provocar falhas para validar. Enviar resultado por critério; indisponibilidade/ausência de grupos não comprova critérios que dependam de ocorrência real.

## DESK-11C/D/E — contexto temático, prioridades e resumo de investigação (candidato)

DESK-11C: associação exclusivamente temática de grupos recorrentes do canal System com alertas nativos atuais: Service Control Manager (IDs 7000, 7001, 7009, 7011, 7023, 7024, 7031, 7034) com SVC-001/002/003; Microsoft-Windows-DNS-Client 1014 com NET-004. Não confirma o serviço, incidente, falha de resolução atual ou causa. Reutiliza a amostra DESK-11A/B já validada, sem filtros da tela e sem agregar eventos de ciclos diferentes. Só no fechamento de ciclo consistente, sem timeout; horário da amostra e da regra dentro do limite temporal conservador [consolidado menos duração, consolidado], não prova início exato nem simultaneidade. Cobertura parcial explícita; ausência de associação não exclui relação. DESK-11D: ordena Soluções rápidas pela gravidade nativa (crítico, atenção, desconhecido), depois recorrência nas duas últimas coletas válidas em ordem temporal, depois presença de contexto temático; empates mantêm ordem do catálogo. Nenhum peso altera as 14 regras nem suas contagens. DESK-11E: resumo na Central de alertas com total de alertas, não confirmadas e primeira prioridade; painel de até três prioridades com evidência, horário, recorrência, até três grupos temáticos por regra e orientação existente. Lista completa preservada. Limpa ao iniciar nova coleta ou resumo inválido/inconsistente. Timeout não compara contexto; desconhecido não recebe associação nem conselho de reparo. Sem nova consulta, comando, intenção nativa, exportação, persistência, rede, IPC, elevação ou remediação. Gates de VM permanecem abertos.

Nove testes Python de contrato adicionais; 189 testes Python desktop e duas fixtures Node (recorrência e investigação) aprovados localmente, com DOM fictício; build legado --check e pscheck aprovados. Previsão Windows: 1275 testes (325 PS, 550 Python, 400 C#), 31 etapas. Compilação .NET e homologação funcional pendentes. Node não é nova dependência da validação consolidada.

1. Abrir desktop sem elevação e aguardar coleta. Conferir resumo na Central de alertas, contagens compatíveis com as 14 condições; nenhuma saúde global inferida.
2. Em Soluções rápidas, conferir Resumo de investigação e lista completa: até três prioridades no resumo, gravidade nativa antes de recorrência/contexto. Se não houver alertas, confirmar mensagem correspondente.
3. Realizar uma segunda atualização normal; quando houver alerta repetido, verificar indicação de duas amostras. Não induzir falhas; marcar não observado se ausente.
4. Se houver associação temática elegível, conferir provedor/ID/horário(s) e aviso de não causalidade; se ausente, informar não observado e conferir texto de limitação. Não alterar serviços, DNS ou criar eventos.
5. Durante atualização, resumo e prioridades anteriores ocultos; após término, dados atuais. Conferir filtros de eventos, temas, navegação e fechamento. Sem testar timeout induzido, remediação ou ServiceLab real.


## DESK-11F/G/H — tendências e condições em três coletas locais (candidato)

DESK-11F: reutiliza o fechamento de ciclo consistente do DESK-11C/D/E; uma janela separada e volátil retém somente as três últimas coletas locais consecutivas, com percentuais minimizados e estados das 14 regras. Não altera o histórico existente de 20 registros, exportações, arquivo importado ou relatório. Ciclo inválido, inconsistente, sem regras conhecidas, com timeout ou horário de conclusão não crescente interrompe a sequência; intervalo de conclusão superior a 20 min inicia nova janela. Cada observação exige horário dentro do limite conservador [consolidado menos duração, consolidado], ordem estritamente crescente, pelo menos 5 min da primeira à última e até 20 min entre adjacentes; valor/estado desconhecido ou horário inválido impede comparação daquela métrica/regra. Percentuais inteiros 0–100 e horário coincidente com a regra básica. Não comprova simultaneidade, cobertura contínua ou causa.

DESK-11G: CPU/RAM crescentes ou disco livre decrescente em três medições monotônicas (igualdade intermediária permitida) e variação total desfavorável de pelo menos 10 pontos percentuais recebem indicador informativo. Exibe valores, variação e período; não calcula previsão, taxa por hora, média ou nova severidade. Mantém os limiares das 14 regras e ordem das recomendações. DESK-11H: compara estados conhecidos de cada regra na mesma janela: três alertas; sem alerta após dois alertas; alerta apenas no meio; alerta apenas na última amostra. Outros padrões não classificados; não equivale a reparo, causa ou persistência contínua. Central de alertas resume contagens e cobertura; Histórico mostra detalhes separados. Oculta durante nova coleta; não usa arquivo importado. Nenhuma consulta adicional, timer, intenção nativa, rede, privilégio, nova persistência ou remediação. Gates de VM permanecem abertos.

Nove testes Python estáticos adicionais; 198 testes Python desktop e três fixtures Node locais (recorrência, investigação e tendência) com DOM fictício aprovados. Node não é dependência nova da validação Windows. Previsão: 1284 testes (325 PS, 559 Python, 400 C#), 31 etapas. Build .NET e homologação funcional pendentes. Otimização de coletores não incluída: requer evidências de duração antes de alterar consultas.

### Roteiro de homologação pendente

1. Abrir desktop sem elevação. Conferir resumo de tendências na Central de alertas e painel em Histórico; primeira coleta apresenta 1/3 ou evidência indisponível, sem inventar tendência.
2. Concluir três coletas locais normais, com pelo menos 5 min da primeira à última e no máximo 20 min entre adjacentes (por exemplo, usar cadência opcional de 5 min, janela ativa; desligar ao terminar). Conferir valores e horários quando comparáveis. Não induzir carga, falta de espaço, falha ou timeout.
3. Conferir indicadores de variação e condições, se existirem; ausência ou cobertura insuficiente deve ser explícita. Marcar não observado se não houver padrões naturais. Alertas nativos e prioridades continuam independentes.
4. Iniciar nova coleta e verificar ocultação da análise anterior; após terminar, a janela é atualizada. Abrir arquivo histórico autorizado se disponível e confirmar que não muda o resumo ao vivo. Se não houver arquivo, registrar não observado.
5. Conferir temas, navegação, histórico original e fechamento; reabrir e verificar que a janela recomeça. Não testar instalação ou remediação.

## Fechamento DESK-11A/H (08/12/2026)

DESK-11A/H: relatorio Windows UTC 2026-12-08T18:22:07.616595+00:00, SHA-256 78c530c0ce096d5854b255dcb81b195818c3b8ac76df15c6c368820ba1f3cf46; branch feature/inteligencia-diagnostico, base 23acb9061f3fd9c2ea35dd7edbce1681d16207cc. 1284 testes (325 PowerShell, 559 Python, 400 C#), 31/31 etapas, 23 arquivos consistentes, entradas estaveis, compilacao sem avisos/erros. Mantenedor confirmou 15/15 criterios funcionais em tres grupos de cinco, incluindo os casos condicionais quando aplicaveis; nao forneceu valores ou exemplos especificos de tendencias ou eventos. Suites cumulativas: 1266, 1275 e 1284, nao somar. Sem novas consultas, remediacao, servico instalado, assinatura ou publicacao. Integracao Git pendente. Consulte `docs/validacoes/DESK-11H-CHECKPOINT.json` e `docs/evidencias/DESK-11H-CHECKPOINT.md` (registro pelo registrador no Windows).

### Referência de desempenho antes de otimizar

Conferir o manifesto e registrar no Windows original; integrar DESK-11H na main local sem push. Antes de otimizar coletores, medir tres ciclos manuais comparaveis pelo painel Historico > Detalhes tecnicos / duracao da ultima coleta (schema 2, detalhes de seguranca), com Auto desligado e sem induzir carga. Preservar cobertura; gates de VM permanecem abertos. Copiar cada JSON separadamente, sem dados brutos; registrar carga aproximada e manter a mesma estação/configuração. Não medir durante build ou atualização de sistema. Duração de parede não é consumo de CPU; detalhes aninhados não somam novamente ao total.


## DESK-12A/B/C/D — desempenho (candidato)

DESK-12A/B: três ciclos manuais na estação do mantenedor (5954/5906/5976 ms), BitLocker 5014/5029/5010 ms com falha (84,4% agregado); dois eventos 5858 com 0x80041003, associação temporal sem identificação confirmada do PID. DESK-12C/D (candidato): espera local de 15 min após negativa explícita da própria consulta BitLocker, manual/periódica, sem armazenar saúde; SEC-004 desconhecido, tentativa no próximo ciclo após expiração ou reabertura; demais consultas intactas. Duração local schema 3, distingue `acesso_negado` e `adiada_acesso_negado` só no detalhe BitLocker. Sem elevação, persistência, mudança de ACL, serviço ou remediação. Não promete cobertura equivalente durante a espera nem ganho no primeiro ciclo; custo de CPU/RAM/I/O não medido. 8 novos C# preparados e 1 Python de ledger; previsão 1293 testes, 31 etapas. Homologação e comparação DESK-12E pendentes. Ver `docs/evidencias/DESK-12A_B_C_D.md`.

## Fechamento DESK-12A/E (08/12/2026)

DESK-12A/E: relatorio Windows UTC 2026-12-08T18:49:22.401702+00:00, SHA-256 1bd372aeb1458dc88f0d8091f1fcd30ceb6a78da9cfdbeeb2f929d66c4b00726; branch feature/otimizacao-desempenho, base b6ce991bd35f7226fbf6da5b7f9a01c3bd2a8b09. 1293 testes (325 PowerShell, 560 Python, 408 C#), 31/31 etapas, 20 arquivos consistentes, entradas estaveis, compilacao sem erros/avisos. Mantenedor confirmou 5/5 criterios funcionais. Meta exploratoria de latencia abaixo de 2 s atingida em duas coletas com adiamento (908 e 1336 ms; media 1122 ms contra 5945,33 ms em tres ciclos anteriores; reducao 81,13%). Nova tentativa: 6800 ms, BitLocker acesso_negado 5015 ms. Integracao Git pendente.

Comparacao de latencia de uma estacao, tres amostras antes e duas adiadas depois; nao representa todos os ciclos, CPU, memoria, I/O ou outras estacoes. Primeira tentativa e nova tentativa apos expirar podem permanecer lentas. SEC-004 desconhecido durante negativa/adiamento; 14 regras mantidas, cobertura BitLocker indisponivel. Sem nova prova de protecao, servico, remediacao ou gate de VM. Consulte `docs/validacoes/DESK-12E-CHECKPOINT.json` e `docs/evidencias/DESK-12E-CHECKPOINT.md` (registro pelo registrador no Windows).

## PROT-04B/05B/06B — revisão passiva de proteção

PROT-04B/05B/06B (candidato, 08/12/2026): revisão passiva da postura de proteção, sem scanner ou monitoramento comportamental de produção. PROT-04B apresenta cobertura separada de quatro regras SEC e cinco indicadores suplementares Defender (modo e quatro flags); só usa fechamento local consistente, sem timeout, com horários válidos. Regras SEC exigem horário entre consolidado menos duração e consolidado; Defender é consultado depois de report.ConsolidadoUtc e antes da mensagem terminal, exigindo horário entre consolidado e consolidado mais duração. São limites conservadores, não horários exatos de início/fim nem simultaneidade. PROT-05B destaca condições nativas adversas e lacunas separadamente; indicadores falsos no modo Normal recebem revisão, modo não Normal pode ser legítimo e WSC sem alerta não identifica o antivírus principal. Nenhum novo alerta nativo, limiar, suspeita de malware ou inferência causal. PROT-06B orientações fixas de revisão com TI, sem alteração de perfil/política, notificações de SO ou resposta. Dashboard resume cobertura; Segurança mostra motivos; oculta na nova coleta e invalidação; arquivo importado não participa. Sem nova consulta, scanner, rede, timer, persistência, permissão, alteração do Defender ou ações reais. ADR-0009 segue proposta; perfis e sinais anteriores continuam inertes; PROT-02/03 (fontes, direitos e cadeia de confiança), PROT-04/05 (inspeção e comportamento reais), PROT-06 (perfis efetivos), PROT-07/08 e gates de VM não encerrados. 7 novos testes Python de contrato, 205 testes Python desktop aprovados localmente; fixture Node com DOM fictício aprovada. Previsão Windows: 1300 testes (325 PS, 567 Python, 408 C#), 31 etapas; build .NET e homologação Windows pendentes. Node não é dependência nova da validação consolidada.

Ver `docs/evidencias/PROT-04B_05B_06B.md`.

## PROT-06B-CHECKPOINT — aceite registrado (08/12/2026)

PROT-04B/05B/06B: relatorio Windows UTC 2026-12-08T19:07:24.422659+00:00, SHA-256 8b0bbea426f54712c5baa937e5206aaf3471a365c3bec1b8c31df8d2aba8d124; branch feature/protecao-complementar, base 933daf576e66c01b1d258e8216afb855db825a7d. 1300 testes (325 PowerShell, 567 Python, 408 C#), 31/31 etapas, 17 arquivos consistentes, entradas estaveis, compilacao sem erros/avisos. Mantenedor confirmou 5/5 criterios funcionais. Revisao passiva de postura, sem novas consultas ou motor de deteccao; integracao pendente. Consulte `docs/validacoes/PROT-06B-CHECKPOINT.json` e `docs/evidencias/PROT-06B-CHECKPOINT.md`. O registro acima de candidato é histórico. ADR-0009 continua proposta; sem inspeção de arquivos, coleta comportamental real, perfil efetivo, inteligencia de ameacas ativa, eficacia antivirus, notificacoes do SO, resposta, quarentena, elevacao ou gate de VM. Cobertura conhecida nao significa protecao integral.

## PROT-04C/D - integridade de arquivo sob demanda

PROT-04C/D (candidato, 08/12/2026; base 503a5a8): PROT-06B integrado conforme Git/contexto do mantenedor, 1300 testes historicos e 5/5 criterios funcionais; impressao tecnica e bundles iguais ao relatorio segundo contexto Windows. PROT-04C adiciona leitura de um arquivo benigno e autorizado, caminho absoluto digitado/colado na janela nativa (sem dialogo de navegacao, argumentos do renderer ou selecao automatica). Recusa lexica de UNC, dispositivos, ADS, segmentos ambiguos, nomes DOS e caminho maior que 259 caracteres; exige DriveType.Fixed, verifica atributos da raiz, ancestrais e alvo (recusa reparse, offline, device e flags de recall observados), tamanho maximo 16 MiB, FileMode.Open/FileAccess.Read/FileShare.Read. Reconfere caminho, comprimento e mtime; verificacoes por caminho sao best effort, nao garantem identidade por handle, ausencia de corridas, redirecionamentos SUBST ou isolamento contra arquivos hostis. Leitura pode gerar efeitos normais do SO/antivirus. PROT-04D calcula SHA-256 incremental em blocos de ate 64 KiB, sem publicar hash parcial; comparacao opcional com 64 hex de referencia informada pelo usuario (sem autenticacao da referencia, sem veredito). Modal exclusivo pausa monitoramento e bloqueia fechamento enquanto worker ativo; prazo de 20 s e cancelamento cooperativos, nao hard timeout. Resultados somente no modal, limpam ao alterar entrada ou repetir; sem armazenamento, exportacao, rede intencional, execucao, elevacao, alteracao do alvo, scanner, reputacao, assinatura digital ou resposta. Diagnostico e 14 regras preservados; sem nova coleta automatica. ADR-0009 segue proposta; confianca de assinatura, cadeia/revogacao, fontes, comportamento, perfis, resposta, homologacao VM e distribuicao pendentes. 4 novos testes Python de contrato, 1 novo teste do ledger e 8 novos casos C# deterministas (nao executados localmente). 209 testes Python desktop e 88 do validador aprovados localmente; build legado --check e pscheck aprovados. Previsao Windows 1313 testes (325 PS, 572 Python, 416 C#), 31 etapas. Compilacao C# e homologacao Windows pendentes. Ver docs/evidencias/PROT-04C_D.md.

## PROT-04D-CHECKPOINT — aceite registrado (08/12/2026)

PROT-04C/04D: relatorio Windows UTC 2026-12-08T19:25:52.109349+00:00, SHA-256 982705d89c6e9ccbd0f321c20a6c0ff2028a5abf253a8b3e49f2b25b4e6379dd; branch feature/inspecao-integridade, base 503a5a8f724dba2226903c76647b3d6555301586. 1313 testes (325 PowerShell, 572 Python, 416 C#), 31/31 etapas, 27 caminhos conferidos e consistentes, entradas estaveis, compilacao desktop sem erros/avisos. Mantenedor confirmou 5/5 criterios funcionais. Inspecao local de arquivo benigno e comparacao SHA-256; integracao pendente. PROT-06B integrado na main 503a5a8 segundo contexto Windows. Consulte `docs/validacoes/PROT-04D-CHECKPOINT.json` e `docs/evidencias/PROT-04D-CHECKPOINT.md`. O registro de candidato e historico. Escopo: um arquivo benigno autorizado, caminho absoluto local digitado/colado, 16 MiB, prazo cooperativo de 20 s. Verificacoes de caminho e atributos best effort; nao comprovam identidade por handle, ausencia de corridas, redirecionamento SUBST ou isolamento hostil. Leitura pode gerar efeitos normais do SO/antivirus; cancelamento real nao foi declarado separadamente. Referencia SHA-256 nao autenticada; igualdade nao demonstra seguranca. ADR-0009 continua proposta. Sem veredito de malware, assinatura digital, reputacao, inteligencia ativa, comportamento real, perfis efetivos, resposta, quarentena, elevacao ou homologacao VM. Nenhuma nova medicao de CPU/RAM/I/O ou latencia.

## PROT-04E/F - avaliacao Authenticode local (candidato)

PROT-04E/F (candidato, 08/12/2026; base 6de250ce074c69d75d3425b07684195965bbd559): PROT-04D integrado na main conforme Git/contexto do mantenedor; 1313 testes historicos e 5/5 criterios; impressao tecnica e bundles iguais ao relatorio segundo contexto Windows. PROT-04E integra chamada opcional WinVerifyTrust, WINTRUST_ACTION_GENERIC_VERIFY_V2, WTD_CHOICE_FILE, UI_NONE e HWND -1, WTD_STATEACTION_IGNORE, CACHE_ONLY_URL_RETRIEVAL, REVOCATION_CHECK_NONE e DISABLE_MD2_MD4. Apenas extensoes .exe/.dll, um arquivo benigno e autorizado, mesmo handle aberto somente leitura para SHA-256, caminho completo requerido pela API, controles e limite de 16 MiB preservados. Nao garante identidade contra corridas de caminho, isolamento hostil, ausencia de trafego de terceiros/OS ou revogacao atual; nao pesquisa catalogos explicitamente. PROT-04F projeta retorno zero como aceita pela politica local, nao localizada pelo provedor, digest invalido, rejeitada em codigos explicitos e indeterminada nos demais; formato fora do escopo e nao solicitada distintos. Codigo de retorno hex quando disponivel. Nao extrai publicador/certificado, nao comprova cadeia independente, carimbo de tempo, todas as assinaturas ou ausencia de malware. Opt-in desmarcado por padrao em nova janela, mudanca de entrada limpa resultado, cancelamento e prazo de 20 s cooperativos; chamada nativa sincrona pode exceder prazo, resultado tardio descartado e modal permanece bloqueando sobreposicao ate retorno. Sem nova coleta automatica, persistencia, envio intencional, elevacao, execucao do alvo ou remediacao. Sem mudanca em regras, IPC ou servico. 3 novos testes Python desktop e 1 de ledger, 8 novos casos C# deterministas preparados. Testes locais: 212 desktop Python, 89 validador, 18 registrador, 45 contexto aprovados; build legado --check e pscheck OK. Previsao Windows: 1325 testes (325 PS, 576 Python, 424 C#), 31 etapas. Sem SDK .NET neste ambiente; compilacao, chamada nativa Windows e homologacao pendentes. ADR-0009 segue proposta; publicador, cadeia/revogacao, catalogos, inteligencia, eficacia, isolamento hostil, VM e distribuicao pendentes. Ver docs/evidencias/PROT-04E_F.md.

## PROT-04F-CHECKPOINT — aceite registrado (08/12/2026)

PROT-04E/F: relatorio Windows UTC 2026-12-08T19:40:30.722267+00:00, SHA-256 dc132324c1f93db5ddf9ddeb07a7d83586f44b631e84a9392d33f6768b14ab91; branch feature/assinatura-authenticode, base 6de250ce074c69d75d3425b07684195965bbd559. 1325 testes (325 PowerShell, 576 Python, 424 C#), 31/31 etapas, 23 caminhos conferidos e consistentes, entradas estaveis, compilacao desktop sem erros/avisos. Mantenedor confirmou 5/5 criterios funcionais e enviou tres capturas de consultas benignas. Integracao pendente. PROT-04D integrado na main 6de250c segundo contexto Windows. Consulte `docs/validacoes/PROT-04F-CHECKPOINT.json` e `docs/evidencias/PROT-04F-CHECKPOINT.md`. O registro de candidato e historico. Escopo benigno: um arquivo local, EXE/DLL opt-in, 16 MiB, prazo cooperativo 20 s. WinVerifyTrust pode bloquear ate retornar; nao foi medido trafego do SO ou testado cancelamento real separadamente. Sem garantia de identidade contra corridas de caminho ou isolamento hostil. ADR-0009 permanece proposta. Sem revogacao atual, pesquisa explicita de catalogos, extracao de publicador/certificado, avaliacao independente de cadeia, timestamp individual ou todas as assinaturas. Aceite local nao e veredito de seguranca. Sem inteligencia ativa, comportamento real, perfis efetivos, quarentena, remediacao, VM ou distribuicao. Nenhuma nova medicao de CPU/RAM/I/O.

## PROT-04G/H — detalhes do signatário (candidato)

Base a5710a4971001234fe3b72ed7af71ec0ab5e8bba, PROT-04F integrado na main segundo Git/contexto do mantenedor (1325 testes e 5/5 critérios históricos). PROT-04G mantém a política local Authenticode e usa WTD_STATEACTION_VERIFY, WTHelperProvDataFromStateData, WTHelperGetProvSignerFromChain (primeiro signatário, não countersigner) e WTHelperGetProvCertFromChain (certificado índice zero). Extrai apenas após retorno zero; ponteiros emprestados consumidos enquanto o estado permanece aberto; WTD_STATEACTION_CLOSE em finally antes de liberar o caminho e handle. Falha de fechamento recusa a leitura; auxiliares ausentes ou certificado indisponível não mudam o código de confiança. PROT-04H copia DER limitado a 64 KiB e exibe subject e emissor declarados (256 caracteres mais marcador de corte, controles e caracteres de formatação removidos), datas declaradas UTC e SHA-256 do certificado, distinto do hash do arquivo. Sem consulta independente de cadeia, revogação atual, carimbo de tempo, pesquisa explícita de catálogos ou todas as assinaturas; o subject não comprova identidade jurídica nem ausência de malware. Escopo anterior preservado: EXE/DLL opt-in, arquivo benigno local até 16 MiB, mesmo handle de leitura, prazo cooperativo 20 s, modal volátil e sem remediação, rede intencional, instalação ou persistência. Não garante isolamento de arquivos hostis, ausência de corrida de caminho ou tráfego do SO. APIs auxiliares podem variar por versão do Windows; chamadas nativas e compatibilidade ainda precisam de homologação. 578 testes Python locais aprovados (213 desktop, 90 validador), build legado --check e pscheck aprovados; 6 novos casos C# preparados, não executados. Previsão Windows: 1333 testes (325 PS, 578 Python, 430 C#), 31 etapas. Sem SDK .NET ou Windows neste ambiente. Impressão técnica do ZIP reconstruído 445516f00506617b1d5279761525615e6de7aa4b3ea4b4d405c8d0626b604ecc diverge da impressão Windows 301dbdbcd44ff054aaed530a9a39a93645cc366902779b8e3d88e188a5d6869f; motivo não comprovado. Conferir aplicação e validação no repositório Windows original. ADR-0009 permanece proposta. Ver docs/evidencias/PROT-04G_H.md.

## Inspeção de aplicativos e arquivos (PROT-04I, candidato)

Segurança → Inspecionar aplicativos e arquivos → Listar aplicativos → pesquisar por nome/fabricante/versão → selecionar registro. Se houver sugestão, confira o caminho real; pode apontar para arquivo auxiliar. Confirme somente arquivo benigno conhecido e autorizado. Sem sugestão, use Selecionar outro arquivo. A assinatura digital continua opcional e desmarcada inicialmente. Clique Verificar arquivo; expanda Detalhes técnicos para SHA-256, tamanho, referência e certificado. A lista representa registros de instalação, não todos os aplicativos; pictogramas genéricos nesta etapa. Limite 16 MiB, leitura local e cancelamento cooperativo. Não equivale a antivírus. Homologação Windows pendente.


## PROT-04J/L — uso do catálogo (candidato)

Segurança → Inspecionar aplicativos e arquivos: o catálogo carrega ao abrir. Pesquise por nome/fabricante/versão, selecione o aplicativo e clique Analisar aplicativo selecionado; confira e confirme o arquivo associado conhecido. Sem sugestão, use Selecionar outro arquivo. Abra Detalhes técnicos para caminho, SHA-256, referência e certificado. O caminho fica somente leitura; assinatura segue opcional. A contagem de ícones e fontes indica cobertura parcial; ícone genérico não indica risco. Atualizar aplicativos refaz a consulta. Cancelamento é cooperativo; não force encerramento. Arquivos benignos até 16 MiB. Homologação Windows pendente.

## PROT-04K/L — resolução, orçamento e progresso (candidato)

PROT-04K/L (candidato): fonte adicional InstallLocation + nome exato do registro + .exe, somente em raízes de programas locais, até 128 consultas de atributos/3 s cooperativos, sem enumeração ou execução; conflito positivo com DisplayIcon bloqueia a sugestão. Confirmação do arquivo e origem explícita; SHA-256 até 64 MiB, buffer de 64 KiB, progresso por bytes e prazo cooperativo de 20 s. Authenticode permanece até 16 MiB; acima disso, se solicitado em EXE/DLL, estado limite_tamanho sem chamada ao provedor; SHA-256 permanece independente. Não comprova executável principal, ausência de malware, cobertura total ou segurança contra corridas de caminho. Candidato Windows pendente.

Na confirmação confira o nome, origem e caminho. Se a associação for ambígua ou ausente, use Selecionar outro arquivo. Em EXE/DLL acima de 16 MiB, a assinatura solicitada é explicitamente não avaliada; ainda pode obter SHA-256 até 64 MiB.

## PROT-04M-A — fundação e ensaio de recursos

PROT-04M-A (candidato): planejamento puro de lote por índices selecionados, em ordem do catálogo, máximo de quatro sugestões distintas por caminho lexical e reserva conservadora de 256 MiB (4 × 64 MiB). Sem alvo, duplicado e limite são explícitos; sugestões aguardam confirmação e não são identidade ou autorização. Sem leitura em lote, UI de seleção múltipla, assinatura em lote ou exportação. Laboratório opt-in separado mede seis leituras reais de arquivos temporários benignos de 32/64 MiB no Windows, pelo leitor existente, com prazo cooperativo de 20 s por leitura e sem Authenticode. Gate de desempenho e validação Windows pendentes.

Ver `docs/evidencias/PROT-04M-A.md` para o ensaio, critérios e limites.

## PROT-04M-B — execução limitada e janela de lote

PROT-04M-B (candidato): janela modal de seleção múltipla com ícones, pesquisa que limpa seleção, seleção de sugestões visíveis, revisão de caminhos e confirmação explícita (Não por padrão). Executa SHA-256 sequencialmente, até quatro caminhos distintos, 64 MiB por arquivo e 256 MiB reservados, prazos cooperativos de 20 s por alvo e 60 s por lote. Progresso geral por alvos finalizados e individual por bytes; cancelamento preserva resultados completos anteriores e marca interrupções e exclusões. Sem Authenticode em lote, exportação, execução de aplicativos ou remediação. Resultados voláteis. Windows e interface pendentes.

Ver `docs/evidencias/PROT-04M-B.md` para evidências e roteiro.

## Fechamento PROT-04M-A/B — evidência posterior

PROT-04M-A/B: validação Windows 09/12/2026, 1391 testes (325 PowerShell, 598 Python, 468 C#), 31/31 etapas, desktop sem erros/avisos, 22 caminhos e entradas estáveis; base f9146944916eea8b9a2e054478d61b474777855a; SHA-256 do relatório a097e33b6b57f8f1d58afcd60cc9a0b77eea1d9deb22ab1d862d1a61afa25f19; 11/11 critérios funcionais declarados pelo mantenedor. Lote SHA-256 sequencial de até quatro alvos, 64 MiB por arquivo, 256 MiB reservados, confirmação explícita, progresso e cancelamento; integração pendente, escopo inicial limitado. Ver `docs/evidencias/PROT-04M-CHECKPOINT.md`. As descrições anteriores de candidato são históricas; os limites e pendências do manifesto permanecem.

## Fechamento UPD-01A/B — evidência posterior

UPD-01A/B: validação Windows 09/12/2026, 1406 testes (325 PowerShell, 601 Python, 480 C#), 31/31 etapas, compilação desktop sem erros/avisos, 25 caminhos e entradas estáveis; base fc425378e65fcfbdf83c510c466c34cadc0774af; SHA-256 do relatório f82c367ce334fc4916e97efb91ad0f64aa773d3c03ddf3468c1d0fe93cd6f4dc; 10/10 critérios funcionais declarados pelo mantenedor. Fundação e interface de catálogo fictício offline, sem HTTP, download ou instalação; integração pendente. Ver `docs/evidencias/UPD-01-CHECKPOINT.md`. A prévia não será disponibilizada como recurso funcional no fluxo público.
