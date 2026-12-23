# DESK-25 — Otimização de inicialização e reparos reais

Data: 23/12/2026. Dev autorizou liberar as funções desenvolvidas e
validadas para quem baixar usar de verdade.

## Otimização (startup)
- Somente usuário atual (HKCU): escreve apenas os bytes de aprovação em
  `StartupApproved\Run` de entradas que já existem em `HKCU\...\Run`
  (nome exato). O comando da entrada nunca é lido, criado, alterado ou
  excluído; entradas de máquina ficam fora do escopo.
- Seleção inicialmente vazia (1–32), sem recomendação automática,
  confirmação vinculada de até 2 minutos, releitura antes/depois e
  Desfazer que restaura os bytes originais (ou a ausência) após conferir
  o estado atual. Divergência bloqueia sem escrever.
- Sem promessa de desempenho; contagem de entradas apenas.

## Reparos rápidos (catálogo fechado)
- Spooler de impressão, serviço de áudio e Explorer do usuário/sessão
  atuais. Estado/tipo/dependências coletados ao vivo; desconhecido,
  desabilitado, transitório, duplicado ou dependências desconhecidas
  ficam inelegíveis com motivo.
- Confirmação vinculada por item com avisos e dependências. Serviços:
  iniciar/reiniciar com dependentes em execução parados e religados;
  quando o Windows exige administrador, uma elevação UAC do próprio
  executável com argumentos fixos do catálogo (sem UI). Desfazer de
  serviço restaura o estado original.
- Explorer: reiniciar fecha as janelas do shell, sem Desfazer exato;
  relança `%WINDIR%\explorer.exe` na mesma sessão se o Windows não
  relançar sozinho.
- Defender/DNS/Windows Update/horário continuam indisponíveis com gate
  próprio. Nenhum outro serviço/processo pode ser nomeado pelo painel.

## Limites honestos
- Reiniciar pode restabelecer; não comprova causa nem garante correção.
- Trabalhos de impressão e reprodução de áudio em curso podem ser
  interrompidos. Janelas do Explorer fecham sem restaurar posições.
- Validação Windows integral e teste real controlado no notebook são a
  prova deste bloco; arquivos pessoais nunca são alvos de teste.
