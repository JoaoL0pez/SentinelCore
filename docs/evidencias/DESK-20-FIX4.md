# DESK-20-FIX4 — Corretivo do contrato do principal nos testes de sessão de inicialização (candidato)

Base: cópia pós-DESK-20-FIX3 (snapshot local `bf5261d`, candidata não
formalizada). Origem: relatório de validação Windows
`validacao/validacao-desk20fix3.json` (notebook, HEAD reconstruído
`e5131ad` pós-DESK-20-FIX3) — 29/31 etapas aprovadas, 1 falhou
(`service_lab_build`), 1 bloqueada (`desktop_read_tests`); PowerShell
325 e Python 717/717 aprovados, contagem C# real não executada. Os
erros anteriores (tipos do atualizador ausentes, CS8752) não
reapareceram. Nenhum comportamento alterado neste corretivo: nenhuma
alteração em código de produção, só teste C#, teste Python e
documentação.

## Correção

- CS1503 (18 erros únicos) em `StartupSessionTests.cs` (linhas 81, 82,
  86, 93, 104, 112, 120, 127, 134, 140, 147, 148, 149, 153, 160, 171,
  185, 198): o argumento 3 de `StartupSession.PrepareFixture` não
  converte de `MaintenancePrincipal` para `string`. O contrato real da
  fixture é `string principal` (SID do usuário vinculado à
  confirmação), o mesmo já usado por `StartupFlowTests`
  (`private const string Principal = "S-1-5-21-1";`) e pelos testes de
  reparos. `MaintenancePrincipal` (UserSid/LogonSid/Session) é a
  identidade da autoridade de limpeza e não é o tipo deste parâmetro; o
  FIX3 corrigiu a declaração para esse tipo e deslocou o erro da linha
  65 para os 18 usos. A fixture volta ao contrato real:
  `private const string Principal = "S-1-5-21-1";`, sem mudar casos,
  valores de identidade nem semântica dos 17 casos da sessão. Produção
  continua recusada (`Unavailable`, sem fallback nem escrita real).
- Teste de fronteira Python do FIX3 atualizado para o contrato correto
  e teste novo do FIX4 provando a assinatura `string principal`, a
  fixture string idêntica à do fluxo e os 18 usos.

## Não executado

Compilação C#/WPF, testes C# e validação Windows integral não
executadas nesta entrega (Linux, sem SDK .NET); a prova é a
revalidação Windows sobre a base exata. Sem homologação real
declarada, nenhum gate aberto.
