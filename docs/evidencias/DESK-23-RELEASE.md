# DESK-23 — Release v0.1.0-beta.1

Dev autorizou em 23/12/2026 a versão `v0.1.0-beta.1`, release sem assinatura com instalador `.exe` por usuário e ZIP portátil.

Os geradores aceitam `--versao` fechada (`vX.Y.Z[-beta.N]`). Sem versão, o modo privado/candidato anterior é preservado. Com versão, manifesto do ZIP e do instalador declaram `version` e `status: beta_unsigned_public`, o publish recebe `Version`/`InformationalVersion`, o script Inno usa `AppVersion` e nome de saída versionados, e os textos declaram beta pública não assinada.

Limites honestos da beta: diagnóstico e vistoria somente leitura; limpeza, otimização e reparos reais não estão liberados; não é antivírus e trabalha junto ao Microsoft Defender; WebView2 Evergreen é pré-requisito externo não baixado/instalado/verificado; sem Authenticode, SmartScreen pode alertar/bloquear e proteções não devem ser desativadas; hashes provam integridade, não identidade nem segurança; ressalva SEC-01A do NOTICE permanece.

Testes Linux: 731/731 OK; `tools/build.py --check`: BUILD_CHECK_OK. Validação Windows integral, pacote 2x, instalador compilado, push/tag e release são etapas seguintes sobre a base exata aplicada.
