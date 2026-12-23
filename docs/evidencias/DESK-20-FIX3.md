# DESK-20-FIX3 — Corretivo de compilação dos testes C# e da asserção Python (candidato)

Base: cópia pós-DESK-20D (snapshot local `96847a1`, candidata não
formalizada). Origem: relatório de validação Windows
`validacao/validacao-desk20fix2.json` (notebook, HEAD reconstruído
`430490b` pós-DESK-20-FIX2) — 28/31 etapas aprovadas, 2 falharam
(`python_tests`, `service_lab_build`), 1 bloqueada
(`desktop_read_tests`); contagem C# real não executada. Os erros do
FIX2 não reapareceram; surgiram os próximos da fila, nunca compilados
no Windows. Nenhum comportamento alterado neste corretivo: nenhuma
alteração em código de produção, só projeto de testes, testes C#,
teste Python e documentação.

## Correções

- CS0103/CS0246 (96 erros únicos) no `SentinelCore.ReadTests`: os
  testes do atualizador (`UpdateCheckFlowTests`,
  `UpdateFixtureSourceTests`, `UpdateCheckUiTests`) usam tipos de
  `UpdateCheckFlow.cs`, `UpdateFixtureSource.cs` e
  `UpdateCheckUi.cs`, fontes puras do Desktop que não constavam como
  `Compile Include` no `SentinelCore.ReadTests.csproj`. Incluídas as
  três, no mesmo padrão das demais fontes puras já ligadas
  (`UpdateCatalogue.cs`, `UpdateTransportLab.cs` etc.); dependências
  dessas fontes (`UpdateCatalogue`, `UpdatePageLab`) já estavam
  incluídas. Nenhuma fonte WPF/janela foi incluída.
- CS8752 `RepairPlanTests.cs` (linhas 49/71/108): chamada de
  argumento único `Snap(new(...))` tem como destino o array
  `params RepairObservation[]`, que não é tipo válido para `new()`.
  Tipo explícito `new RepairObservation(...)` nas 18 observações do
  arquivo, removendo a ambiguidade sem mudar valores nem casos.
- CS1503 `StartupSessionTests.cs(65)`: `Principal` era declarado
  `string` mas construído e usado como `MaintenancePrincipal`
  (UserSid, LogonSid, Session). Tipo corrigido na declaração; valor
  fixture e usos inalterados.
- CRLF no teste Python do FIX2: no Windows, o `TextIOWrapper` traduz
  `\n` para `\r\n`, e a asserção byte a byte de
  `test_desk20_fix2_readtests_compile_and_console_encoding` falhava
  mesmo com o `safe_print` correto (o crash de encoding não
  reapareceu). A asserção agora normaliza `\r\n` para `\n` antes de
  comparar o conteúdo; `tools/validar_projeto.py` não foi alterado.

## Não executado

Compilação C#/WPF, testes C# e validação Windows integral não
executadas nesta entrega (Linux, sem SDK .NET); a prova é a
revalidação Windows sobre a base exata. Sem homologação real
declarada, nenhum gate aberto.
