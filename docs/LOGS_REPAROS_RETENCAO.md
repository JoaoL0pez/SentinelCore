# DESK-71 — retenção dos logs de reparos guiados

Os logs de reparo (`%LOCALAPPDATA%\SentinelCore\logs-reparos\*.log`)
não crescem mais sem limite. Ao fim de cada reparo guiado (inclusive
no helper elevado e no caminho de erro que grava log), a retenção
aplica um contrato fechado e previsível
(`desktop/SentinelCore.Desktop/RepairLogRetention.cs`):

- **Teto**: últimos **20 logs** e **8 MiB** no total, ordenados pelo
  carimbo do nome do arquivo — não pelo horário de modificação, que
  outro programa pode alterar.
- **Nome fechado**: só é candidato arquivo regular
  `<id-do-catálogo>-yyyyMMddHHmmss[-8hex].log`. Qualquer outro nome,
  pasta ou item redirecionado (reparse/junction) **nunca é apagado**.
- **Pasta redirecionada recusa**: se `logs-reparos` (ou a pasta pai)
  for junction/reparse, a retenção é `recusada-reparse` e o reparo
  nem começa (`indisponivel-log-redirecionado`) — o helper elevado
  nunca escreve nem apaga através de redirecionamento plantado.
- **Atual e mais recente preservados**: o log do reparo que acabou
  de rodar e o log mais recente nunca são apagados pela retenção,
  mesmo que um deles sozinho passe do teto de bytes (nesse caso o
  total pode passar de 8 MiB até o próximo reparo).
- **Escrita sem sobrescrever**: log novo é `CREATE_NEW`; colisão no
  mesmo segundo ganha sufixo `-8hex` dentro do nome fechado, sem
  tocar no arquivo existente nem seguir nome plantado.
- **Falha honesta, reparo intacto**: o resultado carrega
  `Retention` ∈ `ok` / `parcial` / `falhou` / `recusada-reparse` /
  `nao-aplicavel` e a contagem removida; a superfície mostra a nota
  quando há o que declarar. Falha de retenção nunca muda o estado
  do reparo, nunca o bloqueia depois de executado e nunca presume
  remoção. A linha `retencao-logs=...` também vai ao fim do log
  atual. Reparo cancelado não grava log nem aplica retenção.
- **Varredura limitada**: mais de 5.000 itens na pasta recusa a
  retenção (`falhou`, nada apagado) em vez de excluir às cegas.

Limites honestos: a reconferência de atributos imediatamente antes
de apagar reduz, mas não elimina por si só, uma troca maliciosa
concorrente do arquivo (TOCTOU) na pasta do próprio usuário — o
apagar é só do arquivo nomeado, nunca recursivo. Arquivos fora do
padrão continuam sendo do usuário: a retenção não os conta nem os
remove, então a pasta pode passar do teto por arquivos estranhos.

Prova: fixture C# `RepairLogRetentionTests` (10 checks em pasta
temporária descartável: nome fechado, tetos de quantidade/bytes,
atual preservado, estranho/pasta intactos, junction de pasta e de
nome conforme recusadas com alvo intacto, somente-leitura parcial,
colisão de segundo) + contrato Python
`tests/test_desktop_logs_reparos.py`. Inventário atualizado em
[`PRIVACIDADE.md`](PRIVACIDADE.md).
