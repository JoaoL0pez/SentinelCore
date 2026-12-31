# Baseline de performance (DESK-70)

Somente medição. Nenhum limiar muda comportamento do produto, nada é
enviado para fora (sem telemetria, sem rede) e nenhum número vira
promessa de desempenho em máquina de usuário.

## O que mede

`tools/baseline_performance.py` mede coletas passivas locais do
repositório (inventário de fontes desktop, testes e docs): tempo de
parede (`perf_counter`), CPU do processo (`process_time`) e pico de
RAM do processo quando a plataforma informa — quando não informa, o
campo é `null`, nunca zero inventado.

Toda coleta registra contexto: rótulo da máquina, base (commit),
método, sistema, Python e processadores lógicos. Coleta que falha
registra `nao-foi-possivel-medir` com o motivo, nunca sucesso.

## Orçamento de regressão

Comparar com uma baseline anterior **da mesma máquina** alerta quando
uma coleta piora além da margem declarada (padrão 25%) **e** além do
piso de ruído (50 ms). Máquina divergente ou medição falha resulta em
`nao-foi-possivel-medir`, não em aprovação. É orçamento de regressão
para desenvolvimento, não garantia nem score.

## Uso

```sh
python tools/baseline_performance.py --maquina notebook --base <commit> --saida baseline.json
python tools/baseline_performance.py --maquina notebook --base <commit> --comparar baseline.json
```

`--saida` nunca sobrescreve arquivo existente. Códigos de saída:
0 dentro do orçamento, 3 regressão acima do orçamento,
4 não foi possível medir/comparar.

## Limites honestos

- Mede coletas passivas do repositório em processo, não o runtime do
  app desktop nem coleta de diagnóstico em máquina de usuário; a
  medição do host desktop segue em `tools/medir_recursos_portatil.py`
  e a avaliação de orçamento em `tools/avaliar_recursos.py`.
- Tempo de parede varia com carga da máquina; baseline só compara
  com a mesma máquina e margem declarada.
- Homologação de performance em máquina real de usuário não foi
  executada nesta entrega.
