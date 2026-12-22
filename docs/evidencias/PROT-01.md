# PROT-01 — proposta de arquitetura (candidato documental)

Base observada Windows: 731b23fb10f9ab5d0a0b94374573478fbb828b4d, com SVC-01A aplicada; candidato SVC-01B ainda sem compilação nativa. Trabalho paralelo independente do loop C#; não altera suas fontes ou contratos.

## Evidência disponível
- ADR-0009 registra separação de módulos, fronteiras, nove riscos PT-01 a PT-09 e gates PROT-01 a 08.
- Referências primárias consultadas: TUF, Microsoft Learn e EICAR (URLs no ADR). Nenhum fornecedor, protocolo próprio, chave, biblioteca ou licença adotado.
- Plano de revisão documental atualizado; nenhuma execução de inspeção, comunicação externa pelo produto, download de amostra, instalação, detecção, quarentena, resposta ou teste de eficácia.
- Revisão do mantenedor e validação técnica consolidada pendentes. A proposta não encerra PROT-01 e não autoriza atravessar gates de SVC.

## Registro do checkpoint de 03/12/2026
Proposta documental incluída na mesma base técnica validada (725 testes, 30 etapas), sem teste dinâmico de proteção. O mantenedor confirmou apenas a regressão desktop 4/4. Revisão específica do desenho antes de implementação permanece pendente. Referência única: `docs/validacoes/SVC-01B.json`; SHA-256 do relatório consolidado: `40612a677daf38e17e42e9ec1643cefd4dc7c7b77afc5198a8692a6befc8fbf8`. Não somar a suíte novamente nem declarar eficácia, detecção ou autorização de rede.
