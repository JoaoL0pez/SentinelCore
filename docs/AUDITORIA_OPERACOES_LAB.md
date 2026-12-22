# DESK-04E — auditoria de operações em memória

## Modelo e limites
Wrapper exclusivo de OperationAuthorizationLab para ensaios com identidades fictícias. Não altera o contrato IPC nem o Desktop. Cada tentativa registrada tem sequência local, ação fechada, ID de solicitação fictício quando presente, operação enumerada quando válida e resultado (Denied, Granted, Simulated, Revoked, Closed). Sem payload, texto arbitrário, credenciais, SID real ou tokens. Denied não identifica causa: expiração e cancelamento são comprovados pelos testes, não inferidos de um código genérico. Simulated nunca significa reparo concluído.

## Concorrência e saturação
Lock único do wrapper serializa decisão e inclusão do evento, e snapshot copia a lista para uma coleção somente leitura. Até 127 registros de tentativas, mais uma posição reservada para encerramento explícito. Quando falta espaço para tentativa normal, a instância é selada, a decisão é negada sem chamar o autorizador, e o contador saturante sinaliza tentativas sem registro; nada é descartado. Desconexão fictícia sela a instância, sem reconectar nem reutilizar concessões. Não há garantias frente a falha fatal de processo/memória ou reinício, nem relógio/identidade confiável ou armazenamento persistente. Não usar o wrapper como fronteira de produção.

## Armazenamento futuro (requisitos, não implementação)
- Proprietário e escrita exclusivos do componente autorizado, leitura restrita por política; ACL explícita, diretório protegido, sem caminho fornecido pelo cliente, validação contra reparse points e substituição. Não armazenar dados de operação em diretórios graváveis por operadores.
- Registrar intenção/autorização antes de ação, resultado verificado depois, identificadores de correlação, relógio confiável e identidades mínimas conforme política. Se o registro prévio falhar, não iniciar mutação; falha posterior é resultado indeterminado/pendente de reconciliação, nunca sucesso automático.
- Escrita durável, limite/rotação e retenção definida; não sobrescrever evidência necessária a replay. Testar falta de espaço, falha de escrita, interrupção, concorrência, corrupção, recuperação, acesso indevido e reinício. Não prometer resistência a administrador/kernel; avaliar integridade e exportação autorizada separadamente.
- Gates: ISO-08, bootstrap real, UAC e política de grupo, Foundation aplicável, SVC e SEC. Sem publicação/assinatura aprovada, sem ações reais. Não desabilitar Defender ou GPO. Spooler real adiado.

## Aceite desta entrega
Validação técnica Windows e revisão documental mais regressão da UI não elevada (14 regras). Prototipação visual após aceite pode usar dados fictícios, sem conectar ações privilegiadas. Persistência protegida e autorização real continuam gates independentes.
