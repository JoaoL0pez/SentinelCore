# DESK-38 — Tempo real opcional em todo o sistema

- Desligado por padrão; ligar/desligar só por gesto explícito e confirmação na
  janela do antivírus, com os limites declarados antes de ativar.
- Agente do usuário atual, sem elevação e sem serviço de máquina: tarefa
  agendada de logon (`/RL LIMITED`) chamando o próprio executável com a flag
  fixa `--monitor-tempo-real`; instância única por mutex nomeado do usuário;
  desligar remove a tarefa e o agente encerra ao ver a configuração desligada.
- Observa unidades locais fixas prontas acessíveis ao usuário, recursivo,
  somente extensões de risco/documento; downloads parciais ignorados;
  excluídos dados do próprio SentinelCore, Lixeira, System Volume Information
  e Recovery. Fila limitada (512) com descarte contado e cobertura parcial
  declarada no status; erro/overflow de watcher também marca parcial.
- Arquivo novo/alterado é vistoriado após assentar, com regras/assinaturas
  locais. Sinalizado gera alerta e registro local limitado (50); quarentena
  reversível somente após consentimento separado. Nada é executado, enviado,
  excluído ou movido automaticamente.
- Status local: ligado/desligado, unidades, início, vistoriados, sinalizados,
  descartes e cobertura parcial.

## Limites honestos

Não é driver/kernel nem intercepta execução: um arquivo pode executar antes da
vistoria. Não cobre áreas sem acesso do usuário, outros usuários, nem mídia
removível/rede. Sem alerta não é garantia de limpo; não é antivírus completo;
o Microsoft Defender continua sendo a proteção principal.
