# SVC-01D/E — evidência candidata

SVC-01D/E (candidato): processo filho descartável do próprio executável ReadTests, ativado exclusivamente por argumento fechado --monitoring-lab-child e streams redirecionados; usa MonitoringHostLab e três fontes fictícias fixas. Um byte inicia, um byte solicita parada; emite marcadores fixos de até duas coletas e de checkpoint terminal validado em memória. Primeira espera usa cadência real de 1 s exclusiva da fixture, segunda aguarda parada; prazo de 15 s no filho e 20 s no pai. EOF e comando inválido encerram sem sucesso; limpeza limitada ao filho criado pelo teste. Sem SCM, WMI, rede, arquivos de histórico, privilégio ou integração com desktop. Streams herdados não são IPC autenticado; não comprovam monitoramento sem logon, serviço residente ou identidade dedicada. Seis casos C# multiprocesso preparados, três novos testes Python; previsão 1179 testes (325 PS, 489 Python, 365 C#). Windows e homologação pendentes.

Aceite: ledger completo dos seis casos e regressão do desktop; não iniciar WMI nem instalar serviço. O filho só existe durante os testes; nenhum processo residente ou serviço é instalado.

Resultados locais: 159 testes Python desktop, 79 do validador e 45 do contexto aprovados, build.py --check e pscheck.py aprovados. Aviso ResourceWarning preexistente no mock_server. SDK .NET ausente; seis testes C# multiprocesso nao executados.

SVC-01D/E: relatório Windows 07/12/2026 18:12:31 UTC, SHA-256 `ec64ff331ad2434dc955312bca257e0e160e4ff8b73a6596f2f6776be8db0566`; 1179 testes (325 PS, 489 Python, 365 C#), 30 etapas, 21 arquivos consistentes, build sem avisos/erros, bundle desktop igual ao SVC-01C. Seis casos multiprocesso aprovados. Sem nova homologação manual ou instalação; integração pendente.
