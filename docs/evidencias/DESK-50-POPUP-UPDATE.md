# DESK-50 — Popup opcional de aviso de nova versão

Implementação do item de roadmap DESK-47, pedido pelo mantenedor em
2026-12-25.

## Comportamento

- **Desligado por padrão.** A opção "Avisar quando houver nova versão"
  fica na janela de atualizações (aberta por Configurações). Sem o
  aceite do usuário, nenhuma consulta de rede acontece ao abrir.
- Com a opção ligada, ao abrir (após a coleta inicial) o aplicativo
  consulta **no máximo uma vez por dia** a lista pública de releases
  oficiais `JoaoL0pez/SentinelCore`, reusando o atualizador DESK-26:
  sem token, sem telemetria, nenhum dado do usuário enviado. A data da
  consulta é registrada antes da consulta, mesmo se ela falhar.
- Havendo versão estritamente maior (ordenação beta < rc < estável,
  sem downgrade), popup informativo mostra versão instalada × nova e
  as notas, com "Atualizar agora", "Depois" e "Não mostrar esta
  versão". **Nada é baixado ou instalado automaticamente**:
  "Atualizar agora" abre a janela de atualizações com a candidata já
  consultada, onde o fluxo de duas etapas (confirmar, baixar, conferir
  tamanho/SHA-256 e só então abrir o instalador) continua exigindo o
  gesto do usuário.
- Versão dispensada não volta a avisar; uma versão ainda mais nova
  volta. Falha de rede ou resposta inválida não gera popup nem
  declaração de "atualizado" — desconhecido nunca é "em dia".
- Preferências locais em
  `%LOCALAPPDATA%\SentinelCore\aviso-atualizacao.json` (ligado/desligado,
  última consulta, versão dispensada), escrita atômica, tamanho
  limitado; arquivo inválido volta ao padrão desligado.

## Limites honestos

- O aviso depende da consulta às releases oficiais; sem rede, nada é
  afirmado. O instalador continua não assinado digitalmente
  (SmartScreen pode avisar) e o hash conferido é o da própria release.
- Homologação visual do popup não executada neste bloco; estados
  cobertos por testes de fronteira DESK-50 (8 casos).
