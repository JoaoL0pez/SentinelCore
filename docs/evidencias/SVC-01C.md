# SVC-01C — evidência candidata

SVC-01C (candidato, base 03e7786): fronteira de ciclo de vida em memória para uma sessão de monitoramento injetada. Valida política antes de criar a sessão, uso único, observação separada de coleta e cancelamento, suprime amostra anterior durante coleta/parada/falha, exporta checkpoint em bytes somente após término sem falha. Não executa SCM, WMI, IPC, persistência física, elevação ou remediação. Desktop e motor legado não mudam. Oito casos C# preparados (Windows pendente) e três novos testes Python de contratos/validador. Previsão: 1170 testes (325 PS, 486 Python, 359 C#), condicionada à validação Windows. Não aprova gates de produção.

Aceite Windows pendente: relatório integral com ledger SVC-01C e regressão breve do desktop; não executar ensaios privilegiados.

Resultados locais: 157 testes Python desktop, 78 do validador e 45 do contexto aprovados; build.py --check e pscheck.py aprovados. Aviso ResourceWarning preexistente em mock_server.py. Nao ha SDK .NET nesta copia; os oito casos C# nao foram executados.


## Resultado Windows

SVC-01C: relatório Windows de 07/12/2026 18:04:23 UTC, branch feature/servico-windows, base 03e7786, SHA-256 `06a76499bcefc89f4b9b90990b6b2ffec7d296a7dc914140ec4d80666a0eaead`; 1170 testes (325 PS, 486 Python, 359 C#), 30 etapas, 17 arquivos, entradas preservadas, compilação sem avisos/erros; mantenedor confirmou abertura, diagnóstico e fechamento (3/3). Integração Git pendente. Nenhum gate de instalação aprovado.
