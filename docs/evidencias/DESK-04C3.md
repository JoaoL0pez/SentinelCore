# DESK-04C3 — Matriz de isolamento IPC

Base ed91cf5; C2B integrada. Harness e matriz preparados; validação técnica Windows aprovada em 01/12/2026, aceite de laboratório confirmado, sem homologação de produção. Nenhuma operação real ou instalação.

## Critérios previstos
- 18 etapas técnicas; 382 testes (191 PowerShell, 100 Python e 91 C#), incluindo três novos C# e três Python. Os testes automáticos verificam alvos restritos e dois processos impostores reais do mesmo logon; não executam sondas remotas nem provam isolamento de outros usuários.
- Revisão da matriz e regressão breve de 14 regras do Desktop. Ensaios manuais ISO-01 a ISO-05 em ambiente autorizado, registrar separadamente evidência positiva, negativa e inconclusiva, sem identificadores brutos.
- ISO-06 e ISO-07 exigem os resultados Windows específicos; ISO-08 permanece bloqueado até implantação protegida, serviço e confiança do binário.

## Observações de validação técnica e manual
Relatório de 2026-12-01T17:22:49.438360+00:00, branch feature/desk-04c3-isolamento-ipc, HEAD ed91cf57839f0015625fb7802ecce554d48713ab, impressão digital técnica eb89c1aabefeb382809ca6d537bcc279f457f56bfdb37bb2ed1d01975fe4dc27. 18/18 etapas, 382 testes (191 PowerShell, 100 Python, 91 C#), compilação desktop sem avisos/erros; entradas estáveis. ISO-06/07 aprovados nos testes automáticos. ISO-01: mantenedor confirmou LAB_ACCESS_OPENED e LAB_CONNECTION_OBSERVED. ISO-02/03/04/05: mantenedor confirmou código 5 sem timeout, controle positivo no mesmo pipe após cada tentativa e diferenças de identidade/ambiente exigidas. ISO-05: mesmo com recusa e controle, não atribuir o bloqueio à flag sem evidência específica. ISO-08 permanece futuro. Revisão documental e regressão breve do Desktop confirmadas (8/8 critérios). Nenhum identificador bruto registrado.

## Limites e aceite
Aprovação técnica do harness não equivale à conclusão da matriz ou do gate DESK-04C. Não elevar, alterar controles ou instalar serviços para passar testes. Não expor operações reais. Ver docs/MATRIZ_ISOLAMENTO_IPC.md.

<!-- validacao:DESK-04C3 -->
## Validacao registrada — DESK-04C3

**Data:** 2026-12-01  
**Estado:** Validação técnica aprovada, matriz manual e regressão confirmadas pelo mantenedor (8/8 critérios); evidência pré-commit, sem homologação de produção  
**Branch e base antes do commit:** feature/desk-04c3-isolamento-ipc / ed91cf57839f0015625fb7802ecce554d48713ab  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório Windows UTC 2026-12-01T17:22:49.438360+00:00: 18/18 etapas aprovadas; 382 testes (191 PowerShell, 100 Python, 91 C#), compilação desktop sem erros e avisos.
- SHA-256 técnico eb89c1aabefeb382809ca6d537bcc279f457f56bfdb37bb2ed1d01975fe4dc27; entradas antes/depois d94061771907cef723b2b87cfc136faccef54541ea3084742329a9e0ffbfb235; contexto de 17:23:17 UTC confirma branch, HEAD e impressões digitais. Cópia reconstruída corresponde aos hashes.
- SHA-256 StationCare.ps1 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável 0f592d72ba7bfb287b1b1c006c7dcc8881006a481a2325146c7fd327260aec9d; pacote fb0b598afd1f0cc9e06a6136c47c765f658a2d84653840a5bbfdf7901efaaf9e. Hashes Windows declarados, não prova de assinatura.
- ISO-01: mantenedor confirmou LAB_ACCESS_OPENED e LAB_CONNECTION_OBSERVED em processos separados do mesmo logon.
- ISO-06 e ISO-07: testes Windows aprovados, impostores reais rejeitados antes do processamento de aplicação. Terceiro teste C# restringe alvo; três novos testes Python no conjunto de 100.
- Aceite 1/8: ISO-02 a ISO-05 retornaram LAB_ACCESS_DENIED 5, sem timeout.
- Aceite 2/8: controles positivos no mesmo pipe funcionaram após cada tentativa negativa.
- Aceite 3/8: diferenças de usuário, logon, sessão e computador verificadas conforme cada cenário.
- Aceite 4/8: nenhuma política ou proteção Windows alterada para viabilizar os testes.
- Aceite 5/8: SentinelCore abriu normalmente, sem elevação administrativa.
- Aceite 6/8: 14 regras de diagnóstico disponíveis.
- Aceite 7/8: aplicativo fechou normalmente.
- Aceite 8/8: mantenedor concorda com requisitos documentados e limites de segurança.
- ISO-02/03/04: acesso negado 5, diferença de identidade prevista e controle positivo confirmados. ISO-05: acesso remoto negado 5 e controle local positivo, sem evidência específica da camada de bloqueio. Nenhum identificador bruto registrado.
- Visão de produto: complemento ao Defender, diagnóstico detalhado de atualidade e futura Central de Soluções Rápidas. Nenhuma nova funcionalidade real implementada.

**Pendencias e limites:**

- ISO-05: comprovação isolada da camada de rejeição remota permanece pendente; recusa observada não comprova isoladamente PIPE_REJECT_REMOTE_CLIENTS. ISO-08: bootstrap e confiança de binário, instalação, ACL e serviço em sessão 0 pendentes. Gate DESK-04C/04C2 e produção aberto.
- DESK-04D/E: autorização, replay, revogação, auditoria, concorrência e limites; somente simulador enquanto gates aplicáveis não atendidos.
- FND-03E adiada, backup e rollback reais pendentes em estação reserva autorizada e isolada. FND-05 a 10, testes ativos e demais gates aplicáveis pendentes.
- Defender detalhado e Soluções Rápidas são requisitos planejados, não funções entregues. Sem desativar proteções, exclusões automáticas ou ações sem autorização.
- SVC/SEC, SAC ativado, assinatura, WDAC/AppLocker, licença/autorização, nome e elegibilidade SignPath pendentes. Projeto privado, sem release oficial.

**Proxima acao:** Registrar aceite, revisar diff, integrar à main e confirmar pelo Git. DESK-04D: política de autorização e catálogo fechado em simulador, sem transporte de produção ou operação real. Preservar requisitos do Defender e Soluções Rápidas e gates Foundation, SVC e SEC.
<!-- /validacao:DESK-04C3 -->
