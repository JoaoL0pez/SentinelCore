# Evidências técnicas — confiabilidade das coletas selecionadas

## Escopo e aceite

- Testes de consultas simuladas de antivírus, firewall, BitLocker, UAC e bateria, sem alterações no Windows.
- Distinguir ausência de resultado, falha de consulta e condições verificadas. Exibir coleta incompleta no painel e relatório, manter contador no histórico novo.
- Fórmula numérica de saúde preservada; a pontuação não prova integridade completa. A interpretação de antivírus permanece heurística e outras coletas ainda exigem revisão.
- Validação no Windows: executar validador e homologar somente diagnóstico de leitura, sem aplicar correções. Registrar resultados efetivamente observados pelo manifesto FND-02B3.

<!-- validacao:FND-02B3 -->
## Validacao registrada — FND-02B3

**Data:** 2026-11-30  
**Estado:** Homologado no Windows no escopo de diagnóstico de leitura; evidência pré-commit  
**Branch e base antes do commit:** feature/fnd-02b3-diagnostico / e93f2312b31b1b89cb442cb0f433fc9c569a858a  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Fontes: relatório validacao.json de 2026-11-30T16:29:43.922849+00:00 e contexto de 2026-11-30T16:29:46.928659+00:00 fornecidos pelo mantenedor; checklist de homologação visual confirmado em 30/11/2026.
- Nove etapas técnicas aprovadas, todas com código de saída 0: build (2.617 linhas), PSCheck, Windows PowerShell 5.1, parser oficial, FND-02A, FND-02B1, FND-02B2, FND-02B3 e testes Python.
- FND-02A: 8/8; FND-02B1: 12/12; FND-02B2: 14/14; FND-02B3: 16/16; Python: 48/48 em 33,015 segundos. Total: 98 testes unitários.
- FND-02B3: testes simulados de falhas de coleta, saída parcial descartada, ausência e invalidade de estados, perfis de firewall ausentes, proteção desativada, bateria ausente/inválida e saúde conhecida; desconhecido não contado como saudável e índice sinalizado como incompleto.
- Homologação de leitura declarada pelo mantenedor: 12/12 (interface, visão geral, diagnóstico, antivírus, firewall, BitLocker, UAC, bateria, índice de saúde, relatório HTML, histórico e encerramento).
- Branch feature/fnd-02b3-diagnostico; HEAD pré-commit e93f2312b31b1b89cb442cb0f433fc9c569a858a. Contexto reconhece FND-02B2 no merge e93f231.
- SHA-256 técnico correspondente: 2860c94434df84edef4a829c93d004678e33d724b0666fa010a50bbba9259342. SHA-256 do StationCare.ps1: c5e1b6244eee852ec5c2e8e6b496a07a9d87f33804e29fe7d5cdad7c71ce852b.
- Impressão digital das entradas antes/depois igual: 19af49d25a2097097cb0f45b95fb6b433b25a592b0d8fcee8f6fcc362ec8c83e. Build acrescentou StationCare.ps1 à lista de alterações esperadas.
- Bypass restrito ao processo indicado no relatório. Homologação funcional posterior ao relatório foi declarada pelo mantenedor, não executada pelo validador.

**Pendencias e limites:**

- Integração da FND-02B3 à main ainda não confirmada; registro pré-commit.
- Cenários reais de coleta indisponível na interface e remediações administrativas não comprovados pela homologação visual; falhas de coleta validadas por simulação.
- A fórmula de saúde permanece inalterada; interpretação de antivírus heurística e outras coletas exigem revisão. FND-02B4 e FND-07 pendentes.
- Backup/restauração, rollback, validação em domínio, licença, disponibilidade do nome e avisos Problems pendentes.
- Integração automática do relatório ao manifesto e gravação documental transacional ainda não implementadas. Renomeação do manual de contexto adiada para entrega técnica que atualize suas referências.

**Proxima acao:** Revisar o registro da FND-02B3, efetuar commit e merge e confirmar integração pelo Git. Em seguida iniciar FND-02B4 (consolidação dos resultados), revisando os fontes atuais e AGENTS.md; FND-03 e DOC-04 permanecem pendentes.
<!-- /validacao:FND-02B3 -->
