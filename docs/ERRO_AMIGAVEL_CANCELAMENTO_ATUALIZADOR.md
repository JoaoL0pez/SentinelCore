# DESK-67 — erro amigável (AUD-76) e cancelamento do atualizador (AUD-40)

Candidato, não publicado. Sem release, sem execução real nesta frente.

## AUD-76 — erro cru na superfície

- Nenhum arquivo da superfície desktop (`desktop/SentinelCore.Desktop/*.cs`)
  expõe mais o texto cru da exceção ao usuário (caminho, jargão .NET).
- `FriendlyError.Describe` mapeia a categoria fechada da exceção
  (cancelamento, rede/serviço oficial, timeout, permissão do Windows,
  arquivo/pasta, inesperado) para causa provável + próximo passo em
  linguagem simples, sem embutir a mensagem original.
- Superfícies trocadas: painel principal/WebView2, ações da página,
  monitoramento periódico, Central avançada (operação e exportação de
  histórico) e janela de atualizações.
- Detalhe técnico continua fora da superfície; log de reparo guiado
  segue registrando a exceção no arquivo de log local (não é tela).

## AUD-40 — download do atualizador

- Botão **Cancelar** na janela de atualizações durante verificação e
  download; fechar a janela também cancela a operação em andamento.
  Nada de `CancellationToken.None` nesta janela.
- Cancelar/fechar nunca abre o instalador depois: há guarda de
  cancelamento/janela fechada após o download e imediatamente antes
  de abrir o instalador (depois do re-hash anti-troca).
- Progresso real em bytes baixados (MB de MB e percentual do tamanho
  declarado do instalador), sem percentual inventado por tempo.
- Sem timeout total de 5 minutos: link lento mas progredindo não
  falha por relógio. Os limites são inatividade por leitura (60 s sem
  progresso) e espera pelos cabeçalhos (60 s); estourar vira
  "indisponível", nunca conclusão. Cancelamento do usuário propaga
  como cancelamento e apaga o parcial.
- Parcial recusado (tamanho/hash/inatividade) só é apagado depois de
  fechar os streams — apagar com o arquivo aberto falhava em silêncio
  e o parcial ficava.
- Retenção de 1 instalador: após download verificado, pastas de
  versão fechada antigas sob `SentinelCore/Atualizacoes` perdem só o
  instalador oficial e o `.part` conhecidos; qualquer outro arquivo é
  preservado e a pasta só some se esvaziar. Falha de retenção não
  bloqueia a atualização.
- Texto honesto do portátil: instalar a partir do ZIP troca para a
  versão instalada; a pasta portátil não é atualizada.

## Preservado

- Nada automático: verificação e instalação só por gesto, com
  consentimento em duas etapas; aviso opcional desligado por padrão.
- Sem downgrade, sem token, sem telemetria, origem oficial fixa,
  SHA-256 + re-hash antes de executar, âncora anti-replay e canal
  estável/prerelease inalterados.
- SHA-256 prova bytes, não autentica o publicador; assinatura segue
  pendência de distribuição.

## Limites / não provado aqui

- Testes Python são de contrato estático sobre o código; compilação
  Windows, clique real em Cancelar/fechar no meio do download, rede
  lenta real e homologação interativa ficam para a validação Windows
  não elevada (rota no relatório da frente).
- Progresso é do corpo do instalador; a etapa de conferir SHA-256
  continua sem barra própria.
