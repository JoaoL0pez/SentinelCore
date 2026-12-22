# SVC-02E — candidato de provedor de máquina

Arquivo separado WindowsMachineProvider com fontes injetáveis e factory local não ligada a runtime. Seis casos C# preparados: consultas fixas, zero e disco livre, falha isolada, volume inválido, pré-cancelamento, cancelamento ativo sem sobreposição. Teste Python de isolamento e escopo. Compilação e execução C# pendentes. Não comprova WMI real, token dedicado ou serviço; SVC-G02/G05 permanecem abertos.

## Evidência intermediária confirmada
Relatório Windows 03/12/2026 21:45:16 UTC, SHA-256 47995b5533898faddf1200c26f16f34e6530e86d7fb3cda5cd57117aa9ff3830, base 87ad22c, branch feature/svc-provedores-monitoramento: 819 testes (325 PS, 209 Python, 285 C#), 30 etapas, compilação sem erros/avisos, 25 arquivos esperados, integridade de entradas e motor preservada. Checklist DESK-06C 8/8 declarado pelo mantenedor, sem screenshot novo; não houve inspeção visual independente. SVC-02E seis casos de fontes injetadas aprovados; SVC-05D desenho apenas. Sem integração, token dedicado ou persistência física.

## Fechamento consolidado
Ver `docs/validacoes/SVC-02F.json` e `docs/evidencias/SVC-02F.md`. Checkpoint anterior SVC-02D integrado no merge 87ad22c conforme contexto. Checkpoint DESK-06C, SVC-02E/F e SVC-05D/E: relatório Windows de 03/12/2026 com 835 testes (325 PowerShell, 211 Python, 299 C#), 30 etapas aprovadas e regressão visual DESK-06C 8/8 declarada após relatório intermediário de 819 testes, pacote desktop idêntico. Cinco incrementos; 20 casos C# novos desde 811. SVC-05D proposta documental; provedor WMI e publicação de checkpoints com fixtures; sem execução real de WMI no novo provedor, serviço ou armazenamento físico. Registro preparado em 04/12/2026; integração pendente. Seis casos injetados; Local() não executado.
