# SVC-02A — Contrato puro de métricas de máquina

Estado: SVC-02A validada tecnicamente no Windows em 03/12/2026; regressão desktop 7/7 declarada no checkpoint SVC-02B; integração pendente. Base 56d219f. Derivado das regras DESK-03B, não de uma nova política de saúde.

| ID | Entrada | Estado conhecido |
|---|---|---|
| CPU-001 | inteiro 0–100, percentual em uso | atenção a partir de 85; não crítico por amostra pontual |
| RAM-001 | inteiro 0–100, percentual em uso | atenção a partir de 85; não crítico por amostra pontual |
| DISK-001 | inteiro 0–100, percentual livre do volume do sistema | crítico abaixo de 10; atenção de 10 a 19; saudável a partir de 20 |

Nulo ou valor fora do intervalo é desconhecido, nunca zero. Cobertura completa/parcial/indisponível independe da severidade conhecida; crítica precede atenção. Saudável entre métricas conhecidas não prova cobertura integral nem ausência de problemas. O adaptador `ReadDiagnosis` mantém schema 1, timestamp original, unidades, títulos, ordem, orientações e estados. A projeção Core não tem identidade, perfil, nomes de máquina, caminhos, I/O ou acesso ao SO. Não representa amostra temporal por si só: origem, UTC, validade e estado de coleta continuam responsabilidade do chamador. Não usar dados antigos como atuais.

O desktop compila o mesmo fonte puro que o Core, sem referência ao projeto Core, IPC ou loop laboratorial. SVC-02B deverá avaliar provedores de máquina separados de perfil interativo e preservar comportamento diante de acesso negado. SVC-G02 permanece pendente de teste com identidade dedicada e sem usuário em VM autorizada. Nenhum serviço instalado, histórico persistido ou rede habilitada.

## SVC-02B — composição laboratorial
Três fontes fixas injetadas, sequenciais, sem dados de usuário. Exceção de uma fonte ou percentual inválido resulta em desconhecido dessa métrica; cancelamento real descarta todo o ciclo e impede chamadas restantes. Uma coleta ativa por instância; não abandonar fonte não cooperativa para iniciar outra. Não há provedor Windows novo, prova de identidade dedicada nem integração com serviço. Contrato laboratorial validado no Windows (8/8 casos); consultar evidência SVC-02B.

## SVC-02E — candidato WMI separado
WindowsMachineProvider compõe as três fontes do MachineCollectorLab, com escopo local root/cimv2, consultas fixas CPU _Total, memória física e volume fixo do sistema (DriveType=3, letra validada). Falhas isoladas, zero conhecido e ausência distintos; prazo WMI de enumeração 8 s não constitui cancelamento forçado. O trabalho síncrono em Task.Run precisa terminar antes de nova coleta, inclusive após cancelamento. Fonte de teste injetada; apenas o projeto de testes inclui o arquivo, sem ligação desktop ou SCM. Local() existe mas não é executado pelos testes. Validar WMI real, permissões do token dedicado, tempo limite efetivo, ausência de sessão e impacto em VM autorizada (SVC-G02/G05).

## SVC-02F — composição candidata
BindSession vincula uma instância de provedor a uma sessão única, valida os limites injetados antes de vincular, recusa concorrência com coleta direta ou outra sessão e não volta à coleta direta após falha de recuperação. Testes usam consultas fictícias, sem execução WMI real.

## Evidência consolidada SVC-02F
Checkpoint anterior SVC-02D integrado no merge 87ad22c conforme contexto. Checkpoint DESK-06C, SVC-02E/F e SVC-05D/E: relatório Windows de 03/12/2026 com 835 testes (325 PowerShell, 211 Python, 299 C#), 30 etapas aprovadas e regressão visual DESK-06C 8/8 declarada após relatório intermediário de 819 testes, pacote desktop idêntico. Cinco incrementos; 20 casos C# novos desde 811. SVC-05D proposta documental; provedor WMI e publicação de checkpoints com fixtures; sem execução real de WMI no novo provedor, serviço ou armazenamento físico. Registro preparado em 04/12/2026; integração pendente. Ver `docs/validacoes/SVC-02F.json`; nenhuma nova homologação de serviço ou armazenamento.
