# SVC-02A — candidato

Base informada pelo mantenedor: 56d219f703196478c71a4b6c53de5b703e94b2ed. Regras puras compartilhadas, três IDs preservados e adaptador de diagnóstico. Oito casos nativos preparados; não executados neste ambiente. Evidências de validação local e de Windows serão distinguidas no fechamento do checkpoint. SVC-02 e SVC-G02 permanecem parciais; sem provedor novo, SCM, coleta real em segundo plano, rede ou remediação. Ver MONITORAMENTO_METRICAS.md e PLANO_DE_TESTES.md.

Validação local do checkpoint: suíte Python completa 201/201 (4,559 s); primeira execução detectou três verificações estáticas dependentes da localização antiga dos IDs/link, corrigidas preservando os 14 IDs e fronteira de dependências. Build legado --check e PSCheck aprovados; SHA-256 do motor preservado. Nenhum teste nativo C# ou PowerShell oficial executado localmente.

## Evidência técnica Windows recebida
Relatório integral UTC 2026-12-03T20:58:06.785692+00:00, branch `feature/svc-02-monitoramento`, HEAD `56d219f703196478c71a4b6c53de5b703e94b2ed`, SHA-256 `3623cf102cbe1e353a647d0aadc4ab31cffe9cf3ac7fd6ab0a2d5b90e3f59f11`. 737 testes (325 PowerShell, 201 Python, 211 C#), 30/30 etapas, zero erros/avisos; hash técnico `77e62fd994cb218962acf345d68028bb1704a1139664aebe842b7967bd550e06`. Oito casos SVC-02A aprovados. A mesma suíte vale para o conjunto, não somar novamente. Aceite funcional/documental e manifesto final pendentes; nenhuma integração presumida.

## Registro consolidado de 03/12/2026
8/8 casos de regras e paridade aprovados; regressão desktop declarada 7/7. Referência canônica: `docs/validacoes/SVC-02B.json`. Relatório Windows UTC 2026-12-03T21:05:18.386577+00:00, SHA-256 `6fd2b355a52a8a3f1aeb2d09632242756f514ec6e37b4d6da063ac78fea5c68e`. 763 testes e 30 etapas do conjunto, contados uma única vez; integração pendente. Nenhum serviço real, rede ou remediação.
