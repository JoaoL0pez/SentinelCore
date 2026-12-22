# SVC-01A — arquitetura do serviço e planejamento de publicação

Base observada: 731b23fb10f9ab5d0a0b94374573478fbb828b4d. Branch: feature/svc-01a-arquitetura. Escopo documental.

## Critérios de aceite
- ADR-0008 propõe serviço de leitura separado, identidade mínima, coleta de máquina, modo portátil e ausência de fallback elevado.
- Ciclo de vida, cancelamento, estados, limites a medir e gates SVC-G01 a G07 explícitos; sem IPC de produção ou remediação real.
- PUBLICACAO_GITHUB.md incorpora preferência Apache-2.0 condicionada, preservação de créditos, orientação para IA e procedimento GitHub com gates de direitos, privacidade e autorização.
- Regressão técnica Windows e breve regressão desktop pendentes de evidência. Previsão: 713 testes, 30 etapas. Nenhuma licença adotada, instalação, publicação, assinatura ou teste em VM realizado nesta entrega documental.

## Registro do checkpoint de 03/12/2026
O relatório individual anterior registrou 713 testes e 30 etapas aprovadas; o checkpoint posterior registrou 725 testes, 30 etapas e regressão desktop 4/4, declarada pelo mantenedor. Ver `docs/validacoes/SVC-01B.json` e `docs/evidencias/SVC-01B.md`. Os totais são da suíte compartilhada, não somáveis. Sem confirmação separada de revisão documental pelo mantenedor; arquitetura de produção e demais gates pendentes. SHA-256 do relatório consolidado: `40612a677daf38e17e42e9ec1643cefd4dc7c7b77afc5198a8692a6befc8fbf8`.
