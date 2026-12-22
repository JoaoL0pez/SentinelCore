# SVC-05J — ensaio físico de checkpoint

SVC-01G/02H-FIX1: relatório Windows de 07/12/2026 19:44:56 UTC, SHA-256 `aba2e68df9850421cadc1ebbf94b2f5e6649ad902f7f0ffb4cd48b2b664f0ef8`; 1219 testes (325 PS, 502 Python, 392 C#), 30 etapas aprovadas, 42 arquivos consistentes, entradas preservadas, build desktop sem avisos/erros e bundle inalterado. Sete casos novos e seis multiprocesso aprovados; erro MSB3024 não voltou a ocorrer. Sem nova homologação funcional manual, integração Git, coleta WMI real ou instalação.

SVC-05J (candidato): experimento físico somente em ReadTests, com dados fictícios e diretório temporário novo de nome aleatório. Duas posições alternadas com geração binária de 8 bytes e checkpoint limitado a 4 MiB, staging CreateNew, Flush(true), releitura, Move sem sobrescrita na primeira ocupação e Replace na reutilização. Compara antes/depois com âncora de fixture mantida em memória fora dos arquivos. Valida a linhagem, recusa geração antiga, corrupção, relógio regressivo, staging remanescente e ausência de evidência; não promove predecessor. O teste remove apenas os três arquivos que criou e o diretório vazio. Não é adaptador de produção, não há ACL, prova de durabilidade em crash, proteção contra corrida/reparse, âncora durável, concorrência entre processos, integração com ServiceLab ou ProgramData. Não implementar adaptador protegido antes de SVC-05F e gate VM. Oito casos C# preparados; três novos testes Python de contratos/ledger. Previsão Windows: 1230 testes (325 PS, 505 Python, 400 C#), 30 etapas. SDK .NET ausente neste ambiente; nenhuma execução C# local.

## Critérios preparados (8)

1. fresh fixture has no checkpoint
2. first publication reopens exact bytes
3. second generation preserves predecessor
4. third generation replaces only older slot
5. stale and invalid candidates preserve committed bytes
6. old anchor and reversed clock deny recovery
7. interrupted staging blocks without deletion
8. corrupt current never promotes predecessor

Somente fixtures de ReadTests, sem executar coleta WMI ou serviço. Conferir relatório integral. A inspeção da VM e a autorização específica continuam pendentes.

## Fechamento da fase de laboratório — 07/12/2026

Relatório Windows UTC 2026-12-07T20:06:25.549097+00:00, SHA-256 `2d7a09e08ca61015b7e8c421fae6f741f6b84b16ca19da2bd174d7bf1757da2e`: 1230 testes (325 PowerShell, 505 Python, 400 C#), 30/30 etapas, 46 arquivos antes do fechamento, entradas e Git estáveis, build desktop sem erros/avisos e reproduzível (SDK 10.0.404). Oito casos físicos SVC-05J aprovados. Integração Git pendente. Aprovação restrita a fixtures e processo finito de laboratório. Sem WMI real, token dedicado, sessão 0, transporte autenticado, ACL de produção, âncora durável, crash real, SCM, remediação ou publicação. Gates SVC-G02 a G07 permanecem abertos. O hash do bundle desktop não cobre ServiceLab. Consulte `docs/validacoes/SVC-05J-CHECKPOINT.json`. Registrar manifesto no Windows original e integrar na main local sem push. Gerar ZIP e contexto pós-merge. Retomar SVC-02G/H em VM autorizada com snapshot e conta padrão, antes de identidade dedicada, IPC, ACL, consumo e instalação; não executar ensaio WMI na estação real.
