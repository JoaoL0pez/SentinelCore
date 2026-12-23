# DESK-22-REL01 — Fluxo normal somente leitura

**Estado:** candidato local sobre a cópia pós-DESK-22-LICENCA. Itens 1–8
aprovados; item 9 não aberto. Sem push, publicação, assinatura, versão
pública ou execução real.

## Implementado

- Soluções rápidas mantém somente consultas/orientações: atualizar
  diagnóstico, consultar proteções, consultar inventários e diagnóstico de
  rede sob confirmação. Removidos do fluxo normal os cartões de reparo
  spooler/áudio/Explorer e os cartões indisponíveis Defender/DNS/Windows
  Update/horário; filtro Impressão e contagem ajustados para 4 soluções.
- Configurações não exibe itens “Planejado” nem a prévia offline de
  atualizações. Distribuição declara Apache-2.0, binário não assinado e não
  publicado.
- Catálogo fechado de intenções nativas não contém mais `repairs` nem
  `updates`; o despacho correspondente foi removido. Motores, janelas e
  fixtures permanecem no código para gates futuros, fora do fluxo normal.
- Janela de manutenção mantém análise, revisão de candidatos, conferência
  física informativa, orientações e vistoria de segurança somente leitura.
  Removidas as etapas preparar/confirmar limpeza e as entradas para
  inicialização seletiva e reparos seletivos. Produção continua recusada;
  nenhum arquivo é excluído e nenhuma configuração é alterada.

## Limites

- Não implementa limpeza, otimização, reparo, atualização ou rede de
  produção.
- Não fecha direitos do código herdado (SEC-01A), marca/ativos, assinatura,
  versão, push, publicação ou release.
- Prova pendente nesta entrega local: aplicação no notebook sobre
  `c913290`, validação Windows integral na nova base exata, pacote final
  regenerado e conferência visual REL-01 na tela.
