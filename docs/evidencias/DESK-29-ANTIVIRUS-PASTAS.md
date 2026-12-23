# DESK-29 — Antivírus: varredura de pastas e assinaturas locais

Dev autorizou continuar sem validação item a item (23/12/2026).

- Varredura recursiva de pasta escolhida pelo usuário: até 512 arquivos, profundidade 8, só extensões executáveis/documento, reparse points ignorados, truncamento declarado como resultado parcial, cancelamento cooperativo.
- Assinaturas locais: EICAR embutida + arquivo opcional `%LOCALAPPDATA%\SentinelCore\assinaturas.json` mantido pelo usuário (formato JSON validado, até 10.000 entradas, hash SHA-256 de 64 hex, severidade alto/suspeito); arquivo inválido cai para somente embutidas. Nada é baixado.
- Sinalizados reutilizam quarentena reversível com manifesto e Desfazer do DESK-28.
- Sem tempo real, sem rede, sem amostras reais, sem execução de arquivos varridos. Sem sinais não é garantia de limpo; Defender continua proteção principal.
- Ledger C# DESK-29 com 10 casos sobre fixtures descartáveis; Python local 731/731.
