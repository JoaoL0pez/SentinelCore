# DESK-32 — Regras locais tipo YARA e varredura agendada opcional

- Regras embutidas + `regras.json` mantido pelo usuário em `%LOCALAPPDATA%\SentinelCore`, nunca baixadas nem executadas: textos literais, condição any/all/mínimo, severidade alto/suspeito, escopo opcional por extensão, limites de tamanho/quantidade e fallback só embutidas se malformado.
- Varredura agendada semanal opcional de Downloads (segunda 09:00) via tarefa do usuário atual com flag fixa; desligada até gesto explícito e confirmação. Só gera relatório local com nomes sinalizados; nunca quarentena, exclui ou executa.
- Limites: não é antivírus completo nem tempo real de todo o sistema; sem sinais não é garantia de limpo; Defender continua proteção principal.
