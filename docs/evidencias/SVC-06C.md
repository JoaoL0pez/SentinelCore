# SVC-06C — limites injetados de política (candidato)

Envelope fechado, recusa de configuração acima dos limites ou inválida sem clamp; não implementa autoridade, GPO ou agendamento. Seis casos C# preparados.

Base e evidência técnica anterior em SVC-02C.md, relatório de 787 testes. Validação nativa e homologação pendentes. Sem persistência real, autorização de origem, serviço, rede ou remediação. Gates SVC-G02/G04 abertos.

Validação local do candidato: suíte Python 207/207 aprovada (4,913 s), `build.py --check` e PSCheck aprovados; motor SHA-256 `56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0`. SDK .NET e PowerShell oficial indisponíveis localmente. Previsão Windows: 811 testes (325 PowerShell, 207 Python, 279 C#), 30 etapas. Não é execução nativa nem homologação.

## Registro consolidado de 03/12/2026
6/6 casos de limites injetados. Referência canônica: `docs/validacoes/SVC-02D.json`. Relatório Windows UTC 2026-12-03T21:27:02.965586+00:00, SHA-256 `4ed8c9114ce5196e63a42b2d478fd8ee305e4f052a9eb24cedc57e2e2489a234`; suíte compartilhada 811 testes e 30 etapas, contadas uma única vez. Regressão desktop 4/4 declarada, integração pendente. Nenhum serviço real, armazenamento protegido, rede ou remediação.
