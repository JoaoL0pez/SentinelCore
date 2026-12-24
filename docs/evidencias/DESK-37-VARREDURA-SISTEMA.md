# DESK-37 — Varredura completa do sistema escolhida, com limites

Na janela do antivírus, novo botão “Varredura completa do sistema
(escolhida, com limites)…”. Nada roda ao abrir: o usuário confirma
antes, vendo as unidades locais fixas prontas que serão percorridas.

Escopo e limites declarados na confirmação e no resultado:

- Somente unidades locais fixas prontas; rede/removível fora.
- Arquivos de risco/documento pelas regras e assinaturas locais já
  existentes (DESK-28/29/32), com SHA-256; nada é executado, enviado,
  excluído ou movido pela varredura.
- Limites: até 5.000 arquivos vistoriados, profundidade 16,
  200.000 entradas percorridas e 2 GiB vistoriados; arquivo individual
  segue o limite de 256 MiB. Sinalizados listados até 256, com
  excedente contado e declarado.
- Links/junções (reparse points), Lixeira, System Volume Information,
  Recovery e os dados do próprio SentinelCore (quarentena/backup) são
  ignorados e contados como ignorados.
- Progresso durante a varredura e botão de cancelar; cancelamento é
  cooperativo e resultado cancelado nunca é presumido completo.
- Se qualquer limite for atingido, o estado é `truncado` e a UI declara
  resultado PARCIAL, sem cobrir todo o sistema.
- Sinalizados só vão para a quarentena reversível existente após
  confirmação separada, com Desfazer.

Limites honestos: não é antivírus completo nem proteção em tempo real
de todo o sistema; extensões fora da lista, arquivos acima dos limites
e áreas ignoradas/inacessíveis não são cobertos. Sem sinais não é
garantia de sistema limpo; o Defender continua sendo a proteção
principal. Homologação funcional/visual não executada nesta etapa.
