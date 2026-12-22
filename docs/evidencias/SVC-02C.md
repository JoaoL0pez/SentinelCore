# SVC-02C — sessão de monitoramento integrada (candidato)

Base Windows observada: 623e27aee8b34825c88e217b3e59e06b7b0df04e; cópia local reconstruída, não equivale ao objeto Git original. O checkpoint anterior SVC-02B consta no contexto pós-merge (763 testes, 30 etapas, regressão 7/7); DOC-03B reconhece SVC.

`MonitoringSessionLab` compõe coletor injetado, loop, política e uma instância de histórico. O loop registra uma vez por resultado terminal antes de esperar, inclusive cancelamento ativo; pré-cancelamento não gera amostra. Rejeição de histórico interrompe a sessão com sinal explícito e exceção; não tenta gravar novamente nem inicia outra coleta. Estado e histórico são snapshots distintos, não transação atômica. O último resultado do loop pode existir mesmo se a gravação for recusada; conferir `HistoryRejected`. Sessão de uso único. Nenhum vínculo com desktop, SCM, WMI, rede ou ações reais.

Oito casos C# preparados no grupo SVC-02C; compilação e execução Windows pendentes. Ver plano e contrato compartilhado. Nenhum aceite de produção.

Validação local deste candidato: suíte Python 205/205 aprovada (5,025 s), `build.py --check` e PSCheck aprovados; motor SHA-256 `56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0`. SDK .NET e PowerShell oficial indisponíveis no ambiente local; previsão Windows 787 testes (325 PowerShell, 205 Python, 257 C#), 30 etapas, não é resultado executado.

## Validação técnica recebida
Relatório Windows 2026-12-03T21:18:45.149848+00:00, branch feature/svc-monitoramento-integracao, base 623e27aee8b34825c88e217b3e59e06b7b0df04e, SHA-256 integral `ec2af15d9b80fbd07a13b5359c52259ce3e3ca27f730d90332504d2e9896a430`: 787 testes (325 PowerShell, 205 Python, 257 C#), 30/30 etapas aprovadas, 20 arquivos esperados antes/depois, entradas inalteradas e compilação sem erros ou avisos. SHA-256 técnico Windows `f3d40236a8c64a30abc5987149b150c4422beb08da17e317d955901dedfb3953`; motor preservado. Homologação funcional e integração pendentes. Hashes desktop variaram entre execuções; não equivalem a falha da reprodutibilidade dentro da mesma execução. Oito casos da sessão aprovados.

## Registro consolidado de 03/12/2026
8/8 casos da sessão. Referência canônica: `docs/validacoes/SVC-02D.json`. Relatório Windows UTC 2026-12-03T21:27:02.965586+00:00, SHA-256 `4ed8c9114ce5196e63a42b2d478fd8ee305e4f052a9eb24cedc57e2e2489a234`; suíte compartilhada 811 testes e 30 etapas, contadas uma única vez. Regressão desktop 4/4 declarada, integração pendente. Nenhum serviço real, armazenamento protegido, rede ou remediação.
