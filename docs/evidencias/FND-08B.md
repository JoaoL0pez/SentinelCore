# FND-08B — Exportação minimizada do histórico

Escopo: projeção JSON de leitura no legado, GET autenticado, UUID e UTC, métricas restritas, omissões explícitas e histórico original preservado. Desktop e relatórios técnicos existentes inalterados.

Validação Windows e homologação pendentes. Testes PowerShell usam funções extraídas e arquivo temporário fictício; não executam operações administrativas. Mock usa somente fixtures.

Limites: não é anonimização garantida, nem saneamento de arquivos históricos, nem vinculação aos arquivos HTML/CSV existentes. Janela das últimas 60 linhas físicas, não total do arquivo; sem garantia de retenção, ACL, tamanho de arquivo ou integridade contra adulteração. Resultado por subetapa e persistência nativa pendentes.

<!-- validacao:FND-08B -->
## Validacao registrada — FND-08B

**Data:** 2026-12-03\
**Estado:** Validação técnica Windows aprovada e regressão funcional desktop 8/8 confirmada pelo mantenedor; evidência pré-commit\
**Branch e base antes do commit:** feature/fnd-08b-exportacao / 9717488ca28b4878944b2570d7a0046ec8f608ad\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório integral validacao.json de 2026-12-03T17:19:19.641852+00:00: 676 testes (313 PowerShell, 170 Python, 193 C#), 27 etapas aprovadas, compilação desktop sem erros ou avisos.
- SHA-256 técnico: 45c8d1fb5a7d6c202df1b3ffa8ff6c0b25b6ae59d1b8f81ed5a672a5a308bde8; entradas antes/depois iguais: 11dfc7271e052e37cfe1aec1bf7350ccaf6f552c85750d51361c4d2efb5f9247.
- SHA-256 StationCare.ps1: 53af0415cb0de85ea7d5364b0c6b19ef494e1001046698caa13d1bbba03cf63e; executável desktop: 6fb13bf0524f557e1f4771652970d6b34069267a1f00eaaac46b220fe25e4bf8; pacote desktop: c1264a17dc12589c0c6d4d217606039e72fa887fac063d4065255148eb68172c.
- Doze testes PowerShell adicionais e dois Python; 15 arquivos alterados ou novos; Git antes/depois idêntico. Bypass restrito ao processo conforme relatório.
- Testes de UUID, UTC, agregados tipados, lista de campos permitidos, esquema, data, duração, estados desconhecidos, falhas e cancelamento, janela de 60 linhas, contagem de omissões, preservação do histórico e GET autenticado.
- Homologação funcional de regressão desktop declarada pelo mantenedor em 03/12/2026, separada da validação técnica; não representa teste funcional da exportação no motor legado.
- Homologação 01/08: Aplicativo inicia sem solicitar UAC.
- Homologação 02/08: Dashboard e as 14 regras de diagnóstico funcionam.
- Homologação 03/08: Detalhes do Microsoft Defender permanecem funcionais.
- Homologação 04/08: Inventários e diagnósticos complementares permanecem funcionais.
- Homologação 05/08: Exportação HTML e JSON funciona normalmente.
- Homologação 06/08: Laboratório de operações permanece exclusivamente simulado.
- Homologação 07/08: Operações administrativas reais permanecem indisponíveis.
- Homologação 08/08: Fechamento e reabertura funcionam normalmente.

**Pendencias e limites:**

- Integração FND-08B à main e conferência do vínculo ao relatório integral no Windows pendentes; conferir diff e integridade pós-merge.
- Exportação minimizada não garante anonimização: UUID e horários permitem correlação. Histórico anterior e relatórios HTML/CSV existentes não foram saneados nem vinculados aos arquivos exportados.
- Janela das últimas 60 linhas físicas, não total do arquivo; sem garantia de retenção, ACL, tamanho do arquivo ou integridade contra adulteração. Resultado por subetapa, persistência nativa e vinculação aos relatórios existentes pendentes.
- Equivalência integral da cópia reconstruída não comprovada. Homologação manual restrita à regressão desktop; exportação legada verificada por testes automatizados.
- FND-07 permanece parcial; índice heurístico legado não certifica saúde. FND-03E, FND-05/06, isolamento IPC, auditoria e autorização de produção, SVC, SEC, paridade integral e retirada HTTP pendentes. Nenhuma release ou remediação real autorizada.

**Proxima acao:** Conferir prévia e aplicação do registrador vinculado ao relatório integral, revisar diff, integrar FND-08B à main e conferir contexto pós-merge. Atualizar a cópia dos fontes pelo Git e iniciar FND-08C: avaliar resultado estruturado por subetapa e sua correlação com a execução, com escopo incremental a confirmar nos fontes atuais; preservar privacidade, compatibilidade e bloqueios de ações reais.
<!-- /validacao:FND-08B -->
