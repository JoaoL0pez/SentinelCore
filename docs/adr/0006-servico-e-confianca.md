# ADR-0006 — Serviço Windows e confiança de distribuição

Status: direção de produto planejada, 01/12/2026. Complementa ADR-0004 e ADR-0005; não implementa serviço, IPC ou assinatura.

## Contexto
O mantenedor deseja um aplicativo com monitoramento em segundo plano, semelhante ao ciclo de vida de soluções de segurança, sem substituir antivírus. O executável não assinado foi bloqueado pelo Smart App Control durante DESK-03A. A homologação local ocorreu com essa proteção desativada; o produto final não deve exigir essa condição.

## Alternativas
- Interface residente por usuário: simples, mas depende de sessão e não cobre estações sem usuário conectado.
- Serviço Windows separado e interface por sessão: cobre monitoramento contínuo, requer instalação autorizada, IPC seguro e controle de recursos.
- Web local: preservar como referência durante migração; não resolve sozinho o ciclo de vida nem as restrições de confiança.

## Direção
Planejar serviço Windows nativo separado da interface desktop, monitoramento somente de leitura inicialmente, identidade de menor privilégio necessária, sem executar comandos arbitrários. Bandeja e notificações por sessão, modo portátil sem serviço, histórico local com retenção e proteção. IPC autenticado e autorizado depende de DESK-04. Não habilitar ações privilegiadas antes de controles, testes e autorização. Central opcional futura, sem execução remota arbitrária.

Para distribuição, prever assinatura confiável dos componentes próprios, timestamp, verificação de cadeia e integridade do pacote, separação de chaves e build, testes com Smart App Control ativado e políticas corporativas autorizadas. SignPath Foundation é estratégia gratuita a investigar, não aprovação ou autorização de publicar; verificar licença original, direitos de derivados, elegibilidade e decisão explícita de abertura antes de disponibilizar código. Avaliar alternativa comercial se necessário. Manter repo privado até autorização.

## Consequências
Serviço, instalador, assinatura, IPC, desempenho e compatibilidade corporativa ainda pendentes; não prometer execução em toda política Windows. Nenhuma remediação automática inicial. Medir impacto e realizar testes isolados antes de implantação. Roadmap SVC e SEC registra entregas planejadas. DESK-06 continua para a fase final.
