# SVC-03A/B — evidência candidata

SVC-03A/B (candidato): modelo sintético de identidade de leitura separado do modelo de mesmo logon DESK-04. Cliente interativo autorizado, não elevado, identidade/logon/sessão/PID/instância esperados; serviço hipotético LocalService, sessão 0, SID de serviço exato e habilitado, evidências independentes de token, conexão local, ACL, vínculo de processo, implantação protegida e privilégio mínimo. Evidências ausentes ou negativas negam antes da decodificação do contrato IPC v1. Somente GetStatus e GetCapabilities retornam Simulated correlacionado; nenhum transporte ou verificação real de token, ACL ou implantação; não é autorização de produção. Sem alteração da UI, SCM, rede, arquivos de histórico ou remediação. Oito casos C# preparados e três testes Python adicionais; previsão 1190 testes (325 PS, 492 Python, 373 C#). SVC-G02/03 e demais gates permanecem abertos.

Aceite técnico: oito casos numerados de identidade, negações, correlação, framing e cancelamento; regressão integral no Windows. Sem homologação de transporte ou instalação. Não executar ensaios privilegiados fora da VM.

Resultados locais: 161 testes Python do desktop, 80 do validador e 45 do contexto aprovados; build.py --check e pscheck.py aprovados. Aviso ResourceWarning preexistente no mock_server. SDK .NET ausente; oito novos casos C# nao executados.
