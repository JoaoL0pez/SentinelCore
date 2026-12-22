# FND-02B1 — Executor nativo e classificação do reparo

## Escopo e critérios

- Não reutilizar código de saída anterior em falhas de invocação.
- Preservar saída e limpar detalhe de progresso, inclusive em falha.
- Diferenciar reparo com falha, aviso e sucesso; não aprovar resultado SFC não identificado.
- Incluir testes sem manutenção real no validador e reconhecer a mensagem de merge DOC-03.

## Limites

A preferência global de erros, comandos diretos de rede/energia, tratamento de coletas, backup, restauração e demais tarefas não foram revisados nesta entrega. CHKDSK com código não zero (exceto -1) exige revisão e não equivale a sucesso; a semântica completa dos códigos de cada utilitário fica para análise posterior. Não houve homologação de remediação real.

## Critério de registro local

Resultados registrados pelo manifesto FND-02B1, após execução autorizada do validador. Não executar DISM, SFC, CHKDSK ou limpeza reais para estes testes.

<!-- validacao:FND-02B1 -->
## Validacao registrada — FND-02B1

**Data:** 2026-11-30  
**Estado:** Validação técnica aprovada no Windows; evidência pré-commit; remediação real pendente  
**Branch e base antes do commit:** feature/fnd-02b1-erros / 74ad92c6506b10fefaada802b6b0db06a70f0c39  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Fontes: validacao.json de 2026-11-30T15:52:58.566680+00:00 e CONTEXTO_IA.md de 2026-11-30T15:53:04.813516+00:00, fornecidos pelo mantenedor.
- Sete etapas técnicas aprovadas, todas com código de saída 0: build (2.544 linhas), PSCheck, Windows PowerShell 5.1, parser oficial, FND-02A, FND-02B1 e testes Python.
- FND-02A: 8/8 testes; FND-02B1: 12/12 testes; Python: 47/47 testes em 20,805 segundos. Total: 67 testes unitários.
- FND-02B1: códigos de saída zero e não zero, executável ausente após sucesso, limpeza do progresso, captura da saída, preferência do chamador preservada, reparos não confirmados, falhas totais, resultados mistos, aviso, sucesso total e nenhuma etapa selecionada: 12/12 aprovados.
- Branch feature/fnd-02b1-erros; HEAD pré-commit 74ad92c6506b10fefaada802b6b0db06a70f0c39. Contexto reconhece DOC-03 no merge 74ad92c.
- SHA-256 técnico correspondente: af43cfb4a31ed0090398ebf074a598b90ede9059ae830ec8b2c31fd5653a2d33. SHA-256 do StationCare.ps1: 872debbccea67bcc7ad4a9f9b7e7b408c0a299e29872d734658df30490049744.
- Impressão digital das entradas antes e depois igual: 6ecfe3dd85d484513cc39479c4efa663de421e0f558e097f1cb6389179e38add. O build adicionou StationCare.ps1 à lista de alterações esperadas.
- Bypass restrito ao processo indicado no relatório; homologação funcional explicitamente não executada.

**Pendencias e limites:**

- Integração da FND-02B1 à main ainda não confirmada; este registro é pré-commit.
- Não foram executados reparos reais DISM, SFC ou CHKDSK nesta homologação. A semântica completa dos códigos específicos de cada utilitário permanece pendente.
- Preferência global de erros, comandos diretos de rede/energia, coletas, backup/restauração e demais tarefas não foram integralmente revisados nesta entrega.
- FND-02B2, B3 e B4 pendentes; validação em ambiente de domínio, rollback, licença, disponibilidade do nome e avisos Problems pendentes.
- Integração automática do relatório ao manifesto e gravação documental transacional ainda não implementadas.

**Proxima acao:** Revisar o registro da FND-02B1, efetuar commit e merge e confirmar integração pelo Git. Depois iniciar FND-02B2 (tratamento de erros dos cmdlets), seguindo AGENTS.md e revisando os fontes atuais; FND-02B3 e B4, FND-03 e DOC-04 permanecem pendentes.
<!-- /validacao:FND-02B1 -->
