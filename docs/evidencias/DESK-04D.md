# DESK-04D — autorização de operações em memória

Base real f123fdb, C3 integrada. Implementação simulada validada no Windows; resultados e aceite constam no manifesto de registro.

## Critérios previstos
- 18 etapas, 397 testes esperados (191 PowerShell, 103 Python, 103 C#), compilação sem avisos/erros, entradas estáveis.
- Revisão do catálogo fechado, separação de solicitante/autorizador/executor, negação por padrão, revalidação, consumo único, expiração, revogação, cancelamento e limite.
- Revisão de que não há execução real, UAC, alteração de Defender ou spooler, ou ligação ao runtime.
- Regressão breve: Desktop abre sem elevação, mantém 14 regras e fecha normalmente.

## Limites e aceite
Relatório Windows aprovado e sete critérios de aceite confirmados pelo mantenedor. Testes reais do spooler adiados por decisão expressa. Não declarar autorização de produção, atualização real do Defender, serviço, auditoria persistente ou integração de IPC. Gates anteriores permanecem; ver docs/AUTORIZACAO_OPERACOES_LAB.md.

<!-- validacao:DESK-04D -->
## Validacao registrada — DESK-04D

**Data:** 2026-12-01  
**Estado:** Validação técnica aprovada e revisão/regressão confirmadas pelo mantenedor (7/7 critérios); simulação apenas, evidência pré-commit  
**Branch e base antes do commit:** feature/desk-04d-autorizacao / f123fdb369f376f935e251f85fe997bd6569d5a4  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório Windows de 2026-12-01T18:07:54.403933+00:00: 18 etapas aprovadas, 397 testes (191 PowerShell, 103 Python, 103 C#); compilação desktop 0 erros e 0 avisos.
- SHA-256 técnico: ea9dffde2731bc4547ae1cedba512eec3b8fe4b94aa43a96b17b34d5279d64ca; entradas antes/depois: 440036aa9e1616603c6afc525d813c5a806a989d9a2832a0afff12206d60241d; 18 arquivos alterados, branch e HEAD correspondentes ao contexto.
- SHA-256 StationCare.ps1: 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; desktop: 872d7dfede6b9856a631c8d6a3bf7a0933f6b6084a7112ac688db28af5fd9287; pacote desktop: 78665fdca0ae263ec6233329d93f81fe056de093dbfa6de084fa8ab218e2456b.
- 12 testes C# de autorização simulada e 3 novos testes Python aprovados; catálogo fechado, negação padrão, vínculo, validade, revogação, cancelamento, consumo único, concorrência e limite do registro.
- Mantenedor confirmou abertura normal sem elevação.
- Mantenedor confirmou disponibilidade das 14 regras de diagnóstico.
- Mantenedor confirmou que nenhuma senha administrativa foi solicitada.
- Mantenedor confirmou que nenhuma operação real foi executada.
- Mantenedor confirmou fechamento normal do aplicativo.
- Mantenedor aceitou arquitetura de elevação administrativa sob demanda.
- Mantenedor aceitou adiamento dos testes reais do spooler.

**Pendencias e limites:**

- Não há UAC real, autenticação Windows de autorizador/executor, validação de grupo TI, integração de IPC, serviço, broker ou autorização de produção.
- Spooler real adiado pelo mantenedor; atualização real do Defender não homologada. Não desativar proteções nem criar exclusões.
- Replay entre reinícios/instâncias, relógio confiável, persistência protegida, auditoria e confiança de implantação (ISO-08) permanecem pendentes. A camada específica da rejeição remota não foi isoladamente comprovada.
- FND-03E, gates Foundation, SEC, licença/autorização de redistribuição e homologação isolada permanecem pendentes.

**Proxima acao:** Registrar aceite, revisar diff, integrar à main e confirmar pelo Git. DESK-04E: auditoria, limites e testes negativos em simulador; prototipação visual após DESK-04E, sem antecipar operações reais.
<!-- /validacao:DESK-04D -->
